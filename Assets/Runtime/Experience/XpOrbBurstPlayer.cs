using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
    /// <summary>
    /// World-space pop at a kill. Motes are read once and cleared so the HUD flight can take over.
    /// Assign <see cref="motes"/> and <see cref="sparks"/> to author the burst in the particle editor.
    /// When they are empty, a default burst is built at runtime.
    /// </summary>
    public sealed class XpOrbBurstPlayer : MonoBehaviour
    {
        [SerializeField]
        private ParticleSystem motes;

        [SerializeField]
        private ParticleSystem sparks;

        [SerializeField]
        private float hopSeconds = 0.2f;

        [SerializeField]
        private float sparkLifetime = 0.45f;

        private readonly List<Vector3> positions = new();
        private ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[16];
        private Tween hop;
        private Tween recycle;
        private int token;
        private static Texture2D texture;
        private static Material sharedMaterial;

        public bool Available { get; set; } = true;

        public void Play(Vector3 origin, int moteCount, Action<IReadOnlyList<Vector3>> onHandoff)
        {
            this.token++;
            var playToken = this.token;
            this.Available = false;
            this.EnsureSystems();
            this.transform.SetPositionAndRotation(origin, Quaternion.identity);
            this.StopHop();
            this.motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            this.sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            this.sparks.Play();
            this.motes.Play();
            this.motes.Emit(Mathf.Max(1, moteCount));

            this.hop = Tween.Delay(this.hopSeconds, () => this.FinishHop(playToken, onHandoff));
        }

        public void Cancel()
        {
            this.token++;
            this.StopHop();
            if (this.motes != null)
            {
                this.motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (this.sparks != null)
            {
                this.sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            this.Available = true;
        }

        private void OnDestroy()
        {
            this.StopHop();
        }

        private void FinishHop(int playToken, Action<IReadOnlyList<Vector3>> onHandoff)
        {
            if (playToken != this.token || onHandoff == null)
            {
                return;
            }

            this.positions.Clear();
            this.ReadMotes(this.positions);
            if (this.motes != null)
            {
                this.motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            onHandoff.Invoke(this.positions);
            this.recycle = Tween.Delay(this.sparkLifetime, () =>
            {
                if (playToken != this.token)
                {
                    return;
                }

                if (this.sparks != null)
                {
                    this.sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                this.Available = true;
            });
        }

        private void ReadMotes(List<Vector3> into)
        {
            if (this.motes == null)
            {
                return;
            }

            var count = this.motes.particleCount;
            if (count <= 0)
            {
                return;
            }

            if (this.buffer.Length < count)
            {
                this.buffer = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(count)];
            }

            var written = this.motes.GetParticles(this.buffer);
            for (var i = 0; i < written; i++)
            {
                into.Add(WorldPosition(this.motes, this.buffer[i]));
            }
        }

        private void StopHop()
        {
            if (this.hop.isAlive)
            {
                this.hop.Stop();
            }

            if (this.recycle.isAlive)
            {
                this.recycle.Stop();
            }
        }

        private void EnsureSystems()
        {
            if (this.motes != null && this.sparks != null)
            {
                return;
            }

            var material = SharedMaterial(Texture());
            if (this.motes == null)
            {
                this.motes = this.CreateSystem(
                    "Motes",
                    material,
                    lifetime: 1.2f,
                    speed: new ParticleSystem.MinMaxCurve(0.6f, 1.6f),
                    size: new ParticleSystem.MinMaxCurve(0.45f, 0.7f),
                    gravity: -0.45f,
                    radius: 0.2f,
                    bursts: 0);
            }

            if (this.sparks == null)
            {
                this.sparks = this.CreateSystem(
                    "Sparks",
                    material,
                    lifetime: this.sparkLifetime,
                    speed: new ParticleSystem.MinMaxCurve(1.4f, 3.2f),
                    size: new ParticleSystem.MinMaxCurve(0.12f, 0.22f),
                    gravity: 0.35f,
                    radius: 0.12f,
                    bursts: 14);
            }
        }

        private ParticleSystem CreateSystem(
            string label,
            Material material,
            float lifetime,
            ParticleSystem.MinMaxCurve speed,
            ParticleSystem.MinMaxCurve size,
            float gravity,
            float radius,
            int bursts)
        {
            var child = new GameObject(label);
            child.transform.SetParent(this.transform, false);
            var system = child.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = 32;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.gravityModifier = gravity;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.72f, 0.22f, 1f),
                new Color(1f, 0.95f, 0.75f, 1f));

            var emission = system.emission;
            emission.rateOverTime = 0f;
            if (bursts > 0)
            {
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)bursts) });
            }
            else
            {
                emission.SetBursts(System.Array.Empty<ParticleSystem.Burst>());
            }

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(0f, 1f),
                });
            color.color = gradient;

            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = -2f;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        private static Texture2D Texture()
        {
            if (texture != null)
            {
                return texture;
            }

            const int size = 32;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "XpOrbParticle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var radius = center;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / radius;
                    var dy = (y - center) / radius;
                    var distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                    var alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.45f, 1f, distance));
                    pixels[(y * size) + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Material SharedMaterial(Texture texture)
        {
            if (sharedMaterial != null)
            {
                return sharedMaterial;
            }

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Particles/Standard Unlit");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            sharedMaterial = new Material(shader)
            {
                name = "XpOrbParticles",
                renderQueue = (int)RenderQueue.Transparent,
            };

            if (sharedMaterial.HasProperty("_BaseColor"))
            {
                sharedMaterial.SetColor("_BaseColor", Color.white);
            }

            if (sharedMaterial.HasProperty("_BaseMap"))
            {
                sharedMaterial.SetTexture("_BaseMap", texture);
            }

            if (sharedMaterial.HasProperty("_MainTex"))
            {
                sharedMaterial.SetTexture("_MainTex", texture);
            }

            if (sharedMaterial.HasProperty("_Surface"))
            {
                sharedMaterial.SetFloat("_Surface", 1f);
            }

            if (sharedMaterial.HasProperty("_Blend"))
            {
                sharedMaterial.SetFloat("_Blend", 0f);
            }

            if (sharedMaterial.HasProperty("_SrcBlend"))
            {
                sharedMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            }

            if (sharedMaterial.HasProperty("_DstBlend"))
            {
                sharedMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            }

            if (sharedMaterial.HasProperty("_ZWrite"))
            {
                sharedMaterial.SetFloat("_ZWrite", 0f);
            }

            sharedMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            sharedMaterial.DisableKeyword("_ALPHATEST_ON");
            sharedMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            return sharedMaterial;
        }

        private static Vector3 WorldPosition(ParticleSystem system, ParticleSystem.Particle particle)
        {
            var space = system.main.simulationSpace;
            if (space == ParticleSystemSimulationSpace.Local)
            {
                return system.transform.TransformPoint(particle.position);
            }

            if (space == ParticleSystemSimulationSpace.Custom && system.main.customSimulationSpace != null)
            {
                return system.main.customSimulationSpace.TransformPoint(particle.position);
            }

            return particle.position;
        }
    }
}
