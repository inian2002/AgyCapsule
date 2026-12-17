using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace AgyCapsule
{
    public class ThemePalette
    {
        public string Key { get; set; }
        public string DisplayName { get; set; }
        public Color SwatchColor { get; set; }
        public Color SwatchBorder { get; set; }
        public bool IsDark { get; set; }
        public bool IsMinionStyle { get; set; }
        public double CapsuleBorderThickness { get; set; }

        public Color CapsuleBg { get; set; }
        public Color CapsuleBgBottom { get; set; }
        public Color CapsuleHoverBg { get; set; }
        public Color CapsuleHoverBgBottom { get; set; }
        public Color CapsuleInnerHighlight { get; set; }
        public Color CapsuleBorder { get; set; }
        public Color TagChipBg { get; set; }
        public Color TimeChipBg { get; set; }
        public Color TimeChipBorder { get; set; }
        public Color CardBg { get; set; }
        public Color SubCardBg { get; set; }
        public Color CardBorder { get; set; }
        public Color Divider { get; set; }
        public Color TextPrimary { get; set; }
        public Color TextSecondary { get; set; }
        public Color TextMuted { get; set; }
        public Color TrackBg { get; set; }
        public Color WeeklyAccent { get; set; }
        public Color SyncAccent { get; set; }
        public Color ButtonBg { get; set; }
        public Color ButtonHoverBg { get; set; }
        public Color ShadowColor { get; set; }
        public Color HighQuotaColor { get; set; }
        public Color MidQuotaColor { get; set; }
        public Color LowQuotaColor { get; set; }

        public ThemePalette()
        {
            CapsuleBorderThickness = 1.0;
            HighQuotaColor = Color.FromRgb(52, 211, 153);
            MidQuotaColor = Color.FromRgb(251, 191, 36);
            LowQuotaColor = Color.FromRgb(248, 113, 113);
        }

        public Color GetQuotaColor(double percent)
        {
            if (percent >= 55.0) return HighQuotaColor;
            if (percent >= 25.0) return MidQuotaColor;
            return LowQuotaColor;
        }

        public LinearGradientBrush CreateCapsuleBrush(bool hover)
        {
            Color top = hover ? CapsuleHoverBg : CapsuleBg;
            Color bot = hover ? CapsuleHoverBgBottom : CapsuleBgBottom;
            if (bot.A == 0) bot = top;
            LinearGradientBrush br = new LinearGradientBrush(top, bot, new System.Windows.Point(0, 0), new System.Windows.Point(0, 1));
            return br;
        }

        public static List<ThemePalette> AllThemes()
        {
            List<ThemePalette> list = new List<ThemePalette>();
            list.Add(Dark());
            list.Add(Light());
            list.Add(Minion());
            list.Add(Cyber());
            list.Add(Matcha());
            list.Add(Sakura());
            list.Add(Ocean());
            return list;
        }

        public static ThemePalette Dark()
        {
            ThemePalette p = new ThemePalette();
            p.Key = "dark";
            p.DisplayName = "暗夜曜石";
            p.SwatchColor = Color.FromRgb(26, 29, 38);
            p.SwatchBorder = Color.FromRgb(100, 116, 139);
            p.IsDark = true;
            p.CapsuleBg = Color.FromArgb(242, 32, 36, 48);
            p.CapsuleBgBottom = Color.FromArgb(244, 18, 20, 27);
            p.CapsuleHoverBg = Color.FromArgb(250, 40, 45, 59);
            p.CapsuleHoverBgBottom = Color.FromArgb(252, 23, 26, 35);
            p.CapsuleInnerHighlight = Color.FromArgb(34, 255, 255, 255);
            p.CapsuleBorder = Color.FromArgb(78, 255, 255, 255);
            p.TagChipBg = Color.FromArgb(30, 255, 255, 255);
            p.TimeChipBg = Color.FromArgb(26, 255, 255, 255);
            p.TimeChipBorder = Color.FromArgb(36, 255, 255, 255);
            p.CardBg = Color.FromArgb(244, 17, 19, 25);
            p.SubCardBg = Color.FromArgb(255, 25, 28, 36);
            p.CardBorder = Color.FromArgb(56, 255, 255, 255);
            p.Divider = Color.FromArgb(36, 255, 255, 255);
            p.TextPrimary = Color.FromRgb(243, 245, 250);
            p.TextSecondary = Color.FromRgb(166, 175, 192);
            p.TextMuted = Color.FromRgb(115, 124, 142);
            p.TrackBg = Color.FromArgb(46, 255, 255, 255);
            p.WeeklyAccent = Color.FromRgb(124, 158, 255);
            p.SyncAccent = Color.FromRgb(56, 189, 248);
            p.ButtonBg = Color.FromArgb(26, 255, 255, 255);
            p.ButtonHoverBg = Color.FromArgb(48, 255, 255, 255);
            p.ShadowColor = Color.FromRgb(0, 0, 0);
            return p;
        }

        public static ThemePalette Light()
        {
            ThemePalette p = new ThemePalette();
            p.Key = "light";
            p.DisplayName = "极简浅霜";
            p.SwatchColor = Color.FromRgb(248, 250, 252);
            p.SwatchBorder = Color.FromRgb(148, 163, 184);
            p.IsDark = false;
            p.CapsuleBg = Color.FromArgb(248, 255, 255, 255);
            p.CapsuleBgBottom = Color.FromArgb(246, 241, 245, 250);
            p.CapsuleHoverBg = Color.FromArgb(255, 255, 255, 255);
            p.CapsuleHoverBgBottom = Color.FromArgb(252, 246, 249, 253);
            p.CapsuleInnerHighlight = Color.FromArgb(180, 255, 255, 255);
            p.CapsuleBorder = Color.FromArgb(52, 15, 23, 42);
            p.TagChipBg = Color.FromArgb(18, 15, 23, 42);
            p.TimeChipBg = Color.FromArgb(14, 15, 23, 42);
            p.TimeChipBorder = Color.FromArgb(24, 15, 23, 42);
            p.CardBg = Color.FromArgb(248, 248, 250, 253);
            p.SubCardBg = Color.FromArgb(255, 255, 255, 255);
            p.CardBorder = Color.FromArgb(34, 15, 23, 42);
            p.Divider = Color.FromArgb(26, 15, 23, 42);
            p.TextPrimary = Color.FromRgb(20, 26, 38);
            p.TextSecondary = Color.FromRgb(84, 96, 118);
            p.TextMuted = Color.FromRgb(132, 144, 166);
            p.TrackBg = Color.FromArgb(24, 15, 23, 42);
            p.WeeklyAccent = Color.FromRgb(79, 118, 246);
            p.SyncAccent = Color.FromRgb(14, 165, 233);
            p.ButtonBg = Color.FromArgb(14, 15, 23, 42);
            p.ButtonHoverBg = Color.FromArgb(28, 15, 23, 42);
            p.ShadowColor = Color.FromRgb(30, 41, 59);
            p.HighQuotaColor = Color.FromRgb(16, 185, 129);
            p.MidQuotaColor = Color.FromRgb(245, 158, 11);
            p.LowQuotaColor = Color.FromRgb(239, 68, 68);
            return p;
        }

        public static ThemePalette Minion()
        {
            // 香蕉亮黄 + 背带裤牛仔蓝 + 护目镜大眼
            ThemePalette p = new ThemePalette();
            p.Key = "minion";
            p.DisplayName = "小黄人";
            p.SwatchColor = Color.FromRgb(255, 217, 46);
            p.SwatchBorder = Color.FromRgb(37, 99, 176);
            p.IsDark = false;
            p.IsMinionStyle = true;
            p.CapsuleBorderThickness = 1.8;
            p.CapsuleBg = Color.FromArgb(252, 255, 233, 92);
            p.CapsuleBgBottom = Color.FromArgb(252, 255, 211, 36);
            p.CapsuleHoverBg = Color.FromArgb(255, 255, 239, 114);
            p.CapsuleHoverBgBottom = Color.FromArgb(255, 255, 219, 58);
            p.CapsuleInnerHighlight = Color.FromArgb(125, 255, 255, 255);
            p.CapsuleBorder = Color.FromRgb(37, 99, 176);       // Denim overalls blue
            p.TagChipBg = Color.FromArgb(30, 37, 99, 176);
            p.TimeChipBg = Color.FromArgb(28, 37, 99, 176);
            p.TimeChipBorder = Color.FromArgb(56, 37, 99, 176);
            p.CardBg = Color.FromArgb(250, 255, 247, 204);
            p.SubCardBg = Color.FromArgb(255, 255, 253, 242);
            p.CardBorder = Color.FromArgb(180, 37, 99, 176);
            p.Divider = Color.FromArgb(52, 37, 99, 176);
            p.TextPrimary = Color.FromRgb(28, 34, 48);
            p.TextSecondary = Color.FromRgb(36, 68, 114);
            p.TextMuted = Color.FromRgb(74, 92, 120);
            p.TrackBg = Color.FromArgb(42, 37, 99, 176);
            p.WeeklyAccent = Color.FromRgb(22, 138, 168);      // Crisp teal-blue distinct from 5H overalls blue
            p.SyncAccent = Color.FromRgb(37, 99, 176);
            p.ButtonBg = Color.FromArgb(28, 37, 99, 176);
            p.ButtonHoverBg = Color.FromArgb(52, 37, 99, 176);
            p.ShadowColor = Color.FromRgb(120, 84, 0);
            p.HighQuotaColor = Color.FromRgb(37, 99, 176);     // Denim blue pops cleanly on yellow!
            p.MidQuotaColor = Color.FromRgb(234, 88, 12);      // Deep tangerine
            p.LowQuotaColor = Color.FromRgb(220, 38, 38);      // Alert red
            return p;
        }

        public static ThemePalette Cyber()
        {
            ThemePalette p = new ThemePalette();
            p.Key = "cyber";
            p.DisplayName = "赛博霓虹";
            p.SwatchColor = Color.FromRgb(192, 38, 211);
            p.SwatchBorder = Color.FromRgb(0, 245, 212);
            p.IsDark = true;
            p.CapsuleBorderThickness = 1.3;
            p.CapsuleBg = Color.FromArgb(244, 28, 19, 54);
            p.CapsuleBgBottom = Color.FromArgb(246, 13, 9, 27);
            p.CapsuleHoverBg = Color.FromArgb(252, 36, 24, 68);
            p.CapsuleHoverBgBottom = Color.FromArgb(252, 18, 13, 38);
            p.CapsuleInnerHighlight = Color.FromArgb(44, 0, 245, 212);
            p.CapsuleBorder = Color.FromArgb(195, 0, 245, 212);
            p.TagChipBg = Color.FromArgb(36, 0, 245, 212);
            p.TimeChipBg = Color.FromArgb(30, 236, 72, 153);
            p.TimeChipBorder = Color.FromArgb(72, 236, 72, 153);
            p.CardBg = Color.FromArgb(246, 14, 10, 28);
            p.SubCardBg = Color.FromArgb(255, 24, 17, 45);
            p.CardBorder = Color.FromArgb(135, 236, 72, 153);
            p.Divider = Color.FromArgb(54, 0, 245, 212);
            p.TextPrimary = Color.FromRgb(245, 243, 255);
            p.TextSecondary = Color.FromRgb(165, 243, 252);
            p.TextMuted = Color.FromRgb(167, 139, 250);
            p.TrackBg = Color.FromArgb(46, 236, 72, 153);
            p.WeeklyAccent = Color.FromRgb(236, 72, 153);
            p.SyncAccent = Color.FromRgb(0, 245, 212);
            p.ButtonBg = Color.FromArgb(34, 0, 245, 212);
            p.ButtonHoverBg = Color.FromArgb(62, 0, 245, 212);
            p.ShadowColor = Color.FromRgb(126, 34, 206);
            p.HighQuotaColor = Color.FromRgb(0, 245, 212);
            p.MidQuotaColor = Color.FromRgb(250, 204, 21);
            p.LowQuotaColor = Color.FromRgb(255, 56, 128);
            return p;
        }

        public static ThemePalette Matcha()
        {
            ThemePalette p = new ThemePalette();
            p.Key = "matcha";
            p.DisplayName = "抹茶拿铁";
            p.SwatchColor = Color.FromRgb(116, 168, 112);
            p.SwatchBorder = Color.FromRgb(58, 107, 68);
            p.IsDark = false;
            p.CapsuleBorderThickness = 1.2;
            p.CapsuleBg = Color.FromArgb(248, 247, 251, 243);
            p.CapsuleBgBottom = Color.FromArgb(248, 232, 241, 226);
            p.CapsuleHoverBg = Color.FromArgb(255, 251, 254, 249);
            p.CapsuleHoverBgBottom = Color.FromArgb(255, 238, 246, 233);
            p.CapsuleInnerHighlight = Color.FromArgb(170, 255, 255, 255);
            p.CapsuleBorder = Color.FromArgb(145, 82, 130, 85);
            p.TagChipBg = Color.FromArgb(26, 62, 102, 66);
            p.TimeChipBg = Color.FromArgb(20, 62, 102, 66);
            p.TimeChipBorder = Color.FromArgb(44, 62, 102, 66);
            p.CardBg = Color.FromArgb(248, 240, 246, 235);
            p.SubCardBg = Color.FromArgb(255, 251, 253, 249);
            p.CardBorder = Color.FromArgb(95, 82, 130, 85);
            p.Divider = Color.FromArgb(42, 62, 102, 66);
            p.TextPrimary = Color.FromRgb(34, 54, 38);
            p.TextSecondary = Color.FromRgb(74, 104, 79);
            p.TextMuted = Color.FromRgb(118, 145, 122);
            p.TrackBg = Color.FromArgb(34, 62, 102, 66);
            p.WeeklyAccent = Color.FromRgb(101, 148, 92);
            p.SyncAccent = Color.FromRgb(56, 152, 118);
            p.ButtonBg = Color.FromArgb(22, 62, 102, 66);
            p.ButtonHoverBg = Color.FromArgb(42, 62, 102, 66);
            p.ShadowColor = Color.FromRgb(42, 72, 46);
            p.HighQuotaColor = Color.FromRgb(64, 145, 88);
            p.MidQuotaColor = Color.FromRgb(217, 139, 43);
            p.LowQuotaColor = Color.FromRgb(214, 75, 75);
            return p;
        }

        public static ThemePalette Sakura()
        {
            ThemePalette p = new ThemePalette();
            p.Key = "sakura";
            p.DisplayName = "樱花粉雾";
            p.SwatchColor = Color.FromRgb(251, 168, 196);
            p.SwatchBorder = Color.FromRgb(219, 98, 142);
            p.IsDark = false;
            p.CapsuleBorderThickness = 1.2;
            p.CapsuleBg = Color.FromArgb(249, 255, 249, 251);
            p.CapsuleBgBottom = Color.FromArgb(249, 255, 234, 242);
            p.CapsuleHoverBg = Color.FromArgb(255, 255, 252, 253);
            p.CapsuleHoverBgBottom = Color.FromArgb(255, 255, 240, 246);
            p.CapsuleInnerHighlight = Color.FromArgb(180, 255, 255, 255);
            p.CapsuleBorder = Color.FromArgb(160, 236, 116, 158);
            p.TagChipBg = Color.FromArgb(26, 190, 68, 112);
            p.TimeChipBg = Color.FromArgb(20, 190, 68, 112);
            p.TimeChipBorder = Color.FromArgb(48, 190, 68, 112);
            p.CardBg = Color.FromArgb(249, 255, 244, 248);
            p.SubCardBg = Color.FromArgb(255, 255, 252, 253);
            p.CardBorder = Color.FromArgb(105, 236, 116, 158);
            p.Divider = Color.FromArgb(42, 190, 68, 112);
            p.TextPrimary = Color.FromRgb(68, 32, 46);
            p.TextSecondary = Color.FromRgb(128, 68, 92);
            p.TextMuted = Color.FromRgb(166, 114, 135);
            p.TrackBg = Color.FromArgb(30, 190, 68, 112);
            p.WeeklyAccent = Color.FromRgb(186, 104, 200);
            p.SyncAccent = Color.FromRgb(236, 72, 153);
            p.ButtonBg = Color.FromArgb(22, 190, 68, 112);
            p.ButtonHoverBg = Color.FromArgb(42, 190, 68, 112);
            p.ShadowColor = Color.FromRgb(157, 56, 94);
            p.HighQuotaColor = Color.FromRgb(225, 86, 138);
            p.MidQuotaColor = Color.FromRgb(245, 158, 11);
            p.LowQuotaColor = Color.FromRgb(220, 38, 38);
            return p;
        }

        public static ThemePalette Ocean()
        {
            ThemePalette p = new ThemePalette();
            p.Key = "ocean";
            p.DisplayName = "深海极光";
            p.SwatchColor = Color.FromRgb(14, 116, 174);
            p.SwatchBorder = Color.FromRgb(56, 189, 248);
            p.IsDark = true;
            p.CapsuleBorderThickness = 1.2;
            p.CapsuleBg = Color.FromArgb(244, 18, 39, 68);
            p.CapsuleBgBottom = Color.FromArgb(246, 10, 22, 39);
            p.CapsuleHoverBg = Color.FromArgb(252, 23, 48, 82);
            p.CapsuleHoverBgBottom = Color.FromArgb(252, 13, 29, 50);
            p.CapsuleInnerHighlight = Color.FromArgb(44, 125, 211, 252);
            p.CapsuleBorder = Color.FromArgb(145, 56, 189, 248);
            p.TagChipBg = Color.FromArgb(34, 56, 189, 248);
            p.TimeChipBg = Color.FromArgb(28, 56, 189, 248);
            p.TimeChipBorder = Color.FromArgb(58, 56, 189, 248);
            p.CardBg = Color.FromArgb(246, 10, 23, 40);
            p.SubCardBg = Color.FromArgb(255, 17, 36, 61);
            p.CardBorder = Color.FromArgb(95, 56, 189, 248);
            p.Divider = Color.FromArgb(44, 125, 211, 252);
            p.TextPrimary = Color.FromRgb(236, 248, 255);
            p.TextSecondary = Color.FromRgb(148, 204, 238);
            p.TextMuted = Color.FromRgb(102, 154, 190);
            p.TrackBg = Color.FromArgb(44, 125, 211, 252);
            p.WeeklyAccent = Color.FromRgb(96, 165, 250);
            p.SyncAccent = Color.FromRgb(34, 211, 238);
            p.ButtonBg = Color.FromArgb(30, 56, 189, 248);
            p.ButtonHoverBg = Color.FromArgb(56, 56, 189, 248);
            p.ShadowColor = Color.FromRgb(2, 18, 38);
            p.HighQuotaColor = Color.FromRgb(45, 212, 191);
            p.MidQuotaColor = Color.FromRgb(251, 191, 36);
            p.LowQuotaColor = Color.FromRgb(248, 113, 113);
            return p;
        }

        public static ThemePalette FromName(string name)
        {
            List<ThemePalette> all = AllThemes();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
            return Dark();
        }

        public static string NextThemeKey(string currentKey)
        {
            List<ThemePalette> all = AllThemes();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Key, currentKey, StringComparison.OrdinalIgnoreCase))
                {
                    return all[(i + 1) % all.Count].Key;
                }
            }
            return all[0].Key;
        }

        public static System.Drawing.Color ToDrawingColor(Color c)
        {
            return System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B);
        }
    }
}
