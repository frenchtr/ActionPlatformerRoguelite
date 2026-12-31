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
| Presentation | `Assets/Runtime/Presentation/` | `TravisRFrench.ActionPlatformerRoguelite.Presentation` | Core, Domain, Content, Infrastructure, Application | Module widgets and screens, shared `UI/` framework, DebugConsole, Playtest, interaction and flow controllers, screen feedback |

Each layer root has:

- `TravisRFrench.ActionPlatformerRoguelite.<Layer>.asmdef`
- `AssemblyInfo.cs` with `InternalsVisibleTo` for the Editor and test assemblies

`IsExternalInit.cs` lives once in `Assets/Runtime/Core/IsExternalInit.cs` as a public polyfill.

Namespaces mirror the layer and folder: `TravisRFrench.ActionPlatformerRoguelite.<Layer>.<Folder path>`.

## Domain entities (from GLOSSARY.md)

The glossary decides which concepts are Domain entities. An entity and its rules live in Domain. Use cases that coordinate entities live in Application. UI and feedback live in Presentation. Authored data lives in Content.

| Glossary term | Domain home |
| --- | --- |
| Run, Run Outcome, Run Summary, Abandon Run | `Domain/Runs/` (`RunOutcome`, `RunSummaryData`, `RunPacingSession`, `EncounterProgress`) |
| Sequence | `Domain/Runs/RunSequence` (ordered Segments; `Content/Runs/EncounterChainDefinition` supplies entries through `IRunSequenceSource`) |
| Segment, Room, Passage | `Domain/Rooms/` (`Room`, gates under `Rooms/Gates` as Passages, `Domain/Rooms/Environments/Passage`) |
| Encounter, Combat Room, Horde | `Domain/Encounters/` (`EncounterSession`, `WaveDefinition`, `RoomClearedSignal`, `SealedGateHintRules`); directors stay in `Application/Encounters/` |
| Elite, Boss | `Domain/Encounters/Elite/`, `Domain/Encounters/Boss/` |
| Offering, Hand, Pending Offering, Recipe, Featured, Reroll, Pity, Draft Sympathy, Prerequisite, Build Tag | `Domain/Offerings/` |
| Reward, Heal, Sustain | `Domain/Offerings/`, `Domain/Vitals/Sustain/`; `RewardService` is an Application use case |
| Boon, Passive Boon, Evolution, Rarity, Rank, Stack, Condition | `Domain/Boons/`, `Domain/Boons/Evolutions/`, `Domain/Conditions/` |
| Gold, Keepsakes, Home Upgrade | `Domain/Runs/Gold/`, `Domain/Homes/` (`MetaCurrencyWallet`, upgrade data; Homes service is an Application use case) |
| Shop, Shop Stock, Restock, Price | `Domain/Shops/` (`ShopVisit`, `ShopStockItem`, `ShopPricing`, `IShopStockLedger`, `ShopStockLedger`) |
| Rest, Crossroads, Event, Trade | `Domain/Rooms/Rest/`, `Domain/Rooms/Crossroads/`, `Domain/Events/` |
| Loadout, Weapon, Ability | `Domain/Runs/StartingWeapons/`, `Domain/Weapons/`, `Domain/Abilities/`; authored Loadout data lives in `Content/Runs/` |
| Home, Biome, Traversal, Endless Continue | `Domain/Homes/` (Home placement), `Domain/Runs/` (`EndlessContinueChoiceSignal`), scene and content data in `Content/` |

## Cross-layer contracts

Use these Core members when a lower layer must stay independent of a higher one:

| Member | Location | Purpose |
| --- | --- | --- |
| `SignalBusAccess` | `Assets/Runtime/Core/Signals/SignalBusAccess.cs` | Gives any layer the active signal bus without referencing `ApplicationManager` |
| `RunPresence` | `Assets/Runtime/Core/RunPresence.cs` | Tells any layer whether a run controller is active without finding it by type |
| `SceneReference` | `Assets/Runtime/Core/SceneReference.cs` | Shared serializable scene reference, with its drawer and tests in Core |
| `RunUiResetReceiver` | `Assets/Runtime/Application/RunUiResetReceiver.cs` | Abstract port so Application can reset the UI for a new run without referencing Presentation |

