<div align="center">
  <img src="src/Assets/app-logo.png" width="108" alt="Grid Launcher">
  <h1>Grid Launcher</h1>
  <p><strong>رتّب برامج السباق لكل لعبة وشغّلها بضغطة وحدة على ويندوز.</strong><br>Set up your sim racing apps for each game and launch them in order with one click on Windows.</p>
  <p dir="ltr"><strong><a href="#english">English</a> &nbsp; · &nbsp; <a href="#العربية">العربية</a></strong></p>
  <p><a href="https://github.com/MarlooSA/GridLauncher/releases/latest/download/GridLauncher.exe"><strong>⬇️ Download for Windows x64 · تحميل البرنامج</strong></a></p>
  <p><a href="https://github.com/MarlooSA/GridLauncher/releases/tag/v2.0">What's new in v2.0 · جديد الإصدار</a> &nbsp; · &nbsp; <a href="https://discord.gg/3sim">Arab Sim Discord · ديسكورد عرب سيم</a></p>
</div>

## English

**Get started** — [Download GridLauncher.exe](https://github.com/MarlooSA/GridLauncher/releases/latest/download/GridLauncher.exe) and open it. The Windows x64 build includes .NET. If you're updating, quit the old launcher from the system tray first. Your profiles stay on this PC.

### 🏁 Launch your apps in order

Drag your apps or shortcuts into a profile. Move **SimHub** above **iRacing UI**, set the delay in seconds, then select **Run all**. Grid Launcher skips apps it detects are already running.

![Demo showing SimHub moving to the top of the list and the apps launching in order](docs/launch-en.gif)

### 🎛️ Switch games with a shortcut

In **Settings**, assign keys to **Previous profile**, **Next profile**, or a specific game. Under **Themes**, give each profile its own colors so you can tell at a glance which one is active.

![Demo of profile shortcuts and a dedicated blue theme for Assetto Corsa](docs/profiles-en.gif)

### 🔧 Before and after a race

- **Check profile** finds missing files and broken shortcuts before launch. Fix the paths in one place or run only the available apps.
- **Close related apps** lets you add the simulator to Content Manager’s close list. **Close all** can then close both without launching the simulator twice.
- **About** checks for updates on demand. **Settings** lets you export the last 100 activity entries for troubleshooting.

[Report a problem](https://github.com/MarlooSA/GridLauncher/issues) · [Join Arab Sim](https://discord.gg/3sim) · [العربية ↓](#العربية)

---

## العربية

<div dir="rtl">

**البداية سهلة** — [حمّل GridLauncher.exe](https://github.com/MarlooSA/GridLauncher/releases/latest/download/GridLauncher.exe) وافتحه على ويندوز 64 بت. ما تحتاج تثبّت ‎.NET‎. إذا بتحدّث من نسخة قديمة، اقفلها من الأيقونة جنب الساعة أول. بروفايلاتك تبقى محفوظة على جهازك.

### 🏁 شغّل برامجك بالترتيب اللي تبيه

اسحب البرامج أو اختصاراتها للبروفايل. مثلًا، حط **SimHub** قبل **iRacing UI**، وحدّد كم ثانية ينتظر بين البرنامجين، ثم اضغط **تشغيل الكل**. إذا اكتشف إن برنامج شغّال، يتخطّاه.

![عرض تجريبي لسحب سيم هب لأوّل القائمة وتشغيل البرامج بالترتيب](docs/launch-ar.gif)

### 🎛️ بدّل بين الألعاب باختصار

من **الإعدادات**، عيّن اختصار للبروفايل السابق والتالي، أو اختصار يودّيك لبروفايل معيّن مباشرة. ومن **الثيمات**، خلّ لكل بروفايل لون خاص عشان تعرف من نظرة أي واحد مفعّل.

![عرض تجريبي لاختصارات البروفايلات وربط ثيم أزرق ببروفايل أسيتو كورسا](docs/profiles-ar.gif)

### 🔧 قبل السباق وبعده

- **فحص البروفايل** ينبّهك إذا ملف انحذف أو اختصار ما عاد يشتغل. عدّل المسارات من نفس النافذة أو شغّل المتاح فقط.
- **العمليات المرتبطة بالإغلاق** تخليك تضيف ملف اللعبة في إعدادات Content Manager عشان **إغلاق الكل** يقفل الاثنين، وتبقى اللعبة تشتغل من Content Manager بس.
- من **حول** تقدر تشيّك على التحديثات، ومن **الإعدادات** تقدر تصدّر آخر 100 عملية إذا واجهتك مشكلة.

[بلّغ عن مشكلة](https://github.com/MarlooSA/GridLauncher/issues) · [انضم لديسكورد عرب سيم](https://discord.gg/3sim) · [English ↑](#english)

</div>

<details>
<summary>🛠️ Build from source · بناء البرنامج من المصدر</summary>

On Windows with the .NET 8 SDK, run the following from the repository root.

```powershell
dotnet publish src/GridLauncher.csproj -c Release -o dist
```

The default build produces the high-performance, self-contained `dist/GridLauncher.exe`. To prioritize a smaller file, add `-p:EnableCompressionInSingleFile=true`.

</details>
