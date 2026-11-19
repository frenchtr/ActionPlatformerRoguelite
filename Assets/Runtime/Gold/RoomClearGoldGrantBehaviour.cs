using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Scene wiring for flat gold-on-room-clear. Lives in the run shell / hub shell.
    /// Resolves the in-run wallet from <see cref="GameplaySceneContext"/> / <see cref="RunMetaBootstrap"/>.
    /// </summary>
    public sealed class RoomClearGoldGrantBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        [Min(0)]
        private int amountPerClear = 25;

        private RoomClearGoldGrant grant;

        private void OnEnable()
        {
            var wallet = this.ResolveWallet();
            if (this.signalBus == null || wallet == null)
            {
                Debug.LogWarning("[RoomClearGoldGrantBehaviour] Missing signal bus or wallet.", this);
                return;
            }

            this.grant = new RoomClearGoldGrant(this.signalBus, wallet, this.amountPerClear);
        }

        private void OnDisable()
        {
            this.grant?.Dispose();
            this.grant = null;
        }

        private IGoldWallet ResolveWallet()
        {
            if (this.runMetaBootstrap != null)
            {
                return this.runMetaBootstrap.GoldWallet;
            }

            if (GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                this.runMetaBootstrap = context.RunMetaBootstrap;
                return context.GoldWallet;
            }

            return null;
        }
    }
}
