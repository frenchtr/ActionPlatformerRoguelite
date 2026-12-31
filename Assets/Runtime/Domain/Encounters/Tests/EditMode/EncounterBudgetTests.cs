using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class EncounterBudgetTests
    {
        [Test]
        public void Spend_ClampsAtZero()
        {
            var budget = new EncounterBudget(ceiling: 28, current: 1);

            var spent = budget.Spend(4);

            Assert.That(spent, Is.EqualTo(1));
            Assert.That(budget.Current, Is.EqualTo(0));
        }

        [Test]
        public void Add_StopsAtTheCeiling()
        {
            var budget = new EncounterBudget(ceiling: 28, current: 26);

            budget.Add(10);

            Assert.That(budget.Current, Is.EqualTo(28));
        }

        [Test]
        public void Fill_RestoresTheCeiling()
        {
            var budget = EncounterBudget.CreateFull();
            budget.Spend(9);

            budget.Fill();

            Assert.That(budget.Current, Is.EqualTo(EncounterBudget.DefaultCeiling));
        }

        [Test]
        public void SetCeiling_PullsTheBalanceDownWithIt()
        {
            var budget = EncounterBudget.CreateFull();

            budget.SetCeiling(6);

            Assert.That(budget.Ceiling, Is.EqualTo(6));
            Assert.That(budget.Current, Is.EqualTo(6));
        }
    }
}
