#ifndef KTH_LASER_SPLIT_INCLUDED
#define KTH_LASER_SPLIT_INCLUDED

void LaserShape_float(float4 UV, float4 Shape, float4 Split, float4 Extra, out float2 OutUV, out float Mask)
{
    float tiles = max(Extra.x, 1.0);
    float row = min(floor(UV.y * tiles), tiles - 1.0);
    float v = UV.y * tiles - row;

    float x = UV.x * Shape.x;
    float y = (v - 0.5) * Shape.y;
    float ay = abs(y);

    float gap = x >= Split.x ? (Split.y + (x - Split.x) * Split.z) * Split.w : 0.0;
    gap = max(gap, 0.0);

    float flare = Shape.w > 0.001 ? saturate(x / Shape.w) : 1.0;
    float hw = 0.5 * Extra.y * lerp(Shape.z, 1.0, flare);

    OutUV = float2(UV.x, (row + 0.5 + 0.5 * y / max(hw, 0.0001)) / tiles);
    Mask = (ay <= hw && ay >= gap) ? 1.0 : 0.0;
}

void LaserShape_half(half4 UV, half4 Shape, half4 Split, half4 Extra, out half2 OutUV, out half Mask)
{
    float2 o;
    float m;
    LaserShape_float(UV, Shape, Split, Extra, o, m);
    OutUV = o;
    Mask = m;
}

void LaserCombine_float(float4 Color, float Mask, out float3 RGB, out float Alpha)
{
    RGB = Color.rgb;
    Alpha = Color.a * Mask;
}

void LaserCombine_half(half4 Color, half Mask, out half3 RGB, out half Alpha)
{
    RGB = Color.rgb;
    Alpha = Color.a * Mask;
}

#endif
