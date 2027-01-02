using System.Globalization;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Conditional relic cards show the live Attack Power or Ability Power
    /// plus the authored condition text.
    /// </summary>
    public static class ConditionalBoonCardText
    {
        public const float ManaStrikeBaseCost = 4f;
        public const float OverchargeCostPerStack = 2f;

        public static string Describe(IBoon boon, int rank, IRunHost host)
        {
            IPlayerStats stats = null;
            host?.TryGet(out stats);
            return Describe(boon, rank, stats, host);
        }

        public static string Describe(IBoon boon, int rank, IPlayerStats stats)
        {
            return Describe(boon, rank, stats, null);
        }

        public static string Describe(IBoon boon, int rank, IPlayerStats stats, IRunHost host)
        {
            var live = DescribeManaStrikeCards(boon, host);
            if (live != null)
            {
                return live;
            }

            live = DescribeFixedDamageCards(boon);
            if (live != null)
            {
                return live;
            }

            var condition = boon != null ? boon.DescribeRank(rank) : string.Empty;
            if (boon is not IRelic relic || stats == null || !TryScope(relic.Rule, out var weapon, out var ability))
            {
                return condition;
            }

            var prefix = string.Empty;
            if (weapon && stats.AttackPower != null)
            {
                prefix = "Attack Power " + Format(stats.AttackPower.Value) + ". ";
            }

            if (ability && stats.AbilityPower != null)
            {
                prefix += "Ability Power " + Format(stats.AbilityPower.Value) + ". ";
            }

            return string.IsNullOrEmpty(prefix) ? condition : prefix + condition;
        }

        private static bool TryScope(BoonRuleId rule, out bool weapon, out bool ability)
        {
            weapon = false;
            ability = false;
            switch (rule)
            {
                case BoonRuleId.ProvenEdge:
                case BoonRuleId.TheQuarry:
                case BoonRuleId.FirstBlood:
                case BoonRuleId.Blindside:
                case BoonRuleId.FullVein:
                case BoonRuleId.OnePartner:
                case BoonRuleId.IntoThePress:
                case BoonRuleId.InsideTheGuard:
                case BoonRuleId.UntouchedForm:
                case BoonRuleId.Returned:
                case BoonRuleId.TheVeil:
                case BoonRuleId.LeaveTheStand:
                case BoonRuleId.Couched:
                case BoonRuleId.SetFeet:
                case BoonRuleId.Hawk:
                case BoonRuleId.UnbrokenLine:
                case BoonRuleId.ThePalm:
                case BoonRuleId.BloodUp:
                case BoonRuleId.StillMine:
                case BoonRuleId.TwoForms:
                case BoonRuleId.AfterTheFirst:
                case BoonRuleId.Seed:
                case BoonRuleId.Audience:
                case BoonRuleId.TheBuild:
                case BoonRuleId.Occupied:
                case BoonRuleId.UmbralCut:
                case BoonRuleId.Nightblade:
                case BoonRuleId.FirstCut:
                case BoonRuleId.Cull:
                case BoonRuleId.HangmansPull:
                case BoonRuleId.NoEscape:
                case BoonRuleId.LineBreaker:
                case BoonRuleId.CloseQuarters:
                case BoonRuleId.DropZone:
                case BoonRuleId.Smite:
                    weapon = true;
                    return true;
                case BoonRuleId.Gravity:
                case BoonRuleId.OneInTheSight:
                case BoonRuleId.DeepDraw:
                case BoonRuleId.TheMarkedSoul:
                case BoonRuleId.KillingDrop:
                case BoonRuleId.WaltzOpener:
                case BoonRuleId.Thunderhead:
                case BoonRuleId.Aftershock:
                case BoonRuleId.GroundZero:
                case BoonRuleId.Crescendo:
                case BoonRuleId.FullCard:
                case BoonRuleId.LastStep:
                case BoonRuleId.Needlework:
                case BoonRuleId.SoloTurn:
                case BoonRuleId.Conductor:
                case BoonRuleId.DistantThunder:
                    ability = true;
                    return true;
                case BoonRuleId.OneGesture:
                case BoonRuleId.MarkedForDeath:
                    weapon = true;
                    ability = true;
                    return true;
                default:
                    return false;
            }
        }

        private static string DescribeFixedDamageCards(IBoon boon)
        {
            if (boon is not IRelic relic)
            {
                return null;
            }

            var value = ResolveFixedDamageCardValue(relic);
            if (value <= 0f)
            {
                return null;
            }

            var amount = Format(value);
            switch (relic.Id)
            {
                case "phantom-edge":
                    return "Dashing through an enemy deals " + amount + " damage.";
                case "their-work":
                    return "A kill deals " + amount
                        + " damage to nearby enemies. Your weapon hits deal 75% damage.";
                case "this-ground":
                    return "Move speed -0.8. Enemies within 3.5 meters take " + amount
                        + " damage per second.";
                case "blink":
                    return "A dash spends 15 mana, grants 0.05 seconds of invulnerability, and deals "
                        + amount + " damage to enemies you pass through.";
                case "venom":
                    return "The ability deals half damage and poisons the target for 4 damage per second for 4 seconds. When a poisoned enemy dies, nearby enemies take "
                        + amount + " damage.";
                case "the-bite":
                    return "Weapon hits heal you for 25% of the damage they deal. Other healing is reduced to 15%. If you go 1.4 seconds without a weapon hit, you take "
                        + amount + " damage per second.";
                default:
                    return null;
            }
        }

        public static float ResolveFixedDamageCardValue(IRelic relic)
        {
            if (relic?.Effects == null)
            {
                return 0f;
            }

            for (var i = 0; i < relic.Effects.Count; i++)
            {
                if (relic.Effects[i] is IFixedDamageCard card)
                {
                    return card.CardValue;
                }
            }

            return 0f;
        }

        private static string DescribeManaStrikeCards(IBoon boon, IRunHost host)
        {
            if (boon == null)
            {
                return null;
            }

            var cost = ResolveManaStrikeCost(host);
            var costText = Format(cost);
            if (IsManaStrike(boon))
            {
                return "A weapon hit spends " + costText
                    + " mana and deals " + costText
                    + " extra damage. If you cannot pay, the hit is unchanged.";
            }

            if (IsOvercharge(boon))
            {
                var bonusText = Format(OverchargeCostPerStack);
                return "Mana-charged weapon hits spend " + bonusText
                    + " more mana and deal " + bonusText
                    + " extra damage. Mana Strike spends " + costText
                    + " mana and deals " + costText + " extra damage.";
            }

            return null;
        }

        public static float ResolveManaStrikeCost(IRunHost host)
        {
            IManaStrikeHitRelay relay = null;
            host?.TryGet(out relay);
            if (relay != null && relay.IsRegistered)
            {
                return relay.Cost;
            }

            var bonus = relay != null ? relay.Bonus : 0f;
            return ManaStrikeBaseCost + bonus;
        }

        private static bool IsManaStrike(IBoon boon)
        {
            return boon.DisplayName == "Mana Strike" || boon.Id == "enchanted-edge";
        }

        private static bool IsOvercharge(IBoon boon)
        {
            return boon.Id == "Overcharge" || boon.DisplayName == "Overcharge";
        }

        private static string Format(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
