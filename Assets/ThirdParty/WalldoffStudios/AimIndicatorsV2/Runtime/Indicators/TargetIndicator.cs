using System.Collections;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    public class TargetIndicator : IndicatorBase
    {
        private const int ShaderVertexCapacity = 800;

        private sealed class ApplyOptionsState
        {
            public Vector4[] VertPoints;
            public Vector4[] ShaderVertPoints;
            public float CachedRadialSize;
            public bool ReserveShaderVertexCapacity;
            public bool MeshUpdatingRoutineRunning;
        }

        private Vector4[] vertPoints = System.Array.Empty<Vector4>();
        private readonly Vector4[] shaderVertPoints =
            new Vector4[ShaderVertexCapacity];
        private static readonly int VertPoints = Shader.PropertyToID("_VertPoints");
        private static readonly int IndicatorShape = Shader.PropertyToID("_IndicatorType");

        private float cachedRadialSize;
        private bool reserveShaderVertexCapacity;
        private Coroutine meshUpdatingRoutine;

        public override Vector3 EndPointWorld => transform.position;

        protected override void SetIndicatorType() => IndicatorType = IndicatorType.TARGET;

        protected override void OnInitialize()
        {
            cachedRadialSize = settings.RadialSize;
            SetRenderFloat(IndicatorShape, 2.0f);
            CreateGeometry();
            UpdateRadialSize();
            ToggleAimRenderer(false);
        }

        private void OnDisable()
        {
            if (meshUpdatingRoutine != null) StopCoroutine(meshUpdatingRoutine);
            meshUpdatingRoutine = null;
        }

        protected override object CaptureDerivedApplyOptionsState()
        {
            return new ApplyOptionsState
            {
                VertPoints = (Vector4[])vertPoints.Clone(),
                ShaderVertPoints = (Vector4[])shaderVertPoints.Clone(),
                CachedRadialSize = cachedRadialSize,
                ReserveShaderVertexCapacity = reserveShaderVertexCapacity,
                MeshUpdatingRoutineRunning = meshUpdatingRoutine != null,
            };
        }

        protected override void RestoreDerivedApplyOptionsState(object state)
        {
            if (!(state is ApplyOptionsState snapshot)) return;

            if (meshUpdatingRoutine != null) StopCoroutine(meshUpdatingRoutine);
            meshUpdatingRoutine = null;
            vertPoints = snapshot.VertPoints;
            System.Array.Copy(
                snapshot.ShaderVertPoints,
                shaderVertPoints,
                Mathf.Min(snapshot.ShaderVertPoints.Length,
                    shaderVertPoints.Length));
            cachedRadialSize = snapshot.CachedRadialSize;
            reserveShaderVertexCapacity = snapshot.ReserveShaderVertexCapacity;

            if (snapshot.MeshUpdatingRoutineRunning && Application.isPlaying &&
                isActiveAndEnabled)
            {
                meshUpdatingRoutine = StartCoroutine(UpdateMeshRoutine());
            }
        }

        private void CreateGeometry()
        {
            if (UsesDecal)
            {
                meshFilter.sharedMesh = null;
                TrackGeneratedMesh();
                vertPoints = System.Array.Empty<Vector4>();
                reserveShaderVertexCapacity = false;
                return;
            }

            meshFilter.sharedMesh = MeshGenerator.CreateTargetMesh(
                settings.RadialSize,
                Is2D);
            TrackGeneratedMesh();
            reserveShaderVertexCapacity = true;
        }

        public override void OnValuesUpdated()
        {
            base.OnValuesUpdated();
            SetRenderFloat(IndicatorShape, 2.0f);
            CreateGeometry();

            if (meshUpdatingRoutine != null) StopCoroutine(meshUpdatingRoutine);
            meshUpdatingRoutine = null;

            if (Application.isPlaying && isActiveAndEnabled)
            {
                meshUpdatingRoutine = StartCoroutine(UpdateMeshRoutine());
            }
            else
            {
                cachedRadialSize = settings.RadialSize;
                UpdateRadialSize();
            }
        }

        private IEnumerator UpdateMeshRoutine()
        {
            while (Mathf.Abs(cachedRadialSize - settings.RadialSize) > 0.01f)
            {
                cachedRadialSize = Mathf.Lerp(
                    cachedRadialSize,
                    settings.RadialSize,
                    settings.LerpTime);
                UpdateRadialSize();
                yield return null;
            }

            cachedRadialSize = settings.RadialSize;
            UpdateRadialSize();
            meshUpdatingRoutine = null;
        }

        private void UpdateRadialSize()
        {
            if (UsesDecal)
            {
                ConfigureDecalProjector(
                    cachedRadialSize,
                    cachedRadialSize,
                    Vector2.zero);
                return;
            }

            if (Is2D)
            {
                vertPoints = new[]
                {
                    new Vector4(-0.5f, -0.5f, 0.0f, 0.0f) * cachedRadialSize,
                    new Vector4(0.5f, -0.5f, 0.0f, 0.0f) * cachedRadialSize,
                    new Vector4(-0.5f, 0.5f, 0.0f, 0.0f) * cachedRadialSize,
                    new Vector4(0.5f, 0.5f, 0.0f, 0.0f) * cachedRadialSize,
                };
            }
            else
            {
                vertPoints = new[]
                {
                    new Vector4(-0.5f, 0.0f, -0.5f, 0.0f) * cachedRadialSize,
                    new Vector4(0.5f, 0.0f, -0.5f, 0.0f) * cachedRadialSize,
                    new Vector4(-0.5f, 0.0f, 0.5f, 0.0f) * cachedRadialSize,
                    new Vector4(0.5f, 0.0f, 0.5f, 0.0f) * cachedRadialSize,
                };
            }

            UpdateVertices();
        }

        private void UpdateVertices()
        {
            SetRenderVectorArrayWithCapacity(
                VertPoints,
                vertPoints,
                shaderVertPoints,
                ref reserveShaderVertexCapacity);
        }

        public override void ToggleAim(bool toggle)
        {
            ToggleAimRenderer(toggle);
        }
    }
}
