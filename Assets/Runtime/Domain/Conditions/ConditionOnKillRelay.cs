using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Listens for <see cref="KilledSignal"/> and applies registered condition templates
    /// when the killer belongs to this entity.
    /// </summary>
    public sealed class ConditionOnKillRelay : MonoBehaviour, IConditionOnKillRelay
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private readonly List<IConditionTemplate> templates = new();
        private IConditionBank bank;
        private bool isSubscribed;

        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            this.bank = this.GetComponent<IConditionBank>();
        }

        private void OnEnable()
        {
            this.Subscribe();
        }

        private void OnDisable()
        {
            this.Unsubscribe();
        }

        public void Add(IConditionTemplate template)
        {
            this.EnsureReady();
            if (template == null)
            {
                return;
            }

            for (var i = 0; i < this.templates.Count; i++)
            {
                if (ReferenceEquals(this.templates[i], template)
                    || (this.templates[i] != null && this.templates[i].Id == template.Id))
                {
                    return;
                }
            }

            this.templates.Add(template);
        }

        public void Clear()
        {
            this.templates.Clear();
        }

        private void EnsureReady()
        {
            if (this.bank == null)
            {
                this.bank = this.GetComponent<IConditionBank>();
            }

            this.Subscribe();
        }

        private void Subscribe()
        {
            if (this.isSubscribed || this.Bus == null)
            {
                return;
            }

            this.Bus.Subscribe<KilledSignal>(this.OnKilled);
            this.isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!this.isSubscribed || this.Bus == null)
            {
                return;
            }

            this.Bus.Unsubscribe<KilledSignal>(this.OnKilled);
            this.isSubscribed = false;
        }

        private void OnKilled(KilledSignal signal)
        {
            this.EnsureReady();
            if (this.bank == null || this.templates.Count == 0)
            {
                return;
            }

            if (!this.IsOwnKill(signal.Killer))
            {
                return;
            }

            for (var i = 0; i < this.templates.Count; i++)
            {
                var template = this.templates[i];
                if (template != null)
                {
                    this.bank.Apply(template, this.gameObject);
                }
            }
        }

        private bool IsOwnKill(IDamageSource killer)
        {
            if (killer is not Component component)
            {
                return false;
            }

            var root = component.transform.root;
            return root == this.transform.root
                || component.transform.IsChildOf(this.transform)
                || this.transform.IsChildOf(component.transform)
                || component.gameObject == this.gameObject;
        }
    }
}
