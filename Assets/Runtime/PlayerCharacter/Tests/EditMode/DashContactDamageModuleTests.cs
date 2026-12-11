using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class DashContactDamageModuleTests
    {
        [Test]
        public void Enable_StaysInert_ForAdvanceFootwork()
        {
            var go = new GameObject(nameof(Enable_StaysInert_ForAdvanceFootwork));
            try
            {
                var contact = go.AddComponent<DashContactDamageModule>();
                contact.Enable(25f);
                contact.AddDamage(5f);

                Assert.That(contact.IsEnabled, Is.False);
                Assert.That(contact.Damage, Is.EqualTo(0f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
