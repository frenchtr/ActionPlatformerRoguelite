using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class DashAfterimageTests
    {
        private GameObject go;
        private DashModule dash;
        private DashAfterimage afterimage;
        private Mesh bodyMesh;
        private Mesh weaponMesh;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject(nameof(DashAfterimageTests));
            this.dash = this.go.AddComponent<DashModule>();
            this.dash.Duration = 0.12f;
            this.dash.Cooldown = 0.35f;
            this.dash.InvulnerabilityDuration = 0f;
            this.afterimage = this.go.AddComponent<DashAfterimage>();

            var shader = Shader.Find("ActionPlatformerRoguelite/DashHologram");
            Assert.That(shader, Is.Not.Null);
            this.afterimage.Hologram = new Material(shader);
            this.afterimage.SampleInterval = 0.04f;
            this.afterimage.FadeDuration = 0.2f;

            this.bodyMesh = TriangleMesh("Body");
            var bone = new GameObject("Bone").transform;
            bone.SetParent(this.go.transform, false);
            var weights = new BoneWeight[3];
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i].boneIndex0 = 0;
                weights[i].weight0 = 1f;
            }

            this.bodyMesh.boneWeights = weights;
            this.bodyMesh.bindposes = new[] { Matrix4x4.identity };
            var skinned = this.go.AddComponent<SkinnedMeshRenderer>();
            skinned.sharedMesh = this.bodyMesh;
            skinned.bones = new[] { bone };
            skinned.rootBone = bone;

            this.weaponMesh = TriangleMesh("Weapon");
            var weapon = new GameObject("Weapon");
            weapon.transform.SetParent(this.go.transform, false);
            weapon.transform.localPosition = new Vector3(0.4f, 1f, 0f);
            weapon.AddComponent<MeshFilter>().sharedMesh = this.weaponMesh;
            weapon.AddComponent<MeshRenderer>();
        }

        [TearDown]
        public void TearDown()
        {
            if (this.go != null)
            {
                Object.DestroyImmediate(this.go);
            }

            if (this.bodyMesh != null)
            {
                Object.DestroyImmediate(this.bodyMesh);
            }

            if (this.weaponMesh != null)
            {
                Object.DestroyImmediate(this.weaponMesh);
            }
        }

        [Test]
        public void Dash_StampsHologramMeshes_ThenReleasesThemAfterTheFade()
        {
            this.StartDash();
            this.afterimage.Tick(0.001f);

            Assert.That(this.afterimage.ActiveCount, Is.EqualTo(2));

            var sawBody = false;
            var sawWeapon = false;
            for (var i = 0; i < this.afterimage.ActiveCount; i++)
            {
                var renderer = this.afterimage.ActiveRenderer(i);
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("ActionPlatformerRoguelite/DashHologram"));
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(renderer.GetComponent<Collider>(), Is.Null);
                Assert.That(mesh, Is.Not.Null);
                Assert.That(mesh.vertexCount, Is.GreaterThan(0));
                Assert.That(renderer.transform.parent, Is.Null);

                if (mesh == this.weaponMesh)
                {
                    sawWeapon = true;
                    Assert.That(renderer.transform.position.x, Is.EqualTo(0.4f).Within(0.001f));
                }
                else
                {
                    sawBody = true;
                    Assert.That(mesh, Is.Not.SameAs(this.bodyMesh));
                }
            }

            Assert.That(sawBody, Is.True);
            Assert.That(sawWeapon, Is.True);

            this.EndDash();
            this.afterimage.Tick(0.2f);

            Assert.That(this.dash.IsDashing, Is.False);
            Assert.That(this.afterimage.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void Backstep_StampsHologramMeshes()
        {
            var backstep = this.go.AddComponent<BackstepModule>();
            backstep.Duration = 0.08f;
            backstep.Cooldown = 0.45f;
            backstep.InvulnerabilityDuration = 0f;

            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { BackstepDown = true },
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = 0.016f,
                FacingSign = 1,
            };
            var velocity = Vector3.zero;
            backstep.ContributeVelocity(context, ref velocity);
            Assert.That(backstep.IsBackstepping, Is.True);

            this.afterimage.Tick(0.001f);

            Assert.That(this.afterimage.ActiveCount, Is.EqualTo(2));
        }

        private void StartDash()
        {
            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { DashDown = true },
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = 0.016f,
                FacingSign = 1,
            };
            var velocity = Vector3.zero;
            this.dash.ContributeVelocity(context, ref velocity);
            Assert.That(this.dash.IsDashing, Is.True);
        }

        private void EndDash()
        {
            var context = new CharacterSimulationContext
            {
                Command = default,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                DeltaTime = this.dash.Duration,
                FacingSign = 1,
            };
            this.dash.AfterUpdate(context);
        }

        private static Mesh TriangleMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 1f, 0f),
                new Vector3(1f, 0f, 0f),
            };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back };
            mesh.triangles = new[] { 0, 1, 2 };
            return mesh;
        }
    }
}
