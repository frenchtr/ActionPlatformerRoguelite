# Offering Hands

Target draw model for Encounter Hands. This is the agreed design, not the live `main` behavior. Live Hands still use Recipes, Featured, Draft Sympathy, and Pity.

Shop Stock and Event grants stay simple draws. They do not use Hand slots.

## Goal

A Hand still offers legal, state-aware cards. Authors see one Encounter Pool, one weight per Offering, and one meaning per slot.

## Encounter Pool

Each Encounter context has one pool: Horde, Elite, Boss. The pool lists Offerings and their weights. A weight is the Offering's share of that pool before run state is applied. Build Tags are not pool membership.

Unlocks, Prerequisites, weapon filters, Rank Caps, and Evolve eligibility stay legality filters. They do not live in weights.

## First deal

1. Drop every illegal Offering from the Encounter Pool.
2. Deal three slots, in this order:
   - **Goal Slot**, only when a Goal is armed.
   - **Owned Slot**: a legal Offering the player already has.
   - **Unowned Slot**: a legal Offering the player does not have.
3. Build Tags and Goal Tags may lean the first deal. They do not add or remove pool membership.
4. A Hand does not repeat an Offering.

Featured is gone. Current Draft Sympathy is gone. Current Pity is gone.

## Reroll

A Reroll draws from the same filtered Encounter Pool, weighted, excluding Offerings already in the Hand. Goal Tags and Build Tags do not shape a Reroll.

## Fallback

If a slot cannot fill, deal any remaining legal Offering. If the filtered pool is empty, deal a Heal.

## Later

Pity returns later, probably as a Legendary drought rule. That rule is not part of this first version.

## Open

These are not settled yet:

- What "owned Offering" and "owned Build Tag" mean
- When a Goal is armed, and what happens when it is not
- Goal Tag versus Build Tag
- Exact fallback order when a slot is empty
- Encounter Pool membership, including Quality
- Whether Rarity is renamed Quality
