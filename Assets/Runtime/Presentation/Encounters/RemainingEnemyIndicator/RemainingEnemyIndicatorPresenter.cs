using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingEnemyIndicator
{
    /// <summary>
    /// One living enemy already projected into the HUD canvas.
    /// <see cref="CanvasPointFromCenter"/> is the raw projection, still mirrored when
    /// <see cref="Viewport"/>.<c>z</c> is not in front of the camera.
    /// </summary>
    public readonly struct EnemySighting
    {
        public EnemySighting(Vector2 planarPosition, Vector3 viewport, Vector2 canvasPointFromCenter)
        {
            this.PlanarPosition = planarPosition;
            this.Viewport = viewport;
            this.CanvasPointFromCenter = canvasPointFromCenter;
        }

        public Vector2 PlanarPosition { get; }

        public Vector3 Viewport { get; }

        public Vector2 CanvasPointFromCenter { get; }

        public bool IsOnScreen =>
            this.Viewport.z > 0f
            && this.Viewport.x >= 0f
            && this.Viewport.x <= 1f
            && this.Viewport.y >= 0f
            && this.Viewport.y <= 1f;
    }

    public class RemainingEnemyIndicatorPresenter
    {
        private readonly IRemainingEnemyIndicatorView view;

        public RemainingEnemyIndicatorPresenter(IRemainingEnemyIndicatorView view)
        {
            this.view = view;
        }

        public void Present(
            bool combatRoom,
            Vector2 playerPlanar,
            IReadOnlyList<EnemySighting> living,
            Vector2 canvasSize,
            float padding)
        {
            if (!combatRoom || living == null || living.Count == 0 || canvasSize.x < 1f || canvasSize.y < 1f)
            {
                this.view.Hide();
                return;
            }

            for (var i = 0; i < living.Count; i++)
            {
                if (living[i].IsOnScreen)
                {
                    this.view.Hide();
                    return;
                }
            }

            var nearest = living[0];
            var nearestDistance = float.MaxValue;
            for (var i = 0; i < living.Count; i++)
            {
                var delta = living[i].PlanarPosition - playerPlanar;
                var distance = delta.sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = living[i];
                }
            }

            var canvasPoint = nearest.Viewport.z > 0f
                ? nearest.CanvasPointFromCenter
                : -nearest.CanvasPointFromCenter;
            var placement = RemainingEnemyIndicatorLayout.Place(canvasPoint, canvasSize, padding);
            if (!placement.HasPlacement)
            {
                this.view.Hide();
                return;
            }

            this.view.Show(placement.AnchoredPosition, placement.RotationZ, living.Count);
        }
    }
}
