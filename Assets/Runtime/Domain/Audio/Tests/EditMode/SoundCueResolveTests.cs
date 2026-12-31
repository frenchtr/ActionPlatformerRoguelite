using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using UnityEngine;
using UnityEngine.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
{
    public class SoundCueResolveTests
    {
        private readonly List<Object> spawned = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < this.spawned.Count; i++)
            {
                if (this.spawned[i] != null)
                {
                    Object.DestroyImmediate(this.spawned[i]);
                }
            }

            this.spawned.Clear();
        }

        [Test]
        public void ResolvePlayResource_WithNoResourceOrVariants_ReturnsNull()
        {
            var cue = this.CreateCue();
            Assert.IsNull(cue.ResolvePlayResource());
        }

        [Test]
        public void ResolvePlayResource_FallsBackToPrimaryWhenVariantsMissing()
        {
            var clip = this.CreateClip("primary");
            var cue = this.CreateCue(resource: clip);

            Assert.AreSame(clip, cue.ResolvePlayResource());
        }

        [Test]
        public void ResolvePlayResource_AvoidsRepeatingLastTakeAcrossPool()
        {
            var a = this.CreateClip("a");
            var b = this.CreateClip("b");
            var c = this.CreateClip("c");
            var cue = this.CreateCue(resource: a, variants: new[] { b, c });

            var first = (AudioClip)cue.ResolvePlayResource();
            var seen = new HashSet<AudioClip> { first };
            var consecutiveSame = 0;
            var previous = first;

            for (var i = 0; i < 24; i++)
            {
                var next = (AudioClip)cue.ResolvePlayResource();
                seen.Add(next);
                if (ReferenceEquals(next, previous))
                {
                    consecutiveSame++;
                }

                previous = next;
            }

            Assert.GreaterOrEqual(seen.Count, 2, "Pool of 3 must surface at least two distinct takes");
            Assert.AreEqual(0, consecutiveSame, "Last-take avoidance should prevent immediate repeats");
        }

        [Test]
        public void AudioService_Play_UsesResolvedVariantPool()
        {
            var service = new AudioService(mixer: null);
            service.Initialize();
            try
            {
                var a = this.CreateClip("svc_a");
                var b = this.CreateClip("svc_b");
                var cue = this.CreateCue(resource: a, variants: new[] { b }, voiceCap: 8, minInterval: 0f);

                service.Play(cue);
                service.Play(cue);

                Assert.AreEqual(2, service.CountActiveVoices(cue));
            }
            finally
            {
                service.Dispose();
            }
        }

        [Test]
        public void AudioService_Play_NullResolvedResource_IsSilence()
        {
            var service = new AudioService(mixer: null);
            service.Initialize();
            try
            {
                var cue = this.CreateCue();
                Assert.DoesNotThrow(() => service.Play(cue));
                Assert.AreEqual(0, service.CountActiveVoices(cue));
            }
            finally
            {
                service.Dispose();
            }
        }

        [Test]
        public void CombatSfxPools_PlayerAndEnemyPaths_AreDisjoint()
        {
            var player = new HashSet<string>(CombatSfxPools.PlayerSwing);
            AddAll(player, CombatSfxPools.PlayerDashSwing);
            foreach (var dashPath in CombatSfxPools.PlayerDash)
            {
                player.Add(dashPath);
            }

            AddAll(player, CombatSfxPools.PlayerBlock);
            foreach (var timedBlockPath in CombatSfxPools.PlayerTimedBlock)
            {
                player.Add(timedBlockPath);
            }
            AddAll(player, CombatSfxPools.PlayerParry);
            AddAll(player, CombatSfxPools.PlayerRiposte);

            foreach (var enemyPath in CombatSfxPools.EnemySlashFamily)
            {
                Assert.IsFalse(
                    player.Contains(enemyPath),
                    $"Enemy path overlaps player pool: {enemyPath}");
            }
        }

        private static void AddAll(HashSet<string> set, string[] paths)
        {
            foreach (var path in paths)
            {
                Assert.IsTrue(set.Add(path), "Sword take listed twice: " + path);
            }
        }

        [Test]
        public void CombatSfxPools_KeepMultipleSwingTakes_AndASingleDashWhoosh()
        {
            Assert.GreaterOrEqual(CombatSfxPools.PlayerSwing.Length, 2);
            Assert.GreaterOrEqual(CombatSfxPools.PlayerDash.Length, 2);
            Assert.GreaterOrEqual(CombatSfxPools.EnemyMeleeSlash.Length, 2);
        }

        private AudioClip CreateClip(string name)
        {
            var clip = AudioClip.Create(name, 4410, 1, 44100, false);
            this.spawned.Add(clip);
            return clip;
        }

        private SoundCue CreateCue(
            AudioResource resource = null,
            AudioClip[] variants = null,
            int voiceCap = 4,
            float minInterval = 0f)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            this.spawned.Add(cue);
            SetField(cue, "bus", AudioBus.Sfx);
            SetField(cue, "resource", resource);
            SetField(cue, "variants", variants ?? System.Array.Empty<AudioClip>());
            SetField(cue, "voiceCap", voiceCap);
            SetField(cue, "minInterval", minInterval);
            return cue;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }
    }
}