## Assets

Non-code assets live under `Assets/Runtime/Content/<Module>/`, with their `.meta` files and GUIDs intact. Scripts reference them by GUID through serialized fields. Path strings point at `Assets/Runtime/Content/...`.

## Editor and tests

`Assets/Editor/` and `Assets/Tests/` hold only the project-wide editor and test asmdefs. Feature editor scripts and tests stay next to their feature in its layer folder, compiled into the matching assembly by `.asmref` files. All three project-wide assemblies reference all six layer assemblies.

## Modules

Keep the six layer assemblies and layer-first folders. Each gameplay module has one external interface and clear ownership. Code and assets live in the settled plural module folders: `Assets/Runtime/{Domain,Application,Content,Presentation}/<Module>/`.

A module’s external interface lives in Application, or in Domain when another Domain module must query it. Presentation talks to that interface. Internals stay inside the module.

```mermaid
flowchart LR
  Encounters -->|EarnHand Elite| Offerings
  Rewards -->|EarnHand LevelUp| Offerings
  Offerings -->|CanOpenWindow| UI
  Offerings -->|Grant pick| Rewards
  Shops -->|Spend Gold| Runs
  Shops -->|Grant purchase| Rewards
  Events -->|Play conversation| Dialogs
  Events -->|Grant invoke| Rewards
  Runs -->|ResetForNewRun| Modules
  Homes -->|Apply Loadout and upgrades| Modules
  Rooms -->|IRoomIdentity| Encounters
```

| Module | Owns | Folders |
| --- | --- | --- |
| Runs | Run lifecycle, Sequence, Pause, Gold, Begin Run reset order | `Domain/Runs/`, `Domain/Runs/Gold/`, `Domain/Runs/RunEconomy/`, `Application/Runs/`, `Application/Runs/Gold/`, `Presentation/Runs/` |
| Rooms | Spatial shell, Passages, Gates, `IRoomIdentity`, enter/load signals | `Domain/Rooms/`, `Domain/Rooms/Environments/`, `Domain/Rooms/Rest/`, `Domain/Rooms/Crossroads/`, `Presentation/Rooms/` |
| Encounters | Horde, Elite, and Boss challenges; spawn tables and directors stay inside | `Domain/Encounters/`, `Application/Encounters/`, `Presentation/Encounters/` |
| Offerings | Hands, Recipes, Reroll, Pity, Pending Offering policy | `Domain/Offerings/`, `Presentation/Offerings/` |
| Rewards | The only grant entry for Offerings, Shops, Events, and Dialogs | `Application/Rewards/` |
| Shops | Shop Stock, Price, Restock, visit flow | `Domain/Shops/`, `Application/Shops/`, `Presentation/Shops/` |
| Events | Event Encounters; starts Dialogs; grants through Rewards | `Domain/Events/`, `Application/Events/`, `Presentation/Events/` |
| Dialogs | Conversations and invokes | `Domain/Dialogs/`, `Application/Dialogs/`, `Presentation/Dialogs/` |
| Homes | Home placement, Loadout, Keepsakes, Home Upgrades, Unlocks | `Domain/Homes/`, `Application/Homes/`, `Presentation/Homes/` |
| Players | Body, movement, input, defeat | `Domain/Players/` |
| Weapons | Equipped Weapon and attack | `Domain/Weapons/` |
| Abilities | Equipped Ability | `Domain/Abilities/`, `Presentation/Abilities/` |
| Enemies | Enemy bodies and AI | `Domain/Enemies/` |
| Vitals | Health, Mana, Sustain | `Domain/Vitals/`, `Presentation/Vitals/` |
| Combat | Damage, defense, and feel | `Domain/Combat/`, `Presentation/Combat/` |
| Boons | Lasting build upgrades, Evolutions, taken Boons and Heals | `Domain/Boons/`, `Application/Boons/`, `Presentation/Boons/` |
| Stats | Stats and modifiers | `Domain/Stats/` |
| Effects | Effect templates and application | `Domain/Effects/` |
| Conditions | Conditions and Stacks | `Domain/Conditions/`, `Presentation/Conditions/` |
| Experience | XP, levels, and the level-up signal that asks Rewards for a Hand | `Domain/Experience/`, `Presentation/Experience/` |
| UI | Framework and shared chrome only | `Presentation/UI/Framework/`, shared HUD chrome |

