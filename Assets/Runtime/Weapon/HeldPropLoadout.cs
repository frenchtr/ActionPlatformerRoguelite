using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Meshes this weapon puts in the knight's bone-locked slots.
    /// The swing pipeline stays on the weapon prefab. This only changes what is held.
    /// </summary>
    public sealed class HeldPropLoadout : MonoBehaviour
    {
        [System.Serializable]
        public struct Piece
        {
            [SerializeField]
            private HeldPropSlotId slot;

            [SerializeField]
            private GameObject prefab;

            [SerializeField]
            private Vector3 localPosition;

            [SerializeField]
            private Vector3 localEulerAngles;

            [SerializeField]
            private Vector3 localScale;

            public Piece(
                HeldPropSlotId slot,
                GameObject prefab,
                Vector3 localPosition,
                Vector3 localEulerAngles,
                Vector3 localScale)
            {
                this.slot = slot;
                this.prefab = prefab;
                this.localPosition = localPosition;
                this.localEulerAngles = localEulerAngles;
                this.localScale = localScale;
            }

            public HeldPropSlotId Slot => this.slot;

            public GameObject Prefab => this.prefab;

            public Vector3 LocalPosition => this.localPosition;

            public Vector3 LocalEulerAngles => this.localEulerAngles;

            /// <summary>
            /// An unset scale serializes as zero. The child stays at unit size until a pose sets one.
            /// </summary>
            public Vector3 LocalScale => this.localScale == Vector3.zero ? Vector3.one : this.localScale;
        }

        [SerializeField]
        private Piece[] pieces = System.Array.Empty<Piece>();

        private readonly List<GameObject> spawned = new();

        internal IReadOnlyList<Piece> Pieces => this.pieces ?? System.Array.Empty<Piece>();

        internal void SetPieces(params Piece[] next)
        {
            this.pieces = next ?? System.Array.Empty<Piece>();
        }

        /// <summary>
        /// Clears every managed slot, then parents this loadout's meshes at their local poses.
        /// A slot with no piece is left empty. A missing slot is skipped.
        /// </summary>
        public void Show(Transform player)
        {
            this.Restore();
            if (player == null)
            {
                return;
            }

            var slots = player.GetComponentsInChildren<HeldPropSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    ClearChildren(slots[i].transform);
                }
            }

            var mounted = this.pieces;
            if (mounted != null)
            {
                for (var i = 0; i < mounted.Length; i++)
                {
                    this.Mount(player, slots, mounted[i]);
                }
            }

            player.GetComponent<DamageHitFlash>()?.RefreshRenderers();
        }

        /// <summary>
        /// Destroys the meshes this loadout spawned. Slot transforms stay where they are.
        /// </summary>
        public void Restore()
        {
            for (var i = 0; i < this.spawned.Count; i++)
            {
                DestroyObject(this.spawned[i]);
            }

            this.spawned.Clear();
        }

        private void Mount(Transform player, HeldPropSlot[] slots, Piece piece)
        {
            if (piece.Prefab == null)
            {
                return;
            }

            var slot = FindSlot(slots, piece.Slot);
            if (slot == null)
            {
                Debug.LogWarning($"[HeldPropLoadout] No {piece.Slot} slot on '{player.name}'.", player);
                return;
            }

            var instance = UnityEngine.Object.Instantiate(piece.Prefab, slot.transform, false);
            instance.name = piece.Prefab.name;
            var pieceTransform = instance.transform;
            pieceTransform.localPosition = piece.LocalPosition;
            pieceTransform.localRotation = Quaternion.Euler(piece.LocalEulerAngles);
            pieceTransform.localScale = piece.LocalScale;
            this.spawned.Add(instance);
        }

        private static HeldPropSlot FindSlot(HeldPropSlot[] slots, HeldPropSlotId id)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot != null && slot.Id == id)
                {
                    return slot;
                }
            }

            return null;
        }

        private static void ClearChildren(Transform slot)
        {
            for (var i = slot.childCount - 1; i >= 0; i--)
            {
                DestroyObject(slot.GetChild(i).gameObject);
            }
        }

        private static void DestroyObject(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            target.SetActive(false);
            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
