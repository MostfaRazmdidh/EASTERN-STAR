# 03 — معماری (Architecture)

## ۱. ساختار پوشه‌ها (واقعی)

```
EASTERN STAR/
├── Assets/
│   ├── Editor/            MapBuilder.cs, ProjectReport.cs        (فقط ادیتور)
│   ├── Scenes/            SampleScene.unity                      (صحنهٔ بازی)
│   ├── Scripts/
│   │   ├── Core/          TimeManager.cs, TimeDebugUI.cs
│   │   ├── Map/           ProvinceView.cs, MapCameraController.cs, WorldMapController.cs
│   │   ├── Military/      (خالی — مرحله ۳)
│   │   ├── Events/        (خالی — مرحله ۴)
│   │   └── UI/            (خالی — HUD)
│   ├── ScriptableObjects/ (خالی — داده‌های شاخه/رویداد)
│   ├── Art/
│   │   ├── Maps/          MapMaterial.mat, Meshes/*.asset        (خروجی MapBuilder)
│   │   ├── Fonts/         Vazirmatn-Regular.ttf + SDF، Vazirmatn-Bold.ttf
│   │   └── UI/
│   ├── Data/Geo/          countries.geojson, iran_provinces.geojson
│   ├── Settings/          تنظیمات URP (فعلاً استفاده نمی‌شود)
│   └── TextMesh Pro/      پکیج Essentials
├── Docs/                  همین مستندات (بیرون از Assets)
├── Packages/              manifest.json (RTLTMPro، Newtonsoft)
└── ProjectSettings/
```

**قاعده:** چیزی که می‌خواهی یونیتی import نکند (مستند، ابزار، خروجی) را بیرون `Assets/` بگذار.

## ۲. صحنهٔ بازی

`Assets/Scenes/SampleScene.unity` بعد از اجرای `Eastern Star ▸ Build Map`:

```
Main Camera           Camera(orthographic, size 12) + MapCameraController
Global Light 2D       (از تمپلیت URP؛ در Built-in نقشی ندارد)
WorldMap              WorldMapController
├── Countries         25 کشور (MeshRenderer + LineRenderer)
└── Provinces         31 استان (MeshRenderer + LineRenderer + PolygonCollider2D + ProvinceView)
GameManagers          TimeManager + TimeDebugUI
```

> `WorldMap` کاملاً توسط `MapBuilder` ساخته و **پاک/بازسازی** می‌شود.
> هرگز داخل آن آبجکت دستی نساز و state بازی را آنجا نگه ندار.

## ۳. اسکریپت‌ها و API عمومی

### `EasternStar.Core.TimeManager`
| عضو | نوع | توضیح |
|---|---|---|
| `Instance` | static | تک‌نمونه |
| `OnHourPassed` / `OnDayPassed` | event | هر ساعت / هر ۲۴ ساعت |
| `OnSpeedChanged(int)` | event | تغییر سرعت |
| `TotalHours` | double | ساعت‌های گذشته (برای ذخیره) |
| `SpeedIndex` / `SpeedMultiplier` / `IsPaused` | — | وضعیت سرعت |
| `CurrentDate` / `DayNumber` | — | تاریخ کامل / شمارهٔ روز |
| `SetSpeed(i)` / `TogglePause()` | void | کنترل |
| `SetTime(y,m,d,h)` | void | پرش به تاریخ (رویدادها) |
| `Restore(hours, speedIndex)` | void | بارگذاری از ذخیره |

جزئیات: یک فریم هرگز بیشتر از `maxHoursPerFrame` ساعت جلو نمی‌رود؛ در پس‌زمینه متوقف است.

### `EasternStar.Map.ProvinceView`
`index`, `provinceName`, `baseColor`, `selectedColor` (Inspector) + `SetSelected(bool)`.
رنگ با `MaterialPropertyBlock` روی متریال مشترک اعمال می‌شود (بدون ساخت متریال جدید).

### `EasternStar.Map.WorldMapController`
`Instance`, `Selected`, event `OnProvinceSelected(ProvinceView)`, `Select(ProvinceView)`.
تپ → `Physics2D.OverlapPoint` → استان. تپ روی پنل موقت نادیده گرفته می‌شود.

### `EasternStar.Map.MapCameraController`
event `OnTap(Vector2 screenPos)`، فیلدهای `minSize`/`maxSize`/`boundsMin`/`boundsMax`/
`tapMaxMovePixels`/`tapMaxSeconds`. پشتیبانی از Input System جدید و Legacy با `#if`.

