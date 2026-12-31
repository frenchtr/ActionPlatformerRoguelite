using System;
using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
{
    public class SoundCueAssetTests
    {
        [TestCase("Assets/Runtime/Content/Audio/Cues/Player Swing.asset", 3)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Player Dash Swing.asset", 2)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Impact Slash.asset", 2)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Enemy Telegraph.asset", 2)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Hit Confirm.asset", 4)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Player Hurt.asset", 4)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Dungeon Bed.asset", 1)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Footstep.asset", 1)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Encounter Music.asset", 1)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Calm Music.asset", 1)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Hub Music.asset", 1)]
        [TestCase("Assets/Runtime/Content/Audio/Cues/Boss Music.asset", 1)]
        public void AuthoredCue_HasBoundAudioResourceAndExpectedPoolSize(string path, int minPoolSize)
        {
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(path);
            Assert.IsNotNull(cue, path);
            Assert.IsNotNull(cue.Resource, $"{path} resource is null — re-run Tools/Audio/Rebind SoundCue Resources");
            Assert.Greater(cue.VoiceCap, 0);
            Assert.GreaterOrEqual(
                AuthoredTakeCount(cue),
                minPoolSize,
                $"{path} expected at least {minPoolSize} takes in the clip pool or Audio Random Container");
        }

        [Test]
        public void SwordWeaponCues_UseManualRandomContainersWithDisjointTakes()
        {
            var specs = new (string Cue, string[] Paths)[]
            {
                ("Player Swing", CombatSfxPools.PlayerSwing),
                ("Player Dash Swing", CombatSfxPools.PlayerDashSwing),
                ("Impact Slash", CombatSfxPools.EnemyMeleeSlash),
                ("Enemy Telegraph", CombatSfxPools.EnemyTelegraph),
                ("Player Parry", CombatSfxPools.PlayerParry),
                ("Player Timed Block", CombatSfxPools.PlayerTimedBlock),
                ("Player Block", CombatSfxPools.PlayerBlock),
                ("Player Riposte", CombatSfxPools.PlayerRiposte),
            };

            var random = EnumValue("UnityEngine.Audio.AudioRandomContainerPlaybackMode", "Random");
            var manual = EnumValue("UnityEngine.Audio.AudioRandomContainerTriggerMode", "Manual");
            var seen = new HashSet<string>();
            foreach (var spec in specs)
            {
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>($"Assets/Runtime/Content/Audio/Cues/{spec.Cue}.asset");
                Assert.IsNotNull(cue, spec.Cue);
                Assert.IsNotNull(cue.Resource, spec.Cue);
                Assert.IsFalse(cue.Resource is AudioClip, spec.Cue + " should play an Audio Random Container");
                Assert.AreEqual(0, cue.Variants.Count, spec.Cue + " clip variants should be empty once an ARC owns variation");

                var container = new SerializedObject(cue.Resource);
                Assert.AreEqual(random, container.FindProperty("m_PlaybackMode").intValue, spec.Cue);
                Assert.AreEqual(manual, container.FindProperty("m_TriggerMode").intValue, spec.Cue);
                Assert.GreaterOrEqual(container.FindProperty("m_AvoidRepeatingLast").intValue, 1, spec.Cue);
                Assert.IsTrue(container.FindProperty("m_PitchRandomizationEnabled").boolValue, spec.Cue);
                Assert.IsTrue(container.FindProperty("m_VolumeRandomizationEnabled").boolValue, spec.Cue);

                var clips = ClipsInContainer(cue.Resource);
                Assert.AreEqual(spec.Paths.Length, clips.Count, spec.Cue);
                var actual = new HashSet<string>();
                foreach (var clip in clips)
                {
                    var clipPath = AssetDatabase.GetAssetPath(clip);
                    Assert.IsTrue(actual.Add(clipPath), spec.Cue + " repeats " + clipPath);
                    Assert.IsTrue(seen.Add(clipPath), clipPath + " is shared across weapon containers");
                }

                foreach (var expected in spec.Paths)
                {
                    Assert.IsTrue(actual.Contains(expected), spec.Cue + " missing " + expected);
                }
            }
        }

        [Test]
        public void PlayerDash_UsesRandomContainerForWhooshVariation()
        {
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Player Dash.asset");
            Assert.IsNotNull(cue);
            Assert.IsNotNull(cue.Resource);
            Assert.IsFalse(cue.Resource is AudioClip, "Player Dash variation is owned by an Audio Random Container");
            Assert.AreEqual(0, cue.Variants.Count);
            Assert.AreEqual(
                "Assets/Runtime/Content/Audio/Containers/Player Dash.asset",
                AssetDatabase.GetAssetPath(cue.Resource));

            var container = new SerializedObject(cue.Resource);
            Assert.AreEqual(0, container.FindProperty("m_TriggerMode").intValue);
            Assert.IsTrue(container.FindProperty("m_PitchRandomizationEnabled").boolValue);
            Assert.IsTrue(container.FindProperty("m_VolumeRandomizationEnabled").boolValue);
            var pitch = container.FindProperty("m_PitchRandomizationRange").vector2Value;
            Assert.AreEqual(-120f, pitch.x);
            Assert.AreEqual(120f, pitch.y);

            var elements = container.FindProperty("m_Elements");
            Assert.AreEqual(1, elements.arraySize);
            var element = new SerializedObject(elements.GetArrayElementAtIndex(0).objectReferenceValue);
            var clip = element.FindProperty("m_AudioClip").objectReferenceValue;
            Assert.AreEqual(CombatSfxPools.PlayerDash[0], AssetDatabase.GetAssetPath(clip));
            Assert.AreEqual(1, CombatSfxPools.PlayerDash.Length);
        }

        [Test]
        public void BodyHitCues_UseSmallBodyTakesFromDeadlyKombat()
        {
            var specs = new (string Cue, string Container)[]
            {
                ("Hit Confirm", "Assets/Runtime/Content/Audio/Containers/Hit Confirm.asset"),
                ("Player Hurt", "Assets/Runtime/Content/Audio/Containers/Player Hurt.asset"),
            };

            var random = EnumValue("UnityEngine.Audio.AudioRandomContainerPlaybackMode", "Random");
            var manual = EnumValue("UnityEngine.Audio.AudioRandomContainerTriggerMode", "Manual");
            foreach (var spec in specs)
            {
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>($"Assets/Runtime/Content/Audio/Cues/{spec.Cue}.asset");
                Assert.IsNotNull(cue, spec.Cue);
                Assert.IsNotNull(cue.Resource, spec.Cue);
                Assert.IsFalse(cue.Resource is AudioClip, spec.Cue + " should play an Audio Random Container");
                Assert.AreEqual(0, cue.Variants.Count, spec.Cue);
                Assert.AreEqual(spec.Container, AssetDatabase.GetAssetPath(cue.Resource), spec.Cue);

                var container = new SerializedObject(cue.Resource);
                Assert.AreEqual(random, container.FindProperty("m_PlaybackMode").intValue, spec.Cue);
                Assert.AreEqual(manual, container.FindProperty("m_TriggerMode").intValue, spec.Cue);
                Assert.GreaterOrEqual(container.FindProperty("m_AvoidRepeatingLast").intValue, 1, spec.Cue);
                Assert.IsTrue(container.FindProperty("m_PitchRandomizationEnabled").boolValue, spec.Cue);
                Assert.IsTrue(container.FindProperty("m_VolumeRandomizationEnabled").boolValue, spec.Cue);

                var clips = ClipsInContainer(cue.Resource);
                Assert.AreEqual(CombatSfxPools.BodyHit.Length, clips.Count, spec.Cue);
                var actual = new HashSet<string>();
                foreach (var clip in clips)
                {
                    var clipPath = AssetDatabase.GetAssetPath(clip);
                    Assert.IsTrue(actual.Add(clipPath), spec.Cue + " repeats " + clipPath);
                }

                foreach (var expected in CombatSfxPools.BodyHit)
                {
                    Assert.IsTrue(actual.Contains(expected), spec.Cue + " missing " + expected);
                }
            }
        }

        [Test]
        public void PlayerSwingAndImpactSlash_DoNotShareClipAssets()
        {
            var player = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Player Swing.asset");
            var enemy = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Impact Slash.asset");
            Assert.IsNotNull(player);
            Assert.IsNotNull(enemy);

            var playerPool = ClipsInContainer(player.Resource);
            var enemyPool = ClipsInContainer(enemy.Resource);
            Assert.GreaterOrEqual(playerPool.Count, 2);
            Assert.GreaterOrEqual(enemyPool.Count, 2);

            foreach (var playerClip in playerPool)
            {
                foreach (var enemyClip in enemyPool)
                {
                    Assert.AreNotSame(
                        playerClip,
                        enemyClip,
                        "Player Swing and Impact Slash must not share AudioClip instances");
                    Assert.AreNotEqual(
                        playerClip.name,
                        enemyClip.name,
                        "Player Swing and Impact Slash must not share clip names");
                }
            }
        }

        [Test]
        public void BossMusicAndEncounterMusic_UseDistinctClipAssets()
        {
            var boss = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Boss Music.asset");
            var encounter = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Encounter Music.asset");
            Assert.IsNotNull(boss);
            Assert.IsNotNull(encounter);
            Assert.IsNotNull(boss.Resource, "Boss Music resource is null");
            Assert.IsNotNull(encounter.Resource, "Encounter Music resource is null");

            Assert.AreNotSame(
                boss.Resource,
                encounter.Resource,
                "Boss Music and Encounter Music must stay on distinct clips after TEMP binding");

            var bossPath = AssetDatabase.GetAssetPath(boss.Resource);
            var encounterPath = AssetDatabase.GetAssetPath(encounter.Resource);
            Assert.AreNotEqual(
                bossPath,
                encounterPath,
                "Boss Music and Encounter Music must resolve to different asset paths");
        }

        [Test]
        public void HubAndCalmMusic_BindMusicFolderClips_NotAmbienceBeds()
        {
            var hubMusic = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Hub Music.asset");
            var calmMusic = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Calm Music.asset");
            var hubBed = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Hub Bed.asset");
            var shopBed = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Shop Bed.asset");
            Assert.IsNotNull(hubMusic);
            Assert.IsNotNull(calmMusic);
            Assert.IsNotNull(hubBed);
            Assert.IsNotNull(shopBed);

            var hubMusicPath = AssetDatabase.GetAssetPath(hubMusic.Resource);
            var calmMusicPath = AssetDatabase.GetAssetPath(calmMusic.Resource);
            var hubBedPath = AssetDatabase.GetAssetPath(hubBed.Resource);
            var shopBedPath = AssetDatabase.GetAssetPath(shopBed.Resource);

            Assert.AreEqual("Assets/Runtime/Content/Audio/Clips/Music/hub_music.ogg", hubMusicPath);
            Assert.AreEqual("Assets/Runtime/Content/Audio/Clips/Music/calm_music.ogg", calmMusicPath);
            Assert.AreNotEqual(hubMusicPath, hubBedPath, "Hub Music must not reuse hub ambience clip");
            Assert.AreNotEqual(calmMusicPath, shopBedPath, "Calm Music must not reuse shop ambience clip");
            Assert.AreNotEqual(hubMusicPath, calmMusicPath);
        }

        private static int AuthoredTakeCount(SoundCue cue)
        {
            if (cue.Resource == null || cue.Resource is AudioClip)
            {
                return cue.CollectClipPool().Count;
            }

            return ClipsInContainer(cue.Resource).Count;
        }

        private static List<AudioClip> ClipsInContainer(UnityEngine.Object resource)
        {
            if (resource is AudioClip clip)
            {
                return new List<AudioClip> { clip };
            }

            var clips = new List<AudioClip>();
            var container = new SerializedObject(resource);
            var elements = container.FindProperty("m_Elements");
            if (elements == null)
            {
                return clips;
            }

            for (var i = 0; i < elements.arraySize; i++)
            {
                var element = elements.GetArrayElementAtIndex(i).objectReferenceValue;
                if (element == null)
                {
                    continue;
                }

                var elementObject = new SerializedObject(element);
                if (elementObject.FindProperty("m_AudioClip").objectReferenceValue is AudioClip take)
                {
                    clips.Add(take);
                }
            }

            return clips;
        }

        private static int EnumValue(string fullName, string name)
        {
            var type = typeof(AudioClip).Assembly.GetType(fullName);
            Assert.IsNotNull(type, fullName);
            return (int)Enum.Parse(type, name);
        }
    }
}
