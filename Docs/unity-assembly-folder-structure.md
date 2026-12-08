# Unity assembly and folder structure

A reusable layout for Unity projects that keeps gameplay code in one runtime assembly, co-locates feature editor/test code with the feature, and isolates third-party imports.

Replace `{Company}.{Product}` with your identity (for example `TravisRFrench.ActionPlatformerRoguelite`).

## Goals

- One primary gameplay assembly — avoid per-feature or “layer” asmdefs for normal code.
- Feature deletion removes that feature’s runtime, editor, and tests together.
- Editor-only and test-only code never ships in player builds.
- Third-party code stays out of the product identity and is referenced explicitly.

## Top-level layout

```
Assets/
  Runtime/          # All first-party gameplay code and feature assets
  Editor/           # Project-wide editor tools + Editor asmdef only
  Tests/
    EditMode/       # Edit Mode test asmdef only (no feature tests)
    PlayMode/       # Play Mode test asmdef only (no feature tests)
  Plugins/          # Native plugins, DLLs, or code that must live under Assets
  ThirdParty/       # Asset Store / vendor bundles with their own asmdefs
  Scenes/           # Scenes (Unity template / project scenes)
  Settings/         # URP, Input, quality, and other project settings
```

Do not put new gameplay scripts or feature assets at the `Assets` root. Leave Unity template leftovers (`TutorialInfo`, `Readme.asset`, default Input Actions, etc.) where they are unless you intentionally relocate them.

## Assemblies

| Assembly | Asmdef location | Platform | Role |
| --- | --- | --- | --- |
| `{Company}.{Product}.Runtime` | `Assets/Runtime/` | Any | All first-party gameplay |
| `{Company}.{Product}.Editor` | `Assets/Editor/` | Editor only | Project-wide + co-located feature editors |
| `{Company}.{Product}.Tests.EditMode` | `Assets/Tests/EditMode/` | Editor only | Edit Mode tests |
| `{Company}.{Product}.Tests.PlayMode` | `Assets/Tests/PlayMode/` | Any (Play Mode) | Play Mode tests |

### Runtime

- Single asmdef under `Assets/Runtime/`.
- `rootNamespace`: `{Company}.{Product}.Runtime`.
- References packages and third-party assemblies as needed (Input System, UI, UniTask, etc.).
- **Do not** add per-feature asmdefs under `Assets/Runtime/<Feature>/` for ordinary gameplay.

Optional exception: a separate assembly when a Unity package or plugin **requires** it (for example Behavior Graph custom nodes that must reference `Unity.Behavior`). Keep that exception narrow and document why it exists.

### Editor

- One Editor-only asmdef under `Assets/Editor/`.
- References Runtime (and any special-case assemblies editor code needs).
- `Assets/Editor/` holds **only** the asmdef and **project-wide** editor tools — not feature inspectors.

### Tests

- Two test asmdefs: Edit Mode and Play Mode.
- Typical settings: `overrideReferences: true`, `nunit.framework.dll`, `autoReferenced: false`, `defineConstraints: ["UNITY_INCLUDE_TESTS"]`.
- Edit Mode asmdef: `includePlatforms: ["Editor"]`.
- Reference Runtime (and any other assemblies under test).
- The `Assets/Tests/...` folders own the asmdefs and stay empty of feature tests.

## Feature folders (co-location)

Put each feature under `Assets/Runtime/<Feature>/`. Scripts, prefabs, ScriptableObjects, and other assets for that feature live there.

### Room vs Rooms (ubiquitous language)

Horde composition terms live in [`encounter-language.md`](./encounter-language.md). The room offers places. Budgeting owns the fight's plan and roster. This folder split is the shell versus the current horde edge.

| Folder | Meaning |
| --- | --- |
| `Assets/Runtime/Rooms/` | **Place / shell** — spatial `Room`, gates, couplers, `IRoomIdentity`. Spawn layout belongs here in the new language. |
| `Assets/Runtime/Room/` | **Horde edge** — today's wave host, clear signal, and telegraph. Budgeting does not live in this folder. |

Share room ids through `IRoomIdentity` on the spatial shell so shop ledger, gold grants, and elite clear filters agree.

