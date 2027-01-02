# Glossary

The shared language of the game. This glossary describes game concepts, not code.

## Run

One attempt, from leaving Home to a Run Outcome or an Abandon Run.

## Segment

A spawned piece of a run. A Segment is either a Room or a Passage.

## Sequence

The ordered list of Segments spawned for a run, Rooms and Passages both.

*Retired: Encounter Chain.*

## Room

A Segment that is not a Passage. A Room may be an Encounter or not. Combat Room, Elite, Boss, and Event are Encounter Rooms. Shop, Rest, Crossroads, Traversal, and Home are Rooms without Encounters.

## Passage

A Segment that connects two Rooms. A Passage is not a Room and holds no challenge. A Gate is the structure that forms a Passage.

## Encounter

A Room that holds a challenge. The player must clear the challenge to continue. A challenge does not have to be combat. Helping a stranger or solving a puzzle can be an Encounter. Combat Room, Elite, Boss, and Event are Encounters.

## Combat Room

A Room with regular combat. The player clears the combat by the rule of that Room. Horde is one kind of Combat Room. A Combat Room is not a Horde unless it uses the Horde rule.

## Horde

A kind of Combat Room where hordes of enemies swarm the player and try to overwhelm them. Horde does not mean any combat Room that is not an Elite or a Boss.

## Elite

An Encounter with one elite enemy and its escorts.

## Boss

A setpiece Encounter that ends a stretch of the run.

## Biome

The geographic and environmental character of the world, such as Enchanted Forest. Biome does not describe run order.

*Retired for now: Region.*

## Home

The Room where a run starts and where the player returns after a run. Home is the place for between-run progression.

*Retired: Hub.*

## Shop

A Room where the player spends Gold.

## Shop Stock

The set of Offerings a Shop sells on a visit. Shop Stock is not a Pending Offering.

## Restock

The replacement of a sold slot in Shop Stock with a new Offering.

## Price

The Gold cost of an Offering in a Shop, set by the Rarity and Rank of the Offering. A Shop does not sell Legendary Boons.

## Rest

A Room where the player can rest once to restore health and mana.

## Crossroads

A Room where the player picks the next Room type from two routes.

## Traversal

A Room without an Encounter. The player moves through it with jump, dash, and wall-jump to reach the next Room or a Reward. Traversal is not a Combat Room.

## Event

An Encounter cleared without combat, through a choice, story, or Trade. An Event grant is a Reward. An Event grant is not a Pending Offering.

## Trade

A type of Event where the player swaps one Boon for another Boon.

## Endless Continue

The choice after the final boss to keep the run going instead of ending it.

## Run Outcome

Victory or Defeat. Death usually leads to Defeat. Defeat does not always require Death.

## Run Summary

The end screen and record for a run that ends in Victory or Defeat.

## Abandon Run

To drop a run before Victory or Defeat. An abandoned run has no Run Summary and no payout.

## Offering

A source of a Reward, presented as a card to choose. When the player chooses an Offering, it gives a Reward. One card in the Offering Window is one Offering. An Offering is not a Reward.

## Offering Window

The overlay that presents a Hand of Offerings to choose from.

## Hand

The set of Offerings dealt for one choice. Also called an Offering Hand. The target Hand is a Goal Slot, an Owned Slot, and an Unowned Slot. See `Docs/offering-hands.md`.

## Encounter Pool

The Offerings and weights for one Encounter context. Horde, Elite, and Boss each have a pool. Build Tags are not pool membership.

## Goal Slot

The Hand card that answers an armed run need. It is dealt only when a Goal is armed.

## Owned Slot

The Hand card drawn from legal Offerings the player already has.

## Unowned Slot

The Hand card drawn from legal Offerings the player does not have.

## Pending Offering

One unopened Hand the player has earned. A Pending Offering is a Hand, not a single card.

Shop Stock and Event grants are not Pending Offerings.

A Horde clear earns a Horde Hand. That Hand opens immediately when idle, waits if a Hand is already open, then opens before leftover level-ups. A level-up Hand stays pending until the player opens it. The badge counts only those Hands. An Elite Hand opens immediately when idle, waits if a Hand is already open, then opens before leftover level-ups. A Boss Hand follows the same open rule when the Run earns one. An empty level-up Hand stays pending. An empty Horde, Elite, or Boss Hand is dropped. Death or Abandon Run loses Pending Offerings.

## Reward

Anything the player gains. Boons, Heals, XP, Gold, and Keepsakes are Rewards. A Reward can come from an Offering or from another source. Not every Reward is an Offering.

## Heal

A Reward that restores health at once and leaves no lasting Boon. Heals: Lay on Hands, Second Wind, and Healing Draught.

## Sustain

The umbrella for all recovery of health and mana during a run. Heal Rewards, Rest Rooms, and on-hit or on-kill recovery are forms of Sustain.

## Boon

A lasting upgrade to the player's build. A Boon stays active until the run ends. Kinds: Passive Boon, Ability Upgrade, Weapon Upgrade, Evolution, Stat Upgrade, Max Health.

