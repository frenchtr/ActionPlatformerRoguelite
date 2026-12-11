using Cysharp.Threading.Tasks;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    public interface IOpenable
    {
        bool IsOpen { get; }
        UniTask Open(bool animate = true);
        UniTask Close(bool animate = true);
    }
}
