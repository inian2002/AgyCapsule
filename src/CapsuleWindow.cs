using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace AgyCapsule
{
    public class CapsuleWindow : Window
    {
        private readonly AppConfig _config;
        private readonly AgyClient _client;
        private ThemePalette _palette;

        private UsageSnapshot _snapshot;
        private List<HistoryPoint> _history;
        private string _lastError;

        // Top pet playground + main pill + edge-peek eye ear
        private readonly Grid _outerGrid;
        private readonly RowDefinition _petRowDef;
        private readonly Canvas _petCanvas;
        private readonly GeminiPetController _geminiPet;

        private readonly Border _pillBorder;
        private readonly Border _peekBorder;
        private readonly AliveEyeVisual _peekEye;

        private readonly Grid _orbHost;
        private readonly Ellipse _statusDot;
        private readonly DropShadowEffect _dotGlow;
        private readonly AliveEyeVisual _capsuleEye;

        // Single-line controls ("single_dual" & "mini")
        private readonly StackPanel _singleLinePanel;
        private readonly TextBlock _primaryTagText;
        private readonly TextBlock _primaryPctText;
        private readonly Border _primaryBarTrack;
        private readonly Border _primaryBarFill;
        private readonly TextBlock _countdownText;
        private readonly Border _divider;
        private readonly StackPanel _secondaryPanel;
        private readonly TextBlock _secondaryTagText;
        private readonly TextBlock _secondaryPctText;
        private readonly Border _secondaryBarTrack;
        private readonly Border _secondaryBarFill;

        // Double-line controls ("double_line")
        private readonly Grid _doubleLineGrid;
        private readonly TextBlock _dlRow1Tag;
        private readonly TextBlock _dlRow1Pct;
        private readonly Border _dlRow1Track;
        private readonly Border _dlRow1Fill;
        private readonly TextBlock _dlRow1CdP1;
        private readonly TextBlock _dlRow1CdP2Num;
        private readonly TextBlock _dlRow1CdP2Unit;
        private readonly TextBlock _dlRow1CdFull;
        private readonly TextBlock _dlRow2Tag;
        private readonly TextBlock _dlRow2Pct;
        private readonly Border _dlRow2Track;
        private readonly Border _dlRow2Fill;
        private readonly TextBlock _dlRow2CdP1;
        private readonly TextBlock _dlRow2CdP2Num;
        private readonly TextBlock _dlRow2CdP2Unit;
        private readonly TextBlock _dlRow2CdFull;

        private readonly DetailWindow _detailWindow;
        private readonly DispatcherTimer _secondTimer;
        private readonly DispatcherTimer _pollTimer;
        private readonly DispatcherTimer _autoHideTimer;
        private readonly DispatcherTimer _animTimer;
        private DateTime _lastAnimUtc = DateTime.UtcNow;
        private readonly System.Windows.Forms.NotifyIcon _trayIcon;

        private bool _isDragging;
        private bool _hasMoved;
        private Point _dragStartScreen;
        private double _dragStartLeft;
        private double _dragStartTop;
        private bool _isTucked;
        private double _expandedLeft;
        private double _expandedTop;
        private bool _isClosing;

        private readonly HashSet<string> _notifiedLowResetKeys = new HashSet<string>();
        private readonly Dictionary<string, double> _previousFractions = new Dictionary<string, double>();
        private readonly HashSet<string> _triggeredZeroRefreshKeys = new HashSet<string>();

        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunRegistryName = "AgyCapsule";
        private const double PetPlaygroundHeight = 52.0;
        private DateTime _mouseLeftDockedUtc = DateTime.MinValue;

        public CapsuleWindow()
        {
            _config = StorageHelper.LoadConfig();
            _client = new AgyClient();
            _palette = ThemePalette.FromName(_config.Theme);
            _history = StorageHelper.LoadHistory();

            Title = "AgyCapsule";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = _config.AlwaysOnTop;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            Opacity = _config.Opacity;
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");

            _outerGrid = new Grid { Margin = new Thickness(12, 4, 12, 12) };
            _petRowDef = new RowDefinition { Height = new GridLength(_config.PetEnabled ? PetPlaygroundHeight : 0) };
            _outerGrid.RowDefinitions.Add(_petRowDef);
            _outerGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // ================= GEMINI PET PLAYGROUND (Row 0) =================
            // Background = null ensures empty transparent sky is 100% click-through!
            _petCanvas = new Canvas
            {
                Height = PetPlaygroundHeight,
                Background = null,
                ClipToBounds = false,
                VerticalAlignment = VerticalAlignment.Bottom
            };
            Grid.SetRow(_petCanvas, 0);
            _outerGrid.Children.Add(_petCanvas);
            _geminiPet = new GeminiPetController(_petCanvas);
            _geminiPet.SetEnabled(_config.PetEnabled);

            // ================= MAIN CAPSULE (Row 1) =================
            _pillBorder = new Border
            {
                Height = 50,
                CornerRadius = new CornerRadius(25),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 5, 16, 5),
                Cursor = Cursors.Hand
            };
            DropShadowEffect pillShadow = new DropShadowEffect
            {
                BlurRadius = 16,
                ShadowDepth = 4,
                Direction = 270,
                Opacity = 0.34
            };
            _pillBorder.Effect = pillShadow;

            StackPanel outerRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Status Orb / Alive Minion Goggle Eye
            _orbHost = new Grid
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            _dotGlow = new DropShadowEffect
            {
                BlurRadius = 8,
                ShadowDepth = 0,
                Opacity = 0.85,
                Color = Color.FromRgb(56, 189, 248)
            };
            _statusDot = new Ellipse
            {
                Width = 8.5,
                Height = 8.5,
                Fill = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Effect = _dotGlow
            };
            _capsuleEye = new AliveEyeVisual(20);
            _capsuleEye.Root.Visibility = Visibility.Collapsed;
            _orbHost.Children.Add(_statusDot);
            _orbHost.Children.Add(_capsuleEye.Root);
            outerRow.Children.Add(_orbHost);

            // ================= SINGLE-LINE PANEL =================
            _singleLinePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            StackPanel primaryBlock = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel primaryTop = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _primaryTagText = new TextBlock
            {
                Text = "GEM",
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 4, 0)
            };
            _primaryPctText = new TextBlock
            {
                Text = "--%",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            primaryTop.Children.Add(_primaryTagText);
            primaryTop.Children.Add(_primaryPctText);

            Grid primaryBarGrid = new Grid { Width = 54, Height = 2.8, Margin = new Thickness(0, 2, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            _primaryBarTrack = new Border { CornerRadius = new CornerRadius(1.4) };
            _primaryBarFill = new Border { CornerRadius = new CornerRadius(1.4), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            primaryBarGrid.Children.Add(_primaryBarTrack);
            primaryBarGrid.Children.Add(_primaryBarFill);

            primaryBlock.Children.Add(primaryTop);
            primaryBlock.Children.Add(primaryBarGrid);
            _singleLinePanel.Children.Add(primaryBlock);

            _countdownText = new TextBlock
            {
                Text = "同步中",
                FontSize = 10.5,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            _singleLinePanel.Children.Add(_countdownText);

            _divider = new Border
            {
                Width = 1,
                Height = 16,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 10, 0)
            };
            _singleLinePanel.Children.Add(_divider);

            _secondaryPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel secondaryTop = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _secondaryTagText = new TextBlock
            {
                Text = "CLD",
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 4, 0)
            };
            _secondaryPctText = new TextBlock
            {
                Text = "--%",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            secondaryTop.Children.Add(_secondaryTagText);
            secondaryTop.Children.Add(_secondaryPctText);

            Grid secBarGrid = new Grid { Width = 46, Height = 2.8, Margin = new Thickness(0, 2, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            _secondaryBarTrack = new Border { CornerRadius = new CornerRadius(1.4) };
            _secondaryBarFill = new Border { CornerRadius = new CornerRadius(1.4), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            secBarGrid.Children.Add(_secondaryBarTrack);
            secBarGrid.Children.Add(_secondaryBarFill);

            _secondaryPanel.Children.Add(secondaryTop);
            _secondaryPanel.Children.Add(secBarGrid);
            _singleLinePanel.Children.Add(_secondaryPanel);

            outerRow.Children.Add(_singleLinePanel);

            // ================= DOUBLE-LINE GRID =================
            _doubleLineGrid = new Grid
            {
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            _doubleLineGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _doubleLineGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _doubleLineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) }); // Tag (5H / 7D)
            _doubleLineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) }); // Pct
            _doubleLineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) }); // Bar + breathing room
            _doubleLineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });    // Countdown

            // Row 1 (Primary 5h)
            _dlRow1Tag = new TextBlock { Text = "5H", FontSize = 9.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            _dlRow1Pct = new TextBlock { Text = "--%", FontSize = 11.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0) };
            Typography.SetNumeralAlignment(_dlRow1Pct, FontNumeralAlignment.Tabular);
            Grid dlBar1 = new Grid { Width = 48, Height = 4.5, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
            _dlRow1Track = new Border { CornerRadius = new CornerRadius(2.25) };
            _dlRow1Fill = new Border { CornerRadius = new CornerRadius(2.25), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            dlBar1.Children.Add(_dlRow1Track);
            dlBar1.Children.Add(_dlRow1Fill);

            Grid dlCd1 = CreateAlignedTimeGrid(0, out _dlRow1CdP1, out _dlRow1CdP2Num, out _dlRow1CdP2Unit, out _dlRow1CdFull);
            _dlRow1CdFull.Text = "同步中";

            Grid.SetRow(_dlRow1Tag, 0); Grid.SetColumn(_dlRow1Tag, 0);
            Grid.SetRow(_dlRow1Pct, 0); Grid.SetColumn(_dlRow1Pct, 1);
            Grid.SetRow(dlBar1, 0);     Grid.SetColumn(dlBar1, 2);
            Grid.SetRow(dlCd1, 0);      Grid.SetColumn(dlCd1, 3);

            // Row 2 (Primary Weekly)
            _dlRow2Tag = new TextBlock { Text = "7D", FontSize = 9.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            _dlRow2Pct = new TextBlock { Text = "--%", FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 4, 8, 0) };
            Typography.SetNumeralAlignment(_dlRow2Pct, FontNumeralAlignment.Tabular);
            Grid dlBar2 = new Grid { Width = 48, Height = 4.5, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 0) };
            _dlRow2Track = new Border { CornerRadius = new CornerRadius(2.25) };
            _dlRow2Fill = new Border { CornerRadius = new CornerRadius(2.25), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            dlBar2.Children.Add(_dlRow2Track);
            dlBar2.Children.Add(_dlRow2Fill);

            Grid dlCd2 = CreateAlignedTimeGrid(4, out _dlRow2CdP1, out _dlRow2CdP2Num, out _dlRow2CdP2Unit, out _dlRow2CdFull);
            _dlRow2CdFull.Text = "--";

            Grid.SetRow(_dlRow2Tag, 1); Grid.SetColumn(_dlRow2Tag, 0);
            Grid.SetRow(_dlRow2Pct, 1); Grid.SetColumn(_dlRow2Pct, 1);
            Grid.SetRow(dlBar2, 1);     Grid.SetColumn(dlBar2, 2);
            Grid.SetRow(dlCd2, 1);      Grid.SetColumn(dlCd2, 3);

            _doubleLineGrid.Children.Add(_dlRow1Tag);
            _doubleLineGrid.Children.Add(_dlRow1Pct);
            _doubleLineGrid.Children.Add(dlBar1);
            _doubleLineGrid.Children.Add(dlCd1);
            _doubleLineGrid.Children.Add(_dlRow2Tag);
            _doubleLineGrid.Children.Add(_dlRow2Pct);
            _doubleLineGrid.Children.Add(dlBar2);
            _doubleLineGrid.Children.Add(dlCd2);

            outerRow.Children.Add(_doubleLineGrid);

            _pillBorder.Child = outerRow;
            Grid.SetRow(_pillBorder, 1);
            _outerGrid.Children.Add(_pillBorder);

            // ================= EDGE-PEEK SINGLE-EYE EAR (Row 1, shown only when tucked!) =================
            _peekBorder = new Border
            {
                Width = 34,
                Height = 40,
                CornerRadius = new CornerRadius(20, 0, 0, 20),
                BorderThickness = new Thickness(1.6, 1.6, 0, 1.6),
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed,
                ToolTip = "移入展开 Antigravity 额度胶囊"
            };
            DropShadowEffect peekShadow = new DropShadowEffect
            {
                BlurRadius = 12,
                ShadowDepth = 2,
                Direction = 270,
                Opacity = 0.34
            };
            _peekBorder.Effect = peekShadow;
            _peekEye = new AliveEyeVisual(22);
            _peekEye.Root.HorizontalAlignment = HorizontalAlignment.Center;
            _peekEye.Root.VerticalAlignment = VerticalAlignment.Center;
            _peekBorder.Child = _peekEye.Root;
            Grid.SetRow(_peekBorder, 1);
            _outerGrid.Children.Add(_peekBorder);

            Content = _outerGrid;

            // Detail Window
            _detailWindow = new DetailWindow(_config);
            _detailWindow.RequestRefresh += delegate { TriggerFetch(true); };
            _detailWindow.RequestCycleTheme += delegate { SelectTheme(ThemePalette.NextThemeKey(_config.Theme)); };
            _detailWindow.RequestSelectTheme += delegate(string key) { SelectTheme(key); };
            _detailWindow.RequestCycleDisplayMode += delegate { CycleDisplayMode(); };
            _detailWindow.RequestToggleAutoHide += delegate { ToggleAutoHide(); };
            _detailWindow.RequestSetOpacity += delegate(double op) { SetOpacityValue(op); };
            _detailWindow.RequestSelectPrimaryGroup += delegate(string groupName)
            {
                _config.PrimaryGroup = groupName;
                StorageHelper.SaveConfig(_config);
                RenderCapsule();
                _detailWindow.UpdateData(_snapshot, _history, _config, _client.IsFetching, _lastError);
            };

            // Mouse events on main pill
            _pillBorder.MouseLeftButtonDown += OnPillMouseDown;
            _pillBorder.MouseMove += OnPillMouseMove;
            _pillBorder.MouseLeftButtonUp += OnPillMouseUp;
            _pillBorder.MouseDown += OnPillAuxMouseDown;
            _pillBorder.MouseRightButtonUp += OnPillRightClick;
            _pillBorder.MouseEnter += OnPillMouseEnter;
            _pillBorder.MouseLeave += OnPillMouseLeave;

            // Mouse events on edge-peek eye ear
            _peekBorder.MouseEnter += delegate
            {
                _mouseLeftDockedUtc = DateTime.MinValue;
                UntuckIfNeeded();
            };
            _peekBorder.MouseRightButtonUp += OnPillRightClick;
            _peekBorder.MouseLeftButtonUp += delegate
            {
                UntuckIfNeeded();
            };

            // System Tray Icon
            _trayIcon = new System.Windows.Forms.NotifyIcon();
            _trayIcon.Text = "AgyCapsule · Antigravity 额度监控";
            _trayIcon.Icon = CreateTrayIcon(100.0, true, _palette);
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object s, System.Windows.Forms.MouseEventArgs e)
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        UntuckIfNeeded();
                        Activate();
                        ToggleDetailWindow();
                    }));
                }
                else if (e.Button == System.Windows.Forms.MouseButtons.Right)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        ShowCapsuleContextMenu();
                    }));
                }
            };

            // Timers
            _secondTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _secondTimer.Tick += OnSecondTick;
            _secondTimer.Start();

            _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(_config.PollIntervalMinutes) };
            _pollTimer.Tick += delegate { TriggerFetch(false); };
            _pollTimer.Start();

            _autoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _autoHideTimer.Tick += delegate
            {
                if (_isTucked || !_config.EdgeAutoHide || string.IsNullOrEmpty(_config.DockedEdge) || _isDragging || _detailWindow.IsVisible)
                {
                    _mouseLeftDockedUtc = DateTime.MinValue;
                    return;
                }

                if (IsCursorNearWindow(10.0))
                {
                    _mouseLeftDockedUtc = DateTime.MinValue;
                }
                else
                {
                    if (_mouseLeftDockedUtc == DateTime.MinValue)
                    {
                        _mouseLeftDockedUtc = DateTime.UtcNow;
                    }
                    else if ((DateTime.UtcNow - _mouseLeftDockedUtc).TotalMilliseconds >= 750)
                    {
                        _mouseLeftDockedUtc = DateTime.MinValue;
                        TuckToEdge();
                    }
                }
            };
            _autoHideTimer.Start();

            // Smooth ~30fps animation loop for living Gemini pet & blinking alive eyes
            _animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();

            ApplyTheme();
            ApplyDisplayModeLayout();

            Loaded += OnLoaded;
            Closing += delegate
            {
                _isClosing = true;
                _secondTimer.Stop();
                _pollTimer.Stop();
                _autoHideTimer.Stop();
                _animTimer.Stop();
                if (_detailWindow != null)
                {
                    try { _detailWindow.Close(); } catch { }
                }
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
            };
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;
            double dt = (now - _lastAnimUtc).TotalSeconds;
            _lastAnimUtc = now;
            if (dt <= 0 || dt > 0.15) dt = 0.033;

            if (_isTucked)
            {
                _peekEye.TrackMouse(dt);
            }
            else
            {
                if (_palette.IsMinionStyle)
                {
                    _capsuleEye.TrackMouse(dt);
                }
                if (_config.PetEnabled)
                {
                    double roofW = _pillBorder.ActualWidth > 10 ? _pillBorder.ActualWidth : 220.0;
                    _petCanvas.Width = roofW;
                    _geminiPet.Tick(dt, roofW);
                }
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            PositionInitialWindow();

            UsageSnapshot cached = StorageHelper.LoadCachedSnapshot();
            if (cached != null)
            {
                _snapshot = cached;
                RecordBaselineFractions(cached);
                RenderCapsule();
                _detailWindow.UpdateData(_snapshot, _history, _config, false, null);
            }

            TriggerFetch(false);
        }

        private void PositionInitialWindow()
        {
            UpdateLayout();
            double workW = SystemParameters.WorkArea.Width;
            double workLeft = SystemParameters.WorkArea.Left;
            double workTop = SystemParameters.WorkArea.Top;

            if (_config.WindowLeft >= 0 && _config.WindowTop >= 0)
            {
                bool visibleOnAnyScreen = false;
                PresentationSource src = PresentationSource.FromVisual(this);
                double sx = 1.0, sy = 1.0;
                if (src != null && src.CompositionTarget != null)
                {
                    sx = src.CompositionTarget.TransformToDevice.M11;
                    sy = src.CompositionTarget.TransformToDevice.M22;
                }
                System.Drawing.Point pt = new System.Drawing.Point((int)(_config.WindowLeft * sx + 40), (int)(_config.WindowTop * sy + 35));
                System.Windows.Forms.Screen[] screens = System.Windows.Forms.Screen.AllScreens;
                for (int i = 0; i < screens.Length; i++)
                {
                    if (screens[i].WorkingArea.Contains(pt))
                    {
                        visibleOnAnyScreen = true;
                        break;
                    }
                }
                if (visibleOnAnyScreen)
                {
                    Left = _config.WindowLeft;
                    Top = _config.WindowTop;
                    _expandedLeft = Left;
                    _expandedTop = Top;
                    return;
                }
            }

            Left = workLeft + workW - ActualWidth - 18;
            Top = workTop + 18;
            _expandedLeft = Left;
            _expandedTop = Top;
        }

        private void TriggerFetch(bool manual)
        {
            bool started = _client.FetchAsync(_config.AgyPath, delegate(AgyFetchResult res)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_isClosing) return;
                    StopPulseAnimation();
                    _geminiPet.SetSyncing(false);

                    if (res.Success && res.Snapshot != null)
                    {
                        _lastError = null;
                        CheckQuotaAlerts(res.Snapshot);
                        _snapshot = res.Snapshot;
                        StorageHelper.SaveLatestRaw(res.RawJson);
                        _history = StorageHelper.AppendHistory(res.Snapshot);
                        RecordBaselineFractions(res.Snapshot);
                    }
                    else
                    {
                        _lastError = res.ErrorMessage;
                    }

                    RenderCapsule();
                    _detailWindow.UpdateData(_snapshot, _history, _config, false, _lastError);
                }));
            });

            if (started)
            {
                StartPulseAnimation();
                _geminiPet.SetSyncing(true);
                if (_snapshot == null)
                {
                    _countdownText.Text = "查询中...";
                    SetAlignedTimeFallback(_dlRow1CdP1, _dlRow1CdP2Num, _dlRow1CdP2Unit, _dlRow1CdFull, "查询中");
                }
                _detailWindow.UpdateFetchingState(true);
            }
        }

        private void RecordBaselineFractions(UsageSnapshot snap)
        {
            if (snap == null) return;
            for (int i = 0; i < snap.Groups.Count; i++)
            {
                QuotaGroup g = snap.Groups[i];
                for (int j = 0; j < g.Buckets.Count; j++)
                {
                    QuotaBucket b = g.Buckets[j];
                    if (!string.IsNullOrEmpty(b.Id))
                    {
                        _previousFractions[b.Id] = b.RemainingFraction;
                    }
                }
            }
        }

        private void CheckQuotaAlerts(UsageSnapshot next)
        {
            if (!_config.NotificationsEnabled || next == null) return;

            for (int i = 0; i < next.Groups.Count; i++)
            {
                QuotaGroup g = next.Groups[i];
                QuotaBucket b5 = g.GetBucket("5h");
                if (b5 == null || string.IsNullOrEmpty(b5.Id)) continue;

                double prevFrac;
                bool hasPrev = _previousFractions.TryGetValue(b5.Id, out prevFrac);

                double pct = b5.RemainingPercent;
                string cycleKey = b5.Id + "|" + (b5.ResetTimeUtc.HasValue ? b5.ResetTimeUtc.Value.ToString("yyyyMMddHHmm") : "none");
                if (pct <= _config.LowQuotaThresholdPercent && !_notifiedLowResetKeys.Contains(cycleKey))
                {
                    if (!hasPrev || prevFrac * 100.0 > _config.LowQuotaThresholdPercent)
                    {
                        _notifiedLowResetKeys.Add(cycleKey);
                        ShowBalloon(
                            "Antigravity 低额度提醒",
                            string.Format("{0} 5小时剩余仅 {1:F1}%，{2}",
                                g.Name, pct, StorageHelper.FormatCountdownFull(b5.GetRemainingTime(DateTime.UtcNow), b5.ResetTimeUtc)),
                            System.Windows.Forms.ToolTipIcon.Warning);
                    }
                }

                if (hasPrev && prevFrac < 0.92 && b5.RemainingFraction >= 0.99)
                {
                    ShowBalloon(
                        "Antigravity 额度已满血重置",
                        string.Format("{0} 5小时额度已恢复至 100%", g.Name),
                        System.Windows.Forms.ToolTipIcon.Info);
                }
            }
        }

        private void ShowBalloon(string title, string text, System.Windows.Forms.ToolTipIcon icon)
        {
            try
            {
                _trayIcon.ShowBalloonTip(4500, title, text, icon);
            }
            catch
            {
            }
        }

        private void OnSecondTick(object sender, EventArgs e)
        {
            if (_snapshot != null)
            {
                UpdateCountdownAndZeroCheck();
                if (_detailWindow.IsVisible)
                {
                    _detailWindow.TickCountdowns();
                }
            }
        }

        private void UpdateCountdownAndZeroCheck()
        {
            if (_snapshot == null) return;
            DateTime now = DateTime.UtcNow;

            QuotaGroup primary = _snapshot.FindPrimaryGroup(_config.PrimaryGroup);

            QuotaBucket p5 = primary != null ? primary.GetBucket("5h") : null;
            TimeSpan? p5Rem = p5 != null ? p5.GetRemainingTime(now) : null;
            _countdownText.Text = p5 != null ? StorageHelper.FormatCountdownShort(p5Rem) : "--";
            SetAlignedTime(_dlRow1CdP1, _dlRow1CdP2Num, _dlRow1CdP2Unit, _dlRow1CdFull, p5 != null, p5Rem);

            QuotaBucket pw = primary != null ? primary.GetBucket("weekly") : null;
            TimeSpan? pwRem = pw != null ? pw.GetRemainingTime(now) : null;
            SetAlignedTime(_dlRow2CdP1, _dlRow2CdP2Num, _dlRow2CdP2Unit, _dlRow2CdFull, pw != null, pwRem);

            for (int i = 0; i < _snapshot.Groups.Count; i++)
            {
                QuotaBucket bucket = _snapshot.Groups[i].GetBucket("5h");
                if (bucket != null && bucket.HasActiveReset)
                {
                    double secsLeft = (bucket.ResetTimeUtc.Value - now).TotalSeconds;
                    if (secsLeft <= -3 && secsLeft >= -60)
                    {
                        string key = bucket.Id + "|" + bucket.ResetTimeUtc.Value.ToString("o");
                        if (!_triggeredZeroRefreshKeys.Contains(key))
                        {
                            _triggeredZeroRefreshKeys.Add(key);
                            TriggerFetch(false);
                        }
                    }
                }
            }
        }

        private static Grid CreateAlignedTimeGrid(
            double topMargin,
            out TextBlock part1,
            out TextBlock part2Num,
            out TextBlock part2Unit,
            out TextBlock fullText)
        {
            // Column-aligned time layout: [3h] [44][m] aligns strictly with [5d] [17][h]
            Grid g = new Grid
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, topMargin, 0, 0),
                Width = 40
            };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(17) }); // "3h" / "5d"
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) }); // "44" / "17"
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(11) }); // "m" / "h"

            part1 = new TextBlock
            {
                FontSize = 10,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 2, 0)
            };
            Typography.SetNumeralAlignment(part1, FontNumeralAlignment.Tabular);

            part2Num = new TextBlock
            {
                FontSize = 10,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Typography.SetNumeralAlignment(part2Num, FontNumeralAlignment.Tabular);

            part2Unit = new TextBlock
            {
                FontSize = 10,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0.5, 0, 0, 0)
            };

            fullText = new TextBlock
            {
                FontSize = 10,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Visibility = Visibility.Collapsed
            };

            Grid.SetColumn(part1, 0);
            Grid.SetColumn(part2Num, 1);
            Grid.SetColumn(part2Unit, 2);
            Grid.SetColumn(fullText, 0);
            Grid.SetColumnSpan(fullText, 3);

            g.Children.Add(part1);
            g.Children.Add(part2Num);
            g.Children.Add(part2Unit);
            g.Children.Add(fullText);
            return g;
        }

        private static void SetAlignedTimeFallback(TextBlock p1, TextBlock p2n, TextBlock p2u, TextBlock full, string text)
        {
            p1.Visibility = Visibility.Collapsed;
            p2n.Visibility = Visibility.Collapsed;
            p2u.Visibility = Visibility.Collapsed;
            full.Visibility = Visibility.Visible;
            full.Text = text;
        }

        private static void SetAlignedTime(TextBlock p1, TextBlock p2n, TextBlock p2u, TextBlock full, bool hasBucket, TimeSpan? rem)
        {
            if (!hasBucket)
            {
                SetAlignedTimeFallback(p1, p2n, p2u, full, "--");
                return;
            }
            if (!rem.HasValue)
            {
                SetAlignedTimeFallback(p1, p2n, p2u, full, "满血");
                return;
            }
            TimeSpan t = rem.Value;
            if (t.TotalSeconds <= 1)
            {
                SetAlignedTimeFallback(p1, p2n, p2u, full, "重置中");
                return;
            }

            p1.Visibility = Visibility.Visible;
            p2n.Visibility = Visibility.Visible;
            p2u.Visibility = Visibility.Visible;
            full.Visibility = Visibility.Collapsed;

            if (t.TotalDays >= 1)
            {
                p1.Text = string.Format("{0}d", (int)t.TotalDays);
                p2n.Text = string.Format("{0:D2}", t.Hours);
                p2u.Text = "h";
            }
            else if (t.TotalHours >= 1)
            {
                p1.Text = string.Format("{0}h", (int)t.TotalHours);
                p2n.Text = string.Format("{0:D2}", t.Minutes);
                p2u.Text = "m";
            }
            else
            {
                p1.Text = string.Format("{0}m", t.Minutes);
                p2n.Text = string.Format("{0:D2}", t.Seconds);
                p2u.Text = "s";
            }
        }

        private QuotaGroup FindSecondaryGroup(QuotaGroup primary)
        {
            if (_snapshot == null) return null;
            for (int i = 0; i < _snapshot.Groups.Count; i++)
            {
                if (_snapshot.Groups[i] != primary) return _snapshot.Groups[i];
            }
            return null;
        }

        private void RenderCapsule()
        {
            if (_snapshot == null || _snapshot.Groups.Count == 0)
            {
                _primaryTagText.Text = "AGY";
                _primaryPctText.Text = "--%";
                _primaryBarFill.Width = 0;
                _secondaryTagText.Text = "CLD";
                _secondaryPctText.Text = "--%";
                _secondaryBarFill.Width = 0;
                _countdownText.Text = _client.IsFetching ? "查询中" : "未连接";

                _dlRow1Tag.Text = "5H";
                _dlRow1Pct.Text = "--%";
                _dlRow1Fill.Width = 0;
                SetAlignedTimeFallback(_dlRow1CdP1, _dlRow1CdP2Num, _dlRow1CdP2Unit, _dlRow1CdFull, _client.IsFetching ? "查询中" : "未连接");
                _dlRow2Tag.Text = "7D";
                _dlRow2Pct.Text = "--%";
                _dlRow2Fill.Width = 0;
                SetAlignedTimeFallback(_dlRow2CdP1, _dlRow2CdP2Num, _dlRow2CdP2Unit, _dlRow2CdFull, "--");
                return;
            }

            QuotaGroup primary = _snapshot.FindPrimaryGroup(_config.PrimaryGroup);
            QuotaGroup secondary = FindSecondaryGroup(primary);

            // Primary 5h
            QuotaBucket p5 = primary.GetBucket("5h");
            double pPct = p5 != null ? p5.RemainingPercent : 100.0;
            Color pColor = _palette.GetQuotaColor(pPct);
            string pPctStr = string.Format("{0:F0}%", Math.Round(pPct));

            _primaryTagText.Text = primary.ShortTag;
            _primaryPctText.Text = pPctStr;
            _primaryBarFill.Background = new SolidColorBrush(pColor);
            _primaryBarFill.Width = Math.Max(pPct > 0 ? 3.0 : 0.0, 54.0 * (pPct / 100.0));

            _dlRow1Tag.Text = "5H";
            _dlRow1Pct.Text = pPctStr;
            _dlRow1Fill.Background = new SolidColorBrush(pColor);
            _dlRow1Fill.Width = Math.Max(pPct > 0 ? 4.5 : 0.0, 48.0 * (pPct / 100.0));

            // Primary Weekly (Row 2 in double-line mode)
            QuotaBucket pw = primary.GetBucket("weekly");
            double pwPct = pw != null ? pw.RemainingPercent : 100.0;
            Color pwColor = pwPct < 25.0 ? _palette.GetQuotaColor(pwPct) : _palette.WeeklyAccent;
            string pwPctStr = string.Format("{0:F0}%", Math.Round(pwPct));

            _dlRow2Tag.Text = "7D";
            _dlRow2Pct.Text = pwPctStr;
            _dlRow2Fill.Background = new SolidColorBrush(pwColor);
            _dlRow2Fill.Width = Math.Max(pwPct > 0 ? 4.5 : 0.0, 48.0 * (pwPct / 100.0));

            if (!_client.IsFetching)
            {
                _statusDot.Fill = new SolidColorBrush(pColor);
                _dotGlow.Color = pColor;
            }
            _capsuleEye.ApplyTheme(_palette, pColor);
            _peekEye.ApplyTheme(_palette, pColor);

            // Secondary (used in single-line dual mode)
            if (secondary != null)
            {
                QuotaBucket s5 = secondary.GetBucket("5h");
                double sPct = s5 != null ? s5.RemainingPercent : 100.0;
                Color sColor = _palette.GetQuotaColor(sPct);
                string sPctStr = string.Format("{0:F0}%", Math.Round(sPct));

                _secondaryTagText.Text = secondary.ShortTag;
                _secondaryPctText.Text = sPctStr;
                _secondaryBarFill.Background = new SolidColorBrush(sColor);
                _secondaryBarFill.Width = Math.Max(sPct > 0 ? 3.0 : 0.0, 46.0 * (sPct / 100.0));
            }

            UpdateCountdownAndZeroCheck();
            ApplyDisplayModeLayout();

            string tip = string.Format("AgyCapsule · {0} 5H {1} | 周 {2}", primary.ShortTag, pPctStr, pwPctStr);
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;

            System.Drawing.Icon oldIcon = _trayIcon.Icon;
            _trayIcon.Icon = CreateTrayIcon(pPct, false, _palette);
            if (oldIcon != null) oldIcon.Dispose();
        }

        private void ApplyDisplayModeLayout()
        {
            string mode = _config.DisplayMode ?? "double_line";
            bool isDouble = string.Equals(mode, "double_line", StringComparison.OrdinalIgnoreCase);
            bool isMini = string.Equals(mode, "mini", StringComparison.OrdinalIgnoreCase);

            if (isDouble)
            {
                _singleLinePanel.Visibility = Visibility.Collapsed;
                _doubleLineGrid.Visibility = Visibility.Visible;
                _pillBorder.Height = 50;
                _pillBorder.CornerRadius = new CornerRadius(25);
                _pillBorder.Padding = new Thickness(13, 5, 16, 5);
            }
            else
            {
                _singleLinePanel.Visibility = Visibility.Visible;
                _doubleLineGrid.Visibility = Visibility.Collapsed;
                _pillBorder.Height = isMini ? 34 : 36;
                _pillBorder.CornerRadius = new CornerRadius(isMini ? 17 : 18);
                _pillBorder.Padding = new Thickness(12, 0, 14, 0);

                bool showSecondary = !isMini && (_snapshot == null || _snapshot.Groups.Count > 1);
                _divider.Visibility = showSecondary ? Visibility.Visible : Visibility.Collapsed;
                _secondaryPanel.Visibility = showSecondary ? Visibility.Visible : Visibility.Collapsed;
                _primaryTagText.Visibility = isMini ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private void ApplyTheme()
        {
            _palette = ThemePalette.FromName(_config.Theme);
            _pillBorder.Background = _palette.CreateCapsuleBrush(false);
            _pillBorder.BorderBrush = new SolidColorBrush(_palette.CapsuleBorder);
            _pillBorder.BorderThickness = new Thickness(_palette.CapsuleBorderThickness);

            _peekBorder.Background = _palette.CreateCapsuleBrush(false);
            _peekBorder.BorderBrush = new SolidColorBrush(_palette.CapsuleBorder);

            DropShadowEffect sh = _pillBorder.Effect as DropShadowEffect;
            if (sh != null)
            {
                sh.Color = _palette.ShadowColor;
                sh.Opacity = _palette.IsDark ? 0.44 : (_palette.IsMinionStyle ? 0.28 : 0.18);
            }

            _statusDot.Visibility = _palette.IsMinionStyle ? Visibility.Collapsed : Visibility.Visible;
            _capsuleEye.Root.Visibility = _palette.IsMinionStyle ? Visibility.Visible : Visibility.Collapsed;

            Brush mutedBrush = new SolidColorBrush(_palette.TextMuted);
            Brush primaryBrush = new SolidColorBrush(_palette.TextPrimary);
            Brush secBrush = new SolidColorBrush(_palette.TextSecondary);
            Brush trackBrush = new SolidColorBrush(_palette.TrackBg);

            _primaryTagText.Foreground = mutedBrush;
            _primaryPctText.Foreground = primaryBrush;
            _primaryBarTrack.Background = trackBrush;
            _countdownText.Foreground = secBrush;
            _divider.Background = new SolidColorBrush(_palette.Divider);
            _secondaryTagText.Foreground = mutedBrush;
            _secondaryPctText.Foreground = primaryBrush;
            _secondaryBarTrack.Background = trackBrush;

            _dlRow1Tag.Foreground = mutedBrush;
            _dlRow1Pct.Foreground = primaryBrush;
            _dlRow1Track.Background = trackBrush;
            _dlRow1CdP1.Foreground = secBrush;
            _dlRow1CdP2Num.Foreground = secBrush;
            _dlRow1CdP2Unit.Foreground = secBrush;
            _dlRow1CdFull.Foreground = secBrush;
            _dlRow2Tag.Foreground = mutedBrush;
            _dlRow2Pct.Foreground = primaryBrush;
            _dlRow2Track.Background = trackBrush;
            _dlRow2CdP1.Foreground = secBrush;
            _dlRow2CdP2Num.Foreground = secBrush;
            _dlRow2CdP2Unit.Foreground = secBrush;
            _dlRow2CdFull.Foreground = secBrush;

            _geminiPet.ApplyTheme(_palette);
            _detailWindow.ApplyTheme(_palette);
            RenderCapsule();
        }

        private void StartPulseAnimation()
        {
            _statusDot.Fill = new SolidColorBrush(_palette.SyncAccent);
            _dotGlow.Color = _palette.SyncAccent;
            DoubleAnimation pulse = new DoubleAnimation(1.0, 0.28, TimeSpan.FromMilliseconds(650));
            pulse.AutoReverse = true;
            pulse.RepeatBehavior = RepeatBehavior.Forever;
            _orbHost.BeginAnimation(OpacityProperty, pulse);
        }

        private void StopPulseAnimation()
        {
            _orbHost.BeginAnimation(OpacityProperty, null);
            _orbHost.Opacity = 1.0;
        }

        // --- Dragging & Click Handling ---

        private void OnPillMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            UntuckIfNeeded();
            _isDragging = true;
            _hasMoved = false;
            _dragStartScreen = PointToScreen(e.GetPosition(this));
            _dragStartLeft = Left;
            _dragStartTop = Top;
            _pillBorder.CaptureMouse();
        }

        private void OnPillMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;
            Point currentScreen = PointToScreen(e.GetPosition(this));

            PresentationSource src = PresentationSource.FromVisual(this);
            double scaleX = 1.0, scaleY = 1.0;
            if (src != null && src.CompositionTarget != null)
            {
                scaleX = src.CompositionTarget.TransformFromDevice.M11;
                scaleY = src.CompositionTarget.TransformFromDevice.M22;
            }

            double dx = (currentScreen.X - _dragStartScreen.X) * scaleX;
            double dy = (currentScreen.Y - _dragStartScreen.Y) * scaleY;

            if (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)
            {
                _hasMoved = true;
                if (_detailWindow.IsVisible)
                {
                    _detailWindow.HideSmooth();
                }
            }

            if (_hasMoved)
            {
                Left = _dragStartLeft + dx;
                Top = _dragStartTop + dy;
            }
        }

        private void OnPillMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _pillBorder.ReleaseMouseCapture();

            if (_hasMoved)
            {
                SnapToScreenEdgeAndSave();
            }
            else
            {
                if ((DateTime.UtcNow - _detailWindow.LastHiddenUtc).TotalMilliseconds > 220)
                {
                    ToggleDetailWindow();
                }
            }
        }

        private void OnPillAuxMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle)
            {
                TriggerFetch(true);
            }
        }

        private void OnPillRightClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            ShowCapsuleContextMenu();
        }

        private void OnPillMouseEnter(object sender, MouseEventArgs e)
        {
            _mouseLeftDockedUtc = DateTime.MinValue;
            _pillBorder.Background = _palette.CreateCapsuleBrush(true);
            UntuckIfNeeded();
        }

        private void OnPillMouseLeave(object sender, MouseEventArgs e)
        {
            _pillBorder.Background = _palette.CreateCapsuleBrush(false);
        }

        private bool IsCursorNearWindow(double padDip)
        {
            try
            {
                PresentationSource src = PresentationSource.FromVisual(this);
                double fromDevX = 1.0, fromDevY = 1.0;
                if (src != null && src.CompositionTarget != null)
                {
                    fromDevX = src.CompositionTarget.TransformFromDevice.M11;
                    fromDevY = src.CompositionTarget.TransformFromDevice.M22;
                }
                System.Drawing.Point mp = System.Windows.Forms.Control.MousePosition;
                double mx = mp.X * fromDevX;
                double my = mp.Y * fromDevY;

                return mx >= Left - padDip && mx <= Left + ActualWidth + padDip &&
                       my >= Top - padDip && my <= Top + ActualHeight + padDip;
            }
            catch
            {
                return IsMouseOver;
            }
        }

        private void GetMonitorWorkArea(out double workLeft, out double workTop, out double workRight, out double workBottom)
        {
            PresentationSource src = PresentationSource.FromVisual(this);
            double toDevX = 1.0, toDevY = 1.0, fromDevX = 1.0, fromDevY = 1.0;
            if (src != null && src.CompositionTarget != null)
            {
                toDevX = src.CompositionTarget.TransformToDevice.M11;
                toDevY = src.CompositionTarget.TransformToDevice.M22;
                fromDevX = src.CompositionTarget.TransformFromDevice.M11;
                fromDevY = src.CompositionTarget.TransformFromDevice.M22;
            }

            System.Drawing.Point centerPx = new System.Drawing.Point(
                (int)((Left + ActualWidth / 2.0) * toDevX),
                (int)((Top + ActualHeight / 2.0) * toDevY));
            System.Windows.Forms.Screen scr = System.Windows.Forms.Screen.FromPoint(centerPx);

            workLeft = scr.WorkingArea.Left * fromDevX;
            workTop = scr.WorkingArea.Top * fromDevY;
            workRight = scr.WorkingArea.Right * fromDevX;
            workBottom = scr.WorkingArea.Bottom * fromDevY;
        }

        private void SnapToScreenEdgeAndSave()
        {
            double workLeft, workTop, workRight, workBottom;
            GetMonitorWorkArea(out workLeft, out workTop, out workRight, out workBottom);

            const double snapDist = 42.0;
            string edge = "";
            double petH = _config.PetEnabled ? PetPlaygroundHeight : 0.0;
            double winW = ActualWidth > 20 ? ActualWidth : 240.0;
            double winH = ActualHeight > 20 ? ActualHeight : 90.0;

            // Use <= / >= so dragging firmly against OR slightly past the screen edge ALWAYS snaps!
            if ((Left + 12.0) <= workLeft + snapDist)
            {
                Left = workLeft - 10.0;
                edge = "Left";
            }
            else if ((Left + winW - 12.0) >= workRight - snapDist)
            {
                Left = workRight - winW + 10.0;
                edge = "Right";
            }

            if ((Top + 4.0 + petH) <= workTop + snapDist)
            {
                Top = workTop - 4.0 - petH;
                if (string.IsNullOrEmpty(edge)) edge = "Top";
            }
            else if (Top + winH - 12.0 > workBottom)
            {
                Top = workBottom - winH + 10.0;
            }

            _expandedLeft = Left;
            _expandedTop = Top;
            _config.WindowLeft = Left;
            _config.WindowTop = Top;
            _config.DockedEdge = edge;
            _mouseLeftDockedUtc = DateTime.MinValue;
            StorageHelper.SaveConfig(_config);
        }

        private void TuckToEdge()
        {
            if (_isTucked || string.IsNullOrEmpty(_config.DockedEdge)) return;
            _expandedLeft = Left;
            _expandedTop = Top;

            double workLeft, workTop, workRight, workBottom;
            GetMonitorWorkArea(out workLeft, out workTop, out workRight, out workBottom);

            double petH = _config.PetEnabled ? PetPlaygroundHeight : 0.0;
            double pillTopScreen = _expandedTop + 4.0 + petH;
            double bThick = Math.Max(1.4, _palette.CapsuleBorderThickness);

            // Switch to sleek single-eye side ear clinging flush to the screen edge!
            _pillBorder.Visibility = Visibility.Collapsed;
            _petCanvas.Visibility = Visibility.Collapsed;
            _petRowDef.Height = new GridLength(0);
            _peekBorder.Visibility = Visibility.Visible;

            if (_config.DockedEdge == "Left")
            {
                _peekBorder.Width = 34;
                _peekBorder.Height = 40;
                _peekBorder.HorizontalAlignment = HorizontalAlignment.Left;
                _peekBorder.CornerRadius = new CornerRadius(0, 20, 20, 0);
                _peekBorder.BorderThickness = new Thickness(0, bThick, bThick, bThick);
                UpdateLayout();
                Left = workLeft - 12.0; // Margin.Left is 12 -> flush with Left edge
                Top = Math.Max(workTop, Math.Min(workBottom - 44.0, pillTopScreen + ((_pillBorder.Height - _peekBorder.Height) / 2.0) - 4.0));
            }
            else if (_config.DockedEdge == "Right")
            {
                _peekBorder.Width = 34;
                _peekBorder.Height = 40;
                _peekBorder.HorizontalAlignment = HorizontalAlignment.Right;
                _peekBorder.CornerRadius = new CornerRadius(20, 0, 0, 20);
                _peekBorder.BorderThickness = new Thickness(bThick, bThick, 0, bThick);
                UpdateLayout();
                Left = workRight - (12.0 + _peekBorder.Width); // Flush with Right edge
                Top = Math.Max(workTop, Math.Min(workBottom - 44.0, pillTopScreen + ((_pillBorder.Height - _peekBorder.Height) / 2.0) - 4.0));
            }
            else if (_config.DockedEdge == "Top")
            {
                _peekBorder.Width = 42;
                _peekBorder.Height = 32;
                _peekBorder.HorizontalAlignment = HorizontalAlignment.Center;
                _peekBorder.CornerRadius = new CornerRadius(0, 0, 20, 20);
                _peekBorder.BorderThickness = new Thickness(bThick, 0, bThick, bThick);
                UpdateLayout();
                Left = Math.Max(workLeft, Math.Min(workRight - 66.0, _expandedLeft + (ActualWidth - (_peekBorder.Width + 24.0)) / 2.0));
                Top = workTop - 4.0; // Flush with Top edge
            }

            _isTucked = true;

            DoubleAnimation popIn = new DoubleAnimation(0.55, _config.Opacity, TimeSpan.FromMilliseconds(160));
            BeginAnimation(OpacityProperty, popIn);
        }

        private void UntuckIfNeeded()
        {
            if (!_isTucked) return;
            _isTucked = false;

            _peekBorder.Visibility = Visibility.Collapsed;
            _petRowDef.Height = new GridLength(_config.PetEnabled ? PetPlaygroundHeight : 0);
            _petCanvas.Visibility = _config.PetEnabled ? Visibility.Visible : Visibility.Collapsed;
            _pillBorder.Visibility = Visibility.Visible;
            UpdateLayout();

            Left = _expandedLeft;
            Top = _expandedTop;

            DoubleAnimation fadeIn = new DoubleAnimation(0.65, _config.Opacity, TimeSpan.FromMilliseconds(140));
            BeginAnimation(OpacityProperty, fadeIn);
        }

        private void ToggleDetailWindow()
        {
            if (_detailWindow.IsVisible)
            {
                _detailWindow.HideSmooth();
            }
            else
            {
                _detailWindow.UpdateData(_snapshot, _history, _config, _client.IsFetching, _lastError);
                _detailWindow.ShowNear(this);
            }
        }

        // --- Settings & Context Menu ---

        private void SelectTheme(string themeKey)
        {
            _config.Theme = themeKey;
            StorageHelper.SaveConfig(_config);
            ApplyTheme();
            _detailWindow.UpdateData(_snapshot, _history, _config, _client.IsFetching, _lastError);
        }

        private void SetOpacityValue(double op)
        {
            if (op < 0.2) op = 0.2;
            if (op > 1.0) op = 1.0;
            _config.Opacity = op;
            BeginAnimation(OpacityProperty, null);
            Opacity = op;
            StorageHelper.SaveConfig(_config);
        }

        private void SetPetEnabled(bool enabled)
        {
            _config.PetEnabled = enabled;
            StorageHelper.SaveConfig(_config);
            _geminiPet.SetEnabled(enabled);
            if (!_isTucked)
            {
                _petRowDef.Height = new GridLength(enabled ? PetPlaygroundHeight : 0);
                _petCanvas.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void SetDisplayMode(string mode)
        {
            _config.DisplayMode = mode;
            _config.MiniMode = string.Equals(mode, "mini", StringComparison.OrdinalIgnoreCase);
            StorageHelper.SaveConfig(_config);
            ApplyDisplayModeLayout();
            _detailWindow.UpdateData(_snapshot, _history, _config, _client.IsFetching, _lastError);
        }

        private void CycleDisplayMode()
        {
            string cur = _config.DisplayMode ?? "double_line";
            if (string.Equals(cur, "double_line", StringComparison.OrdinalIgnoreCase))
            {
                SetDisplayMode("single_dual");
            }
            else if (string.Equals(cur, "single_dual", StringComparison.OrdinalIgnoreCase))
            {
                SetDisplayMode("mini");
            }
            else
            {
                SetDisplayMode("double_line");
            }
        }

        private void ToggleAutoHide()
        {
            _config.EdgeAutoHide = !_config.EdgeAutoHide;
            StorageHelper.SaveConfig(_config);
            if (!_config.EdgeAutoHide)
            {
                UntuckIfNeeded();
            }
            else if (string.IsNullOrEmpty(_config.DockedEdge))
            {
                double workLeft, workTop, workRight, workBottom;
                GetMonitorWorkArea(out workLeft, out workTop, out workRight, out workBottom);
                Left = workRight - ActualWidth + 10;
                _expandedLeft = Left;
                _expandedTop = Top;
                _config.WindowLeft = Left;
                _config.DockedEdge = "Right";
                StorageHelper.SaveConfig(_config);
            }
            _detailWindow.UpdateData(_snapshot, _history, _config, _client.IsFetching, _lastError);
        }

        private void ShowCapsuleContextMenu()
        {
            ContextMenu menu = new ContextMenu();

            MenuItem miRefresh = new MenuItem { Header = _client.IsFetching ? "正在刷新..." : "立即刷新额度  (中键)" };
            miRefresh.IsEnabled = !_client.IsFetching;
            miRefresh.Click += delegate { TriggerFetch(true); };
            menu.Items.Add(miRefresh);

            MenuItem miDetail = new MenuItem { Header = _detailWindow.IsVisible ? "收起详情面板" : "展开详情面板" };
            miDetail.Click += delegate { UntuckIfNeeded(); ToggleDetailWindow(); };
            menu.Items.Add(miDetail);

            menu.Items.Add(new Separator());

            // Mode submenu
            string curMode = _config.DisplayMode ?? "double_line";
            MenuItem miMode = new MenuItem { Header = "胶囊样式" };
            MenuItem miDouble = new MenuItem
            {
                Header = "双行胶囊 (Gemini 5H + 周额度)",
                IsCheckable = true,
                IsChecked = string.Equals(curMode, "double_line", StringComparison.OrdinalIgnoreCase)
            };
            miDouble.Click += delegate { SetDisplayMode("double_line"); };

            MenuItem miSingle = new MenuItem
            {
                Header = "单行双显 (GEM + 倒计时 | CLD)",
                IsCheckable = true,
                IsChecked = string.Equals(curMode, "single_dual", StringComparison.OrdinalIgnoreCase)
            };
            miSingle.Click += delegate { SetDisplayMode("single_dual"); };

            MenuItem miMini = new MenuItem
            {
                Header = "超迷你单显 (单模型 + 倒计时)",
                IsCheckable = true,
                IsChecked = string.Equals(curMode, "mini", StringComparison.OrdinalIgnoreCase)
            };
            miMini.Click += delegate { SetDisplayMode("mini"); };

            miMode.Items.Add(miDouble);
            miMode.Items.Add(miSingle);
            miMode.Items.Add(miMini);
            menu.Items.Add(miMode);

            // Theme submenu (7 themes!)
            MenuItem miTheme = new MenuItem { Header = "外观主题 (" + _palette.DisplayName + ")" };
            List<ThemePalette> themes = ThemePalette.AllThemes();
            for (int i = 0; i < themes.Count; i++)
            {
                ThemePalette t = themes[i];
                string keyCopy = t.Key;
                MenuItem tItem = new MenuItem
                {
                    Header = t.DisplayName,
                    IsCheckable = true,
                    IsChecked = string.Equals(_palette.Key, t.Key, StringComparison.OrdinalIgnoreCase)
                };
                tItem.Click += delegate { SelectTheme(keyCopy); };
                miTheme.Items.Add(tItem);
            }
            menu.Items.Add(miTheme);

            // Opacity submenu (9 fine-grained steps 20% ~ 100%, plus smooth slider in detail card!)
            MenuItem miOpacity = new MenuItem { Header = string.Format("透明度 ({0:F0}%)", _config.Opacity * 100) };
            double[] ops = new double[] { 1.0, 0.9, 0.8, 0.7, 0.6, 0.5, 0.4, 0.3, 0.2 };
            for (int i = 0; i < ops.Length; i++)
            {
                double op = ops[i];
                MenuItem opItem = new MenuItem
                {
                    Header = string.Format("{0:F0}%", op * 100),
                    IsCheckable = true,
                    IsChecked = Math.Abs(_config.Opacity - op) < 0.045
                };
                opItem.Click += delegate
                {
                    SetOpacityValue(op);
                    _detailWindow.UpdateData(_snapshot, _history, _config, _client.IsFetching, _lastError);
                };
                miOpacity.Items.Add(opItem);
            }
            menu.Items.Add(miOpacity);

            // Poll interval submenu
            MenuItem miInterval = new MenuItem { Header = "自动刷新频率" };
            int[] mins = new int[] { 2, 5, 10, 15 };
            for (int i = 0; i < mins.Length; i++)
            {
                int m = mins[i];
                MenuItem mItem = new MenuItem
                {
                    Header = string.Format("每 {0} 分钟", m),
                    IsCheckable = true,
                    IsChecked = _config.PollIntervalMinutes == m
                };
                mItem.Click += delegate
                {
                    _config.PollIntervalMinutes = m;
                    _pollTimer.Interval = TimeSpan.FromMinutes(m);
                    StorageHelper.SaveConfig(_config);
                };
                miInterval.Items.Add(mItem);
            }
            menu.Items.Add(miInterval);

            menu.Items.Add(new Separator());

            MenuItem miPet = new MenuItem { Header = "Gemini 象形字小人 (顶部玩耍)", IsCheckable = true, IsChecked = _config.PetEnabled };
            miPet.Click += delegate { SetPetEnabled(!_config.PetEnabled); };
            menu.Items.Add(miPet);

            MenuItem miTuckNow = new MenuItem { Header = "立即贴边缩成一只眼" };
            miTuckNow.Click += delegate
            {
                _config.EdgeAutoHide = true;
                if (string.IsNullOrEmpty(_config.DockedEdge))
                {
                    double workLeft, workTop, workRight, workBottom;
                    GetMonitorWorkArea(out workLeft, out workTop, out workRight, out workBottom);
                    double center = Left + ActualWidth / 2.0;
                    if (center - workLeft < workRight - center)
                    {
                        Left = workLeft - 10.0;
                        _config.DockedEdge = "Left";
                    }
                    else
                    {
                        Left = workRight - ActualWidth + 10.0;
                        _config.DockedEdge = "Right";
                    }
                    _expandedLeft = Left;
                    _expandedTop = Top;
                    _config.WindowLeft = Left;
                    _config.WindowTop = Top;
                }
                StorageHelper.SaveConfig(_config);
                if (_detailWindow.IsVisible) _detailWindow.HideSmooth();
                TuckToEdge();
            };
            menu.Items.Add(miTuckNow);

            MenuItem miEdge = new MenuItem { Header = "贴边只露一只眼 (自动隐藏)", IsCheckable = true, IsChecked = _config.EdgeAutoHide };
            miEdge.Click += delegate { ToggleAutoHide(); };
            menu.Items.Add(miEdge);

            MenuItem miTop = new MenuItem { Header = "始终置顶", IsCheckable = true, IsChecked = _config.AlwaysOnTop };
            miTop.Click += delegate
            {
                _config.AlwaysOnTop = !_config.AlwaysOnTop;
                Topmost = _config.AlwaysOnTop;
                StorageHelper.SaveConfig(_config);
            };
            menu.Items.Add(miTop);

            MenuItem miNotify = new MenuItem { Header = "低额度 & 满血提醒", IsCheckable = true, IsChecked = _config.NotificationsEnabled };
            miNotify.Click += delegate
            {
                _config.NotificationsEnabled = !_config.NotificationsEnabled;
                StorageHelper.SaveConfig(_config);
            };
            menu.Items.Add(miNotify);

            MenuItem miStartup = new MenuItem { Header = "开机自动启动", IsCheckable = true, IsChecked = IsAutoStartEnabled() };
            miStartup.Click += delegate { SetAutoStart(!IsAutoStartEnabled()); };
            menu.Items.Add(miStartup);

            menu.Items.Add(new Separator());

            MenuItem miFolder = new MenuItem { Header = "打开程序与配置目录" };
            miFolder.Click += delegate
            {
                try { Process.Start("explorer.exe", StorageHelper.BaseDir); } catch { }
            };
            menu.Items.Add(miFolder);

            MenuItem miExit = new MenuItem { Header = "退出 AgyCapsule" };
            miExit.Click += delegate { Application.Current.Shutdown(); };
            menu.Items.Add(miExit);

            menu.IsOpen = true;
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunRegistryName);
                    return val != null && !string.IsNullOrEmpty(Convert.ToString(val));
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exe = Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue(RunRegistryName, "\"" + exe + "\"");
                    }
                    else
                    {
                        key.DeleteValue(RunRegistryName, false);
                    }
                }
            }
            catch
            {
            }
        }

        private static System.Drawing.Icon CreateTrayIcon(double percent, bool syncing, ThemePalette palette)
        {
            using (System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(32, 32))
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Transparent);

                if (palette != null && palette.IsMinionStyle)
                {
                    using (System.Drawing.SolidBrush yellow = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 255, 220, 52)))
                    {
                        g.FillEllipse(yellow, 1.5f, 1.5f, 29f, 29f);
                    }
                    using (System.Drawing.Pen blueRim = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 37, 99, 176), 2.4f))
                    {
                        g.DrawEllipse(blueRim, 2.2f, 2.2f, 27.6f, 27.6f);
                    }
                    using (System.Drawing.SolidBrush strap = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 42, 46, 56)))
                    {
                        g.FillRectangle(strap, 3f, 13.5f, 26f, 5f);
                    }
                    using (System.Drawing.SolidBrush bezel = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 192, 200, 212)))
                    {
                        g.FillEllipse(bezel, 7.5f, 7.5f, 17f, 17f);
                    }
                    using (System.Drawing.SolidBrush white = new System.Drawing.SolidBrush(System.Drawing.Color.White))
                    {
                        g.FillEllipse(white, 10.5f, 10.5f, 11f, 11f);
                    }
                    using (System.Drawing.SolidBrush pupil = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 58, 36, 18)))
                    {
                        g.FillEllipse(pupil, 13.2f, 13.2f, 5.6f, 5.6f);
                    }
                }
                else
                {
                    using (System.Drawing.SolidBrush bg = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(245, 22, 25, 34)))
                    {
                        g.FillEllipse(bg, 2, 2, 28, 28);
                    }

                    using (System.Drawing.Pen track = new System.Drawing.Pen(System.Drawing.Color.FromArgb(70, 255, 255, 255), 3.2f))
                    {
                        g.DrawEllipse(track, 5.5f, 5.5f, 21f, 21f);
                    }

                    Color wpfColor = syncing
                        ? (palette != null ? palette.SyncAccent : Color.FromRgb(56, 189, 248))
                        : (palette != null ? palette.GetQuotaColor(percent) : Color.FromRgb(52, 211, 153));
                    System.Drawing.Color col = ThemePalette.ToDrawingColor(wpfColor);
                    float sweep = (float)(360.0 * Math.Max(0.05, Math.Min(1.0, percent / 100.0)));
                    using (System.Drawing.Pen pen = new System.Drawing.Pen(col, 3.4f))
                    {
                        pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawArc(pen, 5.5f, 5.5f, 21f, 21f, -90f, sweep);
                    }

                    using (System.Drawing.SolidBrush dot = new System.Drawing.SolidBrush(col))
                    {
                        g.FillEllipse(dot, 13, 13, 6, 6);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                System.Drawing.Icon temp = System.Drawing.Icon.FromHandle(hIcon);
                System.Drawing.Icon cloned = (System.Drawing.Icon)temp.Clone();
                DestroyIcon(hIcon);
                return cloned;
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }
}
