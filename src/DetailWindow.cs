using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AgyCapsule
{
    public class DetailWindow : Window
    {
        private readonly Border _cardBorder;
        private readonly Grid _headerOrbHost;
        private readonly Ellipse _headerDot;
        private readonly Grid _headerMinionEye;
        private readonly TextBlock _titleText;
        private readonly TextBlock _statusText;
        private readonly Button _refreshBtn;
        private readonly Button _themeBtn;
        private readonly Button _closeBtn;
        private readonly Border _errorBanner;
        private readonly TextBlock _errorText;
        private readonly StackPanel _groupsPanel;
        private readonly StackPanel _swatchPanel;
        private readonly TextBlock _themeNameText;
        private readonly TextBlock _opacityLabelText;
        private readonly Slider _opacitySlider;
        private readonly TextBlock _opacityValueText;
        private readonly Button _modeToggleBtn;
        private readonly Button _autoHideToggleBtn;
        private readonly TextBlock _footerHintText;
        private bool _suppressOpacityEvent;

        private ThemePalette _palette;
        private UsageSnapshot _snapshot;
        private List<HistoryPoint> _history;
        private AppConfig _config;
        private bool _isFetching;
        private string _lastError;

        private readonly List<Action> _countdownUpdaters = new List<Action>();

        public event Action RequestRefresh;
        public event Action RequestCycleTheme;
        public event Action<string> RequestSelectTheme;
        public event Action RequestCycleDisplayMode;
        public event Action RequestToggleAutoHide;
        public event Action<double> RequestSetOpacity;
        public event Action<string> RequestSelectPrimaryGroup;

        public DateTime LastHiddenUtc { get; private set; }

        public DetailWindow(AppConfig config)
        {
            _config = config;
            _palette = ThemePalette.FromName(config.Theme);
            LastHiddenUtc = DateTime.MinValue;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = 348;
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");

            Grid outer = new Grid();
            outer.Margin = new Thickness(14);

            _cardBorder = new Border();
            _cardBorder.CornerRadius = new CornerRadius(16);
            _cardBorder.BorderThickness = new Thickness(1.2);
            _cardBorder.Padding = new Thickness(14, 12, 14, 12);
            DropShadowEffect shadow = new DropShadowEffect();
            shadow.BlurRadius = 22;
            shadow.ShadowDepth = 6;
            shadow.Direction = 270;
            shadow.Opacity = 0.34;
            _cardBorder.Effect = shadow;

            StackPanel rootStack = new StackPanel();

            // Header
            Grid header = new Grid();
            header.Margin = new Thickness(0, 0, 0, 10);
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleArea = new StackPanel();
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _headerOrbHost = new Grid { Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
            _headerDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                VerticalAlignment = VerticalAlignment.Center
            };
            _headerMinionEye = CreateMiniMinionEye(15);
            _headerMinionEye.Visibility = Visibility.Collapsed;
            _headerOrbHost.Children.Add(_headerDot);
            _headerOrbHost.Children.Add(_headerMinionEye);

            _titleText = new TextBlock
            {
                Text = "Antigravity Quota",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            titleRow.Children.Add(_headerOrbHost);
            titleRow.Children.Add(_titleText);

            _statusText = new TextBlock
            {
                Text = "等待同步...",
                FontSize = 10.5,
                Margin = new Thickness(15, 2, 0, 0)
            };
            titleArea.Children.Add(titleRow);
            titleArea.Children.Add(_statusText);
            Grid.SetColumn(titleArea, 0);
            header.Children.Add(titleArea);

            StackPanel btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Top
            };
            _refreshBtn = CreateIconButton("↻", "立即刷新 (agy usage)");
            _refreshBtn.Click += delegate { if (RequestRefresh != null) RequestRefresh(); };
            _themeBtn = CreateIconButton("◐", "切换下一个主题");
            _themeBtn.Margin = new Thickness(5, 0, 0, 0);
            _themeBtn.Click += delegate { if (RequestCycleTheme != null) RequestCycleTheme(); };
            _closeBtn = CreateIconButton("×", "收起面板");
            _closeBtn.Margin = new Thickness(5, 0, 0, 0);
            _closeBtn.Click += delegate { HideSmooth(); };

            btnRow.Children.Add(_refreshBtn);
            btnRow.Children.Add(_themeBtn);
            btnRow.Children.Add(_closeBtn);
            Grid.SetColumn(btnRow, 1);
            header.Children.Add(btnRow);

            rootStack.Children.Add(header);

            // Error Banner
            _errorBanner = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 8),
                Background = new SolidColorBrush(Color.FromArgb(36, 248, 113, 113)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(90, 248, 113, 113)),
                BorderThickness = new Thickness(1),
                Visibility = Visibility.Collapsed
            };
            _errorText = new TextBlock
            {
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(252, 165, 165)),
                TextWrapping = TextWrapping.Wrap
            };
            _errorBanner.Child = _errorText;
            rootStack.Children.Add(_errorBanner);

            // Groups Container
            _groupsPanel = new StackPanel();
            rootStack.Children.Add(_groupsPanel);

            // Theme Swatch Bar
            Grid themeRow = new Grid { Margin = new Thickness(2, 2, 2, 8) };
            themeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            themeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _swatchPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(_swatchPanel, 0);
            themeRow.Children.Add(_swatchPanel);

            _themeNameText = new TextBlock
            {
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(_themeNameText, 1);
            themeRow.Children.Add(_themeNameText);
            rootStack.Children.Add(themeRow);

            // Opacity Slider Row (20% - 100%)
            Grid opRow = new Grid { Margin = new Thickness(2, 0, 2, 8) };
            opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });

            _opacityLabelText = new TextBlock
            {
                Text = "透明度",
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(_opacityLabelText, 0);
            opRow.Children.Add(_opacityLabelText);

            _opacitySlider = new Slider
            {
                Minimum = 20,
                Maximum = 100,
                TickFrequency = 5,
                IsSnapToTickEnabled = true,
                Value = Math.Round(config.Opacity * 100.0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            _opacitySlider.ValueChanged += delegate
            {
                if (_suppressOpacityEvent) return;
                double val = _opacitySlider.Value / 100.0;
                _opacityValueText.Text = string.Format("{0:F0}%", _opacitySlider.Value);
                if (RequestSetOpacity != null) RequestSetOpacity(val);
            };
            Grid.SetColumn(_opacitySlider, 1);
            opRow.Children.Add(_opacitySlider);

            _opacityValueText = new TextBlock
            {
                Text = string.Format("{0:F0}%", config.Opacity * 100.0),
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(_opacityValueText, 2);
            opRow.Children.Add(_opacityValueText);
            rootStack.Children.Add(opRow);

            // Footer
            Grid footer = new Grid();
            footer.Margin = new Thickness(0, 2, 0, 0);
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel pills = new StackPanel { Orientation = Orientation.Horizontal };
            _modeToggleBtn = CreateFooterChip("双行胶囊");
            _modeToggleBtn.ToolTip = "点击切换：双行胶囊 / 单行双显 / 超迷你";
            _modeToggleBtn.Click += delegate { if (RequestCycleDisplayMode != null) RequestCycleDisplayMode(); };
            _autoHideToggleBtn = CreateFooterChip("贴边隐藏: 关");
            _autoHideToggleBtn.Margin = new Thickness(6, 0, 0, 0);
            _autoHideToggleBtn.Click += delegate { if (RequestToggleAutoHide != null) RequestToggleAutoHide(); };
            pills.Children.Add(_modeToggleBtn);
            pills.Children.Add(_autoHideToggleBtn);
            Grid.SetColumn(pills, 0);
            footer.Children.Add(pills);

            _footerHintText = new TextBlock
            {
                Text = "右键胶囊更多选项",
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_footerHintText, 1);
            footer.Children.Add(_footerHintText);

            rootStack.Children.Add(footer);

            _cardBorder.Child = rootStack;
            outer.Children.Add(_cardBorder);
            Content = outer;

            Deactivated += delegate
            {
                if (IsVisible)
                {
                    HideSmooth();
                }
            };

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) HideSmooth();
            };

            ApplyTheme(_palette);
        }

        public static Grid CreateMiniMinionEye(double size)
        {
            Grid g = new Grid { Width = size + 3, Height = size };

            // Dark goggle strap
            Border strap = new Border
            {
                Height = Math.Max(3.0, size * 0.24),
                CornerRadius = new CornerRadius(1.5),
                Background = new SolidColorBrush(Color.FromRgb(42, 46, 56)),
                VerticalAlignment = VerticalAlignment.Center
            };
            g.Children.Add(strap);

            // Metallic silver goggle bezel with subtle 3D gradient
            LinearGradientBrush bezelBrush = new LinearGradientBrush(
                Color.FromRgb(226, 232, 240),
                Color.FromRgb(140, 152, 168),
                new Point(0, 0),
                new Point(0, 1));
            Ellipse bezel = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = bezelBrush,
                Stroke = new SolidColorBrush(Color.FromRgb(74, 85, 104)),
                StrokeThickness = 1.15,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            g.Children.Add(bezel);

            // White sclera
            double scleraSize = size * 0.68;
            Ellipse sclera = new Ellipse
            {
                Width = scleraSize,
                Height = scleraSize,
                Fill = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            g.Children.Add(sclera);

            // Warm brown iris + dark pupil
            double irisSize = size * 0.36;
            Ellipse iris = new Ellipse
            {
                Width = irisSize,
                Height = irisSize,
                Fill = new SolidColorBrush(Color.FromRgb(92, 56, 26)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            g.Children.Add(iris);

            double pupilSize = size * 0.19;
            Ellipse pupil = new Ellipse
            {
                Width = pupilSize,
                Height = pupilSize,
                Fill = new SolidColorBrush(Color.FromRgb(18, 18, 22)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            g.Children.Add(pupil);

            // Catchlight sparkle
            double glintSize = Math.Max(1.8, size * 0.12);
            Ellipse glint = new Ellipse
            {
                Width = glintSize,
                Height = glintSize,
                Fill = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(size * 0.14, -size * 0.14, 0, 0)
            };
            g.Children.Add(glint);

            return g;
        }

        private void RebuildThemeSwatches()
        {
            _swatchPanel.Children.Clear();
            List<ThemePalette> themes = ThemePalette.AllThemes();
            for (int i = 0; i < themes.Count; i++)
            {
                ThemePalette t = themes[i];
                bool selected = string.Equals(t.Key, _palette.Key, StringComparison.OrdinalIgnoreCase);
                string keyCopy = t.Key;

                Border ring = new Border
                {
                    Width = 18,
                    Height = 18,
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(2),
                    Margin = new Thickness(0, 0, 5, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = "主题：" + t.DisplayName,
                    BorderThickness = new Thickness(selected ? 1.6 : 0.8),
                    BorderBrush = new SolidColorBrush(selected ? _palette.TextPrimary : _palette.Divider),
                    Background = Brushes.Transparent
                };

                Border dot = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = new SolidColorBrush(t.SwatchColor),
                    BorderBrush = new SolidColorBrush(t.SwatchBorder),
                    BorderThickness = new Thickness(1)
                };
                ring.Child = dot;
                ring.MouseLeftButtonUp += delegate
                {
                    if (RequestSelectTheme != null) RequestSelectTheme(keyCopy);
                };
                _swatchPanel.Children.Add(ring);
            }
            _themeNameText.Text = "主题 · " + _palette.DisplayName;
        }

        private Button CreateIconButton(string symbol, string tooltip)
        {
            Button btn = new Button
            {
                Content = symbol,
                ToolTip = tooltip,
                Width = 24,
                Height = 24,
                FontSize = 12.5,
                Cursor = Cursors.Hand,
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0)
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            btn.MouseEnter += delegate { btn.Background = new SolidColorBrush(_palette.ButtonHoverBg); };
            btn.MouseLeave += delegate { btn.Background = new SolidColorBrush(_palette.ButtonBg); };
            return btn;
        }

        private Button CreateFooterChip(string text)
        {
            Button btn = new Button
            {
                Content = text,
                FontSize = 10.5,
                Cursor = Cursors.Hand,
                Padding = new Thickness(8, 3, 8, 3),
                BorderThickness = new Thickness(0)
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            bd.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            btn.MouseEnter += delegate { btn.Background = new SolidColorBrush(_palette.ButtonHoverBg); };
            btn.MouseLeave += delegate { btn.Background = new SolidColorBrush(_palette.ButtonBg); };
            return btn;
        }

        public void ApplyTheme(ThemePalette palette)
        {
            _palette = palette;
            _cardBorder.Background = new SolidColorBrush(palette.CardBg);
            _cardBorder.BorderBrush = new SolidColorBrush(palette.CardBorder);
            DropShadowEffect sh = _cardBorder.Effect as DropShadowEffect;
            if (sh != null)
            {
                sh.Color = palette.ShadowColor;
                sh.Opacity = palette.IsDark ? 0.45 : 0.18;
            }
            _titleText.Foreground = new SolidColorBrush(palette.TextPrimary);
            _statusText.Foreground = new SolidColorBrush(palette.TextMuted);
            _themeNameText.Foreground = new SolidColorBrush(palette.TextMuted);
            _opacityLabelText.Foreground = new SolidColorBrush(palette.TextMuted);
            _opacityValueText.Foreground = new SolidColorBrush(palette.TextSecondary);
            _footerHintText.Foreground = new SolidColorBrush(palette.TextMuted);

            _headerDot.Visibility = palette.IsMinionStyle ? Visibility.Collapsed : Visibility.Visible;
            _headerMinionEye.Visibility = palette.IsMinionStyle ? Visibility.Visible : Visibility.Collapsed;

            Button[] btns = new Button[] { _refreshBtn, _themeBtn, _closeBtn, _modeToggleBtn, _autoHideToggleBtn };
            for (int i = 0; i < btns.Length; i++)
            {
                btns[i].Background = new SolidColorBrush(palette.ButtonBg);
                btns[i].Foreground = new SolidColorBrush(palette.TextSecondary);
            }

            RebuildThemeSwatches();
            UpdateHeaderStatus();
            RebuildGroups();
        }

        public static string DisplayModeLabel(string mode)
        {
            if (string.Equals(mode, "double_line", StringComparison.OrdinalIgnoreCase)) return "双行胶囊";
            if (string.Equals(mode, "mini", StringComparison.OrdinalIgnoreCase)) return "超迷你";
            return "单行双显";
        }

        public void UpdateData(UsageSnapshot snapshot, List<HistoryPoint> history, AppConfig config, bool isFetching, string lastError)
        {
            _snapshot = snapshot;
            _history = history;
            _config = config;
            _isFetching = isFetching;
            _lastError = lastError;

            _modeToggleBtn.Content = DisplayModeLabel(config.DisplayMode);
            _autoHideToggleBtn.Content = config.EdgeAutoHide ? "贴边隐藏: 开" : "贴边隐藏: 关";

            _suppressOpacityEvent = true;
            double pctOp = Math.Round(config.Opacity * 100.0);
            if (pctOp < 20) pctOp = 20;
            if (pctOp > 100) pctOp = 100;
            _opacitySlider.Value = pctOp;
            _opacityValueText.Text = string.Format("{0:F0}%", pctOp);
            _suppressOpacityEvent = false;

            if (!string.IsNullOrEmpty(lastError))
            {
                _errorBanner.Visibility = Visibility.Visible;
                _errorText.Text = lastError;
                _errorText.Foreground = new SolidColorBrush(_palette.IsDark
                    ? Color.FromRgb(252, 165, 165)
                    : Color.FromRgb(185, 28, 28));
            }
            else
            {
                _errorBanner.Visibility = Visibility.Collapsed;
            }

            UpdateHeaderStatus();
            RebuildGroups();
        }

        public void UpdateFetchingState(bool isFetching)
        {
            _isFetching = isFetching;
            UpdateHeaderStatus();
        }

        public void TickCountdowns()
        {
            UpdateHeaderStatus();
            for (int i = 0; i < _countdownUpdaters.Count; i++)
            {
                _countdownUpdaters[i]();
            }
        }

        private void UpdateHeaderStatus()
        {
            if (_isFetching)
            {
                _headerDot.Fill = new SolidColorBrush(_palette.SyncAccent);
                _statusText.Text = _snapshot != null
                    ? "正在后台同步... (上次: " + StorageHelper.FormatRelativeAge(_snapshot.FetchedAtUtc) + ")"
                    : "正在查询官方额度 (~14s)...";
                _refreshBtn.IsEnabled = false;
                _refreshBtn.Opacity = 0.45;
            }
            else
            {
                _refreshBtn.IsEnabled = true;
                _refreshBtn.Opacity = 1.0;
                if (_snapshot != null)
                {
                    QuotaGroup primary = _snapshot.FindPrimaryGroup(_config.PrimaryGroup);
                    QuotaBucket b5 = primary != null ? primary.GetBucket("5h") : null;
                    double pct = b5 != null ? b5.RemainingPercent : 100.0;
                    _headerDot.Fill = new SolidColorBrush(_palette.GetQuotaColor(pct));
                    _statusText.Text = "更新于 " + StorageHelper.FormatRelativeAge(_snapshot.FetchedAtUtc) +
                                       " · 每 " + _config.PollIntervalMinutes + " 分钟自动刷新";
                }
                else
                {
                    _headerDot.Fill = new SolidColorBrush(_palette.TextMuted);
                    _statusText.Text = "暂无额度数据";
                }
            }
        }

        private void RebuildGroups()
        {
            _groupsPanel.Children.Clear();
            _countdownUpdaters.Clear();

            if (_snapshot == null || _snapshot.Groups.Count == 0)
            {
                Border emptyBox = new Border
                {
                    CornerRadius = new CornerRadius(11),
                    Background = new SolidColorBrush(_palette.SubCardBg),
                    BorderBrush = new SolidColorBrush(_palette.Divider),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(12, 16, 12, 16),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                TextBlock tb = new TextBlock
                {
                    Text = _isFetching ? "首次加载中，正在调用 agy usage --json ..." : "点击右上角 ↻ 获取当前额度",
                    FontSize = 11.5,
                    Foreground = new SolidColorBrush(_palette.TextSecondary),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                emptyBox.Child = tb;
                _groupsPanel.Children.Add(emptyBox);
                return;
            }

            QuotaGroup primaryGroup = _snapshot.FindPrimaryGroup(_config.PrimaryGroup);

            for (int i = 0; i < _snapshot.Groups.Count; i++)
            {
                QuotaGroup group = _snapshot.Groups[i];
                bool isPrimary = (primaryGroup != null && string.Equals(group.Name, primaryGroup.Name, StringComparison.OrdinalIgnoreCase));
                _groupsPanel.Children.Add(BuildGroupCard(group, isPrimary));
            }
        }

        private Border BuildGroupCard(QuotaGroup group, bool isPrimary)
        {
            Border card = new Border
            {
                CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(_palette.SubCardBg),
                BorderBrush = new SolidColorBrush(_palette.Divider),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(11, 9, 11, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };

            StackPanel stack = new StackPanel();

            // Group Title Row
            Grid head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock nameTb = new TextBlock
            {
                Text = group.Name,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(_palette.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(nameTb, 0);
            head.Children.Add(nameTb);

            string groupNameCopy = group.Name;
            Color accent = _palette.HighQuotaColor;
            Border pinChip = new Border
            {
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(6, 1.5, 6, 1.5),
                Cursor = Cursors.Hand,
                Background = new SolidColorBrush(isPrimary
                    ? Color.FromArgb(42, accent.R, accent.G, accent.B)
                    : _palette.ButtonBg),
                ToolTip = isPrimary ? "当前主显模型组" : "点击设为胶囊主显模型组"
            };
            TextBlock pinText = new TextBlock
            {
                Text = isPrimary ? "主显" : "设为主显",
                FontSize = 9.5,
                Foreground = new SolidColorBrush(isPrimary ? accent : _palette.TextMuted)
            };
            pinChip.Child = pinText;
            pinChip.MouseLeftButtonUp += delegate
            {
                if (!isPrimary && RequestSelectPrimaryGroup != null)
                {
                    RequestSelectPrimaryGroup(groupNameCopy);
                }
            };
            Grid.SetColumn(pinChip, 1);
            head.Children.Add(pinChip);
            stack.Children.Add(head);

            // Models caption
            if (!string.IsNullOrEmpty(group.Description))
            {
                string cleanDesc = group.Description.Replace("Models within this group:", "").Trim();
                TextBlock descTb = new TextBlock
                {
                    Text = cleanDesc,
                    ToolTip = cleanDesc,
                    FontSize = 9.8,
                    Foreground = new SolidColorBrush(_palette.TextMuted),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 2, 0, 7)
                };
                stack.Children.Add(descTb);
            }
            else
            {
                head.Margin = new Thickness(0, 0, 0, 7);
            }

            // 5h Bucket
            QuotaBucket b5 = group.GetBucket("5h");
            if (b5 != null)
            {
                stack.Children.Add(BuildBucketRow(b5, "5 小时额度", _palette.GetQuotaColor(b5.RemainingPercent), 6.0, true));
            }

            // Weekly Bucket
            QuotaBucket bw = group.GetBucket("weekly");
            if (bw != null)
            {
                UIElement rowW = BuildBucketRow(bw, "周额度 (Weekly)", _palette.WeeklyAccent, 5.0, false);
                FrameworkElement fe = rowW as FrameworkElement;
                if (fe != null) fe.Margin = new Thickness(0, 8, 0, 0);
                stack.Children.Add(rowW);
            }

            // Mini sparkline if we have >= 3 history points for 5h bucket
            if (b5 != null && _history != null)
            {
                List<double> series = StorageHelper.GetRecentSeries(_history, b5.Id, 24);
                if (series.Count >= 3)
                {
                    stack.Children.Add(BuildSparkline(series, _palette.GetQuotaColor(b5.RemainingPercent)));
                }
            }

            card.Child = stack;
            return card;
        }

        private UIElement BuildBucketRow(QuotaBucket bucket, string label, Color barColor, double barHeight, bool showBurnHint)
        {
            StackPanel box = new StackPanel();

            Grid top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock lbl = new TextBlock
            {
                Text = label,
                FontSize = 11,
                Foreground = new SolidColorBrush(_palette.TextSecondary)
            };
            Grid.SetColumn(lbl, 0);
            top.Children.Add(lbl);

            TextBlock pctTb = new TextBlock
            {
                Text = string.Format("{0:F1}%", bucket.RemainingPercent),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(barColor)
            };
            Grid.SetColumn(pctTb, 1);
            top.Children.Add(pctTb);
            box.Children.Add(top);

            // Track + Bar
            Grid barGrid = new Grid { Height = barHeight, Margin = new Thickness(0, 4, 0, 3) };
            Border track = new Border
            {
                CornerRadius = new CornerRadius(barHeight / 2.0),
                Background = new SolidColorBrush(_palette.TrackBg)
            };
            barGrid.Children.Add(track);

            Border fill = new Border
            {
                CornerRadius = new CornerRadius(barHeight / 2.0),
                Background = new SolidColorBrush(barColor),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };
            barGrid.Children.Add(fill);

            double frac = bucket.RemainingFraction;
            if (frac < 0) frac = 0;
            if (frac > 1) frac = 1;
            barGrid.SizeChanged += delegate
            {
                double targetW = barGrid.ActualWidth * frac;
                if (frac > 0 && targetW < barHeight) targetW = barHeight;
                fill.Width = targetW;
            };
            box.Children.Add(barGrid);

            // Bottom meta row (countdown + burn rate)
            Grid meta = new Grid();
            meta.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            meta.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock cdTb = new TextBlock
            {
                FontSize = 10,
                Foreground = new SolidColorBrush(_palette.TextMuted)
            };
            Action updateCd = delegate
            {
                cdTb.Text = StorageHelper.FormatCountdownFull(bucket.GetRemainingTime(DateTime.UtcNow), bucket.ResetTimeUtc);
            };
            updateCd();
            _countdownUpdaters.Add(updateCd);
            Grid.SetColumn(cdTb, 0);
            meta.Children.Add(cdTb);

            if (showBurnHint && _history != null)
            {
                string hint = StorageHelper.ComputeBurnRateHint(_history, bucket.Id, bucket.RemainingFraction);
                if (!string.IsNullOrEmpty(hint))
                {
                    TextBlock hintTb = new TextBlock
                    {
                        Text = hint,
                        FontSize = 9.8,
                        Foreground = new SolidColorBrush(_palette.TextMuted),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(8, 0, 0, 0)
                    };
                    Grid.SetColumn(hintTb, 1);
                    meta.Children.Add(hintTb);
                }
            }

            box.Children.Add(meta);
            return box;
        }

        private UIElement BuildSparkline(List<double> values, Color strokeColor)
        {
            Grid wrapper = new Grid { Margin = new Thickness(0, 7, 0, 0), Height = 20 };
            Canvas canvas = new Canvas { Height = 18, ClipToBounds = true };
            Polyline line = new Polyline
            {
                Stroke = new SolidColorBrush(Color.FromArgb(180, strokeColor.R, strokeColor.G, strokeColor.B)),
                StrokeThickness = 1.4,
                StrokeLineJoin = PenLineJoin.Round
            };
            canvas.Children.Add(line);

            canvas.SizeChanged += delegate
            {
                double w = canvas.ActualWidth;
                double h = canvas.ActualHeight;
                if (w <= 2 || h <= 2 || values.Count < 2) return;
                PointCollection pts = new PointCollection();
                for (int i = 0; i < values.Count; i++)
                {
                    double x = (w / (values.Count - 1)) * i;
                    double v = values[i];
                    if (v < 0) v = 0;
                    if (v > 1) v = 1;
                    double y = (1.0 - v) * (h - 4) + 2;
                    pts.Add(new Point(x, y));
                }
                line.Points = pts;
            };

            wrapper.Children.Add(canvas);
            return wrapper;
        }

        public void ShowNear(Window anchor)
        {
            UpdateLayout();
            if (ActualHeight <= 10)
            {
                Opacity = 0;
                Show();
                UpdateLayout();
            }

            double cardW = Width;
            double cardH = ActualHeight > 10 ? ActualHeight : 340;

            PresentationSource source = PresentationSource.FromVisual(anchor);
            double scaleX = 1.0, scaleY = 1.0, toDevX = 1.0, toDevY = 1.0;
            if (source != null && source.CompositionTarget != null)
            {
                scaleX = source.CompositionTarget.TransformFromDevice.M11;
                scaleY = source.CompositionTarget.TransformFromDevice.M22;
                toDevX = source.CompositionTarget.TransformToDevice.M11;
                toDevY = source.CompositionTarget.TransformToDevice.M22;
            }

            System.Drawing.Point centerPt = new System.Drawing.Point(
                (int)((anchor.Left + anchor.ActualWidth / 2.0) * toDevX),
                (int)((anchor.Top + anchor.ActualHeight / 2.0) * toDevY));
            System.Windows.Forms.Screen scr = System.Windows.Forms.Screen.FromPoint(centerPt);

            double workLeft = scr.WorkingArea.Left * scaleX;
            double workTop = scr.WorkingArea.Top * scaleY;
            double workRight = scr.WorkingArea.Right * scaleX;
            double workBottom = scr.WorkingArea.Bottom * scaleY;

            double targetLeft = anchor.Left + (anchor.ActualWidth - cardW) / 2.0;
            if (targetLeft < workLeft - 6) targetLeft = workLeft - 6;
            if (targetLeft + cardW > workRight + 6) targetLeft = workRight + 6 - cardW;

            double belowTop = anchor.Top + anchor.ActualHeight - 10;
            double aboveTop = anchor.Top - cardH + 10;
            double targetTop = (belowTop + cardH <= workBottom + 6) ? belowTop : aboveTop;
            if (targetTop < workTop - 6) targetTop = workTop - 6;

            Left = targetLeft;
            Top = targetTop;

            if (!IsVisible) Show();
            Activate();

            DoubleAnimation fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(150));
            fadeIn.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(OpacityProperty, fadeIn);
        }

        public void HideSmooth()
        {
            if (!IsVisible) return;
            LastHiddenUtc = DateTime.UtcNow;
            Hide();
        }
    }
}
