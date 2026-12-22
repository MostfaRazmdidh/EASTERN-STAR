# 05 — راهنمای توسعه (Dev Guide)

## ۱. باز کردن و آماده‌سازی

1. Unity Hub → پروژه با **6000.5.9f1** باز شود.
2. صحنه: `Assets/Scenes/SampleScene.unity`.
3. اگر Console ارور قرمز دارد، اول آن را رفع کن؛ با ارور کامپایل هیچ تستی معتبر نیست.
4. پکیج‌های لازم: `com.nosuchstudio.rtltmpro` (Git) و `com.unity.nuget.newtonsoft-json`.
   نبودشان در `Packages/manifest.json` باعث خطای `using RTLTMPro` / `Newtonsoft.Json` می‌شود.

## ۲. ساخت / بازسازی نقشه

منو: **Eastern Star ▸ Build Map**

این ابزار چه می‌کند:

| مرحله | نتیجه |
|---|---|
| خواندن GeoJSON | `Assets/Data/Geo/countries.geojson` و `iran_provinces.geojson` |
| پاک‌سازی | حذف آبجکت `WorldMap` و کل پوشهٔ `Assets/Art/Maps/Meshes` |
| ساخت | `WorldMap/Countries` (۲۵) و `WorldMap/Provinces` (۳۱) با مش + خط + کالایدر |
| کامپوننت | `ProvinceView` روی هر استان، `WorldMapController` روی ریشه |
| دوربین | orthographic، size 12، مرکز ایران، `MapCameraController` + bounds |
| مدیرها | آبجکت `GameManagers` + `TimeManager` + `TimeDebugUI` |
| جهت صفحه | landscape-only (AutoRotation فقط Left/Right) |

**بعد از اجرا حتماً `Ctrl+S`** تا صحنه ذخیره شود.

Console انتظاری:

```
MapBuilder: done. Countries: 25, Iran provinces: 31 (expected 31)
MapBuilder: skipping duplicate province 'Mazandaran'.   ← هشدار طبیعی
```

اگر عدد ۳۱ نبود: داده یا منطق dedupe در `MapBuilder` را چک کن، نه صحنه را.

> ⚠️ هر چیزی داخل `WorldMap` دستی ساختی، با Build بعدی پاک می‌شود.
> state بازی و آبجکت‌های UI را بیرون `WorldMap` بگذار.

## ۳. تست سریع (Smoke Test)

1. Play.
2. پنل موقت بالا-چپ: تاریخ `2026-01-01 00:00 (day 0)`، دکمه‌ها Pause/1x/2x/5x.
3. `1x` → هر ثانیه یک ساعت جلو می‌رود؛ `5x` → پنج ساعت.
4. کلیک/تپ روی مازندران → رنگ نارنجی + پنل اطلاعات موقت.
5. کلیک روی دریا → انتخاب پاک می‌شود.
6. پن و زوم با ماوس (کشیدن / اسکرول) و لمس دو‌انگشتی.
7. Tab → Console بدون ارور.

## ۴. فارسی و RTL

- **همیشه** `RTLTextMeshPro` (نه `TextMeshProUGUI` ساده، نه `OnGUI`). `OnGUI` فارسی را درست نمی‌کشد.
- فونت: `Assets/Art/Fonts/Vazirmatn-Regular SDF.asset`.
- کارهای یک‌بارهٔ لازم:
  1. Project Settings ▸ TextMesh Pro ▸ **Default Font Asset** = `Vazirmatn-Regular SDF`
     (الان روی `LiberationSans SDF` است و همین باعث «مربع» شدن حروف فارسی می‌شود).
  2. روی هر `RTLTextMeshPro`: فونت = Vazirmatn، تیک **Farsi**، تراز راست.
  3. اعداد و علائم: بازه‌های 0600‑06FF در SDF هست؛ اگر علامتی جا افتاد، Atlas را بازسازی کن.
