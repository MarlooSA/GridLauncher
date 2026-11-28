using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace GridLauncher
{
    /// <summary>الألوان والخطوط (تُحدَّث كموارد ديناميكية فتتبدّل الواجهة فورًا).</summary>
    public static class Theme
    {
        public static bool IsDark { get; private set; } = true;

        static readonly Dictionary<string, string> Dark = new Dictionary<string, string>
        {
            { "Bg", "#0F0F12" }, { "Surface", "#16161A" }, { "Card", "#1D1D23" }, { "CardHover", "#24242B" },
            { "Border", "#2A2A32" }, { "BorderHover", "#3A3A44" }, { "Text", "#EDE5D8" }, { "Muted", "#8D8880" },
            { "Accent", "#E0382E" }, { "AccentHover", "#EE4A40" }, { "Input", "#121216" }, { "Ok", "#3DD68C" },
            { "Off", "#5B5B64" },
        };

        static readonly Dictionary<string, string> Light = new Dictionary<string, string>
        {
            { "Bg", "#F4EFE7" }, { "Surface", "#FBF8F3" }, { "Card", "#FFFFFF" }, { "CardHover", "#F8F3EB" },
            { "Border", "#E3DBCE" }, { "BorderHover", "#CFC5B4" }, { "Text", "#1E1C19" }, { "Muted", "#7C766B" },
            { "Accent", "#D92D23" }, { "AccentHover", "#C4251C" }, { "Input", "#FFFFFF" }, { "Ok", "#1FAE6B" },
            { "Off", "#B9B2A5" },
        };

        public static void Apply(string name)
        {
            IsDark = name != "light";
            var map = IsDark ? Dark : Light;
            var res = Application.Current.Resources;
            foreach (var kv in map)
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value));
                brush.Freeze();
                res[kv.Key + "Brush"] = brush;
            }
        }

        public static void ApplyFonts(string lang)
        {
            bool ar = lang != "en";
            var baseUri = new System.Uri("pack://application:,,,/");
            var sci = new FontFamily(baseUri, "./Fonts/#Science Gothic Condensed Medium, Segoe UI, Tahoma");
            var thm = new FontFamily(baseUri, "./Fonts/#thmanyah serif display, Segoe UI, Tahoma");
            var res = Application.Current.Resources;
            res["SciFont"] = sci;
            res["UiFont"] = ar ? thm : sci;
            res["UiFontSize"] = ar ? 14.0 : 16.0;
            res["SmallFontSize"] = ar ? 12.0 : 14.0;
            res["H1Size"] = ar ? 26.0 : 32.0;
            res["H2Size"] = ar ? 18.0 : 22.0;
        }
    }
}
