# Stats and Scaling

**Status: DRAFT.** Notes from a design discussion. Not codified. Open questions wait for a grilling session. Do not treat these rules as final until that session ends and this page is updated.

Working rules for player stats, how abilities and conditions scale from them, and how cards show the results.

## Settled decisions

These two damage-type decisions are settled. The rest of this draft is unchanged.

- **Default type for untagged damage:** none. Untagged damage uses the static `DamageType.None` null object, which implements `IDamageType`. It is not Physical. Callers hold a `DamageType` asset, `IDamageType`, or `DamageType.None`. Do not Resources-load Physical or Fire as a default.
- **Authoring:** a `DamageType` ScriptableObject asset, backed by the `IDamageType` domain interface. Damage effects reference the damage type asset (`DealDamageEffect` and the other damage effects). Conditions do not own the damage type; the effect that deals the damage references the asset.

### Effect source interface

Travis's review of PR 322: replace `EffectSource` and `EffectSourceKind` with `IEffectSource`. Boons, abilities, weapons, and conditions implement it. Do not wrap those types and switch on kind. A GameObject that needs to be a source gets an identity component that implements `IEffectSource` and may expose the GameObject. That GameObject reference stays in the layer that owns the component. Callers use the interface, and cast to a capability interface only when they need that capability. Other open questions on this page stay open.

### APR-316 Ability scaling

Travis settled these Ability rules. Other open design questions on this page stay open.

- **Radius and height are per Ability.** For now, Ability Power does not affect any radius. Radius stays authored and is modified only by the Ability Radius stat. Height has no scaling rule: height stays authored and unscaled.
- **Flickering Waltz damage ratios are per Ability.** Ability Power affects the count of blink attacks only for Flickering Waltz.
- **Which counts scale is per Ability.** Only Flickering Waltz blink count scales with Ability Power. Rolling Thunder `maxActive` and `maxSegments` stay authored.
- **Scaled counts floor, with the base count as the minimum.** Damage, Mana, duration, and radius keep decimals.
- **Every Ability reads current Attack Power and Ability Power when it acts.** The old `UseCasterDamage` switch and copied stat values are gone.

Radius formula used by Abilities that have an area:

```
radius = authoredRadius + (AbilityRadius.Value - AbilityRadius.Base) * abilityRadiusRatio + AbilityPower * abilityPowerRadiusRatio
```

`abilityPowerRadiusRatio` is `0` on every current Ability. `abilityRadiusRatio` is `1` on Pulse, Arc, and Skyfall, and `0` on Abilities with no area.

Count formula:

```
count = max(baseCount, floor(baseCount + AbilityPower * abilityPowerCountRatio + countFlat))
```

Damage formula:

```
damage = AttackPower * attackPowerRatio + AbilityPower * abilityPowerRatio + flat
```

#### Implementation choices Travis authorized

These numbers started from 1:1 ratios and were balanced for current default stats (Shortsword Attack Power `35`, Ability Power `55`). They are implementation choices, not independently settled design.

| Ability | Attack Power ratio | Ability Power ratio | Flat | Radius | Count |
| --- | --- | --- | --- | --- | --- |
| Pulse | 0 | 1.0 | 0 | authored `2.2` + Ability Radius delta | none |
| Arc | 0 | 1.0 | 0 | authored reach `2.2` + Ability Radius delta | none |
| Skyfall | 0 | 1.0 | 0 | authored `2.8` + Ability Radius delta | none |
| Rolling Thunder | 0 | 1.0 | 0 | none | `maxActive` and `maxSegments` stay authored |
| Flickering Waltz | 0.2 | 0.2 | 0 | none | base `10`, Ability Power count ratio `0.02` |
| Grapple | 2.0 | 0.25 | 0 | none | none |
| Shadowstep | 1.5 | 0.25 | 0 | none | none |

Default Flickering Waltz damage stays `18` (`0.2 * 35 + 0.2 * 55`). Default blink count is `11` (`floor(10 + 55 * 0.02)`). Pulse, Arc, Skyfall, and Rolling Thunder keep default damage `55`. Grapple keeps the double Attack Power identity and adds a quarter of Ability Power. Shadowstep keeps the `1.5` backstab Attack Power identity and adds a quarter of Ability Power.

Smite is out of scope for APR-316.


---

## 1. The stat model

Three player stats, in layers:

| Stat | Layer | Base |
|---|---|---|
| **Might** | Root | 0 |
| **Attack Power** | Damage stat for attacks | Weapon |
| **Ability Power** | Damage stat for abilities | Character |

Rules:

- All three are player stats. No stat belongs to a Weapon or to an Ability.
- Attack Power and Ability Power are player stats that start from a base. Attack Power takes its base from the equipped Weapon. Ability Power takes its base from the character.
- The Ability Power base is tied to the character for now. Boons can modify it during a run. It may move to an item later.
- **Might** feeds both Attack Power and Ability Power. A weight controls how much Might adds to each. See "Might weights" below.
- Attack Power and Ability Power take flat, additive, and multiplicative modifiers.

### Might weights (settled: one weight per stat)

There is one global weight per damage stat. Every point of Might uses the same two weights:

```
Attack Power flat  += Might * attackWeight
Ability Power flat += Might * abilityWeight
```

