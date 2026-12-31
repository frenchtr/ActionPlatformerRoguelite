using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// ScrollRect that scrolls via mouse wheel and scrollbars only — pointer drag is ignored.
    /// </summary>
    /// <remarks>
    /// Stock ScrollRect still registers as the drag handler for presses on its children.
    /// Once the pointer moves past the drag threshold, the EventSystem cancels the child
    /// Button click even if drag methods are no-ops. Clearing <c>pointerDrag</c> here
    /// opts out of that drag so clicks reach Buy/other controls.
    /// </remarks>
    public sealed class CustomScrollView : ScrollRect
    {
        public override void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.pointerDrag = null;
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
        }

        public override void OnDrag(PointerEventData eventData)
        {
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
        }
    }
}