### Gameplay boot

Play Mode and player builds enter on **`Gameplay`** (first scene in build settings). `GameplayBootstrap` / `RunController` load **`Hub` additively** when needed. Opening `Hub` alone for Play is unsupported — Hub must not load Gameplay.

```
Assets/Runtime/<Feature>/
  <FeatureType>.cs
  <FeatureBehaviour>.cs
  Editor/
    {Company}.{Product}.Editor.asmref
    <Feature>Editor.cs
  Tests/
    EditMode/
      {Company}.{Product}.Tests.EditMode.asmref
      <Feature>Tests.cs
    PlayMode/
      {Company}.{Product}.Tests.PlayMode.asmref
      <Feature>PlayModeTests.cs
```

### Asmrefs

An `.asmref` pulls a folder into an existing assembly. Contents:

```json
{
  "reference": "{Company}.{Product}.Editor"
}
```

| Co-located folder | Asmref file name | Compiles into |
| --- | --- | --- |
| `<Feature>/Editor/` | `{Company}.{Product}.Editor.asmref` | Editor assembly |
| `<Feature>/Tests/EditMode/` | `{Company}.{Product}.Tests.EditMode.asmref` | Edit Mode tests |
| `<Feature>/Tests/PlayMode/` | `{Company}.{Product}.Tests.PlayMode.asmref` | Play Mode tests |

Rules:

- Feature editor/test code stays next to the feature — **not** under `Assets/Editor` or `Assets/Tests`.
- Do **not** give a feature its own editor or test asmdef.
- Deleting `Assets/Runtime/<Feature>/` must remove that feature’s runtime, editor, and test code together.

Nested features (for example `Assets/Runtime/UI/HUD/ManaBar/`) follow the same pattern: `Editor/` and `Tests/EditMode|PlayMode/` with the same asmrefs.

## Third-party and plugins

| Folder | Use for |
| --- | --- |
| `Assets/Plugins` | Native plugins, precompiled DLLs, or vendor code that must remain under `Assets/Plugins` for Unity’s special handling |
| `Assets/ThirdParty` | Asset Store packages and imported bundles that ship their own folder layout and asmdefs |

- Prefer Package Manager packages when available; use `Assets/ThirdParty` for imports that are not UPM packages.
- Do not merge vendor code into `{Company}.{Product}.Runtime`. Reference their assemblies from Runtime instead.
- If a vendor tree mixes runtime and editor scripts, keep (or add) separate vendor asmdefs so editor types stay out of player builds.
- Leave vendor samples/demos outside the assemblies you reference from gameplay.

## What not to do

- Per-feature runtime asmdefs for normal gameplay (slows iteration, complicates references).
- Moving feature editors into `Assets/Editor/` or feature tests into `Assets/Tests/`.
- Putting first-party gameplay scripts in `Assets/Plugins` or `Assets/ThirdParty`.
- Adding new gameplay content at the `Assets` root.
- Extra “layer” assemblies (`Domain`, `Application`, `Infrastructure`, etc.) unless the project explicitly adopts that architecture.

## Checklist for a new project

1. Create `Assets/Runtime/` with `{Company}.{Product}.Runtime.asmdef`.
2. Create `Assets/Editor/` with `{Company}.{Product}.Editor.asmdef` (Editor-only, references Runtime).
3. Create `Assets/Tests/EditMode/` and `Assets/Tests/PlayMode/` with the two test asmdefs.
4. For each feature: add `Assets/Runtime/<Feature>/`, and only add `Editor/` / `Tests/...` folders (with asmrefs) when you need them.
5. Import third-party content under `Assets/ThirdParty` or `Assets/Plugins`, give or keep vendor asmdefs, and reference them from Runtime.

## Checklist for a new feature

1. Create `Assets/Runtime/<Feature>/` and add runtime scripts/assets.
2. If custom inspectors or editor windows are needed: add `Editor/` + Editor asmref.
3. If tests are needed: add `Tests/EditMode/` and/or `Tests/PlayMode/` + matching asmrefs.
4. Confirm namespaces align with `rootNamespace` / feature path (for example `{Company}.{Product}.Runtime.<Feature>`).
