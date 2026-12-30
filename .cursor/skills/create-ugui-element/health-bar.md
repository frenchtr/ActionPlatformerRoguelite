# HealthBar canonical example

Path: `Assets/Runtime/Presentation/UI/HUD/HealthBar/ (scripts) and `Assets/Runtime/Content/UI/HUD/HealthBar/` (prefabs)`

Namespace: `TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.HealthBar`

## File map

| File | Role |
| --- | --- |
| `HealthBar.cs` | Composition root |
| `HealthBarPresenter.cs` | Signal → view |
| `IHealthBarView.cs` | View contract |
| `HealthBarView.cs` | UGUI + PrimeTween |
| `HealthBar.prefab` | Hierarchy + serialized wiring |

## Composition root

```csharp
public class HealthBar : MonoBehaviour
{
    [SerializeField] private HealthBehaviour entity;
    [SerializeField] private HealthBarView view;
    [SerializeField] private ScriptableSignalBus signalBus;
    private HealthBarPresenter presenter;

    private void Awake()
    {
        this.presenter = new HealthBarPresenter(this.view, this.signalBus, this.entity);
        this.presenter.Initialize();
    }

    private void OnDestroy()
    {
        this.presenter.Dispose();
    }
}
```

## Presenter

- Subscribes to `HealthResetSignal`, `DamagedSignal`, `HealedSignal`.
- Ignores signals whose `Target != this.entity`.
- Reset → `view.SetTo(1f)`; damage/heal → `view.AnimateTo(percentage)`.
- Depends on `IHealthBarView`, `ISignalBus`, `IHasHealth` — not on Image/Tween.

## View contract

```csharp
public interface IHealthBarView
{
    void AnimateTo(float percentage);
    void SetTo(float percentage);
}
```

## View behavior worth copying

- Serialized fill / trail Images and `TweenSettings`.
- `AnimateTo` vs `SetTo` (motion vs snap).
- Layered fill amounts for feel (fill ≤ healing trail ≤ damage trail) — domain-specific; do not copy the trail math into unrelated widgets, copy the separation of concerns.
- `Tween.StopAll` on disable and before snaps.

## Prefab hierarchy (back → front)

1. `BorderImage` (full rect, simple Image)
2. `BackgroundImage`
3. `DamageTrailImage` (Filled)
4. `HealingTrailImage` (Filled)
5. `FillImage` (Filled)

Root components: `HealthBar`, `HealthBarView`, plus Canvas / CanvasScaler / GraphicRaycaster when used as a self-contained canvas piece. Parent `HUD.prefab` instances the HealthBar prefab for the run HUD.

## Dependencies used

- `ScriptableSignalBus` (`Runtime.Core.Signals`)
- Domain health types (`Runtime.Health`)
- PrimeTween for fill animation
- Unity UI `Image` fill amounts
