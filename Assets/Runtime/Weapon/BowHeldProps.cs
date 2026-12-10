using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Replaces the sword under WeaponSlot and the shield under the shield slot
    /// with the bow mesh. The slot transforms stay as they are; only their child models change.
    /// There is no ShieldSlot on the player; the shield is parented to ArmorSlot (Hand_L).
    /// </summary>
    public sealed class BowHeldProps : MonoBehaviour
    {
        [SerializeField]
        private Mesh bowMesh;

        private readonly List<GameObject> hidden = new();

        private readonly List<GameObject> spawned = new();

        public Mesh Mesh
        {
            get => this.bowMesh;
            set => this.bowMesh = value;
        }

        public int HiddenCount => this.hidden.Count;

        public int SpawnedCount => this.spawned.Count;

        public void Show(Transform player)
        {
            this.Restore();
            if (player == null || this.bowMesh == null)
            {
                return;
            }

            var weaponSlot = FindSlot(player, "WeaponSlot");
            var shieldSlot = FindSlot(player, "ShieldSlot") ?? FindSlot(player, "ArmorSlot");
            this.HideModels(weaponSlot);
            this.HideModels(shieldSlot);
            this.Spawn(weaponSlot);
            if (shieldSlot != null && shieldSlot != weaponSlot)
            {
                this.Spawn(shieldSlot);
            }
        }

        public void Restore()
        {
            for (var i = 0; i < this.spawned.Count; i++)
            {
                if (this.spawned[i] != null)
                {
                    DestroyObject(this.spawned[i]);
                }
            }

            this.spawned.Clear();
            for (var i = 0; i < this.hidden.Count; i++)
            {
                if (this.hidden[i] != null)
                {
                    this.hidden[i].SetActive(true);
                }
            }

            this.hidden.Clear();
        }

        private void OnDestroy()
        {
            this.Restore();
        }

        private void HideModels(Transform slot)
        {
            if (slot == null)
            {
                return;
            }

            for (var i = 0; i < slot.childCount; i++)
            {
                var child = slot.GetChild(i).gameObject;
                if (!child.activeSelf || child.name == "Bow")
                {
                    continue;
                }

                child.SetActive(false);
                this.hidden.Add(child);
            }
        }

        private void Spawn(Transform slot)
        {
            if (slot == null)
            {
                return;
            }

            var go = new GameObject("Bow");
            go.transform.SetParent(slot, false);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);
            go.transform.localPosition = new Vector3(-0.261f, -0.598f, -0.096f);
            go.AddComponent<MeshFilter>().sharedMesh = this.bowMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                renderer.sharedMaterial = new Material(shader)
                {
                    color = new Color(0.45f, 0.28f, 0.14f),
                };
            }

            this.spawned.Add(go);
        }

        private static Transform FindSlot(Transform root, string slotName)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == slotName)
                {
                    return transforms[i];
                }
            }

            return null;
        }

        private static void DestroyObject(Object target)
        {
            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
