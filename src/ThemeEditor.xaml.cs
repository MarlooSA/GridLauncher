using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace GridLauncher
{
    public partial class ThemeEditor : Window
    {
        readonly HashSet<string> names;
        readonly string id;
        internal ThemePreset Result { get; private set; }

        internal ThemeEditor(Window owner, ThemePreset current, bool create, IEnumerable<string> existing)
        {
            InitializeComponent();
            names = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
            id = create ? Guid.NewGuid().ToString("N") : current.Id;
            Owner = owner;
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            Title = Loc.T(create ? "new_theme" : "edit_theme");
            NameBox.Text = create ? "" : current.Name;
            LightSwitch.IsChecked = current.IsLight;
            foreach (var (key, swatch) in Theme.Colors)
            {
                var choice = new RadioButton
                {
                    Tag = key,
                    ToolTip = Loc.T(key),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(swatch.Fill)),
                    IsChecked = key == current.Accent
                };
                AutomationProperties.SetName(choice, Loc.T(key));
                Swatches.Children.Add(choice);
            }
            SourceInitialized += (_, _) => Native.SetDarkTitleBar(new WindowInteropHelper(this).Handle, Theme.IsDark);
            Loaded += (_, _) => NameBox.Focus();
        }

        void Save_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            if (name.Length == 0 || names.Contains(name))
            {
                ErrorText.Text = Loc.T("theme_name_invalid");
                NameBox.Focus();
                return;
            }
            var color = Swatches.Children.OfType<RadioButton>().First(b => b.IsChecked == true);
            Result = new ThemePreset(id, name, (string)color.Tag, LightSwitch.IsChecked == true);
            DialogResult = true;
        }
    }
}
