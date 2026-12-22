# EASTERN STAR (ستاره شرق) — Agent Guide

**Last updated:** 2026-12-16
**Purpose:** Handoff document for any AI agent (or human) continuing this Unity project. Read this fully BEFORE touching files.
**Project path (Windows):** `E:\Mostfa\Project\Mini Game\EASTERN STAR`
**Original design brief:** `EASTERN_STAR_CLAUDE_BRIEF.md` (Persian). The owner said it is a **guideline, not law**. This guide overrides it where they differ.

> **به‌روزرسانی 2026-12-16 (این نسخه داخل پروژه قرار گرفت):**
> - `Core/TimeManager.cs` و `Core/TimeDebugUI.cs` روی دیسک نبودند و **بازنویسی شدند** (طبق قرارداد هدر).
> - استان تکراری «مازندران» در `MapBuilder` حذف شد؛ تعداد = ۳۱.
>   **کلید پایدار استان = نام انگلیسی**، چون `shapeISO` تهران `null` است.
> - فایل ذخیره‌شدهٔ صحنه روی دیسک فقط `Main Camera` + `Global Light 2D` دارد (بدون WorldMap).
>   قبل از تست: `Eastern Star ▸ Build Map` → `Ctrl+S` → Play.
> - مستندات تکمیلی و تصمیم‌ها: پوشهٔ `Docs/` (`Docs/README.md`).

---

## 1. Project snapshot

| Item | Value |
|---|---|
| Game | Modern military strategy, regional map, Iran is the only playable country |
| Inspiration | Hearts of Iron, but much simpler, faster, mobile-first |
| Engine | Unity **6.5 (6000.5.9f1)**, 2D project |
| Platform | **Android, landscape only** |
| Map | Flat 2D, Extended Middle East, 31 Iran provinces selectable |
| Time | Real-time, no forced ending (game continues after "day 80" and ceasefires) |
| Core | Full Military: 7 branches (Missile, UAV, Air Defense, Air Force, Navy, Ground, Cyber), automatic abstract outcomes |
| Economy / Diplomacy | Simple, country-level, supports the war loop only |
| Events | Dynamic, condition-based, the heart of replayability |
| Language | UI must be **Persian (RTL)**; code/comments English |

---

## 2. How to work with the owner

- The owner writes **Persian**. Reply in Persian. Keep technical identifiers in English.
- Owner skill: Unity intermediate-to-advanced. Still wants **small, numbered steps**, one script at a time, and confirms each step ("ساخته شد" / "ارور رفع شد") before the next.
- Owner prefers **action over questions**. For undecided items pick a sensible default, build it, make it easy to change. Only ask when a choice is expensive to reverse.
- Owner's internet is unreliable: `raw.githubusercontent.com` failed once, `github.com` and `media.githubusercontent.com` worked. Prefer `github.com` URLs; give a browser fallback.
- Limit awareness: the owner hits chat limits. Keep replies tight, put code in complete files, avoid re-explaining finished work.

### Code conventions (owner requirement)
Every script must be readable by an agent AND editable by a human:
1. **Header comment block** at the top: PURPOSE, HOW IT WORKS, DEPENDENCIES, WHERE TO EDIT. (See `WorldMapController.cs`, `MapBuilder.cs` for the style.)
2. `[Header]`, `[Tooltip]` and `[SerializeField]` for anything tunable, so it can be changed in the Inspector without reading code.
3. Comments in **English**, plus a short **Persian** note where a human is likely to tweak something.
4. Small, well-named methods; one responsibility each.
5. Systems communicate with **C# events** (e.g. `OnProvinceSelected`), not by editing each other's files.
6. Data-driven: ScriptableObjects for static data, a separate versioned save model.
7. Namespaces: `EasternStar.Core`, `EasternStar.Map`, later `EasternStar.Military`, `EasternStar.Events`, `EasternStar.UI`.

### Hard rules
- The game is abstract. **Never implement real operational military detail**: no real targeting, weapon ranges/routes, attack planning, weapon construction, or real cyber-intrusion methods/code. Use abstract meters (readiness, capacity, damage, uncertainty, consequence).
- The scenario is **inspired by** real Iran/Israel/US tensions and the nuclear dispute. Keep documented facts separate from game fiction; present each side's statements as that side's **claims**. Do not present the scenario as news or a prediction. The nuclear theme is an abstract story indicator, not a technical simulation.
- Do not delete or overwrite existing assets without telling the owner. Inspect first, report changes, say how to test.

---

## 3. Current state (what exists and works)

### Environment
- Packages installed and working: **Newtonsoft Json** (`com.unity.nuget.newtonsoft-json`), **RTLTMPro** (via `https://github.com/hk1ll3r/RTLTMPro.git?path=/UPMPackage`).
- TextMeshPro Essentials imported.
- Input: code supports both Input System and legacy via `#if ENABLE_INPUT_SYSTEM` / `#elif ENABLE_LEGACY_INPUT_MANAGER`.
- Note: in Unity 6, TextMeshPro lives inside the uGUI package. RTLTMPro compiled without errors.

