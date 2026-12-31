using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.RunEconomy;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Gold
{
    /// <summary>
    /// Scene wiring for flat gold-on-room-clear. Lives in the run shell / hub shell.
    /// Resolves the in-run wallet from SerializeField / <see cref="ScriptablePlayerService"/>.
    /// </summary>
    public sealed class RoomClearGoldGrantBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        [Min(0)]
        private int amountPerClear = 25;

        private RoomClearGoldGrant grant;

        private void OnEnable()
        {
            this.TryBindGrant();
        }

        private void Start()
        {
            // PlayerCharacter may bind ScriptablePlayerService after this OnEnable on first frame.
            if (this.grant == null)
            {
                this.TryBindGrant();
            }
        }

        private void OnDisable()
        {
            this.grant?.Dispose();
            this.grant = null;
        }

        private void TryBindGrant()
        {
            if (this.grant != null)
            {
                return;
            }

            var wallet = this.ResolveWallet();
            if (this.signalBus == null || wallet == null)
            {
                Debug.LogWarning("[RoomClearGoldGrantBehaviour] Missing signal bus or wallet.", this);
                return;
            }

            this.grant = new RoomClearGoldGrant(
                this.signalBus,
                wallet,
                this.amountPerClear,
                this.ResolveGoldGainMultiplier);
        }

        private float ResolveGoldGainMultiplier()
        {
            IRunRewardScalars scalars = null;
            RunHostAccess.FromPlayer(this.playerService?.Player)?.TryGet(out scalars);
            return scalars?.GoldGain?.Value ?? 1f;
        }

        private IGoldWallet ResolveWallet()
        {
            if (this.goldWallet != null)
            {
                return this.goldWallet;
            }

            var fromRuns = RunGoldAccess.Wallet;
            if (fromRuns != null)
            {
                return fromRuns;
            }

            if (this.runMetaBootstrap != null)
            {
                return this.runMetaBootstrap.GoldWallet;
            }

            return null;
        }
    }
}
