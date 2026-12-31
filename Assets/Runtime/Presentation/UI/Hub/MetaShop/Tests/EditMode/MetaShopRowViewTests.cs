using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.MetaShop
{
    public class MetaShopRowViewTests
    {
        private GameObject root;
        private MetaShopRowView row;
        private TextMeshProUGUI title;
        private TextMeshProUGUI cost;
        private TextMeshProUGUI status;
        private Button buy;

        [SetUp]
        public void SetUp()
        {
            this.root = new GameObject("MetaShopRow", typeof(RectTransform), typeof(MetaShopRowView));
            this.row = this.root.GetComponent<MetaShopRowView>();
            this.title = CreateTmp(this.root.transform, "Title");
            this.cost = CreateTmp(this.root.transform, "Cost");
            this.status = CreateTmp(this.root.transform, "Status");
            var buyGo = new GameObject("Buy", typeof(RectTransform), typeof(Image), typeof(Button));
            buyGo.transform.SetParent(this.root.transform, false);
            this.buy = buyGo.GetComponent<Button>();

            SetField(this.row, "titleText", this.title);
            SetField(this.row, "costText", this.cost);
            SetField(this.row, "statusText", this.status);
            SetField(this.row, "buyButton", this.buy);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.root);
        }

        [Test]
        public void Bind_SetsOwnedState()
        {
            this.row.Bind(new MetaShopRowPresentation
            {
                Id = "iron",
                Title = "Iron",
                Description = "HP",
                Cost = 10,
                IsOwned = true,
                CanAfford = false,
            });

            Assert.AreEqual("Iron", this.title.text);
            Assert.AreEqual("Owned", this.cost.text);
            Assert.AreEqual("Owned", this.status.text);
            Assert.IsFalse(this.buy.interactable);
            Assert.IsTrue(this.root.activeSelf);
        }

        [Test]
        public void Bind_SetsAffordableState()
        {
            this.row.Bind(new MetaShopRowPresentation
            {
                Id = "gold",
                Title = "Gold",
                Description = "Start gold",
                Cost = 15,
                IsOwned = false,
                CanAfford = true,
            });

            Assert.AreEqual("Cost: 15", this.cost.text);
            Assert.AreEqual("Available", this.status.text);
            Assert.IsTrue(this.buy.interactable);
            Assert.AreEqual(DialogChromePalette.Ember, this.cost.color);
            Assert.AreEqual(DialogChromePalette.Ink, this.status.color);
            Assert.AreEqual(DialogChromePalette.Ink, this.title.color);
        }

        [Test]
        public void Bind_CannotAfford_DimsTheTitleAndStatus()
        {
            this.row.Bind(new MetaShopRowPresentation
            {
                Id = "lantern",
                Title = "Lantern",
                Description = "A light",
                Cost = 80,
                IsOwned = false,
                CanAfford = false,
            });

            Assert.AreEqual("Need more currency", this.status.text);
            Assert.AreEqual(DialogChromePalette.InkDim, this.title.color);
            Assert.AreEqual(DialogChromePalette.InkDim, this.status.color);
            Assert.IsFalse(this.buy.interactable);
        }

        [Test]
        public void Bind_UnaffordableUnowned_KeepsBuyInteractableForNavigation()
        {
            this.row.Bind(new MetaShopRowPresentation
            {
                Id = "steel",
                Title = "Steel",
                Description = "Armor",
                Cost = 99,
                IsOwned = false,
                CanAfford = false,
            });

            Assert.AreEqual("Need more currency", this.status.text);
            Assert.IsTrue(this.buy.interactable);
        }

        [Test]
        public void Bind_UsesTheReadableScale()
        {
            var description = CreateTmp(this.root.transform, "Description");
            var buyLabel = CreateTmp(this.root.transform, "Label");
            SetField(this.row, "descriptionText", description);
            SetField(this.row, "buyLabel", buyLabel);

            this.row.Bind(new MetaShopRowPresentation
            {
                Id = "long-breath",
                Title = "Unlock Long Breath",
                Description = "Add Long Breath to the relic draft pool.\nReduce ability cooldown by 0.6s.",
                Cost = 30,
                IsOwned = false,
                CanAfford = true,
            });

            Assert.AreEqual(UiTypeScale.CardTitle, this.title.fontSize);
            Assert.AreEqual(UiTypeScale.Body, description.fontSize);
            Assert.AreEqual(UiTypeScale.Caption, this.cost.fontSize);
            Assert.AreEqual(UiTypeScale.Caption, this.status.fontSize);
            Assert.AreEqual(UiTypeScale.CompactButton, buyLabel.fontSize);
            Assert.AreEqual(DialogChromePalette.InkDim, description.color);
        }

        private static TextMeshProUGUI CreateTmp(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            return go.GetComponent<TextMeshProUGUI>();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
