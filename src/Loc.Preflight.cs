namespace GridLauncher
{
    public sealed partial class Loc
    {
        static void AddCheckStrings()
        {
            Map["check_ready"] = ("مسارات التطبيقات المفعّلة سليمة.", "All enabled app paths passed the check.");
            Map["check_busy"] = ("جارٍ فحص المسارات…", "Checking paths…");
            Map["check_timeout"] = ("تأخّر فحص المسارات. تأكّد من اتصال الأقراص وجرّب مرة ثانية.", "The check timed out. Check that your drives are connected and try again.");
            Map["check_changed"] = ("تغيّر البروفايل أثناء الفحص. أعد المحاولة.", "The profile changed during the check. Please try again.");
            Map["check_shortcut"] = ("تعذّر الوصول إلى هدف الاختصار", "Shortcut target unavailable");
            Map["check_link"] = ("رابط غير صالح", "Invalid link");
            Map["check_missing"] = ("الملف غير موجود أو غير متاح", "File missing or inaccessible");
            Map["check_hint"] = ("عدّل المسار أو اختر الملف، ثم أعد الفحص لحفظ المسارات السليمة.", "Edit a path or browse for a file, then recheck to save valid changes.");
            Map["check_again"] = ("إعادة الفحص", "Recheck");
            Map["check_run_valid"] = ("تشغيل المتاح فقط ({0})", "Run available only ({0})");
            Map["check_running"] = ("التطبيقات المفعّلة شغّالة بالفعل.", "Enabled apps are already running.");
            Map["activity_check_skipped"] = ("«{0}» تم تخطّي «{1}» لتعذّر الوصول إليه.", "Skipped “{1}” in “{0}” because its target was unavailable.");
        }
    }
}
