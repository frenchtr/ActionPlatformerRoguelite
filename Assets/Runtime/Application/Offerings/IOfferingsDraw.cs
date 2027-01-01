using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Offerings
{
    /// <summary>
    /// Offerings module draw interface. Owns Recipe, slot rules, Featured, Draft Sympathy,
    /// Pity, Rank stamping, and Reroll exclusion. Serves both Hand open and Reroll.
    /// </summary>
    public interface IOfferingsDraw
    {
        /// <summary>
        /// Draws a Hand. For a Reroll, pass <see cref="OfferingDrawRequest.Count"/> 1
        /// and the excluded cards.
        /// </summary>
        OfferingDrawResult Draw(OfferingDrawRequest request);

        /// <summary>
        /// Notes the player's choice against Pity: taken Epic clears, passed Epics count.
        /// </summary>
        void RecordChoice(OfferingDrawResult hand, OfferingChoice chosen, IRunHost host);
    }
}