- The weights live on the stat graph, not on the boon.
- One card, one meaning: "Increase Might by 5." always gives `5 * attackWeight` Attack Power and `5 * abilityWeight` Ability Power. The hover shows this split.
- Each contribution is a **flat modifier**. Additive and multiplicative modifiers scale it.
- One direction: Might changes, the flat modifier updates, the stat recalculates, cards and HUD read the new value.
- To skew a card, add a plain Attack Power or Ability Power line.
- A boon that changes a weight ("Might counts 50% more for Attack Power") stays possible later as a modifier on the weight.

Why not a per-source split: two "Might 5" cards would give different results, every card would have to state its split, and the hover would have to itemise per source. The only gain is a Might card skewed to one damage stat, and a plain Attack Power or Ability Power line already does that. Revisit only if many boons need different Might-to-stat ratios.

Recipe: Might 5 with weights 1.0 / 0.5 gives Attack Power +5 and Ability Power +2.5. Card: "Increase Might by 5." Hover: `Might 5 -> +5 Attack Power, +2.5 Ability Power`.

**Rarity rule of thumb:** the broad stat (Might) is rare and gives small values. Narrow stats (Attack Power, Ability Power, keywords) are common and give larger values. A focused build gets a big number from its own stat, and only a small extra from Might.

---

## 2. Stat math

One order for every stat:

```
value = (base + flat) * (1 + additive) * multiplicative
```

Consequences:

- **Flat values are scaled by later steps.** "+2 Attack Power" does not add 2 to the final value. It adds `2 * (1 + additive) * multiplicative`.
- This is intended. It makes flat boons useful late in a run, and it makes multiplicative boons (for example "Attack Power x2") scale everything under them.
- Multiplicative modifiers run last. A "x0" swap ("your attacks do no damage, but your abilities are twice as effective") is a multiplicative modifier in the last group. It works with this order.
- Flat values always come before percentages on every stat. No exceptions.
- Use the priority groups of `Stat` to place modifiers in this order.

---

## 3. The ability layer

An Ability is a consumer of stats, not a stat owner.

- An Ability reads Attack Power and Ability Power.
- For each stat, the Ability applies a **ratio** and an optional **flat bonus**.
- The Ability then wires the result into its effects. A result can be damage per hit, a hit count, or another value.
- The ratio belongs to the Ability. It is data on the Ability, not a rule in code. Each Ability picks its own weights (for example 0.6 Ability Power, 0.4 Attack Power).
- An Ability can use one stat, or both. All abilities use Ability Power in some way. Abilities that make weapon attacks also use Attack Power.
- Ability Power does not have to raise damage. It can raise another part of the Ability, such as radius or hit count, if the card says so.

### Rounding

If a ratio raises a count (hits, targets), the result is not a whole number. APR-316 floors the scaled count and keeps the base count as the minimum. Damage, Mana, duration, and radius keep decimals.

---

## 4. Derived stats and radius

- A derived stat is a stat whose value comes from other stats. Example: Ability radius derived from `AbilityRadius` plus Ability Power.
- A player can raise radius with a general stat or with Ability Power. The Ability decides how much Ability Power counts.
- Keep one written formula per derived stat, and one source of truth. The card and the HUD read the real value.
- Area grows with the square of radius. Keep radius weights small, or let Ability Power raise a count instead of a radius.

**Open:** do we fold `AbilityRadius` into Ability Power, or keep it as a separate stat that feeds a derived radius? The existing `AbilityRadius` stat (`EffectStatTarget.AbilityRadius`, Shockwave boon "+0.2 radius") overlaps with Ability Power raising radius.

---

## 5. Card text and tooltips

### Vocabulary (fixed)

One word per job. Do not mix them.

| Word | Use |
|---|---|
| **Increase** | The stat goes up and stays up for the run. "Increase Attack Power by 2." |
| **Reduce** | The stat goes down and stays down for the run. "Reduce Ability Cooldown by 0.5s." |
| **Gain** | The player receives something at that moment. "Gain 10 Gold", "Gain 1 Charge". |
| **Restore** | Give back Health or Mana. "Restore 15 Health." |
| **Deal** | Cause damage now. "Deal 20 Fire damage." |

"Raise" is not used. It means the same as "Increase".

### Tooltip shape (League of Legends model)

- Icons and colored numbers show live values from current stats.
- The icon names the stat that scales that value.
- When two stats feed one value, show both icons. On hover, split the icons next to their ratio values so the player sees which is which.
- Hover shows the ratio and any formula modifiers.
- Example ability card:

```
Flickering Waltz
Blink between [spark] 3 enemies, attacking each for [sword][spark] 38 damage.
```

- The number is always the real value after modifiers. Never show the raw flat number as the result.
- Offering cards show both the stat change and the real change:

```
Honed Blade
Increase Attack Power by 2.
Attack Power 30 -> 36
```

### Controller

An action platformer on a controller has no pointer. Hover-only tooltips are not enough.

- Anything that can be hovered with a mouse must also be selectable on controller.
- On controller, the player cycles a selection through items of the same type (Boons, and so on).
- When an item is selected, all of its tooltips show at once, next to each other, instead of layered hovers.
- One selection at a time. The breakdown panel sits on one side and does not cover the cards.
- One clear way out (Back or Cancel).

---

## 6. Keywords, damage types, and conditions

Three separate things. Do not mix them.

| Thing | What it is | Examples |
|---|---|---|
| **Damage type** | How the damage is typed | Physical, Fire |
| **Keyword** | A tag on an effect that the player can scale | Bleed |
| **Condition** | An ongoing effect on an entity | Bleeding, Rampage |

Rules:

