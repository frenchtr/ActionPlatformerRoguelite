using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    /// <summary>
    /// Stamps the posed body and gripped meshes during a dash or backstep and fades them
    /// with the hologram material. Ghosts stay in world space and do not move
    /// or collide.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public class DashAfterimage : MonoBehaviour
    {
        public const string OpacityProperty = "_Opacity";

        [SerializeField]
        private Material hologram;

        [SerializeField]
        private float sampleInterval = 0.04f;

        [SerializeField]
        private float fadeDuration = 0.2f;

        private readonly List<Ghost> active = new();

        private readonly Stack<Ghost> pool = new();

        private DashModule dash;

        private BackstepModule backstep;

        private float sampleTimer;

        private bool wasHopping;

        public Material Hologram
        {
            get => this.hologram;
            set => this.hologram = value;
        }

        public float SampleInterval
        {
            get => this.sampleInterval;
            set => this.sampleInterval = Mathf.Max(0.001f, value);
        }

        public float FadeDuration
        {
            get => this.fadeDuration;
            set => this.fadeDuration = Mathf.Max(0.01f, value);
        }

        public int ActiveCount => this.active.Count;

        public MeshRenderer ActiveRenderer(int index)
        {
            return this.active[index].Renderer;
        }

        private void Awake()
        {
            if (this.dash == null)
            {
                this.dash = this.GetComponent<DashModule>();
            }

            if (this.backstep == null)
            {
                this.backstep = this.GetComponent<BackstepModule>();
            }
        }

        private void LateUpdate()
        {
            this.Tick(UnityEngine.Time.deltaTime);
        }

        private void OnDisable()
        {
            this.ReleaseAll();
            this.wasHopping = false;
            this.sampleTimer = 0f;
        }

        private void OnDestroy()
        {
            this.DestroyPooled();
        }

        public void Tick(float deltaTime)
        {
            if (this.dash == null)
            {
                this.dash = this.GetComponent<DashModule>();
            }

            if (this.backstep == null)
            {
                this.backstep = this.GetComponent<BackstepModule>();
            }

            var hopping = (this.dash != null && this.dash.IsDashing)
                || (this.backstep != null && this.backstep.IsBackstepping);
            if (hopping)
            {
                this.Sample(deltaTime);
            }

            this.wasHopping = hopping;
            this.Fade(Mathf.Max(0f, deltaTime));
        }

        private void Sample(float deltaTime)
        {
            if (!this.wasHopping)
            {
                this.Stamp();
                this.sampleTimer = 0f;
            }

            this.sampleTimer += deltaTime;
            var interval = Mathf.Max(0.001f, this.sampleInterval);
            while (this.sampleTimer >= interval)
            {
                this.sampleTimer -= interval;
                this.Stamp();
            }
        }

        private void Stamp()
        {
            if (this.hologram == null)
            {
                return;
            }

            var skinned = this.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            for (var i = 0; i < skinned.Length; i++)
            {
                var source = skinned[i];
                if (!this.CanStamp(source) || source.sharedMesh == null)
                {
                    continue;
                }

                var ghost = this.Rent();
                var baked = new Mesh { name = "DashAfterimage" };
                source.BakeMesh(baked);
                ghost.Filter.sharedMesh = baked;
                ghost.OwnsMesh = true;
                this.Place(ghost.Transform, source.transform);
                this.Show(ghost);
            }

            var meshes = this.GetComponentsInChildren<MeshRenderer>(false);
            for (var i = 0; i < meshes.Length; i++)
            {
                var source = meshes[i];
                var filter = source.GetComponent<MeshFilter>();
                if (!this.CanStamp(source) || filter == null || filter.sharedMesh == null)
                {
                    continue;
                }

                var ghost = this.Rent();
                ghost.Filter.sharedMesh = filter.sharedMesh;
                ghost.OwnsMesh = false;
                this.Place(ghost.Transform, source.transform);
                this.Show(ghost);
            }
        }

        private bool CanStamp(Renderer source)
        {
            return source != null
                && source.enabled
                && source.gameObject.activeInHierarchy;
        }

        private void Place(Transform ghost, Transform source)
        {
            ghost.SetPositionAndRotation(source.position, source.rotation);
            ghost.localScale = source.lossyScale;
        }

        private void Show(Ghost ghost)
        {
            ghost.Age = 0f;
            ghost.Renderer.sharedMaterial = this.hologram;
            ghost.Renderer.shadowCastingMode = ShadowCastingMode.Off;
            ghost.Renderer.receiveShadows = false;
            this.ApplyOpacity(ghost, 1f);
            ghost.GameObject.SetActive(true);
            this.active.Add(ghost);
        }

        private void Fade(float deltaTime)
        {
            var duration = Mathf.Max(0.01f, this.fadeDuration);
            for (var i = this.active.Count - 1; i >= 0; i--)
            {
                var ghost = this.active[i];
                ghost.Age += deltaTime;
                if (ghost.Age >= duration)
                {
                    this.Return(ghost);
                    this.active.RemoveAt(i);
                    continue;
                }

                this.ApplyOpacity(ghost, 1f - (ghost.Age / duration));
            }
        }

        private void ApplyOpacity(Ghost ghost, float opacity)
        {
            ghost.Renderer.GetPropertyBlock(ghost.Block);
            ghost.Block.SetFloat(OpacityProperty, opacity);
            ghost.Renderer.SetPropertyBlock(ghost.Block);
        }

        private Ghost Rent()
        {
            if (this.pool.Count > 0)
            {
                return this.pool.Pop();
            }

            var go = new GameObject("DashAfterimage");
            go.hideFlags = HideFlags.HideAndDontSave;
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            return new Ghost(go, go.transform, filter, renderer);
        }

        private void Return(Ghost ghost)
        {
            if (ghost.OwnsMesh && ghost.Filter.sharedMesh != null)
            {
                var baked = ghost.Filter.sharedMesh;
                ghost.Filter.sharedMesh = null;
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(baked);
                }
                else
                {
                    DestroyImmediate(baked);
                }
            }
            else
            {
                ghost.Filter.sharedMesh = null;
            }

            ghost.OwnsMesh = false;
            ghost.GameObject.SetActive(false);
            this.pool.Push(ghost);
        }

        private void ReleaseAll()
        {
            for (var i = this.active.Count - 1; i >= 0; i--)
            {
                this.Return(this.active[i]);
            }

            this.active.Clear();
        }

        private void DestroyPooled()
        {
            this.ReleaseAll();
            while (this.pool.Count > 0)
            {
                var ghost = this.pool.Pop();
                if (ghost.GameObject != null)
                {
                    if (UnityEngine.Application.isPlaying)
                    {
                        Destroy(ghost.GameObject);
                    }
                    else
                    {
                        DestroyImmediate(ghost.GameObject);
                    }
                }
            }
        }

        private sealed class Ghost
        {
            public Ghost(GameObject gameObject, Transform transform, MeshFilter filter, MeshRenderer renderer)
            {
                this.GameObject = gameObject;
                this.Transform = transform;
                this.Filter = filter;
                this.Renderer = renderer;
                this.Block = new MaterialPropertyBlock();
            }

            public GameObject GameObject { get; }

            public Transform Transform { get; }

            public MeshFilter Filter { get; }

            public MeshRenderer Renderer { get; }

            public MaterialPropertyBlock Block { get; }

            public float Age { get; set; }

            public bool OwnsMesh { get; set; }
        }
    }
}
