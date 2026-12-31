# Unity assembly and folder structure

This project splits gameplay code into six layer assemblies, co-locates feature editor/test code with the feature, and isolates third-party imports. See [application-layers.md](application-layers.md) for the layer contract.

Replace `{Company}.{Product}` with your identity (here `TravisRFrench.ActionPlatformerRoguelite`).

## Goals

- Layer boundaries are enforced by assembly references, not convention.
- Feature deletion removes that feature’s code, assets, editor, and tests together.
- Editor-only and test-only code never ships in player builds.
- Third-party code stays out of the product identity and is referenced explicitly.

## Top-level layout

```
Assets/
  Runtime/
    Core/           # Shared helpers (asmdef, no layer references)
    Domain/         # Gameplay core
    Content/        # Data definitions and all non-code assets
    Infrastructure/ # Technical adapters and tooling
    Application/    # Use cases, orchestration, services
    Presentation/   # UI, DebugConsole, Playtest, interaction/flow controllers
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
| `{Company}.{Product}.Core` | `Assets/Runtime/Core/` | Any | Shared helpers with no gameplay meaning |
| `{Company}.{Product}.Domain` | `Assets/Runtime/Domain/` | Any | Gameplay core |
| `{Company}.{Product}.Content` | `Assets/Runtime/Content/` | Any | Data definitions and content assets |
| `{Company}.{Product}.Infrastructure` | `Assets/Runtime/Infrastructure/` | Any | Technical adapters and tooling |
| `{Company}.{Product}.Application` | `Assets/Runtime/Application/` | Any | Use cases, orchestration, services |
| `{Company}.{Product}.Presentation` | `Assets/Runtime/Presentation/` | Any | UI, debug tools, flow controllers |
| `{Company}.{Product}.Editor` | `Assets/Editor/` | Editor only | Project-wide + co-located feature editors |
| `{Company}.{Product}.Tests.EditMode` | `Assets/Tests/EditMode/` | Editor only | Edit Mode tests |
| `{Company}.{Product}.Tests.PlayMode` | `Assets/Tests/PlayMode/` | Any (Play Mode) | Play Mode tests |

### Layer assemblies

| Layer | `rootNamespace` | References |
| --- | --- | --- |
| Core | `{Company}.{Product}.Core` | external packages only |
| Domain | `{Company}.{Product}.Domain` | Core |
| Content | `{Company}.{Product}.Content` | Core, Domain |
| Infrastructure | `{Company}.{Product}.Infrastructure` | Core, Domain, Content |
| Application | `{Company}.{Product}.Application` | Core, Domain, Content, Infrastructure |
| Presentation | `{Company}.{Product}.Presentation` | Core, Domain, Content, Infrastructure, Application |

- Each layer root has one asmdef and `AssemblyInfo.cs` (`InternalsVisibleTo` for Editor and both test assemblies). `IsExternalInit.cs` lives once in `Assets/Runtime/Core/`.
- **Do not** add per-feature asmdefs under a layer folder.
- Never add a reference that points up the dependency stack.

Optional exception: a separate assembly when a Unity package or plugin **requires** it (for example Behavior Graph custom nodes that must reference `Unity.Behavior`). Keep that exception narrow and document why it exists.

### Editor

- One Editor-only asmdef under `Assets/Editor/`.
- References all six layer assemblies.
- `Assets/Editor/` holds **only** the asmdef and **project-wide** editor tools — not feature inspectors.

### Tests

- Two test asmdefs: Edit Mode and Play Mode.
- Typical settings: `overrideReferences: true`, `nunit.framework.dll`, `autoReferenced: false`, `defineConstraints: ["UNITY_INCLUDE_TESTS"]`.
- Edit Mode asmdef: `includePlatforms: ["Editor"]`.
- Both reference all six layer assemblies.
- The `Assets/Tests/...` folders own the asmdefs and stay empty of feature tests.

## Feature folders (co-location)

Scripts live under the layer-first plural module folder that owns them: `Assets/Runtime/{Domain,Application,Content,Presentation}/<Module>/`. Non-code assets live under `Assets/Runtime/Content/<Module>/` with the same relative path. Keep script, editor, test, and asset folders together.

Settled modules: `Runs`, `Rooms`, `Encounters`, `Offerings`, `Rewards`, `Shops`, `Events`, `Dialogs`, `Homes`, `Players`, `Weapons`, `Abilities`, `Enemies`, `Vitals`, `Combat`, `Boons`, `Stats`, `Effects`, `Conditions`, `Experience`. Shared UI framework stays in `Presentation/UI/` and `Content/UI/`.

### Rooms vs Encounters (ubiquitous language)

| Folder | Meaning |
| --- | --- |
| `Assets/Runtime/Domain/Rooms/`, `Assets/Runtime/Content/Rooms/` | **Place / shell** — spatial `Room`, gates, couplers, `IRoomIdentity` |
| `Assets/Runtime/Domain/Encounters/`, `Assets/Runtime/Application/Encounters/`, `Assets/Runtime/Content/Encounters/` | **Encounter** — waves, `RoomWaveDirector`, `RoomClearedSignal` |

Share room ids through `IRoomIdentity` on the spatial shell so shop ledger, gold grants, and elite clear filters agree.

### Gameplay boot

Play Mode and player builds enter on **`Gameplay`** (first scene in build settings). `GameplayBootstrap` / `RunController` load **`Hub` additively** when needed. Opening `Hub` alone for Play is unsupported — Hub must not load Gameplay.

```
Assets/Runtime/<Layer>/<Module>/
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
Assets/Runtime/Content/<Module>/
  <Feature>.prefab
  <Feature>.asset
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
- Deleting a feature folder must remove that feature’s code, editor, and test code together. Delete its `Assets/Runtime/Content/<Module>/` folder to remove its assets.

