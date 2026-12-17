using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AgyCapsule
{
    /// <summary>
    /// An expressive eye (Minion silver goggle in Minion theme, sleek themed orb-eye in others)
    /// whose pupil tracks the mouse cursor direction smoothly and stays completely still when the mouse stops.
    /// </summary>
    public class AliveEyeVisual
    {
        public Grid Root { get; private set; }

        private readonly Border _strap;
        private readonly Ellipse _bezel;
        private readonly Ellipse _sclera;
        private readonly Grid _pupilGroup;
        private readonly Ellipse _iris;
        private readonly Ellipse _pupil;
        private readonly Ellipse _glint;
        private readonly TranslateTransform _lookTransform;
        private readonly double _size;

        private System.Drawing.Point _lastMousePx = new System.Drawing.Point(int.MinValue, int.MinValue);
        private double _targetLookX;
        private double _targetLookY;
        private double _curLookX;
        private double _curLookY;

        public AliveEyeVisual(double size)
        {
            _size = size;
            Root = new Grid { Width = size + 4, Height = size };

            _strap = new Border
            {
                Height = Math.Max(3.2, size * 0.24),
                CornerRadius = new CornerRadius(1.6),
                Background = new SolidColorBrush(Color.FromRgb(42, 46, 56)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Root.Children.Add(_strap);

            _bezel = new Ellipse
            {
                Width = size,
                Height = size,
                StrokeThickness = 1.2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Root.Children.Add(_bezel);

            double scleraSize = size * 0.70;
            Grid eyeClipHost = new Grid
            {
                Width = scleraSize,
                Height = scleraSize,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Clip = new EllipseGeometry(new Point(scleraSize / 2.0, scleraSize / 2.0), scleraSize / 2.0, scleraSize / 2.0)
            };

            _sclera = new Ellipse
            {
                Width = scleraSize,
                Height = scleraSize,
                Fill = Brushes.White
            };
            eyeClipHost.Children.Add(_sclera);

            _lookTransform = new TranslateTransform(0, 0);
            _pupilGroup = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransform = _lookTransform
            };

            double irisSize = size * 0.37;
            _iris = new Ellipse
            {
                Width = irisSize,
                Height = irisSize,
                Fill = new SolidColorBrush(Color.FromRgb(92, 56, 26)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _pupilGroup.Children.Add(_iris);

            double pupilSize = size * 0.20;
            _pupil = new Ellipse
            {
                Width = pupilSize,
                Height = pupilSize,
                Fill = new SolidColorBrush(Color.FromRgb(18, 18, 22)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _pupilGroup.Children.Add(_pupil);

            double glintSize = Math.Max(2.0, size * 0.12);
            _glint = new Ellipse
            {
                Width = glintSize,
                Height = glintSize,
                Fill = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(size * 0.12, -size * 0.12, 0, 0)
            };
            _pupilGroup.Children.Add(_glint);

            eyeClipHost.Children.Add(_pupilGroup);
            Root.Children.Add(eyeClipHost);
        }

        public void ApplyTheme(ThemePalette palette, Color quotaColor)
        {
            if (palette.IsMinionStyle)
            {
                _strap.Visibility = Visibility.Visible;
                _bezel.Fill = new LinearGradientBrush(
                    Color.FromRgb(228, 234, 242),
                    Color.FromRgb(138, 150, 166),
                    new Point(0, 0), new Point(0, 1));
                _bezel.Stroke = new SolidColorBrush(Color.FromRgb(74, 85, 104));
                _iris.Fill = new SolidColorBrush(Color.FromRgb(96, 58, 26));
            }
            else
            {
                _strap.Visibility = Visibility.Collapsed;
                _bezel.Fill = new SolidColorBrush(palette.CapsuleBg);
                _bezel.Stroke = new SolidColorBrush(quotaColor);
                _iris.Fill = new SolidColorBrush(quotaColor);
            }
        }

        public void TrackMouse(double dt)
        {
            if (Root.Visibility != Visibility.Visible || Root.ActualWidth <= 0) return;

            System.Drawing.Point mousePx = System.Windows.Forms.Control.MousePosition;
            bool mouseMoved = (mousePx.X != _lastMousePx.X || mousePx.Y != _lastMousePx.Y);
            if (mouseMoved)
            {
                _lastMousePx = mousePx;
                try
                {
                    Point eyeCenterPx = Root.PointToScreen(new Point(Root.ActualWidth / 2.0, Root.ActualHeight / 2.0));
                    double dx = mousePx.X - eyeCenterPx.X;
                    double dy = mousePx.Y - eyeCenterPx.Y;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    double maxOffset = _size * 0.18;

                    if (dist < 4.0)
                    {
                        _targetLookX = 0;
                        _targetLookY = 0;
                    }
                    else
                    {
                        double strength = Math.Min(1.0, dist / 65.0);
                        _targetLookX = (dx / dist) * maxOffset * strength;
                        _targetLookY = (dy / dist) * maxOffset * strength;
                    }
                }
                catch
                {
                    return;
                }
            }

            // Smoothly converge to target; once settled and mouse is still, eye does not move at all
            double diffX = _targetLookX - _curLookX;
            double diffY = _targetLookY - _curLookY;
            if (Math.Abs(diffX) < 0.04 && Math.Abs(diffY) < 0.04)
            {
                _curLookX = _targetLookX;
                _curLookY = _targetLookY;
            }
            else
            {
                double lerp = Math.Min(1.0, dt * 16.0);
                _curLookX += diffX * lerp;
                _curLookY += diffY * lerp;
            }
            _lookTransform.X = _curLookX;
            _lookTransform.Y = _curLookY;
        }
    }

    /// <summary>
    /// Living anthropomorphic "G e m i n i" pictographic letter troupe!
    /// Each letter has cute blinking eyes, tiny kicking legs (and glowing ✦ dots on the 'i's),
    /// marching, wave-hopping, scattering to play, flipping when poked, and napping on top of the capsule!
    /// </summary>
    public class GeminiPetController
    {
        private enum TroupeMode
        {
            March,
            WaveHop,
            ScatterPlay,
            IdleLook,
            Nap,
            SyncWave
        }

        private class LivingLetter
        {
            public int Index;
            public char Glyph;
            public Grid Root;
            public TextBlock OutlineText;
            public TextBlock MainText;
            public Path SparkDot; // Only for 'i'
            public Grid LeftEye;
            public Grid RightEye;
            public TranslateTransform EyeLook;
            public Line LeftLeg;
            public Line RightLeg;
            public RotateTransform LeftLegRot;
            public RotateTransform RightLegRot;

            public TranslateTransform Pos;
            public RotateTransform Rot;
            public ScaleTransform Scale;

            public double X;
            public double Y;
            public double TargetX;
            public double VelY;
            public double SpinAngle;
            public bool IsFlipping;
            public double StepPhase;
            public double JumpDelay;
            public double BlinkTimer;
            public double BlinkDur;
            public Color BaseColor;
        }

        private class SparkParticle
        {
            public Ellipse Visual;
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double Life;
            public double MaxLife;
        }

        private readonly Canvas _canvas;
        private readonly List<LivingLetter> _letters = new List<LivingLetter>();
        private readonly List<SparkParticle> _particles = new List<SparkParticle>();
        private readonly TextBlock _zzzText;
        private readonly Random _rng = new Random();

        private const double LetterW = 25.0;
        private const double LetterH = 35.0;
        private const double GroundY = 17.0; // Bottom of 52px canvas -> feet stand right on top of the capsule

        private TroupeMode _mode = TroupeMode.March;
        private double _modeTimer = 3.5;
        private double _elapsed = 0.0;
        private double _groupX = 32.0;
        private double _groupDir = 1.0;
        private double _marchSpeed = 24.0;
        private bool _isSyncing = false;
        private bool _enabled = true;
        private Color _sparkColor = Color.FromRgb(96, 165, 250);

        private static readonly string Word = "Gemini";

        public GeminiPetController(Canvas canvas)
        {
            _canvas = canvas;

            _zzzText = new TextBlock
            {
                Text = "Z",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253)),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _canvas.Children.Add(_zzzText);

            Color[] defaultColors = new Color[]
            {
                Color.FromRgb(66, 133, 244),   // G - Google Blue
                Color.FromRgb(99, 102, 241),   // e - Indigo
                Color.FromRgb(139, 92, 246),   // m - Violet
                Color.FromRgb(192, 132, 252),  // i - Orchid
                Color.FromRgb(236, 72, 153),   // n - Rose
                Color.FromRgb(56, 189, 248)    // i - Sky
            };

            for (int i = 0; i < Word.Length; i++)
            {
                LivingLetter ll = CreateLivingLetter(i, Word[i], defaultColors[i]);
                _letters.Add(ll);
                _canvas.Children.Add(ll.Root);
            }

            ApplyTheme(ThemePalette.Dark());
        }

        private Grid CreateCuteLetterEye()
        {
            Grid g = new Grid { Width = 4.6, Height = 5.0 };
            Ellipse sclera = new Ellipse
            {
                Width = 4.6,
                Height = 5.0,
                Fill = Brushes.White,
                Stroke = new SolidColorBrush(Color.FromRgb(26, 28, 38)),
                StrokeThickness = 0.85
            };
            Ellipse pupil = new Ellipse
            {
                Width = 2.2,
                Height = 2.4,
                Fill = new SolidColorBrush(Color.FromRgb(20, 22, 30)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            g.Children.Add(sclera);
            g.Children.Add(pupil);
            return g;
        }

        private LivingLetter CreateLivingLetter(int index, char glyph, Color color)
        {
            LivingLetter ll = new LivingLetter();
            ll.Index = index;
            ll.Glyph = glyph;
            ll.BaseColor = color;
            ll.X = 24.0 + index * 24.0;
            ll.Y = GroundY;
            ll.TargetX = ll.X;
            ll.StepPhase = index * 0.9;
            ll.BlinkTimer = 1.5 + _rng.NextDouble() * 3.5;

            Grid root = new Grid
            {
                Width = LetterW,
                Height = LetterH,
                Cursor = Cursors.Hand,
                ToolTip = "活着的 Gemini 象形字 (戳一戳一起玩!)"
            };

            // Clearly visible animated kicking cartoon legs at the bottom of each letter
            Canvas legCanvas = new Canvas { Width = LetterW, Height = LetterH, IsHitTestVisible = false };
            ll.LeftLegRot = new RotateTransform(0, 9.5, 25.5);
            ll.LeftLeg = new Line
            {
                X1 = 9.5, Y1 = 25.5, X2 = 8.0, Y2 = 33.5,
                Stroke = new SolidColorBrush(Color.FromRgb(45, 52, 68)),
                StrokeThickness = 2.3,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                RenderTransform = ll.LeftLegRot
            };
            ll.RightLegRot = new RotateTransform(0, 15.5, 25.5);
            ll.RightLeg = new Line
            {
                X1 = 15.5, Y1 = 25.5, X2 = 17.0, Y2 = 33.5,
                Stroke = new SolidColorBrush(Color.FromRgb(45, 52, 68)),
                StrokeThickness = 2.3,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                RenderTransform = ll.RightLegRot
            };
            legCanvas.Children.Add(ll.LeftLeg);
            legCanvas.Children.Add(ll.RightLeg);
            root.Children.Add(legCanvas);

            // Big chunky rounded pictographic letter body
            string displayStr = (glyph == 'i') ? "ı" : glyph.ToString();
            FontFamily playfulFont = new FontFamily("Arial Rounded MT Bold, Segoe UI Black, Comic Sans MS, Segoe UI");
            double fontSize = (glyph == 'G') ? 24.5 : (glyph == 'm' ? 22.5 : 23.5);

            // Soft crisp outline halo behind glyph for instant readability on any wallpaper
            ll.OutlineText = new TextBlock
            {
                Text = displayStr,
                FontFamily = playfulFont,
                FontSize = fontSize,
                FontWeight = FontWeights.Black,
                Foreground = new SolidColorBrush(Color.FromArgb(225, 255, 255, 255)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0.5, 0, 0),
                IsHitTestVisible = false
            };
            DropShadowEffect glyphShadow = new DropShadowEffect
            {
                BlurRadius = 5,
                ShadowDepth = 1.2,
                Opacity = 0.55,
                Color = Colors.Black
            };
            ll.OutlineText.Effect = glyphShadow;
            root.Children.Add(ll.OutlineText);

            ll.MainText = new TextBlock
            {
                Text = displayStr,
                FontFamily = playfulFont,
                FontSize = fontSize,
                FontWeight = FontWeights.Black,
                Foreground = new SolidColorBrush(color),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -0.5, 0, 0)
            };
            root.Children.Add(ll.MainText);

            // For 'i', top with a bright 9.5px glowing ✦ 4-pointed Gemini sparkle!
            if (glyph == 'i')
            {
                Geometry miniStar = Geometry.Parse(
                    "M 4.75,0 C 5.2,2.9 6.6,4.3 9.5,4.75 C 6.6,5.2 5.2,6.6 4.75,9.5 C 4.3,6.6 2.9,5.2 0,4.75 C 2.9,4.3 4.3,2.9 4.75,0 Z");
                ll.SparkDot = new Path
                {
                    Data = miniStar,
                    Fill = new SolidColorBrush(color),
                    Stroke = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)),
                    StrokeThickness = 0.6,
                    Width = 9.5,
                    Height = 9.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, -2.5, 0, 0),
                    IsHitTestVisible = false
                };
                root.Children.Add(ll.SparkDot);
            }

            // Expressive cute eyes clearly visible on each letter
            ll.EyeLook = new TranslateTransform(0, 0);
            StackPanel eyeRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, glyph == 'G' ? 10.5 : (glyph == 'i' ? 13.0 : 12.5), 0, 0),
                RenderTransform = ll.EyeLook,
                IsHitTestVisible = false
            };
            ll.LeftEye = CreateCuteLetterEye();
            ll.LeftEye.Margin = new Thickness(0, 0, 1.8, 0);
            ll.RightEye = CreateCuteLetterEye();
            eyeRow.Children.Add(ll.LeftEye);
            eyeRow.Children.Add(ll.RightEye);
            root.Children.Add(eyeRow);

            TransformGroup tg = new TransformGroup();
            ll.Scale = new ScaleTransform(1, 1, LetterW / 2.0, LetterH);
            ll.Rot = new RotateTransform(0, LetterW / 2.0, LetterH / 2.0);
            ll.Pos = new TranslateTransform(ll.X, ll.Y);
            tg.Children.Add(ll.Scale);
            tg.Children.Add(ll.Rot);
            tg.Children.Add(ll.Pos);
            root.RenderTransform = tg;

            int idxCopy = index;
            root.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                PokeLetter(idxCopy);
            };

            ll.Root = root;
            return ll;
        }

        private void PokeLetter(int idx)
        {
            if (!_enabled || idx < 0 || idx >= _letters.Count) return;
            _zzzText.Visibility = Visibility.Collapsed;
            if (_mode == TroupeMode.Nap)
            {
                _mode = TroupeMode.IdleLook;
                _modeTimer = 2.0;
            }

            LivingLetter main = _letters[idx];
            main.VelY = -145.0;
            main.IsFlipping = true;
            main.SpinAngle = 0;
            SpawnBurst(main.X + LetterW / 2.0, main.Y + 8.0, 5, main.BaseColor);

            // Neighbors do a cute startled little sympathy hop!
            if (idx > 0 && _letters[idx - 1].Y >= GroundY - 1)
            {
                _letters[idx - 1].VelY = -85.0;
            }
            if (idx < _letters.Count - 1 && _letters[idx + 1].Y >= GroundY - 1)
            {
                _letters[idx + 1].VelY = -85.0;
            }
        }

        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            _canvas.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SetSyncing(bool syncing)
        {
            _isSyncing = syncing;
            if (syncing)
            {
                _mode = TroupeMode.SyncWave;
                _zzzText.Visibility = Visibility.Collapsed;
            }
            else if (_mode == TroupeMode.SyncWave)
            {
                _mode = TroupeMode.WaveHop;
                _modeTimer = 2.2;
                TriggerWaveHop();
            }
        }

        public void ApplyTheme(ThemePalette palette)
        {
            Color[] colors;
            Color legColor;
            Color outlineColor;

            if (palette.IsMinionStyle)
            {
                colors = new Color[]
                {
                    Color.FromRgb(29, 78, 216),    // G - Royal Denim Blue
                    Color.FromRgb(79, 70, 229),    // e - Indigo
                    Color.FromRgb(124, 58, 237),   // m - Violet
                    Color.FromRgb(14, 165, 233),   // i - Bright Sky
                    Color.FromRgb(225, 29, 72),    // n - Punch Rose
                    Color.FromRgb(37, 99, 235)     // i - Blue
                };
                legColor = Color.FromRgb(30, 41, 59);
                outlineColor = Color.FromArgb(230, 255, 255, 255);
                _sparkColor = Color.FromRgb(37, 99, 235);
            }
            else if (palette.Key == "sakura")
            {
                colors = new Color[]
                {
                    Color.FromRgb(236, 72, 153),
                    Color.FromRgb(244, 114, 182),
                    Color.FromRgb(192, 132, 252),
                    Color.FromRgb(168, 85, 247),
                    Color.FromRgb(244, 63, 94),
                    Color.FromRgb(236, 72, 153)
                };
                legColor = Color.FromRgb(108, 42, 68);
                outlineColor = Color.FromArgb(220, 255, 255, 255);
                _sparkColor = Color.FromRgb(244, 114, 182);
            }
            else if (palette.Key == "matcha")
            {
                colors = new Color[]
                {
                    Color.FromRgb(34, 139, 84),
                    Color.FromRgb(56, 161, 105),
                    Color.FromRgb(49, 151, 149),
                    Color.FromRgb(59, 130, 246),
                    Color.FromRgb(72, 187, 120),
                    Color.FromRgb(43, 108, 176)
                };
                legColor = Color.FromRgb(34, 54, 38);
                outlineColor = Color.FromArgb(220, 255, 255, 255);
                _sparkColor = Color.FromRgb(56, 161, 105);
            }
            else
            {
                // Vibrant Gemini Aurora letters
                colors = new Color[]
                {
                    Color.FromRgb(66, 133, 244),
                    Color.FromRgb(109, 118, 248),
                    Color.FromRgb(155, 114, 233),
                    Color.FromRgb(196, 115, 224),
                    Color.FromRgb(236, 98, 148),
                    Color.FromRgb(56, 189, 248)
                };
                legColor = palette.IsDark ? Color.FromRgb(210, 220, 240) : Color.FromRgb(45, 52, 68);
                outlineColor = palette.IsDark ? Color.FromArgb(160, 15, 20, 35) : Color.FromArgb(220, 255, 255, 255);
                _sparkColor = Color.FromRgb(125, 211, 252);
            }

            for (int i = 0; i < _letters.Count; i++)
            {
                LivingLetter ll = _letters[i];
                ll.BaseColor = colors[i % colors.Length];
                ll.MainText.Foreground = new SolidColorBrush(ll.BaseColor);
                ll.OutlineText.Foreground = new SolidColorBrush(outlineColor);
                ll.LeftLeg.Stroke = new SolidColorBrush(legColor);
                ll.RightLeg.Stroke = new SolidColorBrush(legColor);
                if (ll.SparkDot != null)
                {
                    ll.SparkDot.Fill = new SolidColorBrush(ll.BaseColor);
                }
            }
            _zzzText.Foreground = new SolidColorBrush(colors[0]);
        }

        private void TriggerWaveHop()
        {
            for (int i = 0; i < _letters.Count; i++)
            {
                _letters[i].JumpDelay = i * 0.11;
            }
        }

        public void Tick(double dt, double roofWidth)
        {
            if (!_enabled || roofWidth < 80) return;
            _elapsed += dt;

            double spacing = roofWidth >= 210 ? 23.0 : Math.Max(15.0, (roofWidth - 44.0) / 6.0);
            double wordTotalW = spacing * (_letters.Count - 1) + LetterW;
            double minGroupX = 16.0;
            double maxGroupX = Math.Max(minGroupX + 4.0, roofWidth - wordTotalW - 16.0);

            if (_groupX < minGroupX) _groupX = minGroupX;
            if (_groupX > maxGroupX) _groupX = maxGroupX;

            if (_mode != TroupeMode.SyncWave)
            {
                _modeTimer -= dt;
                if (_modeTimer <= 0)
                {
                    PickNextMode(minGroupX, maxGroupX, roofWidth);
                }
            }

            // Update formation targets
            if (_mode == TroupeMode.March)
            {
                _groupX += _groupDir * _marchSpeed * dt;
                if (_groupX <= minGroupX)
                {
                    _groupX = minGroupX;
                    _groupDir = 1.0;
                }
                else if (_groupX >= maxGroupX)
                {
                    _groupX = maxGroupX;
                    _groupDir = -1.0;
                }
                for (int i = 0; i < _letters.Count; i++)
                {
                    _letters[i].TargetX = _groupX + i * spacing;
                }
            }
            else if (_mode == TroupeMode.SyncWave)
            {
                double center = (minGroupX + maxGroupX) / 2.0;
                _groupX += (center - _groupX) * Math.Min(1.0, dt * 4.0);
                for (int i = 0; i < _letters.Count; i++)
                {
                    _letters[i].TargetX = _groupX + i * spacing;
                }
            }
            else if (_mode != TroupeMode.ScatterPlay)
            {
                for (int i = 0; i < _letters.Count; i++)
                {
                    _letters[i].TargetX = _groupX + i * spacing;
                }
            }

            // Update each living letter
            for (int i = 0; i < _letters.Count; i++)
            {
                LivingLetter ll = _letters[i];

                // Blinking
                ll.BlinkTimer -= dt;
                if (ll.BlinkTimer <= 0 && _mode != TroupeMode.Nap)
                {
                    ll.BlinkDur = 0.13;
                    ll.BlinkTimer = 2.0 + _rng.NextDouble() * 3.8;
                }
                bool eyesClosed = (_mode == TroupeMode.Nap) || (ll.BlinkDur > 0);
                if (ll.BlinkDur > 0) ll.BlinkDur -= dt;
                double eyeScaleY = eyesClosed ? 0.22 : 1.0;
                ll.LeftEye.RenderTransform = new ScaleTransform(1.0, eyeScaleY, 2.3, 2.5);
                ll.RightEye.RenderTransform = new ScaleTransform(1.0, eyeScaleY, 2.3, 2.5);

                // Delayed wave jump trigger
                if (ll.JumpDelay > 0)
                {
                    ll.JumpDelay -= dt;
                    if (ll.JumpDelay <= 0 && ll.Y >= GroundY - 0.5)
                    {
                        ll.VelY = -112.0;
                        SpawnSpark(ll.X + LetterW / 2.0, GroundY + LetterH - 2.0, ll.BaseColor);
                    }
                }

                // Horizontal movement toward target
                double dx = ll.TargetX - ll.X;
                bool movingHoriz = Math.Abs(dx) > 0.8 || _mode == TroupeMode.March;
                if (Math.Abs(dx) > 0.2)
                {
                    double step = Math.Sign(dx) * Math.Min(Math.Abs(dx), dt * (_mode == TroupeMode.ScatterPlay ? 46.0 : 58.0));
                    ll.X += step;
                    ll.EyeLook.X = Math.Sign(dx) * 1.0;
                }
                else if (_mode == TroupeMode.March)
                {
                    ll.EyeLook.X = _groupDir * 1.0;
                }
                else
                {
                    ll.EyeLook.X = Math.Sin(_elapsed * 1.6 + i * 0.2) * 1.1;
                }

                // Vertical physics & mode animations
                if (ll.Y < GroundY || ll.VelY < 0)
                {
                    ll.VelY += 460.0 * dt;
                    ll.Y += ll.VelY * dt;
                    if (ll.IsFlipping)
                    {
                        ll.SpinAngle += 540.0 * dt;
                        ll.Rot.Angle = ll.SpinAngle;
                    }
                    else
                    {
                        ll.Rot.Angle = Math.Sin(_elapsed * 14.0 + i) * 9.0;
                    }
                    ll.Scale.ScaleX = 0.92;
                    ll.Scale.ScaleY = 1.09;
                    ll.LeftLegRot.Angle = -24;
                    ll.RightLegRot.Angle = 24;

                    if (ll.Y >= GroundY)
                    {
                        ll.Y = GroundY;
                        ll.VelY = 0;
                        ll.IsFlipping = false;
                        ll.SpinAngle = 0;
                        ll.Rot.Angle = 0;
                        ll.Scale.ScaleX = 1.14;
                        ll.Scale.ScaleY = 0.88;
                    }
                }
                else if (_mode == TroupeMode.SyncWave)
                {
                    double wave = Math.Max(0, Math.Sin(_elapsed * 6.5 - i * 0.65));
                    ll.Y = GroundY - wave * 6.5;
                    ll.Rot.Angle = Math.Cos(_elapsed * 6.5 - i * 0.65) * 8.0;
                    ll.Scale.ScaleX = 1.0;
                    ll.Scale.ScaleY = 1.0 + wave * 0.08;
                    ll.LeftLegRot.Angle = wave * -20.0;
                    ll.RightLegRot.Angle = wave * 20.0;
                }
                else if (_mode == TroupeMode.Nap)
                {
                    double breathe = Math.Sin(_elapsed * 2.2 + i * 0.3);
                    ll.Y = GroundY + 1.5;
                    ll.Rot.Angle = 5.0;
                    ll.Scale.ScaleX = 1.07 + breathe * 0.03;
                    ll.Scale.ScaleY = 0.88 - breathe * 0.03;
                    ll.LeftLegRot.Angle = 22;
                    ll.RightLegRot.Angle = -22;
                }
                else if (movingHoriz)
                {
                    ll.StepPhase += dt * 13.0;
                    double bob = Math.Abs(Math.Sin(ll.StepPhase));
                    ll.Y = GroundY - bob * 2.4;
                    ll.Rot.Angle = Math.Sin(ll.StepPhase) * 8.5;
                    ll.Scale.ScaleX += (1.0 - ll.Scale.ScaleX) * Math.Min(1.0, dt * 12.0);
                    ll.Scale.ScaleY += (1.0 - ll.Scale.ScaleY) * Math.Min(1.0, dt * 12.0);
                    ll.LeftLegRot.Angle = Math.Sin(ll.StepPhase) * 32.0;
                    ll.RightLegRot.Angle = -Math.Sin(ll.StepPhase) * 32.0;
                }
                else
                {
                    double idle = Math.Sin(_elapsed * 3.0 + i * 0.5);
                    ll.Y = GroundY;
                    ll.Rot.Angle = idle * 2.5;
                    ll.Scale.ScaleX += (1.0 + idle * 0.02 - ll.Scale.ScaleX) * Math.Min(1.0, dt * 10.0);
                    ll.Scale.ScaleY += (1.0 - idle * 0.02 - ll.Scale.ScaleY) * Math.Min(1.0, dt * 10.0);
                    ll.LeftLegRot.Angle = 0;
                    ll.RightLegRot.Angle = 0;
                }

                // Subtle twinkle on the 'i' star dot
                if (ll.SparkDot != null)
                {
                    ll.SparkDot.Opacity = 0.72 + 0.28 * Math.Sin(_elapsed * 5.0 + i * 2.0);
                }

                ll.Pos.X = ll.X;
                ll.Pos.Y = ll.Y;
            }

            // Floating Zzz during Nap
            if (_mode == TroupeMode.Nap && _letters.Count > 0)
            {
                LivingLetter last = _letters[_letters.Count - 1];
                _zzzText.Visibility = Visibility.Visible;
                double zFloat = (_elapsed * 0.65) % 1.0;
                Canvas.SetLeft(_zzzText, last.X + LetterW - 1.0 + Math.Sin(zFloat * 4.0) * 2.0);
                Canvas.SetTop(_zzzText, GroundY - 2.0 - zFloat * 8.0);
                _zzzText.Opacity = Math.Sin(zFloat * Math.PI);
            }
            else
            {
                _zzzText.Visibility = Visibility.Collapsed;
            }

            UpdateParticles(dt);
        }

        private void PickNextMode(double minGroupX, double maxGroupX, double roofWidth)
        {
            if (_isSyncing)
            {
                _mode = TroupeMode.SyncWave;
                return;
            }

            int roll = _rng.Next(100);
            if (roll < 36)
            {
                _mode = TroupeMode.March;
                _groupDir = _rng.Next(2) == 0 ? -1.0 : 1.0;
                _marchSpeed = 16.0 + _rng.NextDouble() * 14.0;
                _modeTimer = 3.0 + _rng.NextDouble() * 3.0;
            }
            else if (roll < 58)
            {
                _mode = TroupeMode.WaveHop;
                _modeTimer = 2.2 + _rng.NextDouble() * 1.2;
                TriggerWaveHop();
            }
            else if (roll < 78)
            {
                // Accordion play: strictly preserve G-e-m-i-n-i order while playfully stretching/bouncing/flipping!
                _mode = TroupeMode.ScatterPlay;
                _modeTimer = 2.6 + _rng.NextDouble() * 1.4;
                double minX = 14.0;
                double maxX = Math.Max(minX + 60.0, roofWidth - LetterW - 14.0);
                double wideStep = (maxX - minX) / Math.Max(1, _letters.Count - 1);
                for (int i = 0; i < _letters.Count; i++)
                {
                    _letters[i].TargetX = minX + i * wideStep;
                }
                // Pick 1 or 2 letters to do a joyful flip in place without breaking order
                int starIdx = _rng.Next(_letters.Count);
                _letters[starIdx].JumpDelay = 0.15;
                _letters[starIdx].IsFlipping = true;
                int starIdx2 = (starIdx + 2 + _rng.Next(2)) % _letters.Count;
                _letters[starIdx2].JumpDelay = 0.45;
            }
            else if (roll < 90)
            {
                _mode = TroupeMode.IdleLook;
                _modeTimer = 2.0 + _rng.NextDouble() * 2.0;
            }
            else
            {
                _mode = TroupeMode.Nap;
                _modeTimer = 4.0 + _rng.NextDouble() * 3.5;
            }
        }

        private void SpawnSpark(double x, double y, Color col)
        {
            if (_particles.Count > 18) return;
            double sz = 2.2 + _rng.NextDouble() * 1.5;
            Ellipse dot = new Ellipse
            {
                Width = sz,
                Height = sz,
                Fill = new SolidColorBrush(col),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(dot, x);
            Canvas.SetTop(dot, y);
            _canvas.Children.Add(dot);

            SparkParticle p = new SparkParticle();
            p.Visual = dot;
            p.X = x;
            p.Y = y;
            p.Vx = (_rng.NextDouble() - 0.5) * 24.0;
            p.Vy = -14.0 - _rng.NextDouble() * 20.0;
            p.MaxLife = 0.45 + _rng.NextDouble() * 0.35;
            p.Life = p.MaxLife;
            _particles.Add(p);
        }

        private void SpawnBurst(double x, double y, int count, Color col)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnSpark(x + (_rng.NextDouble() - 0.5) * 6.0, y + (_rng.NextDouble() - 0.5) * 4.0, col);
            }
        }

        private void UpdateParticles(double dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                SparkParticle p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _canvas.Children.Remove(p.Visual);
                    _particles.RemoveAt(i);
                    continue;
                }
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                Canvas.SetLeft(p.Visual, p.X);
                Canvas.SetTop(p.Visual, p.Y);
                p.Visual.Opacity = Math.Max(0, p.Life / p.MaxLife);
            }
        }
    }
}