- A Condition is named with a noun form that differs from its keyword. The Condition is **Bleeding**. The keyword is **Bleed**.
- Bleeding deals Physical damage. Fire has a damage type. Bleed does not: it is a keyword the player can build along, and its damage is Physical.
- **Keywords are not Build Tags.** `BuildTag` is an offering-side tag for Draft Sympathy (Health, Mana, Weapon, Bow, Ability, Dash, Jump, Parry, Block, Skyfall, Bleed, and the other live build directions). A keyword says what an effect carries. Use a separate field. Bleed as a Build Tag still is not the Bleed Keyword.
- The player can scale a damage type (Fire, Physical) and a keyword (Bleed) separately. One source can carry more than one.

### Keyword scaling lives on the effect

- A keyword bonus (for example "Bleed +X%") applies only to the effect that carries that keyword.
- It must not touch unrelated effects in the same Condition. Example: an effect that applies 10 Bleeding and also slows by 20%. "Bleed +X%" raises the Bleeding effect only, never the slow.
- Each effect applies the keyword layer once, on itself. The inner effect applies only the damage type layer and the final number. So a keyword counts one time.

---

## 7. Conditions, effects, and Magnitude

### Condition = a vehicle

**Rule:** a Condition holds only its own data (identity, polarity, icon, duration, max stacks, refresh mode, Magnitude, tick interval) and its effect entries. It holds no effect data and no behavior code of its own.

The Condition is the **time component**. It ticks on its interval and invokes its effects on apply, tick, expire, dispel, or remove. The Effect is what deals damage or changes the entity.

- `ConditionTemplate` today still has `EffectTemplate[]` arrays (`onAppliedEffects`, `onTickedEffects`, ...) and a baked `tickDamagePerSecond`. The arrays become `EffectEntry[]`. `tickDamagePerSecond` moves into a damage Effect. `tickInterval` stays on the template as timing data.
- All specific behavior on `Condition` moves to Effects: tick damage, mana barrier, and chill. See section 9.

### Magnitude

- Both a Condition and an Effect have their own **Magnitude**. Magnitude is the thing's own value. It is not a player stat.
- Magnitude can grow or shrink during the effect's life (ramp up). Ramp lives on the instance, not in the stat graph. A ramp must never raise a stat that sets its own damage, or a tick feeds itself.
- The player scales Magnitude through the normal layers: keywords, damage type, Attack Power, Ability Power.

### EffectEntry on the Condition

The Condition holds a list of entries. Each entry pairs an Effect template with a ratio:

```
EffectEntry
+ Effect : EffectTemplate
+ Ratio  : float
```

- The ratio is stored on the entry, so one Effect template serves any weight. No new template per weight.
- The Condition never reads what the Effect does. It only passes its Magnitude and the entry ratio.
- At create time, the template passes the ratio into the created Effect.
- Ratio `0` means "this Effect ignores the owner's Magnitude". That is the default.

### Effect result

```
effectResult = effectMagnitude + conditionMagnitude * ownerMagnitudeRatio
```

Example: one Condition (Magnitude 10) with two effects.

- Fire damage effect, ratio 5: `effectMagnitude + 50` damage.
- Slow effect, ratio 0.5: slows by `(effectMagnitude + 5)%`.

Both read the same Condition Magnitude. Each effect says what one point of it is worth to that effect.

### Order of layers (one place)

1. Resolve the Condition Magnitude.
2. Combine each effect with it: `effectMagnitude + conditionMagnitude * ownerMagnitudeRatio`.
3. Apply keyword and player-stat layers, at the effect that owns them.
4. Damage type layer and final damage.

Each layer applies once. Write this order next to the stat math order.

### Nested effects

An effect can wrap an inner effect. Keep the chain short (two steps is easy to read; three is the limit).

Example, a Bleeding damage effect:

```
DealBleedDamageEffect   (owns keyword Bleed, Magnitude 10)
  -> applies Bleed keyword layer once
  -> wraps DealPhysicalDamageEffect   (reads Physical damage type layer)
       -> base damage from own and parent Magnitude
```

- The tooltip resolves the chain to one number: "Deals 8 Physical damage per tick."
- Hover shows the steps: `10 Bleed x 1.5 (Bleed +50%) -> 15 -> 8 after Physical type`.

### Live, not snapshot

- Tick damage is derived from live runtime state, not a snapshot taken when the Condition was applied.
- A buff that lands after the Condition starts still counts.
- A tooltip shows the value now, so say "per tick" and do not promise a total.
- Guard against loops: a Bleed tick must not raise the stat that sets the Bleed damage.

### Open: stacking and refresh

When a new Bleeding lands on a target that already has one: refresh the old one, replace it, or add a Stack? Each answer changes what Magnitude and the tooltip show. (Glossary: a Stack is one active instance; Conditions Stack.)

---

## 8. Effect and Condition contexts (settled for a later refactor)

Travis chose `EffectContext` for effect inputs and `ConditionContext` for condition inputs. Both are inputs. Neither is an output.

Two inputs, two jobs.

| Input | Built by | Fields | Used by |
|---|---|---|---|
| **`EffectContext`** | Any caller (boon, condition, heal, test) | `Subject`, `Source`, `OwnerMagnitudeRatio` | The creation input for one effect. `EffectTemplate.Create(context)`. The `Effect` keeps it. Base `Effect.Invoke` skips when `Subject` is null. |
| **`ConditionContext`** | `ConditionBank` only | `Subject` (was `Target`), `Source`, `Condition`, `DeltaTime` | The event input for `ICondition.Apply/Tick/Expire/Dispel/Remove`. Stays inside the condition layer. |

