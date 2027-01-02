using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    public sealed class BoonRankSpec
    {
        public BoonRankSpec(
            BoonRarity rarity,
            int rankCap,
            BoonRankMode rankMode,
            float[] rankValues,
            string rankDescriptionFormat,
            BuildTag[] tags,
            BuildTag[] leanToward,
            BuildTag[] drop)
        {
            this.Rarity = rarity;
            this.RankCap = rankCap;
            this.RankMode = rankMode;
            this.RankValues = rankValues ?? System.Array.Empty<float>();
            this.RankDescriptionFormat = rankDescriptionFormat ?? string.Empty;
            this.Tags = tags ?? System.Array.Empty<BuildTag>();
            this.LeanToward = leanToward ?? System.Array.Empty<BuildTag>();
            this.Drop = drop ?? System.Array.Empty<BuildTag>();
        }

        public BoonRarity Rarity { get; }

        public int RankCap { get; }

        public BoonRankMode RankMode { get; }

        public float[] RankValues { get; }

        public string RankDescriptionFormat { get; }

        public BuildTag[] Tags { get; }

        public BuildTag[] LeanToward { get; }

        public BuildTag[] Drop { get; }
    }

    /// <summary>
    /// Authored rarity, rank, and Build Tags for every run Boon. Heals and meta purchases are absent.
    /// A relic that is not listed is Uncommon and a single take.
    /// </summary>
    public static class BoonRankCatalog
    {
        public static BoonRankSpec UnlistedRelic { get; } = new BoonRankSpec(
            BoonRarity.Uncommon,
            1,
            BoonRankMode.Additive,
            System.Array.Empty<float>(),
            string.Empty,
            System.Array.Empty<BuildTag>(),
            System.Array.Empty<BuildTag>(),
            System.Array.Empty<BuildTag>());

        public static bool TryGet(string assetName, out BoonRankSpec spec)
        {
            return Specs.TryGetValue(assetName ?? string.Empty, out spec);
        }

        public static IReadOnlyCollection<string> Names => Specs.Keys;

        private static readonly Dictionary<string, BoonRankSpec> Specs =
            new Dictionary<string, BoonRankSpec>
            {
            {
                "Frugal Mage",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability, BuildTag.Mana },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Wall Runner",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.WallJump },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Shockwave",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Evoker",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Leech",
                new BoonRankSpec(
                    BoonRarity.Common,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Cleave",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Windstep",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Escape Artist",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Longstride",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Phase Step",
                new BoonRankSpec(
                    BoonRarity.Common,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Mana Font",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Scout",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Treasure Hunter",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Bastion",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Block },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Leap",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Jump },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Endurance",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Ironhide",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Sword Saint",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Parry },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Reaper",
                new BoonRankSpec(
                    BoonRarity.Common,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Sweep",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Pikeman",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Phantom Blade",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Flurry",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Riposte",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Parry },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Scholar",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Honed Blade",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Quick Draw",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Bow },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Lacerate",
                new BoonRankSpec(
                    BoonRarity.Common,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Bleed },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Deadeye",
                new BoonRankSpec(
                    BoonRarity.Common,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Bow },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Marksman",
                new BoonRankSpec(
                    BoonRarity.Common,
                    5,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Bow },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Overcharge",
                new BoonRankSpec(
                    BoonRarity.Common,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon, BuildTag.Mana },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Sentinel",
                new BoonRankSpec(
                    BoonRarity.Common,
                    5,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Parry, BuildTag.Block },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Hunter's Reach",
                new BoonRankSpec(
                    BoonRarity.Common,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Bow },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Disengage",
                new BoonRankSpec(
                    BoonRarity.Common,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Backstep },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Masterwork",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Fortitude",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Keen Edge",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Deep Focus",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Haste",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Colossus",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    2,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Knight's Oath",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    2,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Quickcast",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Stoneskin",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Spring",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Soul Spark",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Mana Leech",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Meditation",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Haggler",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Rampage",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed },
                    new[] { BuildTag.MovementSpeed },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Double Jump",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Jump },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Aegis",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    4,
                    BoonRankMode.Absolute,
                    new[] { 0.1f, 0.25f, 0.5f, 1f },
                    "While you have mana, {0}% of each hit is paid from mana.",
                    new[] { BuildTag.Mana },
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Phantom Dash",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Crimson Brand",
                new BoonRankSpec(
                    BoonRarity.Epic,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Spell Echo",
                new BoonRankSpec(
                    BoonRarity.Epic,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Hemomancer",
                new BoonRankSpec(
                    BoonRarity.Legendary,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health, BuildTag.Ability },
                    new[] { BuildTag.Health },
                    new[] { BuildTag.Mana })
            },
            {
                "First Cut",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep, BuildTag.Weapon },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Umbral Cut",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep, BuildTag.Weapon },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Nightblade",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Cull",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep, BuildTag.Weapon },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Marked for Death",
                new BoonRankSpec(
                    BoonRarity.Epic,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Hangman's Pull",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Grapple, BuildTag.Weapon },
                    new[] { BuildTag.Grapple },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Killing Drop",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Skyfall },
                    new[] { BuildTag.Skyfall },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Waltz Opener",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.FlickeringWaltz },
                    new[] { BuildTag.FlickeringWaltz },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Thunderhead",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.RollingThunder },
                    new[] { BuildTag.RollingThunder },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Killing Veil",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Quiet Blade",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep, BuildTag.Weapon },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Second Shade",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Shadowstep },
                    new[] { BuildTag.Shadowstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Iron Shackle",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Grapple },
                    new[] { BuildTag.Grapple },
                    System.Array.Empty<BuildTag>())
            },
            {
                "No Escape",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Grapple, BuildTag.Weapon },
                    new[] { BuildTag.Grapple },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Come Along",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Grapple },
                    new[] { BuildTag.Grapple },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Public Execution",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Grapple },
                    new[] { BuildTag.Grapple },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Line Breaker",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Grapple },
                    new[] { BuildTag.Grapple },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Close Quarters",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Grapple, BuildTag.Weapon },
                    new[] { BuildTag.Grapple },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Crater",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Skyfall },
                    new[] { BuildTag.Skyfall },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Aftershock",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Skyfall },
                    new[] { BuildTag.Skyfall },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Scatter",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Skyfall },
                    new[] { BuildTag.Skyfall },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Hero's Return",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Skyfall },
                    new[] { BuildTag.Skyfall },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Ground Zero",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Skyfall },
                    new[] { BuildTag.Skyfall },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Drop Zone",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Skyfall, BuildTag.Weapon },
                    new[] { BuildTag.Skyfall },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Encore",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.FlickeringWaltz },
                    new[] { BuildTag.FlickeringWaltz },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Crescendo",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.FlickeringWaltz },
                    new[] { BuildTag.FlickeringWaltz },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Full Card",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.FlickeringWaltz },
                    new[] { BuildTag.FlickeringWaltz },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Last Step",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.FlickeringWaltz },
                    new[] { BuildTag.FlickeringWaltz },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Needlework",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.FlickeringWaltz },
                    new[] { BuildTag.FlickeringWaltz },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Solo Turn",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.FlickeringWaltz },
                    new[] { BuildTag.FlickeringWaltz },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Long Roll",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.RollingThunder },
                    new[] { BuildTag.RollingThunder },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Forked Lightning",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.RollingThunder },
                    new[] { BuildTag.RollingThunder },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Conductor",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.RollingThunder },
                    new[] { BuildTag.RollingThunder },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Distant Thunder",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.RollingThunder },
                    new[] { BuildTag.RollingThunder },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Cloudburst",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.RollingThunder },
                    new[] { BuildTag.RollingThunder },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Afterclap",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.RollingThunder },
                    new[] { BuildTag.RollingThunder },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Ambusher",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Backstab",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Battlerhythm",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability, BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Berserker",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Blade Dance",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Blood Tithe",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health, BuildTag.Mana },
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Brand",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Cheat Death",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health, BuildTag.Ability },
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Combo",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Corpse Burst",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Couched Lance",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash, BuildTag.Weapon },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Crushing Landing",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Jump, BuildTag.Weapon },
                    new[] { BuildTag.Jump },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Desecration",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed },
                    new[] { BuildTag.MovementSpeed },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Duelist",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Parry, BuildTag.Block, BuildTag.Weapon },
                    new[] { BuildTag.Parry, BuildTag.Block },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Executioner",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Feint",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Backstep, BuildTag.Weapon },
                    new[] { BuildTag.Backstep },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Flawless",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Parry },
                    new[] { BuildTag.Parry },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Frost Mage",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability, BuildTag.Chill },
                    new[] { BuildTag.Chill },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Glass Cannon",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Gravity Well",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Grounded",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon, BuildTag.Dash },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Headshot",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Hemorrhage",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Bleed, BuildTag.Weapon },
                    new[] { BuildTag.Bleed },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Hunter's Mark",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Hunter's Rite",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health, BuildTag.Weapon },
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Immovable",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Backstep, BuildTag.Block },
                    new[] { BuildTag.Block },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Ironclad",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Juggernaut",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Last Stand",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health, BuildTag.Weapon },
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Mana Strike",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon, BuildTag.Mana },
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Martyr",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Mirror Image",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash, BuildTag.Backstep, BuildTag.Ability },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Momentum",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Nemesis",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Opening Cut",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Overchannel",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Perfect Riposte",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Parry, BuildTag.Mana },
                    new[] { BuildTag.Parry },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Poisoner",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability, BuildTag.Poison },
                    new[] { BuildTag.Poison },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Pyromancer",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability, BuildTag.Burn },
                    new[] { BuildTag.Burn },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Reckless",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Shadowstep",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Shapeshifter",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Skirmisher",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash, BuildTag.Weapon },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Skyhunter",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Jump, BuildTag.Weapon },
                    new[] { BuildTag.Jump },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Soul Feast",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Mana },
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Spellblade",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Mana, BuildTag.Weapon },
                    new[] { BuildTag.Mana },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Spellweaving",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Ability, BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Spiked Bulwark",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Block },
                    new[] { BuildTag.Block },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Stalwart",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Thorns",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon, BuildTag.Health },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Trollblood",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health, BuildTag.Dash },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Untouchable",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Vampirism",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health, BuildTag.Weapon },
                    new[] { BuildTag.Health },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Vanish",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Dash },
                    new[] { BuildTag.Dash },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Warlord",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Whirlwind",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Berserker",
                RareFightRule()
            },
            {
                "Cheat Death",
                RareFightRule()
            },
            {
                "Glass Cannon",
                RareFightRule()
            },
            {
                "Reckless",
                RareFightRule()
            },
            {
                "Vampirism",
                RareFightRule()
            },
            {
                "Untouchable",
                RareFightRule()
            },
            {
                "Corpse Burst",
                RareFightRule()
            },
            {
                "Last Stand",
                RareFightRule()
            },
            {
                "Skyhunter",
                RareFightRule()
            },
            {
                "Vanish",
                RareFightRule()
            },
            {
                "Spellweaving",
                RareFightRule()
            },
            {
                "Overchannel",
                RareFightRule()
            },
            {
                "Blood Tithe",
                RareFightRule()
            },
            };

        private static BoonRankSpec RareFightRule()
        {
            return new BoonRankSpec(
                BoonRarity.Rare,
                1,
                BoonRankMode.Additive,
                System.Array.Empty<float>(),
                string.Empty,
                System.Array.Empty<BuildTag>(),
                System.Array.Empty<BuildTag>(),
                System.Array.Empty<BuildTag>());
        }
    }
}
