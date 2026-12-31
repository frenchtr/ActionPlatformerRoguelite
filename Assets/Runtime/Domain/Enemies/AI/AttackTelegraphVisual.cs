using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatVfx;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// MonoBehaviour host/factory for atomic typed attack indicators.
    /// Owns shared presentation settings and pools reusable dual-layer box indicators.
    /// </summary>
    public sealed class AttackTelegraphVisual : MonoBehaviour
    {
        [SerializeField]
        private Transform visualRoot;

        [SerializeField]
        private Renderer visualRenderer;

        [SerializeField]
        private Color slashColor = new(1f, 0.72f, 0.12f, 0.55f);

        [SerializeField]
        private Color slamColor = new(1f, 0.18f, 0.12f, 0.6f);

        [SerializeField]
        private Color chargeColor = new(0.15f, 0.8f, 1f, 0.55f);

        [SerializeField]
        private Color beamColor = new(0.8f, 0.25f, 1f, 0.5f);

        [SerializeField]
        private AttackIndicatorPresentationSettings presentation = AttackIndicatorPresentationSettings.Default;

        private readonly List<SlashAttackIndicator> slashPool = new();
        private readonly List<SlamAttackIndicator> slamPool = new();
        private readonly List<ChargeAttackIndicator> chargePool = new();
        private readonly List<BeamAttackIndicator> beamPool = new();
        private readonly List<WarpAttackIndicator> warpPool = new();
        private readonly List<IAttackIndicator> activeIndicators = new();
        private readonly List<SlashStrikeIndicator> strikePool = new();

        private Material sharedMaterial;
        private Transform container;
        private SlashStrikeVfx slashStrike;
        private int slashCursor;
        private int strikeCursor;
        private int slamCursor;
        private int chargeCursor;
        private int beamCursor;
        private int warpCursor;

        private void Awake()
        {
            this.ResolveTemplate();
            this.EnsureContainer();
            this.HideLegacyTemplate();
            this.EnsureSlashStrike();
        }

        private void OnDisable()
        {
            this.HideAll();
        }

        private void OnDestroy()
        {
            DisposePool(this.slashPool);
            DisposePool(this.slamPool);
            DisposePool(this.chargePool);
            DisposePool(this.beamPool);
            DisposePool(this.warpPool);
            for (var i = 0; i < this.strikePool.Count; i++)
            {
                this.strikePool[i]?.Hide();
            }

            this.strikePool.Clear();
        }

        public IAttackIndicator Acquire(CombatMoveId moveId) => moveId switch
        {
            CombatMoveId.MeleeSlash => this.AcquireStrike(),
            CombatMoveId.GroundSlam => this.AcquireSlam(),
            CombatMoveId.LeapSlam => this.AcquireSlam(),
            CombatMoveId.SlamBarrage => this.AcquireSlam(),
            CombatMoveId.ChargeAttack => this.AcquireCharge(),
            CombatMoveId.BeamAttack => this.AcquireBeam(),
            CombatMoveId.Warp => this.AcquireWarp(),
            CombatMoveId.RangedShot => this.AcquireSlash(),
            _ => this.AcquireSlash(),
        };

        public SlashStrikeIndicator AcquireStrike()
        {
            this.EnsureSlashStrike();
            SlashStrikeIndicator indicator;
            if (this.strikeCursor < this.strikePool.Count)
            {
                indicator = this.strikePool[this.strikeCursor];
            }
            else
            {
                indicator = new SlashStrikeIndicator(this.slashStrike);
                this.strikePool.Add(indicator);
            }

            this.strikeCursor++;
            this.TrackActive(indicator);
            return indicator;
        }

        public SlashAttackIndicator AcquireSlash()
        {
            return this.AcquireFromPool(
                this.slashPool,
                ref this.slashCursor,
                color => new SlashAttackIndicator(this.CreateIndicator(), color),
                this.slashColor);
        }

        public SlamAttackIndicator AcquireSlam()
        {
            return this.AcquireFromPool(
                this.slamPool,
                ref this.slamCursor,
                color => new SlamAttackIndicator(this.CreateIndicator(), color),
                this.slamColor);
        }

        public ChargeAttackIndicator AcquireCharge(bool trackActive = true)
        {
            return this.AcquireFromPool(
                this.chargePool,
                ref this.chargeCursor,
                color => new ChargeAttackIndicator(this.CreateIndicator(), color),
                this.chargeColor,
                trackActive);
        }

        public BeamAttackIndicator AcquireBeam()
        {
            return this.AcquireFromPool(
                this.beamPool,
                ref this.beamCursor,
                color => new BeamAttackIndicator(this.CreateIndicator(), color),
                this.beamColor);
        }

        public WarpAttackIndicator AcquireWarp()
        {
            return this.AcquireFromPool(
                this.warpPool,
                ref this.warpCursor,
                color => new WarpAttackIndicator(this.CreateIndicator(), color),
                this.chargeColor);
        }

        internal bool Tracks(IAttackIndicator indicator)
        {
            return indicator != null && this.activeIndicators.Contains(indicator);
        }

        public void TrackActive(IAttackIndicator indicator)
        {
            if (indicator == null || this.activeIndicators.Contains(indicator))
            {
                return;
            }

            this.activeIndicators.Add(indicator);
        }

        public void HoldAtFullSize()
        {
            for (var i = 0; i < this.activeIndicators.Count; i++)
            {
                this.activeIndicators[i]?.HoldAtFullSize();
            }
        }

        public void PlayImpactAndHide()
        {
            for (var i = this.activeIndicators.Count - 1; i >= 0; i--)
            {
                this.activeIndicators[i]?.PlayImpactAndHide();
            }

            this.activeIndicators.Clear();
            this.ResetCursors();
        }

        public void HideAll()
        {
            for (var i = this.activeIndicators.Count - 1; i >= 0; i--)
            {
                this.activeIndicators[i]?.Hide();
            }

            this.activeIndicators.Clear();
            this.ResetCursors();
        }

        private T AcquireFromPool<T>(
            List<T> pool,
            ref int cursor,
            System.Func<Color, T> factory,
            Color color,
            bool trackActive = true)
            where T : BoxAttackIndicator
        {
            this.EnsureContainer();
            T indicator;
            if (cursor < pool.Count)
            {
                indicator = pool[cursor];
                indicator.SetSettings(this.presentation);
            }
            else
            {
                indicator = factory(color);
                indicator.SetSettings(this.presentation);
                pool.Add(indicator);
            }

            cursor++;
            if (trackActive)
            {
                this.TrackActive(indicator);
            }

            return indicator;
        }

        private DualLayerBoxAttackIndicator CreateIndicator()
        {
            return new DualLayerBoxAttackIndicator(this.container, this.sharedMaterial, this.presentation);
        }

        private void EnsureSlashStrike()
        {
            if (this.slashStrike == null)
            {
                this.slashStrike = this.GetComponent<SlashStrikeVfx>();
            }
        }

        private void ResolveTemplate()
        {
            if (this.visualRoot == null)
            {
                var existing = this.transform.Find("TelegraphVisual");
                this.visualRoot = existing != null ? existing : null;
            }

            if (this.visualRenderer == null && this.visualRoot != null)
            {
                this.visualRenderer = this.visualRoot.GetComponentInChildren<Renderer>();
            }

            if (this.visualRenderer != null)
            {
                this.sharedMaterial = this.visualRenderer.sharedMaterial;
            }
        }

        private void EnsureContainer()
        {
            if (this.container != null)
            {
                return;
            }

            var existing = this.transform.Find("AttackIndicatorPool");
            if (existing != null)
            {
                this.container = existing;
                return;
            }

            var go = new GameObject("AttackIndicatorPool");
            go.transform.SetParent(this.transform, false);
            this.container = go.transform;
        }

        private void HideLegacyTemplate()
        {
            if (this.visualRoot != null && this.visualRoot != this.transform)
            {
                this.visualRoot.gameObject.SetActive(false);
            }
        }

        private void ResetCursors()
        {
            this.slashCursor = 0;
            this.strikeCursor = 0;
            this.slamCursor = 0;
            this.chargeCursor = 0;
            this.beamCursor = 0;
            this.warpCursor = 0;
        }

        private static void DisposePool<T>(List<T> pool)
            where T : BoxAttackIndicator
        {
            for (var i = 0; i < pool.Count; i++)
            {
                pool[i]?.Dispose();
            }

            pool.Clear();
        }
    }
}