Rules:

- `Condition.RunEffects` converts a `ConditionContext` into an `EffectContext`. Effects see only what they need.
- `Subject` and `Source` stay. Both structs use the same two names (no more `Target`).
- `OwnerMagnitudeRatio` goes on `EffectContext`, with a has-value flag. `0` means the effect ignores its owner's Magnitude.
- **`RankValue` and `HasRankValue` are removed.** Effects must never know about Boon ranks. The boon turns its rank into a concrete value before it acts (for example, it sets the Condition Magnitude). `BoonRankText.Describe` stays as a text helper for card text.
- Still open: `Subject` and `Source` are `object` today and every effect casts and type-checks. Keep `object`, or make them typed? (See open questions.)

---

## 9. Damage mitigation moves off the Condition (settled direction)

Mana Barrier lives inside `Condition` today: `incomingMitigation`, `absorptionRatio`, `ArmSpendManaUntilRemoved()`, `SetAbsorptionRatio()`, and `MitigateIncomingDamage()`. `EnableManaBarrierEffect` applies the barrier, then calls those setters directly. This breaks the rule that a Condition is only a vehicle for Effects.

The settled direction:

- A **`DamageMitigator`** is its own type. An Effect creates it and registers it on `Health` while the Condition lives, and removes it on expiry. Same shape as `RegisterSustainOnWeaponHitEffect`.
- The mitigator reads a percentage (`MitigationPercentage`), plus an optional flat amount (`MitigationAmount`). These replace `absorptionRatio`.
- The boon rank number reaches it as **Magnitude**: the boon sets the Condition Magnitude, and the effect computes `effectMagnitude + conditionMagnitude * ownerMagnitudeRatio`.
- The Condition template holds the effect. The Condition loses `incomingMitigation`, `absorptionRatio`, and the barrier-specific methods.

**Chill moves too.** The same rule covers chill. `appliesChill`, `chillScale`, `ArmChill()`, and `ClearChill()` on `Condition` become an Effect (a chill effect on applied, removed when the Condition leaves).

Open, to settle before the refactor:

1. **Who spends the Mana.** Option A: the effect subscribes to a signal for "damage taken" and spends Mana itself. Option B: the mitigator exposes an event that fires when it mitigates damage.
2. **Does the mitigator need the Condition instance?** Possibly not.
3. **The existing mitigator contract.** `Health` calls `MitigateIncomingDamage(source, amount, type)` on registered mitigators. Decide how much of that contract stays.

---

## 10. Current code and content gaps

Known gaps against this model, to fix when it is codified:

- `EffectStatTarget` has `WeaponDamage` (2), `AbilityDamage` (4), `AbilityRadius` (5). No `Might` stat and no keyword stats yet.
- Boons like Honed Blade ("Weapon damage +3."), Evoker (class `AbilityCooldownBoon`, text "Ability damage +6."), Shockwave ("Ability radius +0.2.") need renaming to the new vocabulary.
- `Flickering Waltz` now scales from Attack Power and Ability Power through `AbilityScaling`. APR-316 closed the old authored `18` with no-stat path. The chosen ratios are implementation choices recorded above.
- `ConditionTemplate` holds `EffectTemplate[]` arrays and a baked `tickDamagePerSecond`. Needs the `EffectEntry` shape and a Magnitude. `tickInterval` stays as timing data.
- `Condition` owns specific behavior that should move to Effects: tick damage (`tickDamagePerSecond`, `TickDamage`), mana barrier (`incomingMitigation`, `absorptionRatio`, `ArmSpendManaUntilRemoved`, `SetAbsorptionRatio`, `MitigateIncomingDamage`), and chill (`appliesChill`, `chillScale`, `ArmChill`/`ClearChill`). The tick interval and its timer stay on the Condition.
- Input names are settled: Travis chose `EffectContext` for effect inputs and `ConditionContext` for condition inputs.
- `RankValue`/`HasRankValue` on the effect input must go. Boons translate rank into values before acting.
- Card text today is a fixed string in content assets. Live tooltip values need a placeholder format plus a resolver.
- `BuildTag` needs a separate Keyword field. Do not overload `BuildTag`.
- `GLOSSARY.md` has no stats section, no Keyword, Magnitude, or Bleeding entry, and still names "Bleed" as a Condition.

---

## 11. Content sweep (boons, conditions, effects)

Sweep of the Offering cards (46 player cards, 11 infrastructure assets), the Relic boons (70), the Condition layer, and the Effect templates, checked against this model. Counts: 61 of 70 relics use a `BoonRuleId`; 9 use only `effects`. Of 32 Effect templates, ~20 are plain tuning effects (clean apart from missing Magnitude and ratio); ~12 touch damage, conditions, boon magnitude, stat targets, or rank.

### The umbrella finding

`BoonRulesBehaviour` + `BoonRuleState` (~860 lines) is a parallel damage pipeline beside the new model:

- It multiplies final hit damage at hit time (`ModifyWeaponHit`, `ModifyAbilityHit`) instead of changing a stat.
- It holds its own global keyed `magnitudes` dictionary (`bleed`, `enchanted-mana`, ...), separate from per-instance Condition and Effect Magnitude.
- It builds DOT conditions at runtime (`RuntimeDot` via `ConditionTemplate.CreateRuntime`) with hard-coded tick rates and chill fields.

