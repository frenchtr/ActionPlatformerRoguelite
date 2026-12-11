using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Core
{
    public class UnpackTransformsOnStart : MonoBehaviour
    {
        [SerializeField]
        private List<Transform> transformsToUnpack;

        private void Start()
        {
            this.Unpack();
        }

        private void Unpack()
        {
            foreach (var targetTransform in this.transformsToUnpack)
            {
                targetTransform.SetParent(null);
            }
        }
    }
}
