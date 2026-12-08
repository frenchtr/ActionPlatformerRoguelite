#ifndef WALLDOFF_AIM_INDICATOR_DECAL_INCLUDED
#define WALLDOFF_AIM_INDICATOR_DECAL_INCLUDED

// These values are deliberately material uniforms rather than shader keywords.
// Every decal indicator owns one small material instance because URP's
// DecalProjector does not expose a custom MaterialPropertyBlock.
TEXTURE2D(_LengthsTex);
SAMPLER(sampler_LengthsTex);

float4 _MainColor;
float4 _FillColor;
float _Fill;
float _Brightness;
float _IndicatorType;
float _FOV;
float _DistortionAmount;
float _ConeCentered;
float _ConeInsetNormalized;
float _LengthTextureWidth;
float _CurveArcDegrees;
float _CurveDirection;
float _CurveOvalness;
float _CurveThicknessRatio;
float _CurveRenderedFraction;
float _PathScale;

void AimIndicatorDecal_float(
    UnityTexture2D MainTexture,
    float2 UV,
    out float4 RGBA)
{
    const float TwoPi = 6.28318530718;

    float2 sampleUV = UV;
    float shapeAlpha = 1.0;
    float fillMask = 0.0;
    float4 indicatorSample = 1.0;

    // 0 = cone, 1 = line/line-bounce, 2 = target, 3 = curved,
    // 4 = parabolic. The value is constant for each owned material instance,
    // so mobile compilers can cheaply flatten these branches.
    if (_IndicatorType < 0.5)
    {
        float fovRadians = radians(clamp(_FOV, 1.0, 360.0));
        float halfFov = fovRadians * 0.5;
        float2 localPosition;

        if (_ConeCentered > 0.5)
        {
            // FOV > 180 needs a square volume centered on the origin because
            // part of the cone points behind the indicator transform.
            localPosition = (UV - 0.5) * 2.0;
        }
        else
        {
            // The projector is a tight forward rectangle. Its width is
            // 2 * range * sin(FOV / 2), while its length is range.
            localPosition.x = (UV.x - 0.5) * (2.0 * sin(halfFov));
            localPosition.y = UV.y;
        }

        float radius = length(localPosition);
        float angle = atan2(localPosition.x, localPosition.y);
        float angle01 = saturate((angle + halfFov) / max(fovRadians, 0.0001));

        float textureWidth = max(_LengthTextureWidth, 1.0);
        float lengthU = (angle01 * (textureWidth - 1.0) + 0.5) / textureWidth;
        float hitLength = SAMPLE_TEXTURE2D(
            _LengthsTex,
            sampler_LengthsTex,
            float2(lengthU, 0.5)).r;
        float maxRadius = max(0.0, hitLength - _ConeInsetNormalized);

        float radialAA = max(fwidth(radius), 0.0005);
        shapeAlpha = saturate((maxRadius - radius) / radialAA + 0.5);

        if (_FOV < 359.9)
        {
            float angleAA = max(fwidth(angle), 0.0005);
            shapeAlpha *= saturate((halfFov - abs(angle)) / angleAA + 0.5);
        }

        // Cone textures are authored as a radial strip, matching the mesh
        // shader's original (0, distance) sampling convention.
        sampleUV = float2(0.0, saturate(radius + _DistortionAmount));
        indicatorSample = SAMPLE_TEXTURE2D(
            MainTexture.tex,
            MainTexture.samplerstate,
            sampleUV);
        fillMask = step(radius, saturate(_Fill + _DistortionAmount));
    }
    else if (_IndicatorType < 1.5)
    {
        sampleUV = float2(UV.x, UV.y * max(_PathScale, 1.0));
        indicatorSample = SAMPLE_TEXTURE2D(
            MainTexture.tex,
            MainTexture.samplerstate,
            sampleUV);
        fillMask = step(UV.y, saturate(_Fill));
    }
    else if (_IndicatorType < 2.5)
    {
        indicatorSample = SAMPLE_TEXTURE2D(
            MainTexture.tex,
            MainTexture.samplerstate,
            sampleUV);
        float radialDistance = distance(UV, float2(0.5, 0.5));
        fillMask = step(radialDistance, saturate(_Fill) * 0.5);
    }
    else if (_IndicatorType < 3.5)
    {
        // The curved projector encloses the full padded ellipse. Convert its UVs
        // back to ellipse space where the centerline has radius one.
        float ovalness = max(_CurveOvalness, 0.0001);
        float thicknessRatio = max(_CurveThicknessRatio, 0.0001);
        float normalizedX = (UV.x - 0.5) * (2.0 + thicknessRatio);
        float normalizedDepth = (0.5 - UV.y) *
            (2.0 + thicknessRatio / ovalness);
        float ellipseRadius = max(
            length(float2(normalizedX, normalizedDepth)),
            0.0001);

        // First-order ellipse signed distance in units of the lateral radius.
        // This keeps the visible strip thickness stable as ovalness changes.
        float2 ellipseDirection =
            float2(normalizedX, normalizedDepth) / ellipseRadius;
        float gradientLength = max(
            length(float2(ellipseDirection.x, ellipseDirection.y / ovalness)),
            0.0001);
        float signedDistance = (ellipseRadius - 1.0) / gradientLength;
        float halfThickness = thicknessRatio * 0.5;
        float distanceAA = max(fwidth(signedDistance), 0.0005);
        shapeAlpha = saturate(
            (halfThickness - abs(signedDistance)) / distanceAA + 0.5);

        float direction = _CurveDirection < 0.0 ? -1.0 : 1.0;
        // Decal projector UV.x already runs along indicator-local X after the
        // projector's ground-facing rotation, so LEFT/RIGHT match the mesh,
        // the collision path, and the tangent leaving the indicator origin.
        float curveAngle = atan2(direction * normalizedX, normalizedDepth);
        if (curveAngle < 0.0) curveAngle += TwoPi;

        float arcRadians = radians(clamp(_CurveArcDegrees, 1.0, 360.0));
        float visibleArc = arcRadians * saturate(_CurveRenderedFraction);
        if (visibleArc < TwoPi - 0.0001)
        {
            float angleAA = max(fwidth(curveAngle), 0.0005);
            shapeAlpha *= saturate((visibleArc - curveAngle) / angleAA + 0.5);
        }
        shapeAlpha *= step(0.0001, visibleArc);

        float pathFraction = saturate(curveAngle / max(visibleArc, 0.0001));
        float crossPath = saturate(signedDistance / thicknessRatio + 0.5);
        sampleUV = float2(crossPath, pathFraction * max(_PathScale, 1.0));
        indicatorSample = SAMPLE_TEXTURE2D(
            MainTexture.tex,
            MainTexture.samplerstate,
            sampleUV);
        fillMask = step(pathFraction, saturate(_Fill));
    }
    else
    {
        // A parabolic decal is the trajectory's top-down footprint. Its projected
        // path is straight while the DecalProjector conforms it to terrain height.
        sampleUV = float2(UV.x, UV.y * max(_PathScale, 1.0));
        indicatorSample = SAMPLE_TEXTURE2D(
            MainTexture.tex,
            MainTexture.samplerstate,
            sampleUV);
        fillMask = step(UV.y, saturate(_Fill));
    }

    float4 tint = lerp(_MainColor, _FillColor, fillMask);
    RGBA = indicatorSample * tint;
    RGBA.rgb *= max(_Brightness, 0.0);
    RGBA.a *= shapeAlpha;
}

#endif
