using NUnit.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio.Tests.EditMode
{
    public class PlayerAudioSettingsPrefsStoreTests
    {
        [SetUp]
        public void SetUp()
        {
            DeleteKeys();
        }

        [TearDown]
        public void TearDown()
        {
            DeleteKeys();
        }

        [Test]
        public void Load_WhenKeysAreMissing_ReturnsFullVolume()
        {
            var loaded = new PlayerAudioSettingsPrefsStore().Load();

            Assert.That(loaded.Master, Is.EqualTo(1f));
            Assert.That(loaded.Music, Is.EqualTo(1f));
            Assert.That(loaded.Ambience, Is.EqualTo(1f));
            Assert.That(loaded.Sfx, Is.EqualTo(1f));
        }

        [Test]
        public void Save_RoundTripsAMutedMasterAndLeavesTheOtherBuses()
        {
            var store = new PlayerAudioSettingsPrefsStore();
            store.Save(new PlayerAudioSettings(0f, 0.5f, 0.25f, 1f));

            var loaded = store.Load();

            Assert.That(loaded.Master, Is.EqualTo(0f));
            Assert.That(loaded.Music, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(loaded.Ambience, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(loaded.Sfx, Is.EqualTo(1f));
            Assert.That(PlayerPrefs.HasKey(PlayerAudioSettingsPrefsStore.MasterKey), Is.True);
        }

        private static void DeleteKeys()
        {
            PlayerPrefs.DeleteKey(PlayerAudioSettingsPrefsStore.MasterKey);
            PlayerPrefs.DeleteKey(PlayerAudioSettingsPrefsStore.MusicKey);
            PlayerPrefs.DeleteKey(PlayerAudioSettingsPrefsStore.AmbienceKey);
            PlayerPrefs.DeleteKey(PlayerAudioSettingsPrefsStore.SfxKey);
            PlayerPrefs.Save();
        }
    }
}
