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

## License / 许可

[MIT](LICENSE). Provided as-is; back up your craft files before editing. Personal hobby project — updates are very unlikely.
