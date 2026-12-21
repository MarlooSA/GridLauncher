using System;
using System.Linq;
using System.Windows;

namespace GridLauncher
{
    public partial class MainWindow
    {
        void ApplyCurrentTheme()
        {
            bool previousDark = Theme.IsDark;
            Theme.Apply(Theme.Selected(cfg, active));
            if (previousDark != Theme.IsDark)
            {
                UpdateThemeIcon();
                ApplyTitleBar();
            }
            RefreshThemes();
            RequestSave();
        }

        void RefreshThemes()
        {
            if (ThemesPage.Visibility != Visibility.Visible) return;
            if (ThemesPage.Content is not ThemeGallery gallery)
            {
                gallery = new ThemeGallery();
                gallery.Picked += id => SelectTheme(id, null);
                gallery.LinkChanged += LinkTheme;
                gallery.EditRequested += EditTheme;
                gallery.DeleteRequested += DeleteTheme;
                ThemesPage.Content = gallery;
            }
            gallery.Display(cfg, active);
        }

        void SelectTheme(string id, bool? light)
        {
            if (active.Theme != null)
            {
                active.Theme = id;
                active.LightMode = light;
            }
            else
            {
                cfg.Theme = id;
                cfg.LightMode = light;
            }
            ApplyCurrentTheme();
        }

        void LinkTheme(bool link)
        {
            active.Theme = link ? cfg.Theme : null;
            active.LightMode = link ? cfg.LightMode : null;
            ApplyCurrentTheme();
        }

        void EditTheme(bool create)
        {
            var current = Theme.Selected(cfg, active);
            int index = cfg.CustomThemes.FindIndex(t => t.Id == current.Id);
            if (!create && index < 0) return;
            var dialog = new ThemeEditor(this, current, create,
                Theme.Presets.Concat(cfg.CustomThemes).Where(t => create || t.Id != current.Id).Select(Theme.Label));
            if (dialog.ShowDialog() != true) return;
            var theme = dialog.Result;
            if (create) cfg.CustomThemes.Add(theme);
            else cfg.CustomThemes[index] = theme;
            SelectTheme(theme.Id, null);
            if (create && ThemesPage.Content is ThemeGallery gallery) gallery.GalleryScroll.ScrollToTop();
        }

        void DeleteTheme()
        {
            var id = Theme.Selected(cfg, active).Id;
            var theme = cfg.CustomThemes.Find(t => t.Id == id);
            if (theme == null || !PromptDialog.Confirm(this, Loc.T("theme_delete_prompt", theme.Name), Loc.T("delete"))) return;
            cfg.CustomThemes.Remove(theme);
            Theme.Normalize(cfg);
            ApplyCurrentTheme();
        }
    }
}
