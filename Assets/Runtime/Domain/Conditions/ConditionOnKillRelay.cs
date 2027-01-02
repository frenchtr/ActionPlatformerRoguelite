using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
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

        private readonly List<Registration> registrations = new();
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

        public void Add(
            IConditionTemplate template,
            object source,
            GameObject originator,
            float magnitude = 1f)
        {
            this.EnsureReady();
            if (template == null)
            {
                return;
            }

            for (var i = 0; i < this.registrations.Count; i++)
            {
                if (ReferenceEquals(this.registrations[i].Template, template))
                {
                    return;
                }
            }

            this.registrations.Add(new Registration(template, source, originator, magnitude));
        }

        public void Clear()
        {
            this.registrations.Clear();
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
            if (this.bank == null || this.registrations.Count == 0)
            {
                return;
            }

            if (!this.IsOwnKill(signal.Killer))
            {
                return;
            }

            for (var i = 0; i < this.registrations.Count; i++)
            {
                var registration = this.registrations[i];
                if (registration.Template != null)
                {
                    this.bank.Apply(
                        registration.Template,
                        registration.Source,
                        registration.Originator,
                        registration.Magnitude);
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

        private readonly struct Registration
        {
            public Registration(
                IConditionTemplate template,
                object source,
                GameObject originator,
                float magnitude)
            {
                this.Template = template;
                this.Source = source;
                this.Originator = originator;
                this.Magnitude = magnitude;
            }

            public IConditionTemplate Template { get; }

            public object Source { get; }

            public GameObject Originator { get; }

            public float Magnitude { get; }
        }
    }
}
