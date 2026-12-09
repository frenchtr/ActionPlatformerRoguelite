using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.VitalRegen;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText
{
    public sealed class FloatingTextPresenter
    {
        private readonly IFloatingTextView view;
        private readonly ISignalBus signalBus;
        private readonly Func<IHasHealth, Vector2?> project;
        private readonly FloatingTextStyle damageStyle;
        private readonly FloatingTextStyle healStyle;
        private readonly FloatingTextStyle goldStyle;
        private readonly Func<Vector3, Vector2?> projectWorld;

        public FloatingTextPresenter(
            IFloatingTextView view,
            ISignalBus signalBus,
            Func<IHasHealth, Vector2?> project,
            FloatingTextStyle damageStyle,
            FloatingTextStyle healStyle,
            FloatingTextStyle goldStyle = null,
            Func<Vector3, Vector2?> projectWorld = null)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.project = project;
            this.damageStyle = damageStyle;
            this.healStyle = healStyle;
            this.goldStyle = goldStyle;
            this.projectWorld = projectWorld;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Subscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Subscribe<GoldDroppedSignal>(this.OnGoldDropped);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Unsubscribe<HealedSignal>(this.OnHealed);
            this.signalBus.Unsubscribe<GoldDroppedSignal>(this.OnGoldDropped);
        }

        private void OnDamaged(DamagedSignal signal)
        {
            this.Present(signal.Amount, signal.Target, this.damageStyle);
        }

        private void OnHealed(HealedSignal signal)
        {
            if (signal.Source is IVitalRegen)
            {
                return;
            }

            this.Present(signal.Amount, signal.Target, this.healStyle);
        }

        private void OnGoldDropped(GoldDroppedSignal signal)
        {
            if (this.goldStyle == null || this.projectWorld == null || signal.Amount <= 0)
            {
                return;
            }

            var point = this.projectWorld(signal.WorldPosition);
            if (point == null)
            {
                return;
            }

            this.view.Show(point.Value, $"+{signal.Amount}", this.goldStyle);
        }

        private void Present(float amount, IHasHealth target, FloatingTextStyle style)
        {
            if (style == null || !TryFormat(amount, out var label) || target == null)
            {
                return;
            }

            var point = this.project(target);
            if (point == null)
            {
                return;
            }

            this.view.Show(point.Value, label, style);
        }

        private static bool TryFormat(float amount, out string label)
        {
            var rounded = Mathf.RoundToInt(amount);
            if (rounded <= 0)
            {
                label = string.Empty;
                return false;
            }

            label = rounded.ToString();
            return true;
        }
    }
}
