using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Application
{
    [DefaultExecutionOrder(-10000)]
    public class ApplicationManager : MonoBehaviour
    {
        private static ApplicationManager instance;

        [SerializeField]
        private ApplicationService applicationService;

        public static ApplicationManager Instance => instance;

        public ApplicationService Service => this.applicationService;

        public IRunSession RunSession => this.applicationService != null
            ? this.applicationService.RunSession
            : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Bootstrap()
        {
            if (instance == null)
            {
                var prefab = Resources.Load<ApplicationManager>("Application");
                instance = Instantiate(prefab);
                DontDestroyOnLoad(instance);
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this.gameObject);
                return;
            }

            instance = this;
            this.applicationService.Initialize();
            SignalBusAccess.Current = this.applicationService.SignalBus;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                if (ReferenceEquals(SignalBusAccess.Current, this.applicationService.SignalBus))
                {
                    SignalBusAccess.Current = null;
                }

                this.applicationService.Dispose();
                instance = null;
            }
        }
    }
}
