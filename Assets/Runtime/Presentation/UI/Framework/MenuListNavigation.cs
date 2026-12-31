using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Explicit vertical navigation for a header plus a column of row controls.
    /// Hub equip lists focus the confirmed row and keep that button selectable,
    /// so confirming a row does not push the highlight onto another control.
    /// </summary>
    public static class MenuListNavigation
    {
        public static int FirstIndex<T>(IReadOnlyList<T> items, Func<T, bool> match)
        {
            if (items == null || match == null)
            {
                return -1;
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (match(items[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        public static void WireVertical<T>(IReadOnlyList<T> rows, Selectable header)
            where T : Selectable
        {
            if (rows == null || rows.Count == 0)
            {
                if (header != null)
                {
                    header.navigation = new Navigation { mode = Navigation.Mode.None };
                }

                return;
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null)
                {
                    continue;
                }

                row.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? rows[i - 1] : header,
                    selectOnDown = i < rows.Count - 1 ? rows[i + 1] : null,
                };
            }

            if (header != null)
            {
                header.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnDown = rows[0],
                };
            }
        }

        public static void Focus<T>(Selectable preferred, IReadOnlyList<T> rows, Selectable header)
            where T : Selectable
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            }

            if (eventSystem == null)
            {
                return;
            }

            if (IsFocusable(preferred))
            {
                eventSystem.SetSelectedGameObject(preferred.gameObject);
                return;
            }

            if (rows != null)
            {
                for (var i = 0; i < rows.Count; i++)
                {
                    if (IsFocusable(rows[i]))
                    {
                        eventSystem.SetSelectedGameObject(rows[i].gameObject);
                        return;
                    }
                }
            }

            if (IsFocusable(header))
            {
                eventSystem.SetSelectedGameObject(header.gameObject);
            }
        }

        private static bool IsFocusable(Selectable selectable)
        {
            return selectable != null
                && selectable.IsInteractable()
                && selectable.gameObject.activeInHierarchy;
        }
    }
}
