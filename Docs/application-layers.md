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
| Offering, Hand, Pending Offering, Recipe, Featured, Reroll, Pity, Draft Sympathy, Prerequisite, Build Tag | `Domain/Offerings/` |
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

## Modules

Keep the six layer assemblies and the current layer-first folders. Each gameplay module has one external interface and clear ownership. Folder moves wait until those interfaces exist.

Target paths, after the later folder pass: `Assets/Runtime/{Domain,Application,Content,Presentation}/<Module>/`. Until then, code stays in the folders named below.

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

| Module | Owns | Current folders |
| --- | --- | --- |
| Runs | Run lifecycle, Sequence, Pause, Gold, Begin Run reset order | `Domain/Run/`, `Domain/Gold/`, `Domain/RunEconomy/`, `Application/Run/`, `Application/Gold/`, `Presentation/UI/Screens/Pause/`, `Presentation/UI/Screens/RunSummary/`, `Presentation/UI/Screens/EndlessContinue/`, `Presentation/UI/HUD/RunCurrency/` |
| Rooms | Spatial shell, Passages, Gates, `IRoomIdentity`, enter/load signals | `Domain/Rooms/`, `Domain/Environments/`, `Domain/Rest/`, `Domain/Crossroads/`, `Presentation/Environments/`, `Presentation/Rest/`, `Presentation/Crossroads/` |
| Encounters | Horde, Elite, and Boss challenges; spawn tables and directors stay inside | `Domain/Room/`, `Domain/Elite/`, `Domain/Boss/`, `Domain/Arena/`, `Application/Room/`, `Application/Elite/`, `Application/Boss/`, `Presentation/Room/`, `Presentation/Elite/`, `Presentation/Boss/` |
| Offerings | Hands, Recipes, Reroll, Pity, Pending Offering policy | `Domain/Offerings/`, `Presentation/UI/Screens/Offering/`, `Presentation/UI/HUD/PendingOfferingBadge/` |
| Rewards | The only grant entry for Offerings, Shops, Events, and Dialogs | `Application/Rewards/` |
| Shops | Shop Stock, Price, Restock, visit flow | `Domain/Shop/`, `Application/Shop/`, `Presentation/Shop/`, `Presentation/UI/Screens/Shop/` |
| Events | Event Encounters; starts Dialogs; grants through Rewards | `Domain/Event/`, `Application/Event/`, `Presentation/Event/` |
| Dialogs | Conversations and invokes | `Domain/Dialog/`, `Presentation/Dialog/`, `Presentation/UI/Screens/EventDialog/` |
| Homes | Home placement, Loadout, Keepsakes, Home Upgrades, Unlocks | `Domain/Hub/`, `Domain/MetaProgression/`, `Application/MetaProgression/`, `Presentation/Hub/`, `Presentation/UI/Hub/` |
| Players | Body, movement, input, defeat | `Domain/PlayerCharacter/` |
| Weapons | Equipped Weapon and attack | `Domain/Weapon/` |
| Abilities | Equipped Ability | `Domain/Ability/`, `Presentation/Ability/` |
| Enemies | Enemy bodies and AI | `Domain/Enemy/`, `Domain/AI/` |
| Vitals | Health, Mana, Sustain | `Domain/Health/`, `Domain/Mana/`, `Domain/Sustain/`, `Domain/VitalRegen/`, `Domain/Heartbeat/`, `Presentation/UI/HUD/HealthBar/`, `Presentation/UI/HUD/ManaBar/` |
| Combat | Damage, defense, and feel | `Domain/Combat/`, `Domain/CombatImpact/`, `Domain/CombatVfx/`, `Domain/MeleeDefense/`, `Domain/IncomingDamageReduction/`, `Domain/ScreenShake/`, `Presentation/ScreenShake/`, `Presentation/Hitstop/` |
| Boons | Lasting build upgrades, Evolutions, taken Boons and Heals | `Domain/Boons/`, `Domain/Evolutions/`, `Domain/Relics/`, `Application/Boons/`, `Application/Relics/`, `Presentation/UI/HUD/ActiveBoons/` |
| Stats | Stats and modifiers | `Domain/Stats/` |
| Effects | Effect templates and application | `Domain/Effects/` |
| Conditions | Conditions and Stacks | `Domain/Conditions/`, `Presentation/UI/HUD/ConditionTracker/` |
| Experience | XP, levels, and the level-up signal that asks Rewards for a Hand | `Domain/Experience/`, `Presentation/UI/HUD/ExperienceBar/` |
| UI | Framework and shared chrome only | `Presentation/UI/Framework/`, shared HUD chrome |

Encounters is separate from Rooms. Other modules ask Rooms only for `IRoomIdentity` plus enter/load signals. Players exposes the body only. Gold sits behind Runs. Pause stays with Runs. Each gameplay module owns its widgets and screens; shared UI framework stays in `Presentation/UI/`.

Begin Run: Runs asks each module to `ResetForNewRun`, then Homes applies Loadout and Home Upgrades.

## External interfaces

These contracts lock ownership for later phases. Current types stay in place until that module’s interface lands. Today’s public members are not the module boundary.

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