- عنوان‌ها: `Vazirmatn-Bold.ttf` موجود است ولی SDF بولد هنوز ساخته نشده (اختیاری در مرحله ۸).
- متن دکمه‌ها/توولتیپ‌های Inspector انگلیسی بمانند؛ فقط UI بازیکن فارسی.

## ۵. قرارداد افزودن اسکریپت جدید

1. جای درست نام‌فضا: `EasternStar.Core|Map|Military|Events|UI`.
2. هدر چهاربخشی `PURPOSE / HOW IT WORKS / DEPENDENCIES / WHERE TO EDIT`.
3. فیلدهای تنظیمی `[SerializeField]` + `[Header]` + `[Tooltip]` (یک نکتهٔ فارسی هم بگذار).
4. ارتباط با event؛ از فراخوانی مستقیم فایل دیگر پرهیز کن.
5. عملکرد: هیچ `Find` در `Update`، هیچ allocation هر فریم.

## ۶. اندروید و بیلد

| تنظیم | مقدار هدف |
|---|---|
| Orientation | Landscape (توسط `MapBuilder` ست می‌شود) |
| Scripting Backend | IL2CPP (فعلاً Mono است) |
| Target Architectures | ARM64 only ✔ |
| Minimum API | 26 ✔ |
| Bundle Identifier | پیشنهاد: `ir.easternstar.game` (فعلاً خالی) |
| Product Name | `EASTERN STAR` ✔ |

مسیر تست سریع بدون APK: Game view با نسبت 16:9 و بعد 20:9 (گوشی‌های بلند).

## ۷. گیت

- ریموت: `https://github.com/MostfaRazmdidh/EASTERN-STAR.git`
- `git-lfs` نصب است (۳.۷.۱) و `.gitattributes` فونت‌ها/تصاویر را LFS می‌کند.
- قبل از `add` مطمئن شو LFS فعال است؛ فایل `.ttf` بدون LFS هشدار می‌دهد.
- **پوشهٔ تکراری `EASTERN-STAR/`** در ریشهٔ پروژه یک نسخهٔ دوم پروژه است (حجم ~۴MB) و
  نباید کامیت شود؛ حذف یا ignore شود.

پیام کامیت پیشنهادی:

```
feat(map): rebuild map with 31 deduped provinces
feat(core): recreate TimeManager and debug clock panel
docs: add Docs folder
```

## ۸. خطاهای رایج

| نشانه | علت | راه‌حل |
|---|---|---|
| نقشه صورتی | shader/metarial ناسازگار | متریال `Sprites/Default`؛ در Built-in کار می‌کند |
| حروف فارسی مربع | فونت TMP اشتباه | فونت پیش‌فرض = Vazirmatn SDF |
| فارسی جدا/چپ‌به‌راست | کامپوننت TMP ساده | `RTLTextMeshPro` + تیک Farsi |
| کلیک روی استان کار نمی‌کند | کالایدر ندارد/`WorldMapController` نیست | `Build Map` را اجرا کن |
| `no camera tagged MainCamera` | تگ دوربین عوض شده | Main Camera → Tag = MainCamera |
| پن دوربین بیرون نقشه گیر می‌کند | bounds قدیمی | `Build Map` (bounds را از مش‌ها می‌سازد) |
| ارور `FindObjectOfType` منسوخ | Unity 6 | `FindFirstObjectByType` |
| استان ۳۲ تا | داده تکراری | dedupe در `MapBuilder` (اسم، نه shapeISO) |
| تپ روی پنل استانِ پشت را انتخاب می‌کند | پنل موقت OnGUI | فعلاً `panelRect`؛ در UI واقعی از EventSystem استفاده شود |

## ۹. چک‌لیست قبل از تحویل هر مرحله

- [ ] Console بدون ارور، بدون هشدار جدید
- [ ] صحنه ذخیره شده (`Ctrl+S`)
- [ ] تست در Game view 16:9 و 20:9
- [ ] کد کامنت هدر دارد و اعداد جادویی به Inspector منتقل شده‌اند
- [ ] کامیت گیت با پیام روشن
- [ ] به‌روزرسانی `Docs/02-roadmap.md` (وضعیت مرحله)