Nested features (for example `Assets/Runtime/Presentation/Vitals/ManaBar/`) follow the same pattern: `Editor/` and `Tests/EditMode|PlayMode/` with the same asmrefs, and assets in `Assets/Runtime/Content/Vitals/ManaBar/`.

## Third-party and plugins

| Folder | Use for |
| --- | --- |
| `Assets/Plugins` | Native plugins, precompiled DLLs, or vendor code that must remain under `Assets/Plugins` for Unity’s special handling |
| `Assets/ThirdParty` | Asset Store packages and imported bundles that ship their own folder layout and asmdefs |

- Prefer Package Manager packages when available; use `Assets/ThirdParty` for imports that are not UPM packages.
- Do not merge vendor code into a layer assembly. Reference their assemblies from the layers that need them.
- If a vendor tree mixes runtime and editor scripts, keep (or add) separate vendor asmdefs so editor types stay out of player builds.
- Leave vendor samples/demos outside the assemblies you reference from gameplay.

## What not to do

- Per-feature runtime asmdefs for normal gameplay (slows iteration, complicates references).
- Layer references that point up the stack (Domain to Application, Application to Presentation, and so on).
- Moving feature editors into `Assets/Editor/` or feature tests into `Assets/Tests/`.
- Putting first-party gameplay scripts in `Assets/Plugins` or `Assets/ThirdParty`.
- Adding new gameplay content at the `Assets` root.

## Checklist for a new feature

1. Put each script in its layer folder under `Assets/Runtime/<Layer>/<Module>/`.
2. Put non-code assets under `Assets/Runtime/Content/<Module>/`.
3. If custom inspectors or editor windows are needed: add `Editor/` + Editor asmref next to the feature.
4. If tests are needed: add `Tests/EditMode/` and/or `Tests/PlayMode/` + matching asmrefs.
5. Align namespaces with `rootNamespace` / module path (for example `{Company}.{Product}.Domain.<Module>`).
