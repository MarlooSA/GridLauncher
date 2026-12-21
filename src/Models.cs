using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Media;

namespace GridLauncher
{
    public abstract class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>يُرفع عند تغيير أي خاصية يجب حفظها في config.json.</summary>
        public static event Action Persisted;

        protected void OnChanged([CallerMemberName] string name = null)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }

        protected bool Set<T>(ref T field, T value, bool persist = false, [CallerMemberName] string name = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnChanged(name);
            if (persist)
            {
                var p = Persisted;
                if (p != null) p();
            }
            return true;
        }
    }

    public class AppItem : Observable
    {
        string _name = "", _path = "", _proc = "";
        int _wait = 5;
        bool _enabled = true, _admin, _minimized, _running, _closeChildren;
        string _relatedProcesses = "";
        Task<ImageSource> _icon;

        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public string Name
        {
            get { return _name; }
            set { if (Set(ref _name, value ?? "", true)) { _icon = null; OnChanged("IconSource"); } }
        }

        public string Path
        {
            get { return _path; }
            set { if (Set(ref _path, value ?? "", true)) { _icon = null; OnChanged("IconSource"); } }
        }

        public int Wait { get { return _wait; } set { Set(ref _wait, Math.Max(0, Math.Min(3600, value)), true); } }
        public bool Enabled { get { return _enabled; } set { Set(ref _enabled, value, true); } }
        public bool Admin { get { return _admin; } set { Set(ref _admin, value, true); } }
        public bool Minimized { get { return _minimized; } set { Set(ref _minimized, value, true); } }
        public string Proc { get { return _proc; } set { Set(ref _proc, value ?? "", true); } }
        public string RelatedProcesses { get => _relatedProcesses; set => Set(ref _relatedProcesses, value ?? "", true); }
        public bool CloseChildren { get => _closeChildren; set => Set(ref _closeChildren, value, true); }

        [JsonIgnore] public bool IsRunning { get { return _running; } set { if (Set(ref _running, value)) OnChanged("StatusText"); } }
        [JsonIgnore] public string StatusText { get { return Loc.T(_running ? "tip_running" : "tip_stopped"); } }

        [JsonIgnore]
        public ImageSource IconSource
        {
            get
            {
                if (_icon == null)
                {
                    _icon = IconHelper.LoadAsync(_path, _name);
                    if (!_icon.IsCompletedSuccessfully) _ = NotifyIconReadyAsync(_icon);
                }
                return _icon.IsCompletedSuccessfully ? _icon.Result : null;
            }
        }

        async Task NotifyIconReadyAsync(Task<ImageSource> request)
        {
            try { await request; }
            catch { return; }
            // Edits invalidate the cached task. Ignore results for old paths.
            if (request == _icon) OnChanged(nameof(IconSource));
        }

        public void NotifyLang() { OnChanged("StatusText"); }

        public AppItem Clone()
        {
            return new AppItem
            {
                Id = Id, _name = _name, _path = _path, _proc = _proc, _wait = _wait,
                _enabled = _enabled, _admin = _admin, _minimized = _minimized,
                _relatedProcesses = _relatedProcesses, _closeChildren = _closeChildren,
            };
        }
    }

    public class Profile : Observable
    {
        string _shortcut = "";
        bool _active;
        [JsonIgnore] public bool IsActive { get => _active; internal set => Set(ref _active, value); }
        public string Theme { get; set; }
        public bool? LightMode { get; set; }
        public string Name { get; set; } = "";
        public ObservableCollection<AppItem> Apps { get; set; } = new ObservableCollection<AppItem>();
        public string Shortcut
        {
            get => _shortcut;
            set { if (Set(ref _shortcut, value ?? "", true)) OnChanged(nameof(ShortcutDisplay)); }
        }
        [JsonIgnore] public string ShortcutDisplay => HotkeyUtil.Format(Shortcut);
    }

    public class Settings
    {
        public string HotkeyRun { get; set; } = "";
        public string HotkeyClose { get; set; } = "";
        public string HotkeyNextProfile { get; set; } = "";
        public string HotkeyPreviousProfile { get; set; } = "";
        public bool StartMinimized { get; set; }
        public bool Autostart { get; set; }
        public bool TrayOnClose { get; set; }
        public string AfterFinish { get; set; } = "none";   // none | minimize | close
    }

    public class Config
    {
        public string Theme { get; set; } = "dark";
        public bool? LightMode { get; set; }
        public System.Collections.Generic.List<ThemePreset> CustomThemes { get; set; } = new();
        public string Lang { get; set; } = "ar";
        public int Version { get; set; }
        public string ActiveProfile { get; set; } = "Default";
        public ObservableCollection<Profile> Profiles { get; set; } = new ObservableCollection<Profile>();
        public Settings Settings { get; set; } = new Settings();
    }
}
