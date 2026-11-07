namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats
{
    public enum ModifierStackingMode
    {
        /// <summary>Flat addition to the running value.</summary>
        Additive,

        /// <summary>
        /// Percentages in the same group are summed, then applied once:
        /// <c>value *= (1 + sum)</c>. Use fractions (e.g. 0.1 for +10%).
        /// </summary>
        PercentAdditive,

        /// <summary>Compound multiply. Use factors (e.g. 1.1 for +10%).</summary>
        Multiplicative,

        /// <summary>Replaces the running value. Last override in the group wins.</summary>
        Override,
    }
}
