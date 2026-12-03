using System.Collections;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BossHealthBar
{
    public class BossHealthBar : MonoBehaviour
    {
        private const float BossSearchInterval = 0.5f;

        [SerializeField]
        private BossHealthBarView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private BossHealthBarPresenter presenter;

        private void Start()
        {
            if (this.view == null)
            {
                Debug.LogError("[BossHealthBar] BossHealthBarView is not assigned.", this);
                return;
            }

            this.view.Show(false);

            if (this.signalBus == null)
            {
                Debug.LogError("[BossHealthBar] ScriptableSignalBus is not assigned.", this);
                return;
            }

            this.StartCoroutine(this.BindWhenBossFound());
        }

        private IEnumerator BindWhenBossFound()
        {
            while (this.presenter == null)
            {
                var boss = this.ResolveBoss();
                if (boss != null && boss.Health != null)
                {
                    this.presenter = new BossHealthBarPresenter(this.view, this.signalBus, boss, boss.name);
                    this.presenter.Initialize();
                    this.view.SetTo(((IHealth)boss.Health).GetPercentage());
                    yield break;
                }

                yield return new WaitForSecondsRealtime(BossSearchInterval);
            }
        }

        private HealthBehaviour ResolveBoss()
        {
            var marker = Object.FindAnyObjectByType<BossMarker>(FindObjectsInactive.Include);
            return marker != null ? marker.GetComponent<HealthBehaviour>() : null;
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }
    }
}