*Retired: Relic.*

## Passive Boon

A Boon that adds a passive, always-on rule. The old Relic kind.

*Retired: Relic.*

## Evolution

A kind of Boon that transforms a Weapon or an Ability. An Evolution changes how that Weapon or Ability behaves in a fight: a new verb, a new hit rule, a new movement, or another readable change in play. A damage, cooldown, mana, or other number change belongs to a Weapon Upgrade, an Ability Upgrade, or a Stat Upgrade. Evolution is the noun; evolve is the verb.

## Rarity

A Boon's quality tier. Rarity sets the card frame and the ceiling of the Boon. Tiers from low to high: Common, Uncommon, Rare, Epic, Legendary.

## Rank

The number of times a Boon has been taken during the run. Each Rank adds the Boon's effect again, unless the Boon's ranks are absolute. A Rank Cap is the highest Rank a Boon can reach.

## Active Boons

The HUD strip of Boons held this run. Each Boon appears once, with its Rank. Heals do not appear there.

*Avoid: Boon indicators, Active Offerings.*

## Condition

An ongoing effect on an entity. A Condition can be Positive or Negative. It lasts for a duration or until removed. A Condition can Stack. Bleeding and Chilled are Conditions. Invisibility is a Condition.

## Stack

One active instance of a Condition on an entity. When the same Condition is applied again, it adds a Stack, up to the Condition's limit. Conditions Stack; Boons have Ranks.

## Recipe

The rule for the Rarities in a Hand for an Encounter. A Hand is the cards drawn. A Recipe is the rule. Rank is how many times a Boon has been taken. A Recipe slot accepts a Boon by Rarity. Rank does not decide which Encounter may offer that Boon.

An Elite Hand always contains at least one Rare-or-better Boon. The player may still pick Uncommon or Heal. An empty slot becomes a Heal, unless that Heal would leave the Elite Hand with no Rare-or-better card.

## Featured

The open card in a Hand. Featured deals a Boon that changes a fight rule: a new verb, a new hit rule, a new movement, or another readable change in the next fight. A number-only bump does not fill Featured. Its allowed Rarities depend on the Encounter. Horde: Uncommon or Rare, or Epic when Draft Sympathy is armed and the card matches the player's Build Tags. Elite: Rare, Epic, or Legendary. Boss: no Featured card. Draft Sympathy and Pity can steer only the Featured card.

## Reroll

To replace a card with a new Offering. A Reroll can apply to a card in a Hand or to an Offering in another place in the game. A player has a set number of Rerolls per card in each Hand. A Home Upgrade can add more Rerolls.

## Pity

A rule that puts an Epic Boon the player passed twice into the Featured card of the next Elite Hand. Taking the Epic clears the count.

## Build Tag

A tag on a Boon or Heal that marks its build direction, such as Bow, Dash, Skyfall, or Bleed. A Build Tag is not a Keyword.

## Draft Sympathy

A rule that helps players get items that are good for their build, based on their current Build Tags.

## Prerequisite

A requirement that must be met before an Offering can be shown or granted.

## Gold

The currency used during a run. The player spends Gold in Shops. Gold does not carry over to the next run.

## Keepsakes

The currency kept between runs. The player earns Keepsakes at the end of a run in Victory or Defeat, and spends them in Home on permanent upgrades and unlocks. Keepsakes carry over between runs.

## Home Upgrade

A permanent purchase in Home. A Home Upgrade spends Keepsakes.

*Retired: Meta Upgrade.*

## Unlock

A Home Upgrade that adds new choices to the pool, such as Weapons, Abilities, Boons, or room types.

## Loadout

The Weapon and Ability the player starts a run with. The player creates the Loadout in Home.

*Retired: Starter Kit.*

## Weapon

The primary attack. A Loadout contains one Weapon.

*Retired: Starting Weapon.*

## Ability

An active skill that the player triggers. A Loadout contains one Ability.

*Retired: Signature Ability.*

## Might

A player stat. Might adds to Attack Power and Ability Power. Might starts at 0.

## Attack Power

The player damage stat for attacks. Attack Power takes its base from the equipped Weapon. Might adds to Attack Power.

## Ability Power

The player damage stat for Abilities. Ability Power takes its base from the character. Might adds to Ability Power. Every Ability uses Ability Power in some way.

## Ability Radius

A player stat that feeds an Ability's area. Ability Radius stays separate from Ability Power.

## Keyword

A tag on an effect that the player can scale, such as Bleed. A Keyword is not a Damage Type or a Build Tag.

## Bleed

The Keyword that Bleeding uses. Bleed is not a Damage Type. Bleeding is the Condition that uses Bleed.

## Damage Type

How damage is typed, such as Physical or Fire. A Damage Type is not a Keyword. The player can scale a Damage Type separately from a Keyword.

## Magnitude

The own value of a Condition or an Effect. Magnitude is not a player stat. Magnitude can grow or shrink while the Condition or Effect lasts.

## Bleeding

The Condition that uses the Bleed Keyword. Bleeding deals Physical damage.
