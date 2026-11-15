using Cysharp.Threading.Tasks;
using PrimeTween;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    /// <summary>
    /// Bridges PrimeTween awaitables into UniTask for door motion.
    /// </summary>
    public static class PrimeTweenUniTaskExtensions
    {
        public static UniTask ToUniTask(this Tween tween)
        {
            if (!tween.isAlive)
            {
                return UniTask.CompletedTask;
            }

            var completion = AutoResetUniTaskCompletionSource.Create();
            tween.OnComplete(() => completion.TrySetResult());
            return completion.Task;
        }
    }
}