Most friction below comes from this. Settle the umbrella first, then the rest of the list. The umbrella should be refactored: move stat changes out of the rule interpreter, and keep only conditional hit-time rules there until #10 is settled.

### Works today, would break with the new model

These features work in the current game. The new model changes the code they rely on. Each item needs a decision before the refactor.

- **Hit-time relic multipliers (27 rule relics).** Works today: `SwingDamageEffect` calls `rules.ModifyWeaponHit(query)` and `DamageEffect` calls `rules.ModifyAbilityHit(...)`. They read the hit (behind, airborne, target count, mana) and scale the final number (x2, x3, x0.5, x0.65, +25% per stack). Breaks: the stat formula and live tooltip cannot show a hit-time multiplier, so the card number would not match the hit. Decide: keep conditional hit-time bonuses (the tooltip says "x2 from behind"), or turn them into stat modifiers. Frontier #10.
- **Runtime DOTs (Hemorrhage, Poisoner, Pyromancer, Frost Mage).** Works today: `BoonRulesBehaviour.RuntimeDot` builds a template in code (bleed 4/s, poison 4/s, burn 5/s, chill); `ApplyDot` applies it and calls `ConditionBank.ArmLatestTick(id, bonus)`; `Condition.AddTickBonus` adds `bonusTickPerSecond`. Breaks: `ConditionTemplate` loses baked `tickDamagePerSecond` / `tickInterval` / `appliesChill`; `Condition` loses `TickDamage` / `ArmChill` / `AddTickBonus`. The DOT becomes an `EffectEntry` (tick damage effect) with Magnitude, and the bonus becomes Magnitude. Display names become "Bleeding", and so on.
- **Aegis / Mana Barrier.** Works today: `RelicDefinition` turns rank into `RankValue`; `EnableManaBarrierEffect` reads `RankValue` (fallback 0.5), applies the barrier, then calls `ArmSpendManaUntilRemoved()` and `SetAbsorptionRatio(ratio)`; `Condition.MitigateIncomingDamage` spends `min(amount * absorptionRatio, mana)`. Breaks: `RankValue` is removed and `Condition` loses the mitigation methods. It moves to the `DamageMitigator` effect. Mana Barrier is defined twice (asset + `CreateRuntime`).
- **Glass Cannon.** Works today: rule 35 sets ability x3 in `ModifyAbilityHit`, weapon x0.5 in `WeaponScale`, plus `ShrinkMaxHealth(25)` and `AddAbilityCooldown(1.5)`. Breaks: hit-time scales cannot show real values on the card. As multiplicative stat modifiers, the formula and tooltip carry them. Frontier #10.
- **Fixed damage boons.** Phantom Dash 25, Corpse Burst 15, Desecration 4/s, Shadowstep 12, Poisoner burst 10, Vampirism 2/s. Works today: the number sits in `rulePrimary`, code deals it on the trigger. Breaks: no stat, no Magnitude, no damage type. Decide: an Effect with Magnitude and a damage type, or boon-owned flat damage. Frontier #11.
- **Mana-spent damage.** Mana Strike adds spent Mana to the hit; Smite spends 20 Mana for x3 else x0.5; Overcharge uses key `enchanted-mana`. Works today. Breaks: the model has no Mana-to-damage layer. Frontier #12.
- **Lacerate.** Works today: `AddBoonMagnitudeEffectTemplate` with `key: bleed`, `amount: 2` on the global dictionary, read by `ArmLatestTick`. Its gate `requiresBoonId: nicked` names no card, so the bonus applies whenever the relic is owned. Breaks: the global keyed dictionary has no home; keyword scaling lives on each effect and instance. Frontier #6 and #7.
- **Overcharge key.** `enchanted-mana` on the same global dictionary. No home in the model. Part of #7 and #12.
- **Kill Momentum.** Works today: `onAppliedEffects` / `onRemovedEffects` arrays, 3 stacks, `stackRefreshMode: 1` (`RefreshAll`). Breaks only in shape: it moves to `EffectEntry` arrays. With ratio 0 it keeps the same result.
- **Ability prefabs mix authored and stat damage.** Closed by APR-316: every catalog Ability reads current Attack Power and Ability Power through `AbilityScaling`. The old `UseCasterDamage` copy path is gone. Chosen ratios are implementation choices recorded above.
- **Static marks.** Works today: `StunMark.Arm` from `SwingDamageEffect` (grapple) and `GrappleDelivery`; `ChillMark.Arm` from `Condition.ArmChill`. AI reads them with `GetComponentInParent<StunMark>()` and `GetComponent<ChillMark>()`. Breaks: `Condition` loses `ArmChill`. Decide: keep marks as engine output called by an Effect, or put them behind Conditions. Frontier #14.
- **Frost Mage (rule Rime), not a break.** The asset `Frost Mage.asset` has `id: rime`. It applies the chill condition, which arms `ChillMark` with `chillScale 1.4` (40% slower attacks). The text and code agree today. Keep the data. Only the name and the route (Condition to Effect) change.

**Clean:** ~38 of 46 player cards, ~20 of 32 effect templates, and 10-12 utility relics use plain stat modifiers or tuning effects. They keep working after the context rename and the vocabulary pass. Data duplication (the number sits in both card text and effect value) is the only common issue.

### Structural questions in detail

Each question below shows the current code and the two answers.

**Applied Condition Magnitude.** A boon or an ability applies Bleeding. Where does that instance's Magnitude come from?

