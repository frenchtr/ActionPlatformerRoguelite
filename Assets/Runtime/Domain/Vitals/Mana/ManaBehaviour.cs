using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana
{
    public class ManaBehaviour : MonoBehaviour, IHasMana
    {
        [Header("Base Values")]
        [SerializeField]
        private float baseMaximum = 100f;
        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private Mana mana;

        public Mana Mana => this.mana;

        IMana IHasMana.Mana => this.mana;

        private void Awake()
        {
            this.mana = new Mana(this, this.signalBus, this.baseMaximum);
        }

        private void Start()
        {
            this.mana.Reset();
        }

        private void OnDestroy()
        {
            this.mana?.Dispose();
        }
    }
}
