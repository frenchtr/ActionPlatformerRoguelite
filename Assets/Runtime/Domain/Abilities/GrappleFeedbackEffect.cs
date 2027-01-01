using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Shows the Grapple hook: a tether from the owner to the hooked enemy while the pull
    /// lasts, and a short line that shoots forward and retracts when the cast misses.
    /// </summary>
    public sealed class GrappleFeedbackEffect : MonoBehaviour, IAbilityEffect, IAbilityTickable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Color tetherColor = new(0.95f, 0.82f, 0.35f, 1f);

        [SerializeField]
        private float tetherThickness = 0.09f;

        [SerializeField]
        private float ownerAnchorHeight = 1f;

        [SerializeField]
        private float targetAnchorHeight = 0.7f;

        [SerializeField]
        private float missReach = 2.4f;

        [SerializeField]
        private float missRetractDuration = 0.2f;

        private GrappleDelivery delivery;
        private Transform owner;
        private GameObject tether;
        private Material tetherMaterial;
        private GameObject missShot;
        private Material missShotMaterial;

        public Color TetherColor
        {
            get => this.tetherColor;
            set => this.tetherColor = value;
        }

        public float MissReach
        {
            get => this.missReach;
            set => this.missReach = Mathf.Max(0.1f, value);
        }

        public bool IsTetherVisible => this.tether != null;

        public void Apply(AbilityContext context)
        {
            if (context == null)
            {
                return;
            }

            this.ResolveDelivery();
            if (this.delivery != null && this.delivery.IsPulling)
            {
                this.owner = context.Owner != null ? context.Owner.transform : null;
                this.ClearMissShot();
                this.UpdateTether();
                return;
            }

            this.ClearTether();
            if (context.Targets == null || context.Targets.Count == 0)
            {
                this.PlayMissShot(context);
            }
        }

        public void Tick(float deltaTime)
        {
            this.ResolveDelivery();
            if (this.tether == null)
            {
                return;
            }

            if (this.delivery == null || !this.delivery.IsPulling)
            {
                this.ClearTether();
                return;
            }

            this.UpdateTether();
        }

        private void OnDisable()
        {
            this.ClearTether();
            this.ClearMissShot();
        }

        private void ResolveDelivery()
        {
            if (this.delivery == null)
            {
                this.delivery = this.GetComponent<GrappleDelivery>();
            }
        }

        private void UpdateTether()
        {
            if (this.owner == null || this.delivery == null)
            {
                this.ClearTether();
                return;
            }

            var from = this.owner.position + new Vector3(0f, this.ownerAnchorHeight, 0f);
            var to = this.delivery.HookedPosition + new Vector3(0f, this.targetAnchorHeight, 0f);
            to.z = from.z;
            if (this.tether == null)
            {
                this.tetherMaterial = CreateMaterial(this.tetherColor);
                this.tether = CreateLine("GrappleTether", this.tetherMaterial);
            }

            PlaceLine(this.tether, from, to, this.tetherThickness);
        }

        private void ClearTether()
        {
            if (this.tether != null)
            {
                Tween.StopAll(this.tether.transform);
                Destroy(this.tether);
            }

            if (this.tetherMaterial != null)
            {
                Destroy(this.tetherMaterial);
            }

            this.tether = null;
            this.tetherMaterial = null;
        }

        private void PlayMissShot(AbilityContext context)
        {
            this.ClearMissShot();
            if (context.Owner == null)
            {
                return;
            }

            var facing = context.AimData.Direction.x < 0f ? -1f : 1f;
            var from = context.Owner.transform.position + new Vector3(0f, this.ownerAnchorHeight, 0f);
            var to = from + new Vector3(facing * Mathf.Max(0.1f, this.missReach), 0f, 0f);
            this.missShotMaterial = CreateMaterial(this.tetherColor);
            var line = CreateLine("GrappleMissShot", this.missShotMaterial);
            PlaceLine(line, from, to, this.tetherThickness);
            this.missShot = line;

            var material = this.missShotMaterial;
            var retracted = new Vector3(0.05f, this.tetherThickness, this.tetherThickness);
            Tween.Scale(line.transform, retracted, Mathf.Max(0.05f, this.missRetractDuration), Ease.InCubic)
                .OnComplete(() =>
                {
                    if (this.missShot == line)
                    {
                        this.missShot = null;
                        this.missShotMaterial = null;
                    }

                    if (line != null)
                    {
                        Destroy(line);
                    }

                    if (material != null)
                    {
                        Destroy(material);
                    }
                });
        }

        private void ClearMissShot()
        {
            if (this.missShot != null)
            {
                Tween.StopAll(this.missShot.transform);
                Destroy(this.missShot);
            }

            if (this.missShotMaterial != null)
            {
                Destroy(this.missShotMaterial);
            }

            this.missShot = null;
            this.missShotMaterial = null;
        }

        private static GameObject CreateLine(string name, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            return go;
        }

        private static void PlaceLine(GameObject line, Vector3 from, Vector3 to, float thickness)
        {
            var delta = to - from;
            var length = delta.magnitude;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            line.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.Euler(0f, 0f, angle));
            line.transform.localScale = new Vector3(Mathf.Max(0.05f, length), Mathf.Max(0.01f, thickness), Mathf.Max(0.01f, thickness));
        }

        private static Material CreateMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader);
            var opaque = color;
            opaque.a = 1f;
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, opaque);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, opaque);
            }

            material.color = opaque;
            return material;
        }
    }
}
