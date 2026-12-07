using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RunCurrency;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.RunCurrency
{
    public class RunCurrencyPresenterTests
    {
        private readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = this.created.Count - 1; i >= 0; i--)
            {
                if (this.created[i] != null)
                {
                    Object.DestroyImmediate(this.created[i]);
                }
            }

            this.created.Clear();
        }

        [Test]
        public void Initialize_WhenRunInactive_HidesAndShowsCurrentBalances()
        {
            var gold = new GoldWallet();
            gold.Add(12);
            var meta = this.Wallet(4);
            var view = new FakeView();
            var presenter = this.Presenter(view, new SignalBus(), meta, () => gold);

            presenter.Initialize(visibleForRun: false);

            Assert.That(view.Visible, Is.False);
            Assert.That(view.Gold, Is.EqualTo(12));
            Assert.That(view.MetaCurrency, Is.EqualTo(4));
            presenter.Dispose();
        }

        [Test]
        public void Initialize_WhenRunActive_ShowsReadout()
        {
            var view = new FakeView();
            var presenter = this.Presenter(view, new SignalBus(), this.Wallet(0), () => new GoldWallet());

            presenter.Initialize(visibleForRun: true);

            Assert.That(view.Visible, Is.True);
            Assert.That(view.Gold, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void GoldChanges_UpdateTheReadout()
        {
            var gold = new GoldWallet();
            var view = new FakeView();
            var presenter = this.Presenter(view, new SignalBus(), null, () => gold);
            presenter.Initialize(visibleForRun: true);

            gold.Add(20);
            Assert.That(view.Gold, Is.EqualTo(20));

            Assert.That(gold.TrySpend(6), Is.True);
            Assert.That(view.Gold, Is.EqualTo(14));

            Assert.That(gold.TrySpend(100), Is.False);
            gold.Add(0);
            Assert.That(view.Gold, Is.EqualTo(14));

            gold.Reset();
            Assert.That(view.Gold, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void MetaCurrencyChanges_UpdateTheReadout()
        {
            var meta = this.Wallet(0);
            var view = new FakeView();
            var presenter = this.Presenter(view, new SignalBus(), meta, () => null);
            presenter.Initialize(visibleForRun: true);

            meta.Add(9);
            Assert.That(view.MetaCurrency, Is.EqualTo(9));

            Assert.That(meta.TrySpend(4), Is.True);
            Assert.That(view.MetaCurrency, Is.EqualTo(5));
            presenter.Dispose();
        }

        [Test]
        public void HubChromeUnavailable_ShowsReadoutAndBindsGold()
        {
            var bus = new SignalBus();
            var gold = new GoldWallet();
            gold.Add(40);
            IGoldBalanceSource current = null;
            var view = new FakeView();
            var presenter = this.Presenter(view, bus, this.Wallet(3), () => current);
            presenter.Initialize(visibleForRun: false);
            Assert.That(view.Gold, Is.EqualTo(0));

            current = gold;
            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = false });

            Assert.That(view.Visible, Is.True);
            Assert.That(view.Gold, Is.EqualTo(40));
            Assert.That(view.MetaCurrency, Is.EqualTo(3));

            gold.Add(5);
            Assert.That(view.Gold, Is.EqualTo(45));
            presenter.Dispose();
        }

        [Test]
        public void HubChromeAvailable_HidesReadout()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = this.Presenter(view, bus, this.Wallet(1), () => new GoldWallet());
            presenter.Initialize(visibleForRun: true);

            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = true });

            Assert.That(view.Visible, Is.False);
            Assert.That(view.MetaCurrency, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void Dispose_StopsBalanceUpdates()
        {
            var gold = new GoldWallet();
            var meta = this.Wallet(0);
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = this.Presenter(view, bus, meta, () => gold);
            presenter.Initialize(visibleForRun: true);
            presenter.Dispose();

            gold.Add(8);
            meta.Add(2);
            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = true });

            Assert.That(view.Gold, Is.EqualTo(0));
            Assert.That(view.MetaCurrency, Is.EqualTo(0));
            Assert.That(view.Visible, Is.True);
        }

        private RunCurrencyPresenter Presenter(
            FakeView view,
            SignalBus bus,
            MetaCurrencyWallet meta,
            System.Func<IGoldBalanceSource> resolveGold)
        {
            return new RunCurrencyPresenter(view, bus, meta, resolveGold);
        }

        private MetaCurrencyWallet Wallet(int balance)
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            this.created.Add(wallet);
            if (balance > 0)
            {
                wallet.Add(balance);
            }

            return wallet;
        }

        private sealed class FakeView : IRunCurrencyView
        {
            public int Gold { get; private set; } = -1;
            public int MetaCurrency { get; private set; } = -1;
            public bool Visible { get; private set; }

            public void SetGold(int balance) => this.Gold = balance;

            public void SetMetaCurrency(int balance) => this.MetaCurrency = balance;

            public void SetVisible(bool visible) => this.Visible = visible;
        }
    }
}
