Grid Launcher (C# / WPF) — ملف exe واحد جاهز، لا يحتاج تثبيت .NET على جهاز المستخدم.

الطريقة 1 — على جهازك:
  1) ثبّت .NET SDK 8  (https://dotnet.microsoft.com/download/dotnet/8.0)
  2) شغّل build.bat
  3) الناتج: dist\GridLauncher.exe

الطريقة 2 — بدون تثبيت أي شيء (GitHub):
  1) أنشئ مستودعًا جديدًا وارفع محتويات هذا المجلد كما هو (مع مجلد .github)
  2) تبويب Actions ← Build exe ← Run workflow
  3) حمّل GridLauncher.exe من Artifacts بعد انتهاء البناء

الإعدادات تُحفظ في %LOCALAPPDATA%\GridLauncher\config.json.
