using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Recipe values that shape enemy threat across a run: depth curve rates, Endless Continue
    /// growth per encounter room, and the player-level pace.
    /// </summary>
    public readonly struct EncounterThreatRecipe
    {
        public EncounterThreatRecipe(
            float healthScalePerRoom,
            float damageScalePerRoom,
            float xpPerCombatRoom,
            float scalePerSurplusLevel,
            int midRoomCount = 0,
            float hordeWeight = 0f,
            float eliteWeight = 0f,
            float totalPoolWeight = 0f)
        {
            this.HealthScalePerRoom = Mathf.Max(0f, healthScalePerRoom);
            this.DamageScalePerRoom = Mathf.Max(0f, damageScalePerRoom);
            this.XpPerCombatRoom = Mathf.Max(0f, xpPerCombatRoom);
            this.ScalePerSurplusLevel = Mathf.Max(0f, scalePerSurplusLevel);
            this.MidRoomCount = Mathf.Max(0, midRoomCount);
            this.HordeWeight = Mathf.Max(0f, hordeWeight);
            this.EliteWeight = Mathf.Max(0f, eliteWeight);
            this.TotalPoolWeight = Mathf.Max(0f, totalPoolWeight);
        }

        public float HealthScalePerRoom { get; }

        public float DamageScalePerRoom { get; }

        public float XpPerCombatRoom { get; }

        public float ScalePerSurplusLevel { get; }

        public int MidRoomCount { get; }

        public float HordeWeight { get; }

        public float EliteWeight { get; }

        public float TotalPoolWeight { get; }

        public static EncounterThreatRecipe Default => new EncounterThreatRecipe(
            EncounterThreat.DefaultHealthScalePerRoom,
            EncounterThreat.DefaultDamageScalePerRoom,
            PlayerLevelEnemyScale.DefaultXpPerCombatRoom,
            PlayerLevelEnemyScale.DefaultScalePerSurplusLevel);
    }

    /// <summary>
    /// Run phase facts for one enemy room: room depth, Endless Continue, player level, and Recipe.
    /// </summary>
    public readonly struct EncounterThreatFacts
    {
        public RoomType RoomType { get; init; }

        /// <summary>Horde and Elite rooms strictly before this entry.</summary>
        public int CombatOrdinal { get; init; }

        /// <summary>Horde and Elite rooms the run expects, or at least 1.</summary>
        public int ExpectedCombatRooms { get; init; }

        /// <summary>Encounter rooms reached through this entry, counted for Endless Continue.</summary>
        public int EncounterRoomsReached { get; init; }

        /// <summary>Horde, Elite, and Boss rooms strictly before this entry.</summary>
        public int CombatRoomsBefore { get; init; }

        public bool EndlessActive { get; init; }

        public bool HasPlayerLevel { get; init; }

        public int PlayerLevel { get; init; }

        public float BaseRequiredXp { get; init; }

        public EncounterThreatRecipe Recipe { get; init; }
    }

    /// <summary>Health and outgoing damage multipliers for one enemy.</summary>
    public readonly struct EncounterThreatMultipliers
    {
        public EncounterThreatMultipliers(float health, float damage)
        {
            this.Health = Mathf.Max(0f, health);
            this.Damage = Mathf.Max(0f, damage);
        }

        public float Health { get; }

        public float Damage { get; }

        public static EncounterThreatMultipliers One => new EncounterThreatMultipliers(1f, 1f);
    }

    /// <summary>
    /// The external interface of the threat scaling module.
    /// </summary>
    public interface IEncounterThreat
    {
        bool AppliesTo(RoomType roomType);

        EncounterThreatMultipliers MultipliersFor(in EncounterThreatFacts facts);
    }

    /// <summary>
    /// One module for enemy threat. Composes room depth, Endless Continue, player-level surplus,
    /// and the Recipe into one health and damage multiplier pair.
    /// Depth health lerps 1 → 1.4 and depth damage lerps 1 → 1.7. Boss uses the top of the curve.
    /// Endless health adds per encounter room reached, and endless damage adds slower.
    /// A player above the level pace raises both, and never softens a room.
    /// </summary>
    public sealed class EncounterThreat : IEncounterThreat
    {
        public const float MaxHealthMultiplier = 1.4f;

        public const float MaxDamageMultiplier = 1.7f;

        public const float DefaultHealthScalePerRoom = 0.04f;

        public const float DefaultDamageScalePerRoom = 0.015f;

        public static EncounterThreat Default { get; } = new EncounterThreat();

        public bool AppliesTo(RoomType roomType)
        {
            return roomType is RoomType.Horde or RoomType.Elite or RoomType.Boss;
        }

        public EncounterThreatMultipliers MultipliersFor(in EncounterThreatFacts facts)
        {
            if (!this.AppliesTo(facts.RoomType))
            {
                return EncounterThreatMultipliers.One;
            }

            var depth = DepthProgress(facts);
            var depthHealth = Mathf.Lerp(1f, MaxHealthMultiplier, depth);
            var depthDamage = Mathf.Lerp(1f, MaxDamageMultiplier, depth);
            var endlessHealth = EndlessMultiplier(facts.EndlessActive, facts.EncounterRoomsReached, facts.Recipe.HealthScalePerRoom);
            var endlessDamage = EndlessMultiplier(facts.EndlessActive, facts.EncounterRoomsReached, facts.Recipe.DamageScalePerRoom);
            var surplus = PlayerLevelSurplus(facts);
            return new EncounterThreatMultipliers(
                depthHealth * endlessHealth * surplus,
                depthDamage * endlessDamage * surplus);
        }

        /// <summary>Depth curve position: 0 on the first combat room and 1 on the boss.</summary>
        public static float DepthProgress(in EncounterThreatFacts facts)
        {
            if (facts.RoomType == RoomType.Boss)
            {
                return 1f;
            }

            if (facts.ExpectedCombatRooms <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01(facts.CombatOrdinal / (float)facts.ExpectedCombatRooms);
        }

        public static float EndlessMultiplier(bool endlessActive, int encounterRoomsReached, float scalePerRoom)
        {
            if (!endlessActive || encounterRoomsReached <= 0 || scalePerRoom <= 0f)
            {
                return 1f;
            }

            return 1f + (scalePerRoom * encounterRoomsReached);
        }

        public static float PlayerLevelSurplus(in EncounterThreatFacts facts)
        {
            if (!facts.HasPlayerLevel)
            {
                return 1f;
            }

            return PlayerLevelEnemyScale.ForSpawn(
                facts.PlayerLevel,
                facts.CombatRoomsBefore,
                facts.Recipe.XpPerCombatRoom,
                facts.BaseRequiredXp,
                facts.Recipe.ScalePerSurplusLevel);
        }

        /// <summary>
        /// Horde and Elite rooms the recipe expects over its mid-room count.
        /// Falls back to counting those rooms on <paramref name="chain"/> when the recipe has no pool weights.
        /// </summary>
        public static int ExpectedCombatRooms(in EncounterThreatRecipe recipe, RunSequence chain)
        {
            if (recipe.TotalPoolWeight > 0f && recipe.MidRoomCount > 0)
            {
                var combat = recipe.HordeWeight + recipe.EliteWeight;
                return Mathf.Max(1, Mathf.RoundToInt(recipe.MidRoomCount * (combat / recipe.TotalPoolWeight)));
            }

            return Mathf.Max(1, CountCombatRooms(chain));
        }

        public static int CountCombatRooms(RunSequence chain)
        {
            if (chain == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < chain.Count; i++)
            {
                var type = chain.GetRoomType(i);
                if (type == RoomType.Horde || type == RoomType.Elite)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
