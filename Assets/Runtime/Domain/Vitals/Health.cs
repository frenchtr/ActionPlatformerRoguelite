using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    public sealed class Health : IHealth, IDisposable
    {
        private readonly IHasHealth entity;
        private readonly ISignalBus signalBus;
        private readonly Stat current;
        private readonly Stat maximum;
        private readonly List<IIncomingDamageMitigator> mitigators = new();
        private bool wasDisposed;
        private bool isDead;
        private bool stickyInvulnerable;
        private int invulnerabilitySourceCount;

        public Stat Current => this.current;
        public Stat Maximum => this.maximum;
        public bool IsDead => this.isDead;

        /// <summary>
        /// Effective invulnerability. True when the sticky latch is on or any temporary
        /// source (e.g. dash i-frames) is held. The setter writes the sticky latch only
        /// (god mode / inspector); temporary sources use
        /// <see cref="AddInvulnerabilitySource"/> / <see cref="RemoveInvulnerabilitySource"/>.
        /// </summary>
        public bool IsInvulnerable
        {
            get => this.stickyInvulnerable || this.invulnerabilitySourceCount > 0;
            set
            {
                if (this.stickyInvulnerable == value)
                {
                    return;
                }

                var wasInvulnerable = this.IsInvulnerable;
                this.stickyInvulnerable = value;
                if (wasInvulnerable != this.IsInvulnerable)
                {
                    this.InvulnerabilityChanged?.Invoke();
                }
            }
        }

        /// <summary>
        /// Sticky latch written by <see cref="IsInvulnerable"/>'s setter. Temporary sources
        /// can make <see cref="IsInvulnerable"/> true without this latch.
        /// </summary>
        public bool IsInvulnerabilityLatched => this.stickyInvulnerable;

        /// <summary>
        /// Raised when effective <see cref="IsInvulnerable"/> changes.
        /// </summary>
        public event Action InvulnerabilityChanged;

        IStat IHealth.Current => this.current;
        IStat IHealth.Maximum => this.maximum;

        public Health(IHasHealth entity, ISignalBus signalBus, float baseValue)
        {
            this.current = new Stat()
            {
                Base = baseValue,
            };
            this.maximum = new Stat()
            {
                Base = baseValue,
            };

            this.entity = entity ?? throw new ArgumentNullException(nameof(entity));
            this.current = this.current ?? throw new ArgumentNullException(nameof(this.current));
            this.maximum = this.maximum ?? throw new ArgumentNullException(nameof(this.maximum));
            this.signalBus = signalBus;

            this.maximum.Changed += this.OnMaximumChanged;
            this.ClampCurrentToMaximum();
        }

        private void SetCurrent(float value)
        {
            this.current.Base = Mathf.Clamp(value, 0f, this.maximum.Value);
        }

        public void AddInvulnerabilitySource()
        {
            var wasInvulnerable = this.IsInvulnerable;
            this.invulnerabilitySourceCount++;
            if (!wasInvulnerable)
            {
                this.InvulnerabilityChanged?.Invoke();
            }
        }

        public void RemoveInvulnerabilitySource()
        {
            if (this.invulnerabilitySourceCount <= 0)
            {
                return;
            }

            var wasInvulnerable = this.IsInvulnerable;
            this.invulnerabilitySourceCount--;
            if (wasInvulnerable != this.IsInvulnerable)
            {
                this.InvulnerabilityChanged?.Invoke();
            }
        }

        public void AddDamageMitigator(IIncomingDamageMitigator mitigator)
        {
            if (mitigator == null || this.mitigators.Contains(mitigator))
            {
                return;
            }

            this.mitigators.Add(mitigator);
        }

        public void RemoveDamageMitigator(IIncomingDamageMitigator mitigator)
        {
            if (mitigator == null)
            {
                return;
            }

            this.mitigators.Remove(mitigator);
        }

        public T FindDamageMitigator<T>() where T : class, IIncomingDamageMitigator
        {
            for (var i = 0; i < this.mitigators.Count; i++)
            {
                if (this.mitigators[i] is T match)
                {
                    return match;
                }
            }

            return null;
        }

        public void RemoveDamageMitigators<T>() where T : class, IIncomingDamageMitigator
        {
            for (var i = this.mitigators.Count - 1; i >= 0; i--)
            {
                if (this.mitigators[i] is T)
                {
                    this.mitigators.RemoveAt(i);
                }
            }
        }

        public void TakeDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (this.isDead || amount <= 0f)
            {
                return;
            }

            if (this.IsInvulnerable)
            {
                if (!this.stickyInvulnerable && this.invulnerabilitySourceCount > 0)
                {
                    this.signalBus?.Publish(new DamageAvoidedSignal
                    {
                        Source = source,
                        Target = this.entity,
                        Amount = amount,
                    });
                }

                return;
            }

            type = DamageTypes.Resolve(type);
            amount = this.ApplyMitigation(source, amount, type);
            amount = this.FinishBoonIncoming(amount);
            if (amount <= 0f)
            {
                return;
            }

            this.current.Base = Mathf.Clamp(this.current.Base - amount, 0f, this.maximum.Value);

            var signal = new DamagedSignal()
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
                Type = type,
            };

            this.signalBus?.Publish(signal);

            if (this.current.Base > 0f)
            {
                return;
            }

            this.isDead = true;
            this.signalBus?.Publish(new DiedSignal
            {
                Source = source,
                Target = this.entity,
                Type = type,
            });
        }

        /// <summary>
        /// Intentional resource spend (e.g. ability cast cost). Bypasses invulnerability and
        /// publishes <see cref="HealthSpentSignal"/> instead of combat <see cref="DamagedSignal"/>.
        /// </summary>
        public void Spend(IHealthSpendSource source, float amount)
        {
            if (this.isDead)
            {
                return;
            }

            this.current.Base = Mathf.Clamp(this.current.Base - amount, 0f, this.maximum.Value);

            this.signalBus?.Publish(new HealthSpentSignal
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
            });

            if (this.current.Base > 0f)
            {
                return;
            }

            this.isDead = true;
            this.signalBus?.Publish(new DiedSignal
            {
                Source = null,
                Target = this.entity,
                Type = null,
            });
        }

        /// <summary>
        /// Publishes <see cref="HealthDeniedSignal"/> without changing current health.
        /// </summary>
        public void NotifySpendRejected(IHealthSpendSource source)
        {
            this.signalBus?.Publish(new HealthDeniedSignal
            {
                Source = source,
                Target = this.entity,
            });
        }

        private float ApplyMitigation(IDamageSource source, float amount, IDamageType type)
        {
            if (amount <= 0f || this.mitigators.Count == 0)
            {
                return amount;
            }

            for (var i = 0; i < this.mitigators.Count; i++)
            {
                var mitigator = this.mitigators[i];
                if (mitigator == null)
                {
                    continue;
                }

                amount = mitigator.MitigateIncomingDamage(source, amount, type);
                if (amount <= 0f)
                {
                    return 0f;
                }
            }

            return amount;
        }

        private float FinishBoonIncoming(float amount)
        {
            if (amount <= 0f || this.entity is not Component component)
            {
                return amount;
            }

            var rules = component.GetComponent<BoonRulesBehaviour>()
                ?? component.GetComponentInParent<BoonRulesBehaviour>();
            return rules != null ? rules.FinishIncoming(amount) : amount;
        }

        public void Heal(IHealingSource source, float amount)
        {
            if (this.isDead)
            {
                return;
            }

            if (source is not BoonRulesBehaviour && this.entity is Component component)
            {
                var rules = component.GetComponent<BoonRulesBehaviour>()
                    ?? component.GetComponentInParent<BoonRulesBehaviour>();
                if (rules != null)
                {
                    amount *= rules.HealScale;
                }
            }

            this.current.Base = Mathf.Clamp(this.current.Base + amount, 0f, this.maximum.Value);

            var signal = new HealedSignal()
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
            };

            this.signalBus?.Publish(signal);
        }

        public void Reset()
        {
            this.isDead = false;
            this.current.Base = this.maximum.Value;

            var signal = new HealthResetSignal()
            {
                Target = this.entity,
            };

            this.signalBus?.Publish(signal);
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.mitigators.Clear();
            this.maximum.Changed -= this.OnMaximumChanged;
            this.InvulnerabilityChanged = null;
        }

        private void OnMaximumChanged()
        {
            this.ClampCurrentToMaximum();
        }

        private void ClampCurrentToMaximum()
        {
            if (this.current.Base > this.maximum.Value)
            {
                this.current.Base = this.maximum.Value;
            }
        }
    }
}
