using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class CustomScrollViewTests
    {
        [Test]
        public void DragHandlers_DoNotMoveContent()
        {
            var root = new GameObject("Scroll", typeof(RectTransform), typeof(CustomScrollView));
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(root.transform, false);
            var scroll = root.GetComponent<CustomScrollView>();
            scroll.content = content.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;

            var before = scroll.content.anchoredPosition;
            var eventData = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = Vector2.zero,
                pointerDrag = scroll.gameObject,
            };

            scroll.OnInitializePotentialDrag(eventData);
            Assert.IsNull(eventData.pointerDrag);

            eventData.pointerDrag = scroll.gameObject;
            scroll.OnBeginDrag(eventData);
            eventData.delta = new Vector2(0f, -40f);
            scroll.OnDrag(eventData);
            scroll.OnEndDrag(eventData);

            Assert.AreEqual(before, scroll.content.anchoredPosition);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void OnInitializePotentialDrag_ClearsPointerDrag()
        {
            var root = new GameObject("Scroll", typeof(RectTransform), typeof(CustomScrollView));
            var scroll = root.GetComponent<CustomScrollView>();
            var eventData = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pointerDrag = scroll.gameObject,
            };

            scroll.OnInitializePotentialDrag(eventData);

            Assert.IsNull(eventData.pointerDrag);
            Object.DestroyImmediate(root);
        }
    }
}
