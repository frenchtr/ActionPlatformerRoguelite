# Timeline Animation samples

Use **Tools → Timeline Animation → Create Transform Tween Sample Timeline** in the Unity Editor to generate `TransformTweenSample.playable`.

The sample includes:

- Sequential position override with PrimeTween easing
- Overlapping additive position contribution on a second track
- Scale animation on a separate track
- Rotation animation later on the timeline

Bind every track to the same `Transform` on a `PlayableDirector` to exercise cross-track blending. Scrub the Timeline window to verify deterministic evaluation.
