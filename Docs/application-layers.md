# Application layers

The game code is split into six layer assemblies. Code moves down the dependency stack only:

```
Presentation -> Application -> Infrastructure -> Content -> Domain -> Core
        \______________\______________\____________\______/
```

| Layer | Folder | Assembly | May reference | Contains |
| --- | --- | --- | --- | --- |
| Core | `Assets/Runtime/Core/` | `TravisRFrench.ActionPlatformerRoguelite.Core` | — | Shared helpers with no gameplay meaning: `IsExternalInit`, `SignalBusAccess`, `RunPresence`, `SceneReference` |
| Domain | `Assets/Runtime/Domain/` | `TravisRFrench.ActionPlatformerRoguelite.Domain` | Core | Gameplay core: entities, rules, signals, gameplay MonoBehaviours and ScriptableObjects, time/audio services, AI |
| Content | `Assets/Runtime/Content/` | `TravisRFrench.ActionPlatformerRoguelite.Content` | Core, Domain | Data definitions and all non-code assets (prefabs, `.asset` files, audio, materials, Resources) |
| Infrastructure | `Assets/Runtime/Infrastructure/` | `TravisRFrench.ActionPlatformerRoguelite.Infrastructure` | Core, Domain, Content | Technical adapters and tooling: timeline animation, engine helpers, file stores |
| Application | `Assets/Runtime/Application/` | `TravisRFrench.ActionPlatformerRoguelite.Application` | Core, Domain, Content, Infrastructure | Use cases, orchestration services, run/room/reward flow |
| Presentation | `Assets/Runtime/Presentation/` | `TravisRFrench.ActionPlatformerRoguelite.Presentation` | Core, Domain, Content, Infrastructure, Application | `UI/**`, DebugConsole, Playtest, interaction and flow controllers, screen feedback |

Each layer root has:

- `TravisRFrench.ActionPlatformerRoguelite.<Layer>.asmdef`
- `AssemblyInfo.cs` with `InternalsVisibleTo` for the Editor and test assemblies

`IsExternalInit.cs` lives once in `Assets/Runtime/Core/IsExternalInit.cs` as a public polyfill.

Namespaces mirror the layer and folder: `TravisRFrench.ActionPlatformerRoguelite.<Layer>.<Folder path>`.

## Domain entities (from GLOSSARY.md)

The glossary decides which concepts are Domain entities. An entity and its rules live in Domain. Use cases that coordinate entities live in Application. UI and feedback live in Presentation. Authored data lives in Content.

| Glossary term | Domain home |
| --- | --- |
| Run, Run Outcome, Run Summary, Abandon Run | `Domain/Run/` (`RunOutcome`, `RunSummaryData`, `RunPacingSession`, `EncounterProgress`) |
| Sequence | `Domain/Run/RunSequence` (ordered Segments; `Content/Run/EncounterChainDefinition` supplies entries through `IRunSequenceSource`) |
| Segment, Room, Passage | `Domain/Rooms/` (`Room`, gates under `Rooms/Gates` as Passages, `Domain/Environments/Passage`) |
| Encounter, Combat Room, Horde | `Domain/Room/` (`EncounterSession`, `WaveDefinition`, `RoomClearedSignal`, `SealedGateHintRules`); directors stay in `Application/Room/` |
| Elite, Boss | `Domain/Elite/`, `Domain/Boss/` |
| Offering, Hand, Recipe, Featured, Reroll, Pity, Draft Sympathy, Prerequisite, Build Tag | `Domain/Offerings/` |
| Reward, Heal, Sustain | `Domain/Offerings/`, `Domain/Sustain/`; `RewardService` is an Application use case |
| Boon, Passive Boon, Evolution, Rarity, Rank, Stack, Condition | `Domain/Boons/`, `Domain/Evolutions/`, `Domain/Conditions/` |
| Gold, Keepsakes, Home Upgrade | `Domain/Gold/`, `Domain/MetaProgression/` (`MetaCurrencyWallet`, upgrade data; `MetaProgressionService` is an Application use case) |
| Shop, Shop Stock, Restock, Price | `Domain/Shop/` (`ShopVisit`, `ShopStockItem`, `ShopPricing`, `IShopStockLedger`, `ShopStockLedger`) |
| Rest, Crossroads, Event, Trade | `Domain/Rest/`, `Domain/Crossroads/`, `Domain/Event/` |
| Loadout, Weapon, Ability | `Domain/Run/StartingWeapons/`, `Domain/Weapon/`, `Domain/Ability/`; authored Loadout data lives in `Content/Run/` |
| Home, Biome, Traversal, Endless Continue | `Domain/Hub/` (Home placement), `Domain/Run/` (`EndlessContinueChoiceSignal`), scene and content data in `Content/` |

## Cross-layer contracts

Use these Core members when a lower layer must stay independent of a higher one:

| Member | Location | Purpose |
| --- | --- | --- |
| `SignalBusAccess` | `Assets/Runtime/Core/Signals/SignalBusAccess.cs` | Gives any layer the active signal bus without referencing `ApplicationManager` |
| `RunPresence` | `Assets/Runtime/Core/RunPresence.cs` | Tells any layer whether a run controller is active without finding it by type |
| `SceneReference` | `Assets/Runtime/Core/SceneReference.cs` | Shared serializable scene reference, with its drawer and tests in Core |
| `RunUiResetReceiver` | `Assets/Runtime/Application/RunUiResetReceiver.cs` | Abstract port so Application can reset the UI for a new run without referencing Presentation |

## Assets

Non-code assets live under `Assets/Runtime/Content/<OriginalRelativePath>/`, with their `.meta` files and GUIDs intact. Scripts reference them by GUID through serialized fields. Path strings point at `Assets/Runtime/Content/...`.

## Editor and tests

`Assets/Editor/` and `Assets/Tests/` hold only the project-wide editor and test asmdefs. Feature editor scripts and tests stay next to their feature in its layer folder, compiled into the matching assembly by `.asmref` files. All three project-wide assemblies reference all six layer assemblies.

## Rules

- A layer must not reference a layer above it.
- Do not add per-feature asmdefs.
- Put a shared contract in the lowest layer that needs it instead of casting or using reflection.
- New shared types in Domain must not depend on Application, Infrastructure, Presentation, or Content.
