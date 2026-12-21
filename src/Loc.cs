using System.Collections.Generic;
using System.ComponentModel;

namespace GridLauncher
{
    /// <summary>الترجمة: عربي / إنجليزي (يدعم الربط من XAML بالشكل {Binding [key], Source={x:Static local:Loc.Instance}}).</summary>
    public sealed partial class Loc : INotifyPropertyChanged
    {
        static Loc() { AddCheckStrings(); }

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
            ["about"] = ("حول", "About"),
            ["about_description"] = ("شغّل برامج السباقات بالترتيب من مكان واحد، واضبط بروفايل لكل لعبة أو جلسة.", "Launch your sim racing apps in order from one place, with a profile for each game or session."),
            ["about_version"] = ("الإصدار المثبّت", "Installed version"),
            ["about_updates"] = ("التحديثات", "Updates"),
            ["check_updates"] = ("التحقق من وجود تحديث", "Check for updates"),
            ["open_release"] = ("فتح صفحة الإصدار", "Open release page"),
            ["update_checking"] = ("جاري التحقق من GitHub…", "Checking GitHub…"),
            ["update_available"] = ("فيه إصدار جديد متاح: {0}", "A new release is available: {0}"),
            ["update_current"] = ("عندك آخر إصدار منشور.", "You have the latest release."),
            ["update_ahead"] = ("نسختك أحدث من آخر إصدار منشور ({0}).", "Your installed version is newer than the latest release ({0})."),
            ["update_no_release"] = ("ما حصلنا إصدار منشور على GitHub.", "No published release was found on GitHub."),
            ["update_unavailable"] = ("تعذّر التحقق من التحديثات. جرّب مرة ثانية.", "Couldn’t check for updates. Please try again."),
            ["open_release_failed"] = ("تعذّر فتح صفحة الإصدار.", "Couldn’t open the release page."),
            ["new_profile"] = ("بروفايل جديد", "New profile"),
            ["del_profile"] = ("حذف البروفايل", "Delete profile"),
            ["profile_name"] = ("اسم البروفايل", "Profile name"),
            ["profile_shortcuts"] = ("اختصارات البروفايلات", "Profile shortcuts"),
            ["hk_next_profile"] = ("البروفايل التالي", "Next profile"),
            ["hk_prev_profile"] = ("البروفايل السابق", "Previous profile"),
            ["profile_shortcuts_hint"] = ("تنقّل بين البروفايلات بالترتيب، أو اختر اختصارًا مستقلًا لكل بروفايل.", "Cycle through profiles in either direction or set a shortcut for each profile."),
            ["hk_placeholder"] = ("اختر اختصارًا", "Set shortcut"),
            ["hk_listening"] = ("اضغط الاختصار الآن", "Press keys now"),
            ["check_profile"] = ("فحص البروفايل", "Check profile"),
            ["active_profile"] = ("البروفايل الحالي", "Active profile"),
            ["autostart_error"] = ("تعذّر تغيير إعداد بدء التشغيل في ويندوز.", "Couldn’t change the Windows startup setting."),
            ["run_with_errors"] = ("انتهى التشغيل. تعذّر تشغيل {0} من التطبيقات.", "Finished with {0} failed launches."),
            ["themes"] = ("الثيمات", "Themes"),
            ["new_theme"] = ("ثيم جديد", "New theme"),
            ["edit_theme"] = ("تعديل الثيم", "Edit theme"),
            ["delete_theme"] = ("حذف الثيم", "Delete theme"),
            ["theme_delete_prompt"] = ("حذف ثيم «{0}»؟ البروفايلات المرتبطة فيه بترجع للثيم العام.", "Delete “{0}”? Profiles using this theme will return to the global theme."),
            ["theme_name"] = ("اسم الثيم", "Theme name"),
            ["theme_name_invalid"] = ("اكتب اسمًا جديدًا للثيم.", "Enter a unique name for your theme."),
            ["theme_accent"] = ("لون الأزرار والتحديد", "Accent color"),
            ["theme_link"] = ("ثيم خاص ببروفايل «{0}»", "Use a separate theme for “{0}”"),
            ["theme_link_on"] = ("اختيارك هنا يتغيّر تلقائيًا مع هذا البروفايل.", "Your selection applies only to this profile."),
            ["theme_link_off"] = ("اختيارك ينطبق على كل البروفايلات اللي ما لها ثيم خاص.", "Your selection applies to all profiles without a separate theme."),
            ["theme_carbon"] = ("كربون", "Carbon"),
            ["theme_snow"] = ("ثلج", "Snow"),
            ["theme_midnight"] = ("منتصف الليل", "Midnight"),
            ["theme_mint"] = ("نعناع", "Mint"),
            ["theme_iris"] = ("بنفسج", "Iris"),
            ["theme_sand"] = ("رمال", "Dune"),
            ["red"] = ("أحمر", "Red"), ["blue"] = ("أزرق", "Blue"),
            ["purple"] = ("بنفسجي", "Purple"), ["green"] = ("أخضر", "Green"),
            ["orange"] = ("برتقالي", "Orange"), ["pink"] = ("وردي", "Pink"),
            ["cyan"] = ("سماوي", "Cyan"), ["gold"] = ("ذهبي", "Gold"),
            ["profile_switched"] = ("البروفايل الحالي: {0}", "Active profile: {0}"),
            ["profile_exists"] = ("هذا الاسم موجود مسبقًا", "That name already exists"),
            ["last_profile"] = ("يجب أن يبقى بروفايل واحد على الأقل", "At least one profile must remain"),
            ["confirm_del_profile"] = ("حذف البروفايل «{0}» وجميع تطبيقاته؟", "Delete profile “{0}” and all its apps?"),
            ["confirm_del_app"] = ("حذف «{0}» من القائمة؟", "Remove “{0}” from the list?"),
            ["delete"] = ("حذف", "Delete"),
            ["add_app"] = ("إضافة تطبيق", "Add app"),
            ["edit_app"] = ("تعديل التطبيق", "Edit app"),
            ["n_apps"] = ("التطبيقات المفعّلة  {0} من {1}", "{0} of {1} enabled"),
            ["empty_title"] = ("أضف أول تطبيق للبروفايل", "Add your first app"),
            ["empty_hint"] = ("اسحب البرامج أو اختصاراتها هنا، أو اضغط «إضافة تطبيق».", "Drop programs or shortcuts here, or choose Add app."),
            ["drop_result"] = ("تمت الإضافة: {0} · تم تخطي: {1}", "Added: {0} · Skipped: {1}"),
            ["run_all"] = ("تشغيل الكل", "Run all"),
            ["stop"] = ("إيقاف", "Stop"),
            ["close_all"] = ("إغلاق الكل", "Close all"),
            ["launching"] = ("جارٍ تشغيل {0}", "Launching {0}"),
            ["next_in"] = ("التالي بعد {0} ث", "Next in {0}s"),
            ["skipped"] = ("{0} يعمل مسبقًا — تم تخطيه", "{0} is already running — skipped"),
            ["run_done"] = ("اكتمل تسلسل التشغيل", "Launch sequence complete"),
            ["run_stopped"] = ("تم الإيقاف", "Stopped"),
            ["launch_failed"] = ("تعذّر تشغيل {0}", "Couldn’t launch {0}"),
            ["no_enabled"] = ("لا توجد تطبيقات مفعّلة", "No enabled apps"),
            ["no_proc"] = ("لا توجد أسماء عمليات لإغلاقها", "No process names to close"),
            ["closed"] = ("تم إغلاق البرامج", "Apps closed"),
            ["close_none_running"] = ("ما فيه عمليات مطابقة شغّالة", "No matching processes are running"),
            ["close_remaining"] = ("باقي {0} عملية شغّالة. قد تحتاج صلاحيات المسؤول.", "{0} processes are still running. Administrator access may be required."),
            ["close_failed"] = ("تعذّر فحص العمليات للإغلاق", "Could not check processes to close"),
            ["name"] = ("الاسم", "Name"),
            ["path"] = ("ملف البرنامج أو الاختصار أو رابط Steam", "Program, shortcut or Steam link"),
            ["browse"] = ("استعراض", "Browse"),
            ["wait"] = ("الانتظار (ثوانٍ)", "Delay (seconds)"),
            ["admin"] = ("تشغيل كمسؤول", "Run as administrator"),
            ["minimized"] = ("تشغيل مصغّر", "Start minimized"),
            ["min_unconfirmed"] = ("تعذّر التأكد من تصغير «{0}»", "Could not confirm that {0} was minimized"),
            ["proc"] = ("اسم العملية (اختياري)", "Process name (optional)"),
            ["proc_hint"] = ("مثل AssettoCorsa.exe. لروابط Steam، أدخل اسم ملف اللعبة التنفيذي لمتابعة نافذتها عند التصغير.", "For example, AssettoCorsa.exe. For Steam links, enter the game's executable name to track its window when minimizing."),
            ["related_close"] = ("عمليات مرتبطة عند الإغلاق", "Related processes to close"),
            ["related_close_hint"] = ("تُغلق مع التطبيق عند «إغلاق الكل». اكتب مسار ملف EXE أو اسم العملية، كل واحد بسطر.", "These close with the app when you use Close all. Enter an EXE path or process name per line."),
            ["close_children"] = ("شمل العمليات الفرعية للتطبيق عند الإغلاق", "Include the app’s child processes when closing"),
            ["pick_running"] = ("اختيار من البرامج الشغّالة", "Pick running apps"),
            ["pick_exe"] = ("اختيار ملفات EXE", "Pick EXE files"),
            ["pick_related_hint"] = ("شغّل اللعبة أول، ثم اختر نافذتها من القائمة. تقدر تختار أكثر من برنامج.", "Start the game first, then pick its window. You can select more than one app."),
            ["pick_related_add"] = ("إضافة المحدّد", "Add selected"),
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
            ["copyright"] = ("جميع الحقوق محفوظة لعرب سيم", "© Arab Sim · All rights reserved"),
            ["copied"] = ("تم النسخ", "Copied"),
            ["activity_log"] = ("سجل العمليات", "Activity log"),
            ["activity_show"] = ("عرض السجل", "View log"),
            ["activity_log_hint"] = ("آخر 100 عملية محفوظة على جهازك، والأحدث فوق.", "The last 100 events are stored on this device, newest first."),
            ["activity_empty"] = ("ما فيه عمليات مسجلة للحين.", "No activity has been recorded yet."),
            ["activity_copy"] = ("نسخ السجل", "Copy log"),
            ["activity_export"] = ("تصدير TXT", "Export TXT"),
            ["activity_done"] = ("إغلاق", "Close"),
            ["activity_copy_failed"] = ("تعذّر نسخ السجل. جرّب مرة ثانية.", "Could not copy the log. Try again."),
            ["activity_exported"] = ("تم حفظ ملف السجل.", "Log file saved."),
            ["activity_export_failed"] = ("تعذّر حفظ ملف السجل.", "Could not save the log file."),
            ["activity_text_filter"] = ("ملفات نصية (*.txt)|*.txt", "Text files (*.txt)|*.txt"),
            ["activity_profile"] = ("تم اختيار البروفايل «{0}».", "Selected profile “{0}”."),
            ["activity_run_started"] = ("بدأ تشغيل تطبيقات «{0}» ({1} تطبيق).", "Started the launch sequence for “{0}” ({1} apps)."),
            ["activity_run_empty"] = ("«{0}»: ما فيه تطبيقات مفعّلة للتشغيل.", "“{0}”: no apps are enabled for launch."),
            ["activity_launch"] = ("«{0}»: أُرسل طلب تشغيل «{1}».", "“{0}”: launch requested for “{1}”."),
            ["activity_launch_skipped"] = ("«{0}»: تم تخطّي «{1}» لأنه شغّال.", "“{0}”: skipped “{1}” because it was already running."),
            ["activity_launch_failed"] = ("«{0}»: تعذّر تشغيل «{1}».", "“{0}”: couldn’t launch “{1}”."),
            ["activity_min_unconfirmed"] = ("«{0}»: تعذّر تأكيد تصغير «{1}».", "“{0}”: couldn’t confirm that “{1}” was minimized."),
            ["activity_run_done"] = ("انتهى ترتيب التشغيل لـ «{0}».", "Finished the launch sequence for “{0}”."),
            ["activity_run_stopped"] = ("أُلغي تشغيل تطبيقات «{0}».", "Canceled the launch sequence for “{0}”."),
            ["activity_run_error"] = ("توقّف ترتيب التشغيل لـ «{0}» بسبب خطأ.", "The launch sequence for “{0}” stopped due to an error."),
            ["activity_close_result"] = ("«{0}»: إغلاق الكل طابق {1} عملية. المتبقي شغّال: {2}.", "“{0}”: Close all matched {1} processes. Still running: {2}."),
            ["activity_close_empty"] = ("«{0}»: ما فيه عمليات محددة للإغلاق.", "“{0}”: no processes are configured to close."),
            ["activity_close_error"] = ("«{0}»: تعذّر فحص العمليات للإغلاق.", "“{0}”: could not check processes to close."),
            ["tip_copy"] = ("نسخ اسم المستخدم", "Copy username"),
            ["set_hotkeys"] = ("اختصارات الكيبورد", "Keyboard shortcuts"),
            ["hk_run"] = ("تشغيل الكل", "Run all"),
            ["hk_close"] = ("إغلاق الكل", "Close all"),
            ["hk_busy"] = ("الاختصار مستخدم أو محجوز من ويندوز", "That shortcut is already in use or reserved by Windows"),
            ["hk_hint"] = ("اضغط الاختصار · Esc للإلغاء · Delete للمسح", "Press the shortcut · Esc to cancel · Delete to clear"),
            ["clear"] = ("مسح", "Clear"),
            ["set_system"] = ("النظام", "System"),
            ["autostart"] = ("التشغيل مع ويندوز", "Start with Windows"),
            ["start_minimized"] = ("تشغيل مصغّر عند بدء ويندوز فقط", "Start minimized with Windows only"),
            ["tray"] = ("الإبقاء على البرنامج في علبة النظام عند إغلاق النافذة", "Minimize to tray when clicking X"),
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
