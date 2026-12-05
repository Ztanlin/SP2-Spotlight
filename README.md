# SP2 Spotlight

> ℹ️ **Personal project / 个人兴趣项目**
> This is a personal hobby project. Updates are very unlikely — it is provided as-is, with no maintenance commitment.
> 这是个人兴趣项目，后续极大概率不会提供更新，按现状提供，不承诺维护。

> ⚠️ **AI-Generated Content Notice / AI 生成内容标识**
> This project (code, in-game text, and documentation) was produced with the assistance of an AI.
> 本项目（代码、游戏内文本与文档）由 AI 辅助生成。

A BepInEx mod for *SimplePlanes 2* that adds two placeable **spotlight** parts, reusing the stock beacon-light and formation-light bodies but attaching a real Unity Spot Light (plus an optional visible beam cone).

给《简单飞机 2》加两个可安装的 **射灯** 零件，外形复用原版信标灯与编队灯，灯本身带真实聚光灯（Spot Light）+ 可选可见光柱。

---

## Parts / 零件

| Part / 零件 | Body / 外形 | Notes / 说明 |
| --- | --- | --- |
| Spotlight (Beacon) | Stock `BeaconLight` (`LightCap`) | Dome lamp, suits fuselage / roof. 圆顶灯罩，适合机身、车顶。 |
| Spotlight (Formation) | Stock `FormationLight` (`LightFormation`) | Flat lamp, suits wingtips / edges. 薄片灯，适合翼尖、边条。 |

Both parts appear under `Gizmos → Lights` in the designer.
两个零件都在设计器的 `Gizmos → Lights` 分类里。

## Per-part parameters / 零件参数

Select a part, then use the stock **Part Properties** panel (left side of the designer):

- **Range (m)** — beam reach, 5–500 m（可 XML 超限到 20 km）
- **Beam Angle (°)** — cone angle, 5–120°（可 XML 超限到 179°）
- **Intensity (cd)** — brightness, 200–200000（可 XML 超限）
- **Color (#RRGGBB)**
- **Falloff Compensation** / **Near Brightness** / **Ground Exposure Cap (lux)** — keep near objects from blowing out while keeping far objects lit
- **Visible Beam** — on = draw a beam cone, off = light only
- **Activation Group** — `0` = always on, `1–8` = cockpit action groups (mirrors the stock beacon lamp)
- **Input Expression (FunkyTree)** — e.g. `Gear`, `(Alt > 1000) & (Gear == 0)`

Panel edits are saved into the craft file and restored on load.
面板改动会写进 craft 存档，重开还在。

## Global settings / 全局设置

Open the game's own settings UI: **Settings → Game → Spotlight** (works from the main menu and the in-flight pause menu). It is built on the game's native settings framework — no third-party mod menu dependency.

- Enable Spotlight
- Designer Beam
- Beam Opacity
- Max Simultaneous Lamps

Values apply immediately and are stored in the mod's BepInEx config (`local.sp2.spotlight.cfg`), never in the game's own settings file.

## Key / 按键

`L` — toggle all spotlights (configurable via `KeyToggle`).

## Notes / 注意

- The beam cone is a procedurally generated mesh with an additive material, not true volumetric fog.
- Shadows are off by default (`CastShadows`).
- Default max concurrent lights is 8 (`MaxLights`).
- Multiplayer: peers without this mod treat the two parts as missing parts (stock tolerance — no crash, but the lamp won't light).

## Build / 编译安装

```
powershell -NoProfile -ExecutionPolicy Bypass -File D:\SP2-Spotlight\build.ps1 -Install
```

Output: `D:\SP2-Spotlight\dist\SP2Spotlight.dll` → `…\SimplePlanes 2\BepInEx\plugins\`.

## Disclaimer / 免责声明

- **Not official.** This is a third-party, fan-made mod. It is not affiliated with, endorsed by, or connected to the developer/publisher of *SimplePlanes 2* in any way. 这是非官方、粉丝自制的第三方模组，与《简单飞机 2》开发者/发行方无任何关联或背书。
- **BepInEx injection.** The mod works by injecting code into the game at runtime through BepInEx; it does not modify any game files on disk. 本模组通过 BepInEx 在运行时向游戏注入代码，不修改磁盘上的任何游戏文件。
- **No game content redistributed.** This repository contains only the mod's own source code and the compiled plugin DLL. It does not include, bundle, or redistribute any game assets, files, or the game itself. 本仓库只包含模组自身的源码与编译出的插件 DLL，不含、不打包、不分发任何游戏资源、文件或游戏本体。
- **Use at your own risk.** The mod is provided as-is with no warranty, may break after game updates, and may cause craft files to reference parts that peers without this mod do not have. Back up your craft files before editing. 按现状提供、不保证可用，游戏更新后可能失效；未装此模组的联机方会把这两个零件视为缺失零件，编辑前请备份存档。
- **Personal project, no maintenance.** Updates are very unlikely. 个人兴趣项目，后续极大概率不更新。

## License / 许可

[MIT](LICENSE). Provided as-is; back up your craft files before editing. Personal hobby project — updates are very unlikely.
