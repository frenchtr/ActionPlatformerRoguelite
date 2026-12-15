using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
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
    /// Authored rarity and rank for every run Boon. Heals and meta purchases are absent.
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
                "Thrifty Cast",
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
                "Wall Racer",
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
                "Wide Pulse",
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
                "Arc Surge",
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
                "Blood Siphon",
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
                "Broader Blade",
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
                "Dash Force",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed, BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Dash Spring",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed, BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Dash Stretch",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed, BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Dash Veil",
                new BoonRankSpec(
                    BoonRarity.Common,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed, BuildTag.Dash },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Deep Reservoir",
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
                "Fleet Footing",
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
                "Gilded Eye",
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
                "Guard Oil",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Guard },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "High Bound",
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
                "Iron Reserve",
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
                "Iron Skin",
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
                "Keen Guard",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Guard },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Kill Feast",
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
                "Lingering Edge",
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
                "Long Arm",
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
                "Phantom Tip",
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
                "Quick Hands",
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
                "Riposte Honing",
                new BoonRankSpec(
                    BoonRarity.Common,
                    0,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Guard },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Scholar Mark",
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
                "Sharpened Edge",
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
                "Swift Draw",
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
                "Deeper Nick",
                new BoonRankSpec(
                    BoonRarity.Common,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Far Shot",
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
                "Full Draw",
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
                "Heavier Edge",
                new BoonRankSpec(
                    BoonRarity.Common,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Weapon },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Patient Guard",
                new BoonRankSpec(
                    BoonRarity.Common,
                    5,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Guard },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Quarry Reach",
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
                "Short Retreat",
                new BoonRankSpec(
                    BoonRarity.Common,
                    4,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Glass Fang",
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
                "Iron Heart",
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
                "Keen Blade",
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
                "Long Breath",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    3,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Swift Mind",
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
                "Blood Oak",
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
                "Fortify",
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
                "Quickened Focus",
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
                "Hardened Hide",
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
                "Living Well",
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
                "Kill Spark",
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
                "Mana Siphon",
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
                "Quiet Focus",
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
                "Merchant Badge",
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
                "Bloodrush",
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
                "Second Bound",
                new BoonRankSpec(
                    BoonRarity.Uncommon,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed },
                    System.Array.Empty<BuildTag>(),
                    System.Array.Empty<BuildTag>())
            },
            {
                "Mana Barrier",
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
                "Phantom Edge",
                new BoonRankSpec(
                    BoonRarity.Rare,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.MovementSpeed },
                    new[] { BuildTag.MovementSpeed },
                    System.Array.Empty<BuildTag>())
            },
            {
                "Crimson Arc",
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
                "Echo Cast",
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
                "Blood Price",
                new BoonRankSpec(
                    BoonRarity.Legendary,
                    1,
                    BoonRankMode.Additive,
                    System.Array.Empty<float>(),
                    "",
                    new[] { BuildTag.Health },
                    new[] { BuildTag.Health },
                    new[] { BuildTag.Mana })
            },
            };
    }
}
