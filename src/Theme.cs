using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace GridLauncher
{
    public sealed record ThemePreset(string Id, string Name, string Accent, bool IsLight);

    public static class Theme
    {
        public static bool IsDark { get; private set; } = true;

        internal static readonly ThemePreset[] Presets =
        {
            new("dark", "theme_carbon", "red", false),
            new("midnight", "theme_midnight", "blue", false),
            new("mint", "theme_mint", "green", false),
            new("light", "theme_snow", "red", true),
            new("iris", "theme_iris", "purple", true),
            new("dune", "theme_sand", "gold", true)
        };

        // The fill always uses white foreground. Dark backgrounds get a separate, brighter text color.
        internal sealed record Swatch(string Fill, string Hover, string Bright, string Night, string Day);

        internal static readonly Dictionary<string, Swatch> Colors = new()
        {
            ["red"]    = new("#CE3338", "#B92830", "#FF8081", "#111216", "#F4F5F8"),
            ["orange"] = new("#BF4B0D", "#A83F09", "#FF9865", "#1B1513", "#FDF5EF"),
            ["gold"]   = new("#996104", "#835104", "#EFBC61", "#1D1912", "#FAF4E8"),
            ["green"]  = new("#0B795D", "#07674F", "#4AD7AA", "#0B1B1B", "#EDF8F3"),
            ["cyan"]   = new("#06748E", "#025F78", "#49D7ED", "#0A1921", "#EFF8FC"),
            ["blue"]   = new("#285BCD", "#1D49B0", "#80ADFF", "#0A1326", "#EFF4FF"),
            ["purple"] = new("#7441C7", "#6030AE", "#B898FF", "#181428", "#F4F1FB"),
            ["pink"]   = new("#BD2861", "#A22253", "#FF91BD", "#211421", "#FDF1F6")
        };

        internal static void Normalize(Config config)
        {
            var ids = new HashSet<string>(Presets.Select(t => t.Id));
            config.CustomThemes ??= new();
            config.CustomThemes.RemoveAll(t => t == null || !Guid.TryParseExact(t.Id, "N", out _) ||
                string.IsNullOrWhiteSpace(t.Name) || t.Accent == null || !Colors.ContainsKey(t.Accent) || !ids.Add(t.Id));
            if (!ids.Contains(config.Theme)) { config.Theme = "dark"; config.LightMode = null; }
            foreach (var p in config.Profiles)
                if (!ids.Contains(p.Theme)) { p.Theme = null; p.LightMode = null; }
        }

        internal static ThemePreset Selected(Config cfg, Profile profile)
        {
            bool linked = profile?.Theme != null;
            string id = linked ? profile.Theme : cfg.Theme;
            var theme = Array.Find(Presets, t => t.Id == id) ?? cfg.CustomThemes.Find(t => t.Id == id) ?? Presets[0];
            var light = linked ? profile.LightMode : cfg.LightMode;
            return light.HasValue ? theme with { IsLight = light.Value } : theme;
        }

        internal static string Label(ThemePreset t) => Presets.Any(p => p.Id == t.Id) ? Loc.T(t.Name) : t.Name;

        static string appliedAccent;
        internal static void Apply(ThemePreset value)
        {
            bool light = value.IsLight;
            if (appliedAccent == value.Accent && light == !IsDark) return;
            IsDark = !light;
            appliedAccent = value.Accent;
            var hue = Colors[value.Accent];
            var background = Parse(light ? hue.Day : hue.Night);

            void Brush(string key, Color color)
            {
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                Application.Current.Resources[key + "Brush"] = brush;
            }

            Color Blend(byte amount) => Color.FromRgb((byte)(background.R + amount),
                (byte)(background.G + amount), (byte)(background.B + amount));

            Brush("Bg", background);
            Brush("Surface", light ? Parse("#FCFCFE") : Blend(7));
            Brush("Card", light ? Parse("#FFFFFF") : Blend(14));
            Brush("CardHover", light ? Parse("#F1F3F8") : Blend(23));
            Brush("Border", light ? Parse("#DCE0E8") : Blend(32));
            Brush("BorderHover", light ? Parse("#AEB5C1") : Blend(60));
            Brush("Text", Parse(light ? "#1A202C" : "#F4F5F8"));
            Brush("Muted", Parse(light ? "#586273" : "#ADB3BE"));
            Brush("Input", light ? Parse("#F7F8FA") : Blend(3));
            Brush("Ok", Parse(light ? "#00805C" : "#48D8A2"));
            Brush("Off", Parse(light ? "#939BAD" : "#686F7E"));
            Brush("Accent", Parse(hue.Fill));
            Brush("AccentHover", Parse(hue.Hover));
            Brush("AccentText", Parse(light ? hue.Fill : hue.Bright));
            Brush("Selected", Parse(light ? "#17" + hue.Fill.Substring(1) : "#22" + hue.Bright.Substring(1)));
        }

        static Color Parse(string s) => (Color)ColorConverter.ConvertFromString(s);

        internal static void ApplyFonts()
        {
            var res = Application.Current.Resources;
            res["UiFont"] = new FontFamily("Segoe UI");
            res["UiFontSize"] = 14.0;
            res["SmallFontSize"] = 13.0;
            res["H1Size"] = 24.0;
            res["H2Size"] = 18.0;
        }
    }
}
