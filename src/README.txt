Grid Launcher (C# / WPF) — ويندوز 64 بت

البناء المحلي من المجلد الرئيسي للمشروع بعد تثبيت .NET SDK 8

• النسخة المحمولة — شغّل src\build.bat
• نسخة التثبيت — شغّل .\installer\Build.ps1 في PowerShell
• تلقى الملفين داخل مجلد dist. تفاصيل بناء المثبّت موجودة في installer/README.md.

البناء عبر GitHub Actions

1. افتح Actions ثم Build portable app and installer.
2. اضغط Run workflow واختر الفرع المطلوب.
3. بعد نجاح البناء، حمّل النسخة المناسبة من Artifacts.
   GridLauncher للنسخة المحمولة وGridLauncher-Setup-x64 للمثبّت.

البروفايلات والإعدادات تبقى محفوظة في %LOCALAPPDATA%\GridLauncher حتى بعد إزالة البرنامج.
