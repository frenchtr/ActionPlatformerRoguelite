using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Wieldables this weapon puts in the knight's hands.
    /// The swing pipeline stays on the weapon prefab. This only changes what is held.
    /// </summary>
    public sealed class HeldPropLoadout : MonoBehaviour
    {
        [System.Serializable]
        public struct Piece
        {
            [SerializeField]
            private GameObject prefab;

            public Piece(GameObject prefab)
            {
                this.prefab = prefab;
            }

            public GameObject Prefab => this.prefab;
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
        /// Clears every hand, then parents each wieldable under its grip at identity.
        /// A both-handed object keeps the other hand empty. A missing hand or grip is skipped.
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
                    ClearSlot(slots[i]);
                }
            }

            var mounted = this.pieces;
            var reservesBoth = false;
            var reservedMount = HandSide.Right;
            if (mounted != null)
            {
                for (var i = 0; i < mounted.Length; i++)
                {
                    if (this.Mount(player, slots, mounted[i], out var wieldable))
                    {
                        if (wieldable.Hands == WieldHands.Both)
                        {
                            reservesBoth = true;
                            reservedMount = wieldable.MountHand;
                        }
                    }
                }
            }

            if (reservesBoth)
            {
                for (var i = 0; i < slots.Length; i++)
                {
                    if (slots[i] != null && slots[i].Hand != reservedMount)
                    {
                        ClearSlot(slots[i]);
                    }
                }
            }

            player.GetComponent<DamageHitFlash>()?.RefreshRenderers();
        }

        /// <summary>
        /// Destroys the meshes this loadout spawned. Grip transforms stay where they are.
        /// </summary>
        public void Restore()
        {
            for (var i = 0; i < this.spawned.Count; i++)
            {
                DestroyObject(this.spawned[i]);
            }

            this.spawned.Clear();
        }

        private bool Mount(Transform player, HeldPropSlot[] slots, Piece piece, out Wieldable wieldable)
        {
            wieldable = null;
            if (piece.Prefab == null)
            {
                return false;
            }

            wieldable = piece.Prefab.GetComponent<Wieldable>();
            if (wieldable == null)
            {
                Debug.LogWarning($"[HeldPropLoadout] '{piece.Prefab.name}' has no Wieldable.", piece.Prefab);
                return false;
            }

            var slot = FindSlot(slots, wieldable.MountHand);
            if (slot == null)
            {
                Debug.LogWarning($"[HeldPropLoadout] No {wieldable.MountHand} hand on '{player.name}'.", player);
                return false;
            }

            var grip = slot.FindGrip(wieldable.Grip);
            if (grip == null)
            {
                Debug.LogWarning(
                    $"[HeldPropLoadout] No {wieldable.Grip} grip on the {wieldable.MountHand} hand of '{player.name}'.",
                    player);
                return false;
            }

            var instance = UnityEngine.Object.Instantiate(piece.Prefab, grip.transform, false);
            instance.name = piece.Prefab.name;
            var pieceTransform = instance.transform;
            pieceTransform.localPosition = Vector3.zero;
            pieceTransform.localRotation = Quaternion.identity;
            pieceTransform.localScale = Vector3.one;
            this.spawned.Add(instance);
            return true;
        }

        private static HeldPropSlot FindSlot(HeldPropSlot[] slots, HandSide hand)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot != null && slot.Hand == hand)
                {
                    return slot;
                }
            }

            return null;
        }

        private static void ClearSlot(HeldPropSlot slot)
        {
            var hand = slot.transform;
            for (var i = hand.childCount - 1; i >= 0; i--)
            {
                var child = hand.GetChild(i);
                if (child.GetComponent<HandGrip>() != null)
                {
                    ClearChildren(child);
                }
                else
                {
                    DestroyObject(child.gameObject);
                }
            }
        }

        private static void ClearChildren(Transform grip)
        {
            for (var i = grip.childCount - 1; i >= 0; i--)
            {
                DestroyObject(grip.GetChild(i).gameObject);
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
