using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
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
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                this.applicationService.Dispose();
                instance = null;
            }
        }
    }
}