### Folder layout (created)
```
Assets/
├── Editor/            MapBuilder.cs   (ProjectReport.cs may still exist: delete it if present)
├── Scenes/            Game (renamed SampleScene), MainMenu (may not exist yet: verify)
├── Scripts/
│   ├── Core/          TimeManager.cs, TimeDebugUI.cs
│   ├── Map/           ProvinceView.cs, MapCameraController.cs, WorldMapController.cs
│   ├── Military/      (empty)
│   ├── Events/        (empty)
│   └── UI/            (empty)
├── ScriptableObjects/ (empty)
├── Art/
│   ├── Maps/          MapMaterial.mat, Meshes/*.asset (generated)
│   ├── UI/
│   └── Fonts/         Vazirmatn-Regular.ttf, Vazirmatn-Regular SDF.asset
└── Data/Geo/          countries.geojson (Natural Earth 50m), iran_provinces.geojson (geoBoundaries IRN ADM1 simplified)
```

### Stage 0 — Time (code written, NOT yet confirmed tested by owner)
- `Core/TimeManager.cs` (singleton): `gameHoursPerRealSecond = 1` (1 real second = 1 game hour at 1x), speeds `{0,1,2,5}` (Pause,1x,2x,5x), start date 2026-01-01, events `OnHourPassed`, `OnDayPassed`, `OnSpeedChanged`, methods `SetSpeed`, `TogglePause`, `SetTime` (for save/load). Uses `Time.unscaledDeltaTime`. Pauses when the app is backgrounded (`OnApplicationPause`).
- `Core/TimeDebugUI.cs`: temporary `OnGUI` buttons. Both attached to an object `GameManagers` in the Game scene.
- Written before the header-comment convention: add headers when next editing.
- Owner said "we'll confirm TimeManager later". Ask once whether it works.

### Stage 1 — Map (working, verified by screenshot)
- Menu **Eastern Star ▸ Build Map** (`Editor/MapBuilder.cs`) builds everything from the two GeoJSON files into the open scene. Safe to re-run: it **deletes and rebuilds the `WorldMap` root and all meshes**, so do not hand-edit objects under `WorldMap`; change the builder or use runtime components instead.
- Structure: `WorldMap/Countries/*`, `WorldMap/Provinces/*`. Each feature = Mesh (ear-clipping triangulation with hole bridging) + `LineRenderer` outlines. Provinces also get `PolygonCollider2D` (outer rings only) + `ProvinceView`. `WorldMapController` is added to the `WorldMap` root.
- Projection: `x = lon * 0.87`, `y = lat` (degrees as world units). Camera: orthographic, size 12, centered at lon 53 / lat 32, background `(0.04,0.08,0.13)`. Camera gets `MapCameraController`.
- Region (Natural Earth `ADM0_A3`): IRN IRQ TUR SYR LBN ISR PSX JOR SAU KWT BHR QAT ARE OMN YEM EGY CYP GEO ARM AZE TKM UZB TJK AFG PAK. Iran also drawn as an underlay beneath its provinces.
- Rendering: shared material `MapMaterial.mat` (`Sprites/Default`). Country colors are baked into vertex colors. Province color is applied by `ProvinceView` via `MaterialPropertyBlock("_Color")` with `[ExecuteAlways]`. Sorting orders: countries 0, country lines 1, provinces 2, province lines 3. Provinces at z = -0.1.
- `MapCameraController`: one-finger pan, two-finger pinch zoom, mouse drag/scroll, bounds clamp, tap detection (`OnTap(Vector2 screenPos)`, max move 25 px, max 0.4 s). Fields: `minSize`, `maxSize`, `boundsMin/Max` (set by MapBuilder).
- `WorldMapController`: on tap → `Physics2D.OverlapPoint` → `ProvinceView` selected; event `OnProvinceSelected(ProvinceView)`; `Select(null)` clears. Shows a **temporary OnGUI info panel** (name + index).
- `MapBuilder.SetupLandscape()` sets `UIOrientation.AutoRotation` with only Landscape Left/Right allowed.
- Verified: map renders, Mazandaran selects with orange highlight and panel. **Unconfirmed:** the Console line `Iran provinces: N (expected 31)`. If N != 31, switch/fix the province data source.

