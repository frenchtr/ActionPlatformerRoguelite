using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio.Tests.EditMode
{
    public class SoundCueAssetTests
    {
        [TestCase("Assets/Runtime/Audio/Cues/Player Swing.asset", 3)]
        [TestCase("Assets/Runtime/Audio/Cues/Player Dash.asset", 2)]
        [TestCase("Assets/Runtime/Audio/Cues/Player Dash Swing.asset", 2)]
        [TestCase("Assets/Runtime/Audio/Cues/Impact Slash.asset", 2)]
        [TestCase("Assets/Runtime/Audio/Cues/Enemy Telegraph.asset", 2)]
        [TestCase("Assets/Runtime/Audio/Cues/Hit Confirm.asset", 1)]
        [TestCase("Assets/Runtime/Audio/Cues/Dungeon Bed.asset", 1)]
        [TestCase("Assets/Runtime/Audio/Cues/Footstep.asset", 1)]
        [TestCase("Assets/Runtime/Audio/Cues/Encounter Music.asset", 1)]
        [TestCase("Assets/Runtime/Audio/Cues/Calm Music.asset", 1)]
        [TestCase("Assets/Runtime/Audio/Cues/Hub Music.asset", 1)]
        [TestCase("Assets/Runtime/Audio/Cues/Boss Music.asset", 1)]
        public void AuthoredCue_HasBoundAudioResourceAndExpectedPoolSize(string path, int minPoolSize)
        {
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(path);
            Assert.IsNotNull(cue, path);
            Assert.IsNotNull(cue.Resource, $"{path} resource is null — re-run Tools/Audio/Rebind SoundCue Resources");
            Assert.Greater(cue.VoiceCap, 0);
            Assert.GreaterOrEqual(
                cue.CollectClipPool().Count,
                minPoolSize,
                $"{path} expected at least {minPoolSize} takes in the clip pool");
        }

        [Test]
        public void PlayerSwingAndImpactSlash_DoNotShareClipAssets()
        {
            var player = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Player Swing.asset");
            var enemy = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Impact Slash.asset");
            Assert.IsNotNull(player);
            Assert.IsNotNull(enemy);

            var playerPool = player.CollectClipPool();
            var enemyPool = enemy.CollectClipPool();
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
            var boss = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Boss Music.asset");
            var encounter = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Encounter Music.asset");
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
            var hubMusic = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Hub Music.asset");
            var calmMusic = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Calm Music.asset");
            var hubBed = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Hub Bed.asset");
            var shopBed = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Shop Bed.asset");
            Assert.IsNotNull(hubMusic);
            Assert.IsNotNull(calmMusic);
            Assert.IsNotNull(hubBed);
            Assert.IsNotNull(shopBed);

            var hubMusicPath = AssetDatabase.GetAssetPath(hubMusic.Resource);
            var calmMusicPath = AssetDatabase.GetAssetPath(calmMusic.Resource);
            var hubBedPath = AssetDatabase.GetAssetPath(hubBed.Resource);
            var shopBedPath = AssetDatabase.GetAssetPath(shopBed.Resource);

            Assert.AreEqual("Assets/Runtime/Audio/Clips/Music/hub_music.ogg", hubMusicPath);
            Assert.AreEqual("Assets/Runtime/Audio/Clips/Music/calm_music.ogg", calmMusicPath);
            Assert.AreNotEqual(hubMusicPath, hubBedPath, "Hub Music must not reuse hub ambience clip");
            Assert.AreNotEqual(calmMusicPath, shopBedPath, "Calm Music must not reuse shop ambience clip");
            Assert.AreNotEqual(hubMusicPath, calmMusicPath);
        }
    }
}
