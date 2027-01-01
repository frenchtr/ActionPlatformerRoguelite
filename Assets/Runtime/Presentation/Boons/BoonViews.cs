using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons
{
    /// <summary>
    /// Builds a <see cref="BoonView"/> from authored presentation. Old cards still read <see cref="IBoon"/> display fields.
    /// </summary>
    public static class BoonViews
    {
        public static bool TryCreate(IBoon boon, int rank, out BoonView view)
        {
            view = null;
            if (boon is IBoonTemplate template
                && BoonPresentationIndex.TryGet(template, out var presentation))
            {
                view = new BoonView(
                    presentation.Icon,
                    presentation.DisplayName,
                    presentation.DescribeRank(rank < 1 ? 1 : rank),
                    presentation.RankText(rank));
                return true;
            }

            return false;
        }

        public static BoonView ForChoice(OfferingChoice choice)
        {
            if (choice == null)
            {
                return new BoonView(null, string.Empty, string.Empty, string.Empty);
            }

            if (choice.IsBoon && TryCreate(choice.Boon, choice.OfferRank, out var view))
            {
                return view;
            }

            return new BoonView(
                choice.Icon,
                choice.DisplayName,
                choice.Description,
                string.Empty);
        }
    }
}