### Persian text (in progress)
- Font Asset `Assets/Art/Fonts/Vazirmatn-Regular SDF.asset` created (Atlas 2048, SDFAA, Unicode ranges `20-7E,A0-FF,200C-200F,2013-2014,2026,0600-06FF,FB50-FDFF,FE70-FEFF`).
- A test object `Text - RTLTMP` (with a Canvas + EventSystem) exists in the Game scene. **Its Font Asset is still `LiberationSans SDF`**, which causes squares and many "character not found" warnings. Fix: assign `Vazirmatn-Regular SDF` (Material Preset follows), tick **Farsi**, right-align, then verify connected letters / right-to-left order / no squares. Owner has not yet confirmed.
- Rule: **all Persian UI must use `RTLTextMeshPro` (RTL Text Mesh Pro) components with the Vazirmatn font asset**, never plain TMP or `OnGUI` (OnGUI cannot render Persian properly).
- Suggested: set Vazirmatn as the default TMP font (Project Settings ▸ TextMesh Pro ▸ Default Font Asset). Optionally add a Bold font asset for titles.

---

## 4. Immediate next steps (in order)

1. **Finish Persian proof:** assign the font to the test object, confirm correct rendering, delete the test object afterwards.
2. **Persian province names:** read the real `shapeName` values from `Assets/Data/Geo/iran_provinces.geojson` (do not assume spellings; only "Mazandaran" has been seen), build a mapping English→Persian for all 31. Store it data-driven (static table or ScriptableObject keyed by `shapeName`) and apply at runtime (e.g. `ProvinceView.PersianName` looked up on Start), so re-running `Build Map` does not lose it. Also check there are exactly 31 and flag any missing/extra (Alborz etc.).
3. **Real province info panel** (uGUI + RTLTMPro, landscape-friendly, anchored so it does not block much of the map) replacing the `OnGUI` panel in `WorldMapController`. Subscribe to `OnProvinceSelected`. Keep a "tap on panel does not select behind it" behavior (use the EventSystem instead of the manual rect).
4. **Small map polish:** scale border line width with zoom; darken neighbor-country fill so Iran stands out; optional cut at the southern edge near Saudi Arabia (cosmetic).
5. Confirm `TimeManager` works; add header comments; hook a Persian clock/date + speed buttons into a top HUD bar.

## 5. Roadmap (stages)

| # | Stage | Status |
|---|---|---|
| 0 | Foundation: folders, Android setup, TimeManager | Done (time untested) |
| 1 | Map: GeoJSON → meshes, 31 provinces, pan/zoom, selection | Done; Persian names + real panel pending |
| 2 | Save/Load: `GameState`, versioned JSON `SaveManager` | Not started |
| 3 | Military core: one `MilitaryBranch` class + 7 ScriptableObject instances, dashboard of 7 cards, abstract auto-calculated results | Not started |
| 4 | Events: `EventData` (condition, text, choices, consequence, cooldown, chain), `EventManager`, event popup + news feed, 15–20 events | Not started (**first fully playable loop**: map → time → event → decision → meter change) |
| 5 | Simple economy + diplomacy: one budget number, upkeep from branches, one relation value per country, reactive AI, fixed alliances | Not started |
| 6 | Live map layers: military/damage/alert colors per province, events tied to provinces | Not started |
| 7 | Simple research, story timeline/milestones, 50+ events, ceasefire and resumption | Not started |
| 8 | Final UI, Persian polish, audio, balance, performance on weak phones, APK test | Not started |

### Proposed defaults (owner has not objected; change freely)
- Time: 1 real second = 1 game hour at 1x; speeds Pause/1x/2x/5x; time **pauses** when the app is backgrounded (no offline progress yet).
- Command style: **Hybrid**: map selects regions, panels manage branches.
- Seven branches share **one** `MilitaryBranch` model (capacity, readiness, tech level, upkeep, status) driven by ScriptableObjects, not seven separate systems.
- Budget: start with a single defense budget; per-branch allocation later if it feels good.
- Missions from the old 30-day campaign are **not** required; optional goals may appear as events. No forced game ending.
- Performance: no heavy per-frame work; run events/AI on timed intervals; avoid per-frame allocations; keep UI draw calls low.

---

## 6. Known gotchas

- `MapBuilder` rebuild wipes `WorldMap`. Never store gameplay state or manual edits there.
- geoBoundaries files are Git-LFS: raw/`github.com/.../raw` URLs return a pointer; use `media.githubusercontent.com/media/...` (already downloaded; `iran_provinces.geojson` is 1,187,190 bytes, `countries.geojson` 3,083,490 bytes).
- Material is `Sprites/Default` (unlit, works in URP 2D and built-in). If the map ever turns pink, check the render pipeline/shader.
- `OnGUI` is only for temporary debug UI; it does not support Persian.
- Province colliders ignore holes (enclaves are not separately selectable).
- Android Player Settings that still need owner confirmation: Scripting Backend IL2CPP, ARM64 only, Minimum API 26+ (orientation is set by `MapBuilder`).
- Unity 6.5: use `Object.FindFirstObjectByType`, not the deprecated `FindObjectOfType`.

## 7. Per-step reporting format (use after each task)
1. Files created/changed (full paths).
2. How the owner tests it (exact clicks/menu items).
3. What they should see.
4. Known problems / what is next.

Never rewrite existing working files from scratch; make targeted edits and explain them.
