#ifndef KTH_LASER_SPLIT_INCLUDED
#define KTH_LASER_SPLIT_INCLUDED

// 레이저 body 파티클용. UV.x = 빔 길이 방향, UV.y = 폭 방향
// Shape : x = 길이(월드), y = 파티클 쿼드 폭(월드), z = 시작 굵기 비율, w = 최대 굵기까지 거리(월드)
// Split : x = 갈라지는 위치(월드, body 시작 기준), y = 시작 틈 반폭, z = 벌어지는 기울기(tan), w = 열림 0~1
// Extra : x = Texture Sheet Animation 세로 칸 수, y = 빔 굵기(월드)
// 빔을 원뿔로 좁히고, 막으면 바깥은 그대로 두고 가운데만 삼각형으로 파냄
// 텍스처는 원래 무늬 그대로 (바깥 진한 띠는 그대로, 가운데 코어만 잘림)
void LaserShape_float(float4 UV, float4 Shape, float4 Split, float4 Extra, out float2 OutUV, out float Mask)
{
    // 파티클 UV.y는 시트 한 칸 범위만 들어와서 칸 안 좌표로 바꿈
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
