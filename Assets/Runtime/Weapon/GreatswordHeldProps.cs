using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Hides the straight sword and shield, and parents the greatsword mesh under WeaponSlot.
    /// The slot transforms stay where they are. The shield lives under ArmorSlot.
    /// </summary>
    public sealed class GreatswordHeldProps : MonoBehaviour, IEquippedWeaponPresentation
    {
        [SerializeField]
        private GameObject meshPrefab;

        private readonly List<HiddenChild> hiddenChildren = new();
        private GameObject spawned;

        public void Show(Transform player)
        {
            this.Restore();
            if (player == null)
            {
                return;
            }

            var weaponSlot = FindNamed(player, "WeaponSlot");
            var armorSlot = FindNamed(player, "ArmorSlot");
            this.HideChildren(weaponSlot);
            this.HideChildren(armorSlot);
            if (weaponSlot == null || this.meshPrefab == null)
            {
                if (this.meshPrefab == null)
                {
                    Debug.LogWarning("[GreatswordHeldProps] No greatsword mesh assigned.", this);
                }

                return;
            }

            this.spawned = Object.Instantiate(this.meshPrefab, weaponSlot, false);
            this.spawned.name = this.meshPrefab.name;
        }

        public void Restore()
        {
            this.DestroySpawned();
            for (var i = 0; i < this.hiddenChildren.Count; i++)
            {
                var hidden = this.hiddenChildren[i];
                if (hidden.Target != null)
                {
                    hidden.Target.SetActive(hidden.WasActive);
                }
            }

            this.hiddenChildren.Clear();
        }

        private void HideChildren(Transform slot)
        {
            if (slot == null)
            {
                return;
            }

            for (var i = 0; i < slot.childCount; i++)
            {
                var child = slot.GetChild(i).gameObject;
                this.hiddenChildren.Add(new HiddenChild(child, child.activeSelf));
                child.SetActive(false);
            }
        }

        private void DestroySpawned()
        {
            if (this.spawned == null)
            {
                return;
            }

            var target = this.spawned;
            this.spawned = null;
            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root == null)
            {
                return null;
            }

            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindNamed(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private readonly struct HiddenChild
        {
            public HiddenChild(GameObject target, bool wasActive)
            {
                this.Target = target;
                this.WasActive = wasActive;
            }

            public GameObject Target { get; }

            public bool WasActive { get; }
        }
    }
}