### `MapBuilder` (Editor)
- `Eastern Star ▸ Build Map`: خواندن GeoJSON → ساخت `WorldMap` + مش‌ها + کالایدرها + کامپوننت‌ها.
- تنظیم دوربین، `bounds`، ساخت `GameManagers`، و قفل کردن جهت به landscape.
- **دادهٔ استان:** بر اساس **نام انگلیسی** تکراری‌ها حذف می‌شوند (۳۱ استان).
  دلیل: `shapeISO` قابل اعتماد نیست (تهران `null` دارد).

## ۴. جریان داده و ارتباط

```
MapBuilder (ادیتور)  ── می‌سازد ──▶  WorldMap / Meshes / ProvinceView / GameManagers
                                              │
MapCameraController ─OnTap─▶ WorldMapController ─OnProvinceSelected─▶ (UI، نظامی، رویدادها)
TimeManager ─OnHour/OnDay─▶ (اقتصاد، نظامی، رویدادها)  [مراحل بعد]
```

**قانون:** سیستم‌ها فقط **event** منتشر می‌کنند و به event گوش می‌دهند.
هیچ سیستمی فایل سیستمی دیگر را برای هماهنگی ویرایش نمی‌کند.

## ۵. قراردادهای کد (الزامی)

1. **هدر چهاربخشی** بالای هر فایل: `PURPOSE` / `HOW IT WORKS` / `DEPENDENCIES` / `WHERE TO EDIT`.
2. هر چیزی که در Inspector قابل تنظیم است: `[SerializeField]` + `[Header]` + `[Tooltip]`.
3. کامنت انگلیسی + یک نکتهٔ کوتاه فارسی در جاهایی که انسان دست می‌زند.
4. متدهای کوچک و تک‌مسئولیتی؛ نام‌گذاری: `PascalCase` برای متد/کلاس، `camelCase` برای فیلد.
5. نام‌فضاها: `EasternStar.Core`, `EasternStar.Map`, `EasternStar.Military`,
   `EasternStar.Events`, `EasternStar.UI`. نام‌فضای خالی = باگ سبک.
6. دیتا در ScriptableObject؛ state در مدل ذخیره‌ای نسخه‌دار.
7. Unity 6: `Object.FindFirstObjectByType` (نه `FindObjectOfType`).

## ۶. ذخیره/بارگذاری (طراحی مرحله ۲)

```
GameState (POCO، نسخه‌دار)
├── saveVersion        int        (شروع از 1؛ مهاجرت با switch)
├── savedAtUtc         string     (فقط برای نمایش/دیباگ)
├── totalHours         double     ← TimeManager.TotalHours
├── speedIndex         int        ← TimeManager.SpeedIndex
├── budget             int        (مرحله ۵)
├── provinces[]        { id, controller, damage, alert, ... }
├── branches[]         { id, capacity, readiness, techLevel }
├── relations[]        { countryCode, value }
└── events[]           { id, seenCount, lastDay }
```

قواعد:
- **کلید استان = `shapeName` انگلیسی** (مثل `Mazandaran`) — چون `shapeISO` تهران `null` است.
  ایندکس ترتیبی (`ProvinceView.index`) هرگز در فایل ذخیره استفاده نشود.
- نوشتن اتمیک: ابتدا `save.tmp` سپس `File.Replace`/`Move` تا فایل نصفه‌نیمه نماند.
- مسیر: `Application.persistentDataPath`؛ در ادیتور زیر `%userprofile%/AppData/LocalLow/DefaultCompany/EASTERN STAR/`.
- هرگز فایل ذخیره را داخل `Assets/` ننویس.

## ۷. عملکرد (موبایل)

- بدون کار سنگین در `Update`: محاسبات دوره‌ای (مثلاً هر ساعت بازی) به‌جای هر فریم.
- بدون allocation در حلقه‌ها؛ از `MaterialPropertyBlock` و متریال مشترک استفاده کن.
- `LineRenderer` هر کشور/استان جدا است؛ اگر draw call زیاد شد، در مرحله ۶ ادغام کن.
- UI: تعداد Canvas کم، بدون `Layout` سنگین هر فریم.

## ۸. ریسک‌های معماری فعلی

| ریسک | توضیح | راه‌حل |
|---|---|---|
| بدون assembly definition | همهٔ اسکریپت‌ها در یک `Assembly-CSharp` | در صورت بزرگ شدن: `asmdef` برای Core/Map/... |
| تک‌نمونه‌ها (Singleton) | `TimeManager.Instance` و `WorldMapController.Instance` | فقط برای مدیرهای سراسری؛ سیستم‌های دیگر event-محور بمانند |
| `MapBuilder` مخرب | `WorldMap` را پاک می‌کند | state بیرون از آن نگه داشته شود |
| URP نصب ولی غیرفعال | دو مسیر رندر در پروژه | تصمیم در `06-decisions.md` |
