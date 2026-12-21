using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GridLauncher
{
    public partial class ThemeGallery : UserControl
    {
        internal event Action<string> Picked;
        internal event Action<bool> LinkChanged;
        internal event Action<bool> EditRequested;
        internal event Action DeleteRequested;

        public ThemeGallery() => InitializeComponent();

        internal void Display(Config cfg, Profile profile)
        {
            var current = Theme.Selected(cfg, profile);
            bool linked = profile.Theme != null;
            LinkSwitch.IsChecked = linked;
            LinkTitle.Text = Loc.T("theme_link", profile.Name);
            LinkHint.Text = Loc.T(linked ? "theme_link_on" : "theme_link_off");
            CustomActions.Visibility = cfg.CustomThemes.Any(t => t.Id == current.Id) ? Visibility.Visible : Visibility.Collapsed;
            Options.ItemsSource = cfg.CustomThemes.AsEnumerable().Reverse().Concat(Theme.Presets).Select(t =>
            {
                bool selected = current.Id == t.Id;
                bool light = selected ? current.IsLight : t.IsLight;
                var color = Theme.Colors[t.Accent];
                return new
                {
                    t.Id, Name = Theme.Label(t), Selected = selected,
                    Background = light ? color.Day : color.Night,
                    Panel = light ? "#FFFFFF" : "#1CFFFFFF",
                    Ink = light ? "#434B59" : "#D6D8E4",
                    Accent = light ? color.Fill : color.Bright,
                    Mode = Loc.T(light ? "theme_light" : "theme_dark")
                };
            }).ToList();
        }

        void Pick_Click(object sender, RoutedEventArgs e) => Picked?.Invoke((string)((Button)sender).Tag);
        void Link_Click(object sender, RoutedEventArgs e) => LinkChanged?.Invoke(LinkSwitch.IsChecked == true);
        void Create_Click(object sender, RoutedEventArgs e) => EditRequested?.Invoke(true);
        void Edit_Click(object sender, RoutedEventArgs e) => EditRequested?.Invoke(false);
        void Delete_Click(object sender, RoutedEventArgs e) => DeleteRequested?.Invoke();
    }
}
