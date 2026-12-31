using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.SignatureAbility;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Hub.SignatureAbility
{
    public class SignatureAbilityViewSelectionTests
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
        }

        [Test]
        public void PreferredRowIndex_UsesTheEquippedRow()
        {
            var rows = new List<SignatureAbilityRowPresentation>
            {
                new SignatureAbilityRowPresentation { Id = "signature-pulse", IsEquipped = false },
                new SignatureAbilityRowPresentation { Id = "arc", IsEquipped = true },
            };

            Assert.That(SignatureAbilityView.PreferredRowIndex(rows), Is.EqualTo(1));
            rows[0] = new SignatureAbilityRowPresentation { Id = "signature-pulse", IsEquipped = true };
            rows[1] = new SignatureAbilityRowPresentation { Id = "arc", IsEquipped = false };
            Assert.That(SignatureAbilityView.PreferredRowIndex(rows), Is.EqualTo(0));
            Assert.That(SignatureAbilityView.PreferredRowIndex(null), Is.EqualTo(-1));
        }

        [Test]
        public void SetRows_SelectsTheEquippedRow_AndKeepsItSelectable()
        {
            var eventSystemGo = this.Track(new GameObject("EventSystem", typeof(EventSystem)));
            var eventSystem = eventSystemGo.GetComponent<EventSystem>();
            var view = this.CreateView();

            view.SetRows(Rows(equippedId: "arc"));

            var selected = eventSystem.currentSelectedGameObject;
            Assert.That(selected, Is.Not.Null);
            Assert.That(selected.transform.parent.name, Is.EqualTo("Row1"));
            Assert.That(selected.GetComponent<Button>().interactable, Is.True);

            view.SetRows(Rows(equippedId: "signature-pulse"));

            selected = eventSystem.currentSelectedGameObject;
            Assert.That(selected, Is.Not.Null);
            Assert.That(selected.transform.parent.name, Is.EqualTo("Row0"));
            Assert.That(selected.GetComponent<Button>().interactable, Is.True);
        }

        [Test]
        public void Bind_ShowsEquipStateOnlyOnTheButton()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<SignatureAbilityRowView>(
                "Assets/Runtime/Content/UI/Hub/SignatureAbility/SignatureAbilityRow.prefab");
            var row = Object.Instantiate(prefab);
            this.created.Add(row.gameObject);

            row.Bind(new SignatureAbilityRowPresentation
            {
                Id = "arc",
                Title = "Arc",
                IsEquipped = true,
            });

            Assert.That(row.transform.Find("Buy/Label").GetComponent<TMP_Text>().text, Is.EqualTo("Equipped"));
            Assert.That(row.transform.Find("Meta").gameObject.activeSelf, Is.False);

            row.Bind(new SignatureAbilityRowPresentation
            {
                Id = "signature-pulse",
                Title = "Pulse",
                IsEquipped = false,
            });

            Assert.That(row.transform.Find("Buy/Label").GetComponent<TMP_Text>().text, Is.EqualTo("Equip"));
            Assert.That(row.transform.Find("Meta").gameObject.activeSelf, Is.False);
        }

        private SignatureAbilityView CreateView()
        {
            var viewGo = this.Track(new GameObject("SignatureAbilities", typeof(RectTransform), typeof(Canvas), typeof(SignatureAbilityView)));
            var view = viewGo.GetComponent<SignatureAbilityView>();
            var rowsGo = this.Track(new GameObject("Rows", typeof(RectTransform)));
            rowsGo.transform.SetParent(viewGo.transform, false);

            var prefabGo = this.Track(new GameObject("RowPrefab", typeof(RectTransform), typeof(SignatureAbilityRowView)));
            prefabGo.SetActive(false);
            var rowPrefab = prefabGo.GetComponent<SignatureAbilityRowView>();
            var buttonGo = new GameObject("Buy", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(prefabGo.transform, false);
            SetField(rowPrefab, "buyButton", buttonGo.GetComponent<Button>());

            var closeGo = this.Track(new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button)));
            closeGo.transform.SetParent(viewGo.transform, false);

            SetField(view, "root", viewGo);
            SetField(view, "rowsParent", rowsGo.transform);
            SetField(view, "rowPrefab", rowPrefab);
            SetField(view, "closeButton", closeGo.GetComponent<Button>());
            return view;
        }

        private static List<SignatureAbilityRowPresentation> Rows(string equippedId)
        {
            return new List<SignatureAbilityRowPresentation>
            {
                new SignatureAbilityRowPresentation
                {
                    Id = "signature-pulse",
                    Title = "Pulse",
                    IsEquipped = equippedId == "signature-pulse",
                },
                new SignatureAbilityRowPresentation
                {
                    Id = "arc",
                    Title = "Arc",
                    IsEquipped = equippedId == "arc",
                },
            };
        }

        private T Track<T>(T obj)
            where T : Object
        {
            this.created.Add(obj);
            return obj;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }
    }
}
