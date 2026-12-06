using UnityEngine;

// 레이저 프리팹에 붙음. 모양은 프리팹 파티클에서 바꾸고 여기선 위치, 방향, 길이, 굵기만 맞춤
// root(시작 쪽 가늘어지는 부분), body, tip(둥근 끝)은 파티클 1개씩이고 트랜스폼 스케일로 늘린다
// body는 KTH_LaserSplit 셰이더 그래프 머티리얼을 씀 : 원뿔로 넓어지고, 막으면 가운데가 삼각형으로 갈라짐
public class KTH_LaserBeam : MonoBehaviour
{
    private const float BaseWidth = 1.2f; // 프리팹 파티클 크기를 맞춘 굵기
    private static readonly int ShapeId = Shader.PropertyToID("_Shape");
    private static readonly int SplitId = Shader.PropertyToID("_Split");
    private static readonly int ExtraId = Shader.PropertyToID("_Extra");

    [SerializeField] private Transform root;
    [SerializeField] private Transform body;
    [SerializeField] private Transform tip;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private ParticleSystem impact;
    [SerializeField] private float rootLength = 2f;

    [Header("원뿔")]
    [SerializeField, Range(0.05f, 1f)] private float startRatio = 0.35f; // 보스 쪽 굵기 비율
    [SerializeField] private float flareLength = 10f;                    // 이 거리까지 가면 최대 굵기

    [Header("갈라짐")]
    [SerializeField] private float splitOffset = 0.25f;  // 막는 지점에서 이만큼 뒤에서 갈라짐
    [SerializeField] private float splitStartGap = 0f;   // 갈라지는 순간 틈 반폭 (0이면 뾰족한 꼭짓점)
    [SerializeField] private float splitAngle = 16f;     // 틈 한쪽이 벌어지는 각도
    [SerializeField] private float openSpeed = 6f;       // 열리고 닫히는 속도

    private ParticleSystem[] pieces;
    private float tiles = 1f;
    private ParticleSystemRenderer bodyRenderer;
    private MaterialPropertyBlock block;
    private float length = 1f;
    private float width;
    private bool splitOn;
    private float splitDistance;
    private float open;
    private float sparkRate;
    private ParticleSystem.MinMaxCurve sparkSize, sparkSpeed, impactSize, impactSpeed;
    private float impactRadius;

    private void Awake()
    {
        pieces = new[] { root.GetComponent<ParticleSystem>(), body.GetComponent<ParticleSystem>(), tip.GetComponent<ParticleSystem>() };
        bodyRenderer = body.GetComponent<ParticleSystemRenderer>();
        block = new MaterialPropertyBlock();
        // body는 Texture Sheet Animation(세로 칸)을 써서 셰이더가 칸 안 좌표로 계산해야 함
        var sheet = body.GetComponent<ParticleSystem>().textureSheetAnimation;
        tiles = sheet.enabled ? sheet.numTilesY : 1;
        sparkRate = sparks.emission.rateOverTimeMultiplier;
        sparkSize = sparks.main.startSize;
        sparkSpeed = sparks.main.startSpeed;
        impactSize = impact.main.startSize;
        impactSpeed = impact.main.startSpeed;
        impactRadius = impact.shape.radius;
        Stop();
    }

    public void Fire()
    {
        width = 0f;
        splitOn = false;
        open = 0f;
        Refresh();
        foreach (ParticleSystem p in pieces) p.Play();
        sparks.Play();
    }

    public void SetWidth(float w)
    {
        width = Mathf.Max(0f, w);
        Refresh();
    }

    public void Aim(Vector2 origin, Vector2 dir, float len)
    {
        if (dir.sqrMagnitude < 0.000001f) dir = Vector2.right;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(new Vector3(origin.x, origin.y, transform.position.z), Quaternion.Euler(0, 0, angle));
        length = Mathf.Max(0.01f, len);
        Refresh();
    }

    // 막는 지점 거리. 음수면 닫힘
    public void SetSplit(float distance)
    {
        splitOn = distance >= 0f;
        if (splitOn) splitDistance = distance;
        Refresh();
    }

    public void SetImpact(bool on)
    {
        if (on && !impact.isEmitting) impact.Play();
        else if (!on && impact.isEmitting) impact.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    public void Stop()
    {
        foreach (ParticleSystem p in pieces) p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        impact.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        splitOn = false;
        open = 0f;
    }

    private void Update()
    {
        float target = splitOn ? 1f : 0f;
        if (Mathf.Approximately(open, target)) return;
        open = Mathf.MoveTowards(open, target, openSpeed * Time.deltaTime);
        Refresh();
    }

    private float Ratio(float x)
    {
        return Mathf.Lerp(startRatio, 1f, flareLength > 0.01f ? Mathf.Clamp01(x / flareLength) : 1f);
    }

    private void Refresh()
    {
        float scale = width / BaseWidth;
        float tipLen = Mathf.Min(width * 0.5f, length * 0.3f);
        float rootLen = Mathf.Min(rootLength * scale, (length - tipLen) * 0.3f);
        float bodyLen = Mathf.Max(0.01f, length - tipLen - rootLen);
        bool splitting = open > 0f;

        // 셰이더 값은 body 시작 기준 월드 거리
        float ease = Mathf.SmoothStep(0f, 1f, open);
        float splitX = splitDistance + splitOffset - rootLen;
        float slope = Mathf.Tan(splitAngle * Mathf.Deg2Rad);

        // root 끝 굵기 = body 시작 굵기, tip 굵기 = body 끝 굵기 (가운데가 파이는 중엔 tip 숨김)
        Place(root, 0f, rootLen, width * Ratio(rootLen));
        Place(body, rootLen, bodyLen, width);
        Place(tip, rootLen + bodyLen, tipLen, splitting ? 0f : width * Ratio(length));

        block.SetVector(ShapeId, new Vector4(bodyLen, width, Ratio(rootLen), Mathf.Max(0.01f, flareLength - rootLen)));
        block.SetVector(SplitId, new Vector4(splitX, splitStartGap, slope, ease));
        block.SetVector(ExtraId, new Vector4(tiles, width, 0f, 0f));
        bodyRenderer.SetPropertyBlock(block);

        // 굵기에 맞춰 도트 크기랑 속도도 같이 키움
        var sMain = sparks.main;
        sMain.startSize = Scaled(sparkSize, scale);
        sMain.startSpeed = Scaled(sparkSpeed, scale);
        var sShape = sparks.shape;
        sShape.radius = length * 0.5f;
        sShape.position = new Vector3(length * 0.5f, 0f, 0f);
        var sEmission = sparks.emission;
        sEmission.rateOverTimeMultiplier = width > 0.01f ? sparkRate * length : 0f;

        var iMain = impact.main;
        iMain.startSize = Scaled(impactSize, scale);
        iMain.startSpeed = Scaled(impactSpeed, scale);
        var iShape = impact.shape;
        iShape.radius = impactRadius * Mathf.Max(scale, 0.01f);
        impact.transform.localPosition = new Vector3(splitting ? splitDistance : length, 0f, 0f);
    }

    private static ParticleSystem.MinMaxCurve Scaled(ParticleSystem.MinMaxCurve c, float s)
    {
        return new ParticleSystem.MinMaxCurve(c.constantMin * s, c.constantMax * s);
    }

    private static void Place(Transform piece, float start, float len, float w)
    {
        piece.localPosition = new Vector3(start + len * 0.5f, 0f, 0f);
        piece.localScale = new Vector3(Mathf.Max(len, 0.0001f), Mathf.Max(w, 0.0001f), 1f);
    }
}