```csharp
// ApplyConditionEffect.cs
bank.Apply(this.conditionTemplate, ResolveSourceObject(this.Situation));

// ConditionBank.cs
public void Apply(IConditionTemplate template, GameObject source)

// RegisterConditionOnKillEffect.cs
relay?.Add(this.conditionTemplate);
```

`Apply` takes no Magnitude, and `ConditionTemplate` has no Magnitude. Today, applying Bleeding gives no per-instance value: only a template with `tickDamagePerSecond` or the `ArmLatestTick` bonus deals damage. Under the model, `Apply` takes a Magnitude: `Apply(template, source, magnitude)`. The applying effect supplies it, because boon rank and ability scaling both end there. The template holds a default (0 or a base value). Frontier #13.

**Static marks.**

```csharp
// SwingDamageEffect.cs (grapple stun)
StunMark.Arm(targetComponent.gameObject, grappleStun);

// Condition.cs (chill)
ChillMark.Arm(bank.gameObject, this.template.Duration, this.template.ChillScale);

// AICombatBehaviourBase.cs
var chill = this.GetComponent<ChillMark>();

// EnemyActionGate.cs
var stun = enemy.GetComponentInParent<StunMark>();
```

The marks are MonoBehaviours with their own timer and a static `Arm`. They do not use `ConditionBank`: Stun has no Condition template; Chill is a side wire from `Condition.ArmChill`.

- Option A: keep the marks as engine output. An Effect calls `Arm` (the chill effect replaces `ArmChill`). AI code does not change.
- Option B: make Conditions "Stunned" and "Chilled" with an Effect that arms the mark. AI still reads the mark or a new interface.

Recommendation: A now. The AI reads marks directly, and the Condition layer adds nothing for stun.

**Rule numbers in code defaults.**

```csharp
// BoonRuleState.cs
var spend = (this.Primary(BoonRuleId.DeepDraw) > 0f ? this.Primary(BoonRuleId.DeepDraw) : 25f)
    * Mathf.Clamp01(manaFraction);
actions.SetDashCooldown(this.Primary(BoonRuleId.Gone) > 0f ? this.Primary(BoonRuleId.Gone) : 1.6f);
```

```yaml
# Frost Mage.asset
rule: 14
rulePrimary: 0
```

Many relic assets have `rulePrimary: 0`. The real number is a fallback in code. Text and code agree today, but the asset does not show the number and the editor cannot tune it. Under the model the number moves into `Magnitude` or effect values. Do not carry fallback defaults into the new Effects.

**Three damage owners collapse.**

```csharp
// WeaponModule.cs
private Stat damageStat;
public IStat Damage => this.damageStat;

// AbilityCasterModule.cs
private Stat damageStat;
this.damageStat = new Stat { Base = this.damage };

// BoonRulesBehaviour.cs DropImage
var damage = this.GetComponent<IAbilityLoadout>()?.Damage?.Value ?? 0f;
```

Weapon owns a Stat with a base from the weapon. The ability owns a Stat with a base from the prefab. `DropImage` reads ability damage for a dash attack. New model: the player owns Attack Power (base = equipped weapon) and Ability Power (base = character).

- Option A: the player holds the two stats. `WeaponModule.Damage` and `AbilityCasterModule.Damage` become read-only views. Weapon swap replaces the Attack Power base. `DropImage` reads Ability Power.
- Option B: keep the two module stats and add a player aggregator.

Recommendation: A. One source of truth for cards and HUD.

**Damage type is always null.**

```csharp
// SwingDamageEffect.cs
target.Health.TakeDamage(source, amount, null);

// Condition.cs TickDamage
health?.Health?.TakeDamage(null, rate * ticks, null);

// BoonRulesBehaviour.cs PulseNearby
health.Health.TakeDamage(this, amount, null);
```

`Health.TakeDamage(source, amount, IDamageType type)` accepts a type. There is no implementation of `IDamageType` in the project and no caller passes one. The damage type layer starts from zero. Decisions: the default type for untagged damage, and where the type is authored (effect template, Condition, or both).

**Ability prefabs mix authored and stat damage.** Closed by APR-316. Each catalog Ability authors `AbilityScaling` ratios and reads live Attack Power and Ability Power when it acts. `UseCasterDamage` is gone. The chosen ratios are implementation choices recorded in the APR-316 section above.

**Boon classes do not match cards.**

```csharp
// WeaponDamageBoon.cs
if (this.effects != null && this.effects.Length > 0)
{
    EffectTemplate.InvokeAll(this.effects, new EffectSituation(host, this));
}
else
{
    loadout.AddDamageBonus(this.amount);
}
```

`WeaponDamageBoon` backs 10 cards. Only Honed Blade reaches `AddDamageBonus`; the other cards use the shared `effects` list. `AbilityCooldownBoon` backs 4 cards. Only Quickcast reaches `SetCooldownDuration`; Frugal Mage is mana cost, Evoker is Ability Power, Shockwave is Ability Radius. The class is a card container, not a behavior.

- Option A: rename the classes to a neutral container (for example `EffectBoon`) and take `BoonKind` from data.
- Option B: keep one class per real behavior.

Recommendation: A. The effect list and tags already carry the meaning.

**Kill Momentum as the EffectEntry test case.**

```yaml
maxStacks: 3
stackRefreshMode: 1
onAppliedEffects:
- {fileID: ..., guid: 373fa14ea33f4a28bf5ab2fcf9fe4b15}   # Kill Momentum Speed Boost (MoveSpeed +2)
onRemovedEffects:
- {fileID: ..., guid: 6fe261ad1ec8423cb7b966cae36df52d}   # Kill Momentum Clear Speed
```

