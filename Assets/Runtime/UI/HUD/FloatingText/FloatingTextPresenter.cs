using System;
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

        public FloatingTextPresenter(
            IFloatingTextView view,
            ISignalBus signalBus,
            Func<IHasHealth, Vector2?> project)
        {
            this.view = view;
            this.signalBus = signalBus;
            this.project = project;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Subscribe<HealedSignal>(this.OnHealed);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.signalBus.Unsubscribe<HealedSignal>(this.OnHealed);
        }

        private void OnDamaged(DamagedSignal signal)
        {
            this.Present(signal.Amount, signal.Target, FloatingTextKind.Damage);
        }

        private void OnHealed(HealedSignal signal)
        {
            if (signal.Source is IVitalRegen)
            {
                return;
            }

            this.Present(signal.Amount, signal.Target, FloatingTextKind.Heal);
        }

        private void Present(float amount, IHasHealth target, FloatingTextKind kind)
        {
            if (!TryFormat(amount, out var label) || target == null)
            {
                return;
            }

            var point = this.project(target);
            if (point == null)
            {
                return;
            }

            this.view.Show(point.Value, label, kind);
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
