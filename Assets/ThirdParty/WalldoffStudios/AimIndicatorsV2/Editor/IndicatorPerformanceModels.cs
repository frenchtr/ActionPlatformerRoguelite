using System.Collections.Generic;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    internal enum IndicatorPerformanceLevel
    {
        Minimal,
        Low,
        Moderate,
        High,
        VeryHigh,
    }

    internal struct IndicatorPerformanceProfile
    {
        public IndicatorType IndicatorType;
        public bool Is2D;
        public bool AlwaysDisplay;
        public bool UseDecal;
        public bool UseHitDetection;
        public bool FollowSurface;
        public bool DrawDebug;
        public bool ExtendToGround;
        public bool HasGroundMask;

        public float Range;
        public float Width;
        public float RadialSize;
        public float FieldOfView;
        public float ArcDegrees;
        public float Ovalness;
        public float TimeBetweenRaycasts;
        public float SurfaceSampleDistance;
        public float DecalProjectionDepth;
        public float DecalDrawDistance;

        public int Raycasts;
        public int MaxBounces;
        public int ParabolicPoints;
        public int GroundCheckResolution;
        public int CurvedPoints;
        public int CurvedHitResolution;
        public int SplinePoints;
        public int SplineHitResolution;
        public int SplineDecalResolution;
    }

    internal sealed class IndicatorPerformanceEstimate
    {
        public float CpuScore;
        public float PhysicsScore;
        public float RenderingScore;
        public float OverallScore;
        public int PhysicsQueriesPerSolve;
        public float SolvesPerSecondAt60Fps;
        public bool UsesContinuousCollisionSolves;
        public bool QueryCountIsWorstCase;
        public int RenderObjectCount;
        public int MeshVertexCount;
        public IndicatorPerformanceLevel CpuLevel;
        public IndicatorPerformanceLevel PhysicsLevel;
        public IndicatorPerformanceLevel RenderingLevel;
        public IndicatorPerformanceLevel OverallLevel;
        public readonly List<string> Drivers = new List<string>();
        public readonly List<string> Recommendations = new List<string>();
    }

}
