using System.Collections.Generic;
using System.ComponentModel;

namespace GridLauncher
{
    /// <summary>الترجمة: عربي / إنجليزي (يدعم الربط من XAML بالشكل {Binding [key], Source={x:Static local:Loc.Instance}}).</summary>
    public sealed class Loc : INotifyPropertyChanged
    {
        public static Loc Instance { get; } = new Loc();
        public static string Lang { get; private set; } = "ar";
        public static bool IsRtl { get { return Lang == "ar"; } }

        public event PropertyChangedEventHandler PropertyChanged;
        public string this[string key] { get { return T(key); } }

        public static void SetLang(string lang)
        {
            Lang = lang == "en" ? "en" : "ar";
            var h = Instance.PropertyChanged;
            if (h != null) h(Instance, new PropertyChangedEventArgs("Item[]"));
        }

        public static string T(string key)
        {
            (string, string) v;
            if (Map.TryGetValue(key, out v)) return Lang == "ar" ? v.Item1 : v.Item2;
            return key;
        }

        public static string T(string key, params object[] args)
        {
            try { return string.Format(T(key), args); }
            catch { return T(key); }
        }

        static readonly Dictionary<string, (string, string)> Map = new Dictionary<string, (string, string)>
        {
            ["apps"] = ("التطبيقات", "Apps"),
            ["settings"] = ("الإعدادات", "Settings"),
            ["new_profile"] = ("بروفايل جديد", "New profile"),
            ["del_profile"] = ("حذف البروفايل", "Delete profile"),
            ["profile_name"] = ("اسم البروفايل", "Profile name"),
            ["profile_exists"] = ("هذا الاسم موجود مسبقًا", "That name already exists"),
            ["last_profile"] = ("يجب أن يبقى بروفايل واحد على الأقل", "At least one profile must remain"),
            ["confirm_del_profile"] = ("حذف البروفايل «{0}» وجميع تطبيقاته؟", "Delete profile “{0}” and all its apps?"),
            ["confirm_del_app"] = ("حذف «{0}» من القائمة؟", "Remove “{0}” from the list?"),
            ["delete"] = ("حذف", "Delete"),
            ["add_app"] = ("إضافة تطبيق", "Add app"),
            ["edit_app"] = ("تعديل التطبيق", "Edit app"),
            ["n_apps"] = ("{0} تطبيق", "{0} apps"),
            ["empty_title"] = ("القائمة فارغة", "Nothing here yet"),
            ["empty_hint"] = ("اسحب برامجك أو اختصاراتها وأفلتها هنا، أو اضغط «إضافة تطبيق».", "Drop programs or shortcuts here, or choose Add app."),
            ["drop_result"] = ("تمت الإضافة: {0} · تم تخطي: {1}", "Added: {0} · Skipped: {1}"),
            ["run_all"] = ("تشغيل الكل", "Run all"),
            ["stop"] = ("إيقاف", "Stop"),
            ["close_all"] = ("إغلاق الكل", "Close all"),
            ["launching"] = ("جارٍ تشغيل {0}", "Launching {0}"),
            ["next_in"] = ("التالي بعد {0} ث", "Next in {0}s"),
            ["skipped"] = ("{0} يعمل مسبقًا — تم تخطيه", "{0} is already running — skipped"),
            ["run_done"] = ("تم تشغيل الكل", "Everything is running"),
            ["run_stopped"] = ("تم الإيقاف", "Stopped"),
            ["launch_failed"] = ("تعذّر تشغيل {0}", "Couldn’t launch {0}"),
            ["no_enabled"] = ("لا توجد تطبيقات مفعّلة", "No enabled apps"),
            ["no_proc"] = ("لا توجد أسماء عمليات لإغلاقها", "No process names to close"),
            ["closed"] = ("تم إغلاق البرامج", "Apps closed"),
            ["name"] = ("الاسم", "Name"),
            ["path"] = ("ملف البرنامج أو الاختصار أو رابط Steam", "Program, shortcut or Steam link"),
            ["browse"] = ("استعراض", "Browse"),
            ["wait"] = ("الانتظار بعد التشغيل (ثانية)", "Wait after launch (seconds)"),
            ["admin"] = ("تشغيل كمسؤول", "Run as administrator"),
            ["minimized"] = ("تشغيل مصغّر", "Start minimized"),
            ["min_unconfirmed"] = ("تعذّر التأكد من تصغير «{0}»", "Could not confirm that {0} was minimized"),
            ["proc"] = ("اسم العملية (اختياري)", "Process name (optional)"),
            ["proc_hint"] = ("مثل AssettoCorsa.exe. لروابط Steam، أدخل اسم ملف اللعبة التنفيذي لمتابعة نافذتها عند التصغير.", "For example, AssettoCorsa.exe. For Steam links, enter the game's executable name to track its window when minimizing."),
            ["save"] = ("حفظ", "Save"),
            ["cancel"] = ("إلغاء", "Cancel"),
            ["err_path"] = ("اختر ملفًا أو أدخل رابطًا", "Pick a file or enter a link"),
            ["err_missing"] = ("الملف غير موجود", "File not found"),
            ["tip_enabled"] = ("تفعيل / تعطيل", "Enable / disable"),
            ["tip_delete"] = ("حذف", "Delete"),
            ["tip_edit"] = ("تعديل", "Edit"),
            ["tip_wait"] = ("ثواني الانتظار قبل التطبيق التالي", "Seconds to wait before the next app"),
            ["tip_running"] = ("يعمل", "Running"),
            ["tip_stopped"] = ("مغلق", "Not running"),
            ["tip_drag"] = ("اسحب لإعادة الترتيب", "Drag to reorder"),
            ["sec"] = ("ث", "s"),
            ["theme_light"] = ("الوضع الفاتح", "Light mode"),
            ["theme_dark"] = ("الوضع الداكن", "Dark mode"),
            ["lang_btn"] = ("English", "العربية"),
            ["copyright"] = ("جميع الحقوق محفوظة لعرب سيم", "All rights reserved — Arab Sim"),
            ["copied"] = ("تم النسخ", "Copied"),
            ["tip_copy"] = ("نسخ اسم المستخدم", "Copy username"),
            ["set_hotkeys"] = ("اختصارات الكيبورد", "Keyboard shortcuts"),
            ["hk_run"] = ("تشغيل الكل", "Run all"),
            ["hk_close"] = ("إغلاق الكل", "Close all"),
            ["hk_busy"] = ("الاختصار مستخدم في برنامج آخر", "That shortcut is used by another app"),
            ["hk_hint"] = ("اضغط الاختصار — Delete للمسح", "Press the shortcut — Delete to clear"),
            ["clear"] = ("مسح", "Clear"),
            ["set_system"] = ("النظام", "System"),
            ["autostart"] = ("التشغيل مع ويندوز", "Start with Windows"),
            ["start_minimized"] = ("تشغيل مصغّر عند بدء ويندوز فقط", "Start minimized with Windows only"),
            ["tray"] = ("التصغير إلى شريط المهام عند الضغط على X", "Minimize to tray when clicking X"),
            ["after"] = ("بعد انتهاء تشغيل التطبيقات", "After all apps have started"),
            ["after_none"] = ("لا شيء", "Do nothing"),
            ["after_min"] = ("تصغير اللانشر", "Minimize launcher"),
            ["after_close"] = ("إغلاق اللانشر", "Close launcher"),
            ["tray_msg"] = ("اللانشر يعمل في الخلفية — انقر على الأيقونة لفتحه", "The launcher is still running — click the icon to open it"),
            ["tray_show"] = ("فتح", "Open"),
            ["tray_quit"] = ("خروج", "Quit"),
        };
    }
}
