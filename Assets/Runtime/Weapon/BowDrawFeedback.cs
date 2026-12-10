using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Thin marker along facing. Its length is the distance the current charge would travel.
    /// </summary>
    public sealed class BowDrawFeedback : MonoBehaviour
    {
        private Transform marker;

        public bool IsShowing => this.marker != null && this.marker.gameObject.activeSelf;

        public float ShownLength => this.marker != null && this.marker.gameObject.activeSelf
            ? this.marker.localScale.x
            : 0f;

        public void Present(int facingSign)
        {
            var trigger = this.GetComponent<ChargeOnHoldTrigger>();
            var shot = this.GetComponent<BowShot>();
            if (trigger == null || shot == null || !trigger.IsHolding)
            {
                this.Hide();
                return;
            }

            this.EnsureMarker();
            var range = Mathf.Lerp(shot.MinSpeed, shot.MaxSpeed, trigger.ChargeLevel) * shot.Lifetime;
            var length = Mathf.Max(0.05f, range);
            var sign = facingSign < 0 ? -1f : 1f;
            this.marker.localScale = new Vector3(length, 0.06f, 0.06f);
            this.marker.localPosition = new Vector3(sign * length * 0.5f, 1f, 0f);
            this.marker.gameObject.SetActive(true);
        }

        private void Hide()
        {
            if (this.marker != null)
            {
                this.marker.gameObject.SetActive(false);
            }
        }

        private void EnsureMarker()
        {
            if (this.marker != null)
            {
                return;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Draw";
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(collider);
                }
                else
                {
                    DestroyImmediate(collider);
                }
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && shader != null)
            {
                renderer.sharedMaterial = new Material(shader)
                {
                    color = new Color(0.95f, 0.86f, 0.45f, 0.85f),
                };
            }

            go.transform.SetParent(this.transform, false);
            this.marker = go.transform;
        }
    }
}
