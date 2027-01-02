using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingsServiceTests
    {
        [Test]
        public void EarnHand_LevelUp_DoesNotOpenWindow_AndRaisesPendingCount()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            var changed = 0;
            offerings.PendingLevelUpCountChanged += () => changed++;

            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.LevelUp));

            Assert.AreEqual(1, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(0, window.ShowCount);
            Assert.GreaterOrEqual(changed, 1);
        }

        [Test]
        public void OpenNextLevelUp_KeepsTheLevelUpUntilTheHandCloses()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.IsTrue(offerings.OpenNextLevelUp());
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
            Assert.AreEqual(1, window.ShowCount);

            window.CloseShownHand();
            offerings.NotifyHandClosed();
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
        }

        [Test]
        public void OpenNextLevelUp_WhenDrawFails_KeepsPendingAndDoesNotMarkOpen()
        {
            var window = new FakeOfferingWindow { NextShowSucceeds = false };
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.IsFalse(offerings.OpenNextLevelUp());
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
        }

        [Test]
        public void OpenNextLevelUp_ClearsStaleOpenFlag_WhenWindowAlreadyGone()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            window.CloseShownHand();
            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.IsTrue(offerings.OpenNextLevelUp());
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(2, window.ShowCount);
        }

        [Test]
        public void EarnHand_Elite_WhenIdle_OpensImmediately()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);

            Assert.IsTrue(offerings.EarnHand(OfferingHandKind.Elite));
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
            Assert.AreEqual(1, window.ShowCount);
            Assert.AreEqual(OfferingHandKind.Elite, window.LastShownKind);
        }

        [Test]
        public void EarnHand_Horde_WhenIdle_OpensImmediately()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);

            Assert.IsTrue(offerings.EarnHand(OfferingHandKind.Horde));
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
            Assert.AreEqual(1, window.ShowCount);
            Assert.AreEqual(OfferingHandKind.Horde, window.LastShownKind);
        }

        [Test]
        public void EarnHand_Horde_AfterLevelUp_OpensHordeAndLeavesLevelUpPending()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.IsTrue(offerings.EarnHand(OfferingHandKind.Horde));
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(OfferingHandKind.Horde, window.LastShownKind);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
        }

        [Test]
        public void EarnHand_Horde_WhileLevelUpOpen_WaitsThenOpensOnClose()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Horde));
            Assert.IsTrue(offerings.IsHandOpen);

            window.CloseShownHand();
            offerings.NotifyHandClosed();

            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(OfferingHandKind.Horde, window.LastShownKind);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
        }

        [Test]
        public void NotifyHandClosed_PrefersHordeOverLeftoverLevelUp()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());
            Assert.AreEqual(2, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Horde));

            window.CloseShownHand();
            offerings.NotifyHandClosed();

            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(OfferingHandKind.Horde, window.LastShownKind);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
        }

        [Test]
        public void EarnHand_Horde_WhenDrawFails_DropsTheHand()
        {
            var window = new FakeOfferingWindow { NextShowSucceeds = false };
            var offerings = Create(window);

            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Horde));
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
        }

        [Test]
        public void EarnHand_Boss_WhileLevelUpOpen_WaitsThenOpensOnClose()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Boss));
            Assert.IsTrue(offerings.IsHandOpen);

            window.CloseShownHand();
            offerings.NotifyHandClosed();

            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(OfferingHandKind.Boss, window.LastShownKind);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
        }

        [Test]
        public void NotifyHandClosed_PrefersBossOverLevelUp()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());
            Assert.AreEqual(2, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Boss));

            window.CloseShownHand();
            offerings.NotifyHandClosed();

            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(OfferingHandKind.Boss, window.LastShownKind);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
        }

        [Test]
        public void EarnHand_Elite_WhenDrawFails_DropsTheHand()
        {
            var window = new FakeOfferingWindow { NextShowSucceeds = false };
            var offerings = Create(window);

            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Elite));
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
        }

        [Test]
        public void EarnHand_WhenWindowCannotOpen_KeepsElitePending()
        {
            var window = new FakeOfferingWindow { CanOpenOfferingWindow = false };
            var offerings = Create(window);

            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Elite));
            Assert.IsFalse(offerings.IsHandOpen);

            window.CanOpenOfferingWindow = true;
            offerings.NotifyHandClosed();

            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(OfferingHandKind.Elite, window.LastShownKind);
        }

        [Test]
        public void CommitChoice_AndReroll_ForwardToTheOpenWindow()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            Assert.IsTrue(offerings.Reroll(1));
            Assert.AreEqual(1, window.LastRerollIndex);
            Assert.IsTrue(offerings.CommitChoice(0));
            Assert.AreEqual(0, window.LastCommitIndex);
        }

        [Test]
        public void ClearForNewRun_DropsQueueAndOpenFlag()
        {
            var window = new FakeOfferingWindow();
            var offerings = Create(window);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            var changed = 0;
            offerings.PendingLevelUpCountChanged += () => changed++;
            offerings.ClearForNewRun();

            Assert.AreEqual(0, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.GreaterOrEqual(changed, 1);
        }

        private static OfferingsService Create(FakeOfferingWindow window)
        {
            var offerings = new OfferingsService();
            offerings.BindWindow(window);
            return offerings;
        }

        private sealed class FakeOfferingWindow : IOfferingWindow
        {
            public bool CanOpenOfferingWindow { get; set; } = true;

            public bool IsOfferingWindowOpen { get; private set; }

            public bool NextShowSucceeds { get; set; } = true;

            public int ShowCount { get; private set; }

            public OfferingHandKind LastShownKind { get; private set; }

            public int LastCommitIndex { get; private set; } = -1;

            public int LastRerollIndex { get; private set; } = -1;

            public bool TryShowHand(OfferingHandKind kind)
            {
                this.ShowCount++;
                this.LastShownKind = kind;
                if (!this.NextShowSucceeds)
                {
                    this.IsOfferingWindowOpen = false;
                    this.CanOpenOfferingWindow = true;
                    return false;
                }

                this.IsOfferingWindowOpen = true;
                this.CanOpenOfferingWindow = false;
                return true;
            }

            public bool TryCommitChoice(int index)
            {
                if (!this.IsOfferingWindowOpen)
                {
                    return false;
                }

                this.LastCommitIndex = index;
                return true;
            }

            public bool TryReroll(int index)
            {
                if (!this.IsOfferingWindowOpen)
                {
                    return false;
                }

                this.LastRerollIndex = index;
                return true;
            }

            public void CloseShownHand()
            {
                this.IsOfferingWindowOpen = false;
                this.CanOpenOfferingWindow = true;
            }
        }
    }
}