Encounters is separate from Rooms. Other modules ask Rooms only for `IRoomIdentity` plus enter/load signals. Players exposes the body only. Gold sits behind Runs. Pause stays with Runs. Each gameplay module owns its widgets and screens; shared UI framework stays in `Presentation/UI/`.

Begin Run: Runs asks each module to `ResetForNewRun`, then Homes applies Loadout and Home Upgrades.

## External interfaces

These contracts lock ownership. Callers use the module interface. Internals stay inside the module.

| Module | External interface | Callers may |
| --- | --- | --- |
| Offerings | Offerings interface | `EarnHand(kind)`, `OpenNextLevelUp()`, `CommitChoice`, `Reroll`, read `PendingLevelUpCount`, clear on new Run or Run end. Offerings owns open policy: a level-up Hand stays pending; Elite and Boss Hands open when idle; waiting Elite and Boss Hands open before leftover level-ups; an empty level-up Hand stays; an empty Elite or Boss Hand drops. Offerings asks UI to show a Hand. It does not own overlay stacking. |
| Rewards | Rewards grant entry | Request a grant. Offerings, Shops, Events, and Dialogs use this entry only. Rewards asks Boons, Vitals, Gold, Experience, Conditions, and Homes/Keepsakes to apply their own part. |
| Runs | Runs interface | Begin, end, and abandon a Run; Pause; query and spend Gold; `ChooseBranch`; hide streamer and navigator. Runs asks each module to `ResetForNewRun`. |
| Rooms | `IRoomIdentity` plus enter/load signals | Read room id and type; hear enter and load. Hide `Room`, `Gate`, `LevelModule`, and `ModuleStreamer` from other modules. |
| Encounters | Encounters interface | `Arm` and clear Horde, Elite, and Boss. Hide spawn tables and directors. |
| Events | Events interface | Start an Event. Events starts Dialogs. |
| Dialogs | Dialogs interface | Play a conversation. Dialog invokes go to Rewards or Trade. The NPC does not hold `RewardService`. |
| Shops | Shops interface | `OpenShop`, `TryPurchase`, `Leave`, `ClearStock`. A purchase spends Gold through Runs and grants through Rewards. |
| Homes | Homes interface | Loadout, Keepsakes, Home Upgrades, Unlocks. After Runs resets modules, Homes applies Loadout and Home Upgrades. |
| Players | Players interface | Body, movement, input, defeat. Health, Gold, and `IRunHost` stay off the player body. |
| Weapons | Weapons owner interface | Query and drive the equipped Weapon. |
| Abilities | Abilities owner interface | Query and drive the equipped Ability. |
| Enemies | Enemies owner interface | Spawned enemy queries the rest of the game needs. |
| Vitals | Vitals owner interface | Health, Mana, and Sustain. |
| Combat | Combat owner interface | Damage, defense, and feel. |
| Boons | Boons owner interface | Grant, query, and clear the run build. |
| Stats | Stats owner interface | Read and modify stats. |
| Effects | Effects owner interface | Apply and query effects. |
| Conditions | Conditions owner interface | Apply, query, and clear Conditions. |
| Experience | Experience owner interface | Gain XP, read level, reset. A level-up asks Rewards to earn a Hand. |
| UI | UI framework interface | Show and hide screens and overlays; report `CanOpenOfferingWindow`. UI keeps the Offering Window and badge. Pending Offering policy stays with Offerings. |

`IRunHost` stops being the build service locator. Each owner exposes its own queries. `IPlayer` stops exposing Health, Gold, and RunHost.

## Rules

- A layer must not reference a layer above it.
- Do not add per-feature asmdefs.
- Put a shared contract in the lowest layer that needs it instead of casting or using reflection.
- New shared types in Domain must not depend on Application, Infrastructure, Presentation, or Content.
- Talk to a module through its external interface. Keep another module’s internals inside that module.
