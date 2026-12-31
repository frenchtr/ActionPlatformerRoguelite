using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>PROTOTYPE HUD icons for the throwaway ability verbs and Shadowstep stages.</summary>
    public static class PrototypeAbilityIcons
    {
        private static readonly Dictionary<string, Sprite> Cache = new();

        public static string CurrentKey
        {
            get
            {
                if (PrototypeAbilityRuntime.SelectedId == PrototypeAbilityRuntime.ShadowstepId
                    && PrototypeAbilityRuntime.ShadowstepStage == PrototypeShadowstepDelivery.StrikeStage)
                {
                    return "shadowstep-strike";
                }

                if (PrototypeAbilityRuntime.SelectedId == PrototypeAbilityRuntime.ShadowstepId)
                {
                    return "shadowstep-veil";
                }

                if (PrototypeAbilityRuntime.SelectedId == PrototypeAbilityRuntime.SkyfallId)
                {
                    return "skyfall";
                }

                if (PrototypeAbilityRuntime.SelectedId == PrototypeAbilityRuntime.GrappleId)
                {
                    return "grapple";
                }

                if (PrototypeAbilityRuntime.SelectedId == PrototypeAbilityRuntime.WaltzId)
                {
                    return "flickering-waltz";
                }

                if (PrototypeAbilityRuntime.SelectedId == SignatureAbilityIds.Arc)
                {
                    return "arc";
                }

                if (PrototypeAbilityRuntime.SelectedId == SignatureAbilityIds.RollingThunder)
                {
                    return "rolling-thunder";
                }

                return "pulse";
            }
        }

        public static Sprite CurrentSprite => Load(CurrentKey);

        public static void ApplyToHud()
        {
            var sprite = CurrentSprite;
            if (sprite == null)
            {
                return;
            }

            var images = Object.FindObjectsByType<Image>(FindObjectsInactive.Exclude);
            for (var i = 0; i < images.Length; i++)
            {
                var image = images[i];
                if (image == null || image.gameObject.name != "FillImage" || !IsAbilityCooldownIcon(image.transform))
                {
                    continue;
                }

                image.sprite = sprite;
                image.preserveAspect = true;
                image.color = Color.white;
            }
        }

        public static Sprite Load(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var sprite = Resources.Load<Sprite>(key);
            if (sprite == null)
            {
                var sprites = Resources.LoadAll<Sprite>(key);
                if (sprites != null && sprites.Length > 0)
                {
                    sprite = sprites[0];
                }
            }

            Cache[key] = sprite;
            return sprite;
        }

        private static bool IsAbilityCooldownIcon(Transform transform)
        {
            var current = transform;
            while (current != null)
            {
                if (current.name == "AbilityCooldown")
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }
    }
}
