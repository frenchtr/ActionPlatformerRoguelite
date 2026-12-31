#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossHealthBar;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode
{
    public class BossHealthBarPlayModeTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/Encounters/BossHealthBar/BossHealthBar.prefab";

        private sealed class FakeEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private GameObject canvasGo;
        private GameObject bar;
        private CanvasGroup group;
        private RectTransform rect;
        private ISignalBus bus;

        [SetUp]
        public void SetUp()
        {
            this.canvasGo = new GameObject("Canvas", typeof(Canvas));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null);

            this.bar = Object.Instantiate(prefab, this.canvasGo.transform);
            this.group = this.bar.GetComponent<CanvasGroup>();
            this.rect = (RectTransform)this.bar.transform;
            this.bus = this.bar.GetComponent<BossHealthBar>() != null
                ? (ISignalBus)AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(AssetDatabase.GUIDToAssetPath("c96a6d90602823a428fda4f52769b95d"))
                : null;
            Assert.That(this.bus, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(this.canvasGo);
        }

        [UnityTest]
        public IEnumerator Bar_IsHidden_UntilEncounterStarts_ThenTransitionsIn_AndOutOnDeath()
        {
            yield return null;
            Assert.That(this.group.alpha, Is.EqualTo(0f));
            Assert.That(this.group.blocksRaycasts, Is.False);

            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var hiddenY = this.rect.anchoredPosition.y;
            this.bus.Publish(new BossEncounterStartedSignal { RoomId = "Boss", Boss = entity, BossName = "Crimson Warden" });

            var waited = 0f;
            while (this.group.alpha <= 0.01f && waited < 0.5f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.That(this.group.alpha, Is.GreaterThan(0.01f), "bar should start transitioning in");

            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(this.group.alpha, Is.EqualTo(1f).Within(0.001f));
            Assert.That(this.rect.localScale.x, Is.EqualTo(1f).Within(0.001f));
            Assert.That(this.rect.anchoredPosition.y, Is.LessThan(hiddenY), "bar should have slid down into place");

            this.bus.Publish(new DiedSignal { Target = entity });
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That(this.group.alpha, Is.EqualTo(0f).Within(0.001f));
        }
    }
}
#endif