New shape:

```yaml
magnitude: 0
effectEntries:
- effect: <Kill Momentum Speed Boost>
  ratio: 0
- effect: <Kill Momentum Clear Speed>
  ratio: 0
```

Ratio 0 keeps the current result: each effect uses only its own value. `stackRefreshMode: 1` is `RefreshAll`: a new stack resets all stack timers. Frontier #9 still decides how Magnitude interacts with stacks.

**Effect templates author plain floats.** `amount`, `reductionFraction`, and similar fields write module fields or clamped scalars (for example `IncomingDamageReductionModule.AddReduction` clamps at 0.4). They are clean apart from missing Magnitude and ratio.

### Renames and vocabulary (no design conflict)

- Keen Edge "Weapon damage +2." and Masterwork "Weapon damage +4." -> Attack Power.
- Evoker "Ability damage +6." -> Ability Power (and fix the class mismatch above).
- Shockwave "Ability radius +0.2." -> depends on the AbilityRadius question.
- Deep Focus and Haste "Ability cooldown is 0.2 seconds shorter." -> "Reduce Ability Cooldown by 0.2s."
- Colossus and Fortitude "Maximum health +25, then heal 25." -> "Increase Maximum Health by 25. Restore 25 Health."
- Ironhide "Maximum health +12, then heal 12." -> the same fix as Colossus.
- Blood Tithe "maximum health drops by 4" -> "Reduce Maximum Health by 4."
- Healing Draught, Lay on Hands, Second Wind: "Restore N health." (capital H).
- Most other cards use the old pattern ("X +0.08.", "Drop cooldown is 0.05 seconds shorter..."). All need the fixed vocabulary and live values.
- Hemomancer maps cleanly: AbilityDamage multiplicative modifier plus `ConvertAbilityCostToHealthEffect`. Rename only.
- **Rampage** name collision: the relic "Rampage" grants the Condition "Kill Momentum"; the glossary says "Bleed and Rampage are Conditions".

### Stat targets across offering cards

| `statTarget` | Stat | Cards |
|---|---|---|
| 0 | MoveSpeed | Scout |
| 1 | MaximumHealth | Endurance, Ironhide, Knight's Oath |
| 2 | WeaponDamage -> Attack Power | Honed Blade |
| 3 | MaximumMana | Mana Font |
| 4 | AbilityDamage -> Ability Power | Evoker |
| 5 | AbilityRadius | Shockwave |
| 6 | XpGainMultiplier | Scholar |
| 7 | GoldGainMultiplier | Treasure Hunter |
| 8 | ShopPriceMultiplier | Haggler |

All other cards use dedicated tuning effects or `AddBoonMagnitude`. Only 2 of 46 cards touch a damage stat today (Honed Blade, Evoker) and 1 touches radius. There is almost no existing content for Might, Ability Power scaling, or keywords.

### Clean

- ~10-12 relics are utility or mitigation only (Deep Focus, Haste, Colossus, Fortitude, Trollblood, Cheat Death, Immovable, Spiked Bulwark, ...) with no damage scaling.
- ~38 of 46 player offering cards have no model friction beyond wording and live tooltips.
- ~20 of 32 effect templates are plain tuning effects, clean apart from missing Magnitude and ratio.

---

## 12. Open questions (the frontier)

Stats and scaling

1. **Might weights:** settled. One global weight per damage stat. See section 1.
2. **Weight-changing boons** ("Might counts 50% more for Attack Power"): allowed later; not needed yet.
3. **Attack Power naming:** Attack Power, or Weapon Power?
4. **Rounding rule** for scaled counts: settled by APR-316. Floor, with the base count as the minimum.
5. **AbilityRadius:** fold it into Ability Power, or keep it as a separate stat that feeds a derived radius?
6. **Keyword arithmetic:** can a keyword bonus be flat (Lacerate: "Bleed deals 2 more damage per second"), percent ("Bleed +X%"), or both?
7. **Where a keyword or Magnitude raise lands:** the global keyed `AddBoonMagnitude` dictionary (`bleed`, `enchanted-mana`) vs per-instance Magnitude. How does an offering raise a per-instance Magnitude later (at apply time, on live instances)?
8. **Derived stat updates:** settle the recompute chain and its direction (no loops). Where does the recompute live?

Conditions, effects, and boon rules

