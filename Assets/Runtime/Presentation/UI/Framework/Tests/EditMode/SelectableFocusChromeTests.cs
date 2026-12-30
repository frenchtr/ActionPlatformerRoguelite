using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public sealed class SelectableFocusChromeTests
    {
        private GameObject root;
        private Image fill;
        private Outline outline;
        private SelectableFocusChrome chrome;
        private Color baseFill;

        [SetUp]
        public void SetUp()
        {
            this.root = new GameObject("FocusChrome", typeof(RectTransform));
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image), typeof(Outline));
            fillGo.transform.SetParent(this.root.transform, false);
            this.fill = fillGo.GetComponent<Image>();
            this.outline = fillGo.GetComponent<Outline>();
            this.outline.enabled = false;
            this.baseFill = new Color(0.12f, 0.12f, 0.14f, 0.96f);
            this.fill.color = this.baseFill;

            this.chrome = this.root.AddComponent<SelectableFocusChrome>();
            SetField(this.chrome, "fill", this.fill);
            SetField(this.chrome, "outline", this.outline);
            SetField(this.chrome, "selectedFillTint", new Color(2f, 2f, 1f, 1f));
            SetField(this.chrome, "selectedOutline", new Color(1f, 0.86f, 0.28f, 1f));
            SetField(this.chrome, "hoveredFillTint", new Color(1.2f, 1.2f, 1.2f, 1f));
            SetField(this.chrome, "hoveredOutline", new Color(0.8f, 0.8f, 0.9f, 0.9f));
            SetField(this.chrome, "normalFillTint", Color.white);
            SetField(this.chrome, "selectedOutlineDistance", new Vector2(5f, 5f));
            SetField(this.chrome, "hoveredOutlineDistance", new Vector2(3f, 3f));

            this.chrome.enabled = false;
            this.chrome.enabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.root);
        }

        [Test]
        public void Select_BrightensFillAndEnablesOutline()
        {
            this.chrome.OnSelect(null);

            Assert.That(this.outline.enabled, Is.True);
            Assert.That(this.outline.effectColor, Is.EqualTo(new Color(1f, 0.86f, 0.28f, 1f)));
            Assert.That(this.fill.color.r, Is.GreaterThan(this.baseFill.r * 1.5f));
            Assert.That(this.fill.color.g, Is.GreaterThan(this.baseFill.g * 1.5f));
        }

        [Test]
        public void Deselect_RestoresFillAndDisablesOutline()
        {
            this.chrome.OnSelect(null);
            this.chrome.OnDeselect(null);

            Assert.That(this.outline.enabled, Is.False);
            Assert.That(this.fill.color, Is.EqualTo(this.baseFill));
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(
                name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
