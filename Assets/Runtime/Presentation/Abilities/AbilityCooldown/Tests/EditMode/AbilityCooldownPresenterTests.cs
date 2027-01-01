using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityCooldownPresenterTests
    {
        private sealed class FakeCooldown : IAbilityCooldown
        {
            public bool IsReady { get; set; } = true;
            public float Remaining { get; set; }
            public float Duration { get; set; } = 1f;
            public float ReadyPercentage { get; set; } = 1f;

            public float GetReadyPercentage() => this.ReadyPercentage;
        }

        private sealed class FakeCharges : IAbilityCharges
        {
            public int Charges { get; set; } = 3;
            public int MaxCharges { get; set; } = 3;
            public float RechargeRemaining { get; set; }
            public float RechargeDuration { get; set; } = 8f;
            public float ReadyPercentage { get; set; } = 1f;

            public float GetRechargeReadyPercentage() => this.ReadyPercentage;
        }

        private sealed class FakeEntity : IHasAbilityCooldown, IHasAbilityCharges, IHasAbilityStage, IHasEquippedAbility
        {
            public IAbilityCooldown AbilityCooldown { get; set; }
            public IAbilityCharges AbilityCharges { get; set; }
            public int AbilityStage { get; set; } = 1;
            public string EquippedAbilityId { get; set; } = SignatureAbilityIds.Shadowstep;
        }

        private sealed class FakeIndicatorView : IAbilityCooldownIndicatorView
        {
            public float LastAnimated { get; private set; } = -1f;
            public float LastSet { get; private set; } = -1f;
            public AbilityClockDim LastDim { get; private set; } = AbilityClockDim.None;
            public bool ChargeCountVisible { get; private set; }
            public int LastChargeCount { get; private set; } = -1;
            public int LastStage { get; private set; } = -1;
            public UnityEngine.Sprite LastStageOneIcon { get; private set; }
            public UnityEngine.Sprite LastStageTwoIcon { get; private set; }

            public void SetAbilityIcons(UnityEngine.Sprite stageOneIcon, UnityEngine.Sprite stageTwoIcon)
            {
                this.LastStageOneIcon = stageOneIcon;
                this.LastStageTwoIcon = stageTwoIcon;
            }

            public void AnimateTo(float readyPercentage) => this.LastAnimated = readyPercentage;
            public void SetTo(float readyPercentage) => this.LastSet = readyPercentage;
            public void SetClockDim(AbilityClockDim dim) => this.LastDim = dim;
            public void SetChargeCountVisible(bool visible) => this.ChargeCountVisible = visible;
            public void SetChargeCount(int charges) => this.LastChargeCount = charges;
            public void SetStageIcon(int stage) => this.LastStage = stage;
        }

        [Test]
        public void AbilityCastSignal_ForTarget_SetsViewToReadyPercentage()
        {
            var cooldown = new FakeCooldown { ReadyPercentage = 0f, IsReady = false, Remaining = 2f, Duration = 2f };
            var entity = new FakeEntity { AbilityCooldown = cooldown };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityCastSignal { Target = entity });

            Assert.That(view.LastSet, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(view.LastDim, Is.EqualTo(AbilityClockDim.Cooldown));
            Assert.That(view.ChargeCountVisible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void AbilityCastSignal_ForOtherEntity_IsIgnored()
        {
            var entity = new FakeEntity { AbilityCooldown = new FakeCooldown { ReadyPercentage = 1f } };
            var other = new FakeEntity { AbilityCooldown = new FakeCooldown { ReadyPercentage = 0f } };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();
            var setAfterInitialize = view.LastSet;

            bus.Publish(new AbilityCastSignal { Target = other });

            Assert.That(view.LastSet, Is.EqualTo(setAfterInitialize));
            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void AbilityCooldownChangedSignal_WhileCoolingDown_SetsView()
        {
            var cooldown = new FakeCooldown
            {
                ReadyPercentage = 0.4f,
                IsReady = false,
                Remaining = 1.2f,
                Duration = 2f,
            };
            var entity = new FakeEntity { AbilityCooldown = cooldown };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityCooldownChangedSignal
            {
                Target = entity,
                Remaining = cooldown.Remaining,
                Duration = cooldown.Duration,
                IsReady = false,
            });

            Assert.That(view.LastSet, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(view.LastDim, Is.EqualTo(AbilityClockDim.Cooldown));
            presenter.Dispose();
        }

        [Test]
        public void AbilityCooldownChangedSignal_WhenReady_SetsView()
        {
            var cooldown = new FakeCooldown
            {
                ReadyPercentage = 1f,
                IsReady = true,
                Remaining = 0f,
                Duration = 2f,
            };
            var entity = new FakeEntity { AbilityCooldown = cooldown };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityCooldownChangedSignal
            {
                Target = entity,
                Remaining = 0f,
                Duration = 2f,
                IsReady = true,
            });

            Assert.That(view.LastSet, Is.EqualTo(1f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void ChargeAbility_WithChargesRemaining_UsesSlightDimClockAndCount()
        {
            var charges = new FakeCharges
            {
                Charges = 2,
                MaxCharges = 3,
                ReadyPercentage = 0.25f,
                RechargeRemaining = 6f,
                RechargeDuration = 8f,
            };
            var entity = new FakeEntity { AbilityCharges = charges };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityChargesChangedSignal
            {
                Target = entity,
                Charges = 2,
                MaxCharges = 3,
                RechargeRemaining = 6f,
                RechargeDuration = 8f,
            });

            Assert.That(view.LastSet, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(view.LastDim, Is.EqualTo(AbilityClockDim.Slight));
            Assert.That(view.ChargeCountVisible, Is.True);
            Assert.That(view.LastChargeCount, Is.EqualTo(2));
            presenter.Dispose();
        }

        [Test]
        public void ChargeAbility_WhenEmpty_UsesCooldownDimUntilChargeReturns()
        {
            var charges = new FakeCharges
            {
                Charges = 0,
                MaxCharges = 3,
                ReadyPercentage = 0.1f,
                RechargeRemaining = 7.2f,
                RechargeDuration = 8f,
            };
            var entity = new FakeEntity { AbilityCharges = charges };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            Assert.That(view.LastSet, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(view.LastDim, Is.EqualTo(AbilityClockDim.Cooldown));
            Assert.That(view.ChargeCountVisible, Is.True);
            Assert.That(view.LastChargeCount, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void ChargeAbility_WhenFull_HidesClockAndShowsCount()
        {
            var charges = new FakeCharges
            {
                Charges = 3,
                MaxCharges = 3,
                ReadyPercentage = 1f,
            };
            var entity = new FakeEntity { AbilityCharges = charges };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            Assert.That(view.LastSet, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(view.LastDim, Is.EqualTo(AbilityClockDim.None));
            Assert.That(view.ChargeCountVisible, Is.True);
            Assert.That(view.LastChargeCount, Is.EqualTo(3));
            presenter.Dispose();
        }

        [Test]
        public void ShadowstepStageTwo_HidesTheChargeClockWhileStrikeIsReady()
        {
            var charges = new FakeCharges
            {
                Charges = 0,
                MaxCharges = 2,
                ReadyPercentage = 0.1f,
                RechargeRemaining = 7.2f,
                RechargeDuration = 8f,
            };
            var entity = new FakeEntity
            {
                AbilityCharges = charges,
                AbilityStage = ShadowstepStages.Strike,
            };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            Assert.That(view.LastStage, Is.EqualTo(ShadowstepStages.Strike));
            Assert.That(view.LastSet, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(view.LastDim, Is.EqualTo(AbilityClockDim.None));
            Assert.That(view.ChargeCountVisible, Is.True);
            Assert.That(view.LastChargeCount, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void StagedAbility_SwapsIconWhenTheStageChanges()
        {
            var entity = new FakeEntity
            {
                AbilityCooldown = new FakeCooldown { ReadyPercentage = 1f },
                AbilityStage = 1,
            };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            Assert.That(view.LastStage, Is.EqualTo(1));

            entity.AbilityStage = 2;
            bus.Publish(new AbilityCastSignal { Target = entity });

            Assert.That(view.LastStage, Is.EqualTo(2));
            presenter.Dispose();
        }

        [Test]
        public void EquippedAbility_AppliesCatalogIcons()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<SignatureAbilityCatalog>(
                "Assets/Runtime/Content/Abilities/Signature Ability Catalog.asset");
            Assert.That(catalog.TryGet(SignatureAbilityIds.Shadowstep, out var entry), Is.True);

            var entity = new FakeEntity
            {
                AbilityCooldown = new FakeCooldown { ReadyPercentage = 1f },
                AbilityStage = 1,
                EquippedAbilityId = SignatureAbilityIds.Shadowstep,
            };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity, catalog);
            presenter.Initialize();

            Assert.That(view.LastStageOneIcon, Is.SameAs(entry.Icon));
            Assert.That(view.LastStageTwoIcon, Is.SameAs(entry.StageTwoIcon));
            presenter.Dispose();
        }

        [Test]
        public void AbilityChargesChangedSignal_ForOtherEntity_IsIgnored()
        {
            var entity = new FakeEntity
            {
                AbilityCharges = new FakeCharges { Charges = 3, MaxCharges = 3, ReadyPercentage = 1f },
            };
            var other = new FakeEntity
            {
                AbilityCharges = new FakeCharges { Charges = 0, MaxCharges = 3, ReadyPercentage = 0f },
            };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityChargesChangedSignal
            {
                Target = other,
                Charges = 0,
                MaxCharges = 3,
            });

            Assert.That(view.LastChargeCount, Is.EqualTo(3));
            Assert.That(view.LastDim, Is.EqualTo(AbilityClockDim.None));
            presenter.Dispose();
        }
    }
}
