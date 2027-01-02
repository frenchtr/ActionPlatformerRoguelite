using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ActiveBoonsPresenterTests
    {
        [Test]
        public void Initialize_ShowsNoIcons()
        {
            var view = new FakeView();
            var presenter = new ActiveBoonsPresenter(view, new SignalBus());

            presenter.Initialize();

            Assert.That(view.ShowCount, Is.EqualTo(1));
            Assert.That(view.Icons.Count, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void BuildChanged_StacksTheSameId_AndKeepsFirstSeenOrder()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var first = CreateSprite();
            var second = CreateSprite();

            try
            {
                bus.Publish(new BoonBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice("shop-heal", "Shop Heal", first, RunChoiceSource.Shop),
                        Choice("iron-skin", "Iron Skin", second, RunChoiceSource.Offering),
                        Choice("shop-heal", "Shop Heal", first, RunChoiceSource.Shop),
                        Choice("iron-skin", "Iron Skin", second, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(2));
                Assert.That(view.Icons[0].Id, Is.EqualTo("shop-heal"));
                Assert.That(view.Icons[0].Icon, Is.SameAs(first));
                Assert.That(view.Icons[0].StackCount, Is.EqualTo(2));
                Assert.That(view.Icons[0].Title, Is.EqualTo("Shop Heal"));
                Assert.That(view.Icons[1].Id, Is.EqualTo("iron-skin"));
                Assert.That(view.Icons[1].Icon, Is.SameAs(second));
                Assert.That(view.Icons[1].StackCount, Is.EqualTo(2));
            }
            finally
            {
                DestroySprite(first);
                DestroySprite(second);
                presenter.Dispose();
            }
        }

        [Test]
        public void BuildChanged_SameSpriteDifferentIds_StaySeparate()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var icon = CreateSprite();

            try
            {
                bus.Publish(new BoonBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice("move-speed", "Haste", icon, RunChoiceSource.Offering),
                        Choice("attack-speed", "Haste", icon, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(2));
                Assert.That(view.Icons[0].Id, Is.EqualTo("move-speed"));
                Assert.That(view.Icons[0].StackCount, Is.EqualTo(1));
                Assert.That(view.Icons[1].Id, Is.EqualTo("attack-speed"));
                Assert.That(view.Icons[1].StackCount, Is.EqualTo(1));
            }
            finally
            {
                DestroySprite(icon);
                presenter.Dispose();
            }
        }

        [Test]
        public void BuildChanged_EmptyId_StacksByTitle()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var icon = CreateSprite();

            try
            {
                bus.Publish(new BoonBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice(string.Empty, "Iron Skin", icon, RunChoiceSource.Offering),
                        Choice(null, "Iron Skin", icon, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(1));
                Assert.That(view.Icons[0].Id, Is.EqualTo("Iron Skin"));
                Assert.That(view.Icons[0].StackCount, Is.EqualTo(2));
            }
            finally
            {
                DestroySprite(icon);
                presenter.Dispose();
            }
        }

        [Test]
        public void BuildChanged_SameId_KeepsTheFirstIconAndCountsAMissingSprite()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var first = CreateSprite();
            var later = CreateSprite();

            try
            {
                bus.Publish(new BoonBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice("iron-skin", "Iron Skin", first, RunChoiceSource.Offering),
                        Choice("iron-skin", "Iron Skin", null, RunChoiceSource.Offering),
                        Choice("iron-skin", "Iron Skin", later, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(1));
                Assert.That(view.Icons[0].Icon, Is.SameAs(first));
                Assert.That(view.Icons[0].StackCount, Is.EqualTo(3));
            }
            finally
            {
                DestroySprite(first);
                DestroySprite(later);
                presenter.Dispose();
            }
        }

        [Test]
        public void BuildChanged_SameId_UsesALaterIconWhenTheFirstIsMissing()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var icon = CreateSprite();

            try
            {
                bus.Publish(new BoonBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice("iron-skin", "Iron Skin", null, RunChoiceSource.Offering),
                        Choice("iron-skin", "Iron Skin", icon, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(1));
                Assert.That(view.Icons[0].Icon, Is.SameAs(icon));
                Assert.That(view.Icons[0].StackCount, Is.EqualTo(2));
            }
            finally
            {
                DestroySprite(icon);
                presenter.Dispose();
            }
        }

        [Test]
        public void BuildChanged_OmitsNullIcons()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var icon = CreateSprite();

            try
            {
                bus.Publish(new BoonBuildChangedSignal
                {
                    Build = new[]
                    {
                        Choice("visible", "Visible", icon, RunChoiceSource.Offering),
                        Choice("missing", "Missing", null, RunChoiceSource.Offering),
                    },
                });

                Assert.That(view.Icons.Count, Is.EqualTo(1));
                Assert.That(view.Icons[0].Icon, Is.SameAs(icon));
                Assert.That(view.Icons[0].StackCount, Is.EqualTo(1));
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
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var icon = CreateSprite();

            try
            {
                bus.Publish(new BoonBuildChangedSignal
                {
                    Build = new[] { Choice("iron-skin", "Iron Skin", icon, RunChoiceSource.Offering) },
                });
                bus.Publish(new BoonBuildChangedSignal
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
            var presenter = new ActiveBoonsPresenter(view, bus);
            presenter.Initialize();
            var shown = view.ShowCount;
            presenter.Dispose();

            bus.Publish(new BoonBuildChangedSignal
            {
                Build = new[] { Choice("iron-skin", "Iron Skin", null, RunChoiceSource.Offering) },
            });

            Assert.That(view.ShowCount, Is.EqualTo(shown));
        }

        private static RunChoiceSummary Choice(string id, string title, Sprite icon, RunChoiceSource source)
        {
            return new RunChoiceSummary
            {
                Id = id,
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

        private sealed class FakeView : IActiveBoonsView
        {
            public List<BoonIconState> Icons { get; } = new();

            public int ShowCount { get; private set; }

            public void Show(IReadOnlyList<BoonIconState> icons)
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