9. **Stacking and refresh:** on re-apply, refresh, replace, or add a Stack? How does Magnitude interact with stacks? (Kill Momentum: 3 stacks, `stackRefreshMode: 1`.)
10. **Boon hit-time multipliers:** do the rule multipliers (`ModifyWeaponHit`, `ModifyAbilityHit`: x2, x3, x0.5, Glass Cannon's x3 ability / x0.5 weapon) become stats or keywords (Attack Power x2) so the formula and tooltips carry them, or stay hit-time scales in the interpreter?
11. **Fixed damage boons:** Phantom Dash 25, Corpse Burst 15, Desecration 4/s, Shadowstep 12, Poisoner burst 10, Vampirism 2/s. Become effects with Magnitude and a damage type, or stay boon-owned constants?
12. **Mana-spent damage:** Mana Strike, Smite, Overcharge. A boon value, an effect, or a stat?
13. **Who owns an applied Condition's Magnitude:** the applying effect (`ApplyConditionEffect`, `RegisterConditionOnKillEffect`), or the template?
14. **Static marks:** move `ChillMark` / `StunMark` (and Rime's 40% attack slow) into the Condition/Effect pipeline, or keep them as engine-level marks?
15. **Damage mitigator:** who spends the Mana (effect signal on damage taken, or mitigator event)? Does the mitigator need the Condition instance? What part of the `MitigateIncomingDamage` contract stays?
16. **Payload field types:** keep `Subject` and `Source` as `object`, or make them typed?
17. **Keyword scaling for applied Conditions:** if an Ability applies Bleeding, does Ability Power raise the Bleeding Magnitude at apply time? Which layer owns that number?
18. **Boon classes vs cards:** rename `WeaponDamageBoon` / `AbilityCooldownBoon`, or drive BoonKind from data?

Content data flags

19. **Rime:** checked. `Frost Mage.asset` (id `rime`) applies chill, which arms `ChillMark` with `chillScale 1.4` (40% slower attacks). Text and code agree. Keep the data; rename and route through an Effect.
20. **Lacerate:** `requiresBoonId: nicked` does not exist as a card ID (dead gate).
21. **Mana Barrier:** defined twice (asset and `CreateRuntime`). Keep one.

Docs and tooling

22. **Tooltip placeholder format:** how does live text get authored and resolved? One source for the number, not text and effect value both.
23. **Glossary entries:** add Might, Attack Power, Ability Power, Keyword, Damage Type, Magnitude, Bleeding; split Bleed (keyword) from Bleeding (Condition).
24. **Rampage name collision:** the relic "Rampage" grants the Condition "Kill Momentum". Keep both names, or rename one?

---

## 13. Resolution log

### Runtime DOT conditions (in progress)

**Problem:** Bleed, poison, burn, and chill are built in code (`RuntimeDot`, `CreateRuntime`). Tick damage lives in `Condition`. Lacerate adds +2 to a shared keyed value (`bleed`) and then patches the newest live stack through `ArmLatestTick` / `AddTickBonus`.

**Direction:** no generic DOT type. Bleeding, Poisoned, Burning, and Chilled are Condition template assets. A Condition is the time component: its timing data is on the asset, and it invokes its effects on its callbacks. Effects deal the damage. The bonus from Lacerate comes through the keyword layer, not a global key.

- **Magnitude:** passed by constructor injection. `bank.Apply(template, source, magnitude)` calls `template.Create(source, bank, magnitude)` and then `new Condition(template, source, bank, magnitude)`. The applying effect holds the value. The template Magnitude is the default when no value is passed. A passed value replaces the default.
- **Stacks:** each active copy is its own Condition instance, with its own timer and Magnitude. A `ConditionStack` object implements `ICondition` and sits in the bank. It forwards each callback to every member Condition. The stacking rules come from the template. The tracker reads one bank entry per stack, so it needs no grouping step.
- **Lacerate:** confirmed. Flat Bleed keyword bonus, live on every Bleed tick. The bonus raises every Bleed source.

Open stack rules: at the cap (refresh, replace, or nothing); `Independent` vs `RefreshAll`; what Dispel does to a stack (one member or all); whether non-stackable conditions also use a one-member stack; who builds the member `ConditionContext` copies.

**Stack ownership (settled: Path 2, no stack object).** The template owns the stacking data (cap, refresh mode, at-cap rule). Each copy is an independent `Condition` with its own timer, Magnitude, and effects. `ConditionBank` stores those Conditions directly and applies the template's rules. The tracker and lookups group by template id.

Start here. Revisit a stack object only if the bank's grouping code gets messy. The risks with a stack object: non-stacking conditions get a wrapper of one, and `Count` and similar queries must be delegated through the wrapper.

**Condition API decisions:**
- `ICondition` has no `TemplateId`. The `Template` asset is the identity. The template id is the asset name (`this.name`); remove the serialized `id` field. No two values to keep in sync.
- `StaysUntilRemoved` is template data (`PersistsUntilRemoved`). It is not on the condition.
- `Source` is the direct cause (ability, weapon, boon, another condition). `Originator` is the entity that owns the source (the player or the enemy). Both go on the condition and in the inputs.
- Tick cadence is a `ConditionBank` property. The bank owns the tick accumulator and calls `Tick` on each condition. Conditions keep no timer. (Confirmed: the accumulator is only the lifecycle clock, so it belongs to the bank.)
- Public interface verbs: `Apply`, `Tick`, `Expire`, `Dispel`, `Remove`. The base class implements them and forwards to protected `OnApplied`, `OnTicked`, `OnExpired`, `OnDispelled`, `OnRemoved`.

**Open API questions to resolve next:**
- **Condition back-reference to its bank.** Keep `Bank` on the condition, or drop it? Contexts already carry `Subject` (the bank). Recommendation: drop it; a condition subclass that needs the bank can use the context.
- **Time and duration.** Use `Time` for seconds left and `Duration` for the total (from the template). Does `Time` live on the condition or on the bank? It is real seconds: the tracker uses it for the fill and the soonest expiry, and the bank uses it to expire. Tick cadence is separate. Open: expiry uses frame delta (real seconds), so a 0.5s condition with a 1s bank cadence expires on time without ever ticking.
- **EffectContext magnitude.** Two fields (`OwnerMagnitudeRatio` + `OwnerMagnitude`) or one computed value? Candidate: compute `conditionMagnitude * entryRatio` in `Condition.RunEffects` and pass one `OwnerMagnitude`. The effect adds its own Magnitude. Tooltips can read the ratio from the template entry.
