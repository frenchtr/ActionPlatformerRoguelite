using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public static class EffectStatResolver
    {
        public static GameObject ResolveTargetObject(IConditionBank bank)
        {
            return bank is Component component ? component.gameObject : null;
        }

        public static IStat ResolveStat(IConditionBank bank, EffectStatTarget target)
        {
            var go = ResolveTargetObject(bank);
            if (go == null)
            {
                return null;
            }

            switch (target)
            {
                case EffectStatTarget.MoveSpeed:
                    var move = go.GetComponent<IHasMoveSpeed>();
                    return move?.MoveSpeed;
                default:
                    return null;
            }
        }
    }
}
