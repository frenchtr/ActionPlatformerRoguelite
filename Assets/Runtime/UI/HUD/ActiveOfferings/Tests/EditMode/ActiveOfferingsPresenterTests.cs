using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ActiveOfferingsPresenterTests
    {
        [Test]
        public void Initialize_ShowsNoIcons()
        {
            var view = new FakeView();
            var presenter = new ActiveOfferingsPresenter(view, new SignalBus());

            presenter.Initialize();

            Assert.That(view.ShowCount, Is.EqualTo(1));
            Assert.That(view.Icons.Count, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void BuildChanged_ShowsIconsInOrder_AndRepeatsTheSameSprite()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveOfferingsPresenter(view, bus);
            presenter.Initialize();
            var first = CreateSprite();
            var second = CreateSprite();

            try
            {
                bus.Publish(new OfferingBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice("Shop Heal", first, RunChoiceSource.Shop),
                        Choice("Iron Skin", second, RunChoiceSource.Offering),
                        Choice("Iron Skin", second, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(3));
                Assert.That(view.Icons[0], Is.SameAs(first));
                Assert.That(view.Icons[1], Is.SameAs(second));
                Assert.That(view.Icons[2], Is.SameAs(second));
            }
            finally
            {
                DestroySprite(first);
                DestroySprite(second);
                presenter.Dispose();
            }
        }

        [Test]
        public void BuildChanged_OmitsNullIcons()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveOfferingsPresenter(view, bus);
            presenter.Initialize();
            var icon = CreateSprite();

            try
            {
                bus.Publish(new OfferingBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice("Visible", icon, RunChoiceSource.Offering),
                        Choice("Missing", null, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(1));
                Assert.That(view.Icons[0], Is.SameAs(icon));
            }
            finally
            {
                DestroySprite(icon);
                presenter.Dispose();
            }
        }

        [Test]
        public void BuildChanged_EmptyBuild_ClearsIcons()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveOfferingsPresenter(view, bus);
            presenter.Initialize();
            var icon = CreateSprite();

            try
            {
                bus.Publish(new OfferingBuildChangedSignal
                {
                    Build = new[] { Choice("Iron Skin", icon, RunChoiceSource.Offering) },
                });
                bus.Publish(new OfferingBuildChangedSignal
                {
                    Build = System.Array.Empty<RunChoiceSummary>(),
                });

                Assert.That(view.Icons.Count, Is.EqualTo(0));
            }
            finally
            {
                DestroySprite(icon);
                presenter.Dispose();
            }
        }

        [Test]
        public void Dispose_IgnoresLaterBuildChanges()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveOfferingsPresenter(view, bus);
            presenter.Initialize();
            var shown = view.ShowCount;
            presenter.Dispose();

            bus.Publish(new OfferingBuildChangedSignal
            {
                Build = new[] { Choice("Iron Skin", null, RunChoiceSource.Offering) },
            });

            Assert.That(view.ShowCount, Is.EqualTo(shown));
        }

        private static RunChoiceSummary Choice(string title, Sprite icon, RunChoiceSource source)
        {
            return new RunChoiceSummary
            {
                Title = title,
                Description = string.Empty,
                Icon = icon,
                Source = source,
            };
        }

        private static Sprite CreateSprite()
        {
            var texture = new Texture2D(2, 2);
            return Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
        }

        private static void DestroySprite(Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            var texture = sprite.texture;
            Object.DestroyImmediate(sprite);
            if (texture != null)
            {
                Object.DestroyImmediate(texture);
            }
        }

        private sealed class FakeView : IActiveOfferingsView
        {
            public List<Sprite> Icons { get; } = new();

            public int ShowCount { get; private set; }

            public void Show(IReadOnlyList<Sprite> icons)
            {
                this.ShowCount++;
                this.Icons.Clear();
                if (icons == null)
                {
                    return;
                }

                for (var i = 0; i < icons.Count; i++)
                {
                    this.Icons.Add(icons[i]);
                }
            }
        }
    }
}
