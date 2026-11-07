using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    [DefaultExecutionOrder(-10000)]
    public class ApplicationManager : MonoBehaviour
    {
        private static ApplicationManager instance;
        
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
        
        [SerializeField]
        private ApplicationService applicationService;

        private void Awake()
        {
            this.applicationService.Initialize();
        }

        private void OnDestroy()
        {
            this.applicationService.Dispose();
        }
    }
}
