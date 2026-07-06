using UnityEngine;

/// <summary>
/// 로봇 공격 시 레이저/번쩍임 이펙트를 생성한다. 프리팹마다 type/색/길이만 다르게 설정한다.
/// 런타임에 흰색 사각/원형(링) 스프라이트를 만들어 쓰므로 별도 에셋·머티리얼 세팅이 필요 없다.
/// Robot 이 공격을 확정한 순간 RobotAttack.PlayFx() 를 통해 Play() 가 호출된다.
///
/// 종류별 권장 설정:
///  - 밀기(push)   : Beam,          forwardTiles = 1
///  - 어깨빵(charge): Beam,          forwardTiles = 2
///  - 당기기(pull)  : ShrinkingBeam, forwardTiles = 1 (앞끝이 로봇 쪽으로 줄어듦)
///  - 멈춰(stop)    : CircleFlash,   forwardTiles = 원 반지름(칸), 붉은색
/// </summary>
public class RobotAttackFx : MonoBehaviour
{
    public enum FxType { Beam, ShrinkingBeam, CircleFlash }

    [SerializeField] private FxType type = FxType.Beam;
    [Tooltip("Beam/ShrinkingBeam: 빔 길이(칸). CircleFlash: 원 반지름(칸).")]
    [SerializeField] private float forwardTiles = 1f;
    [SerializeField] private Color color = new Color(1f, 0.25f, 0.25f, 1f);
    [Tooltip("빔 두께(월드 단위). CircleFlash 에서는 사용 안 함.")]
    [SerializeField] private float width = 0.22f;
    [Tooltip("이펙트 지속 시간(초).")]
    [SerializeField] private float duration = 0.2f;
    [Tooltip("빔 시작점을 로봇 중심에서 앞으로 띄우는 거리(월드 단위).")]
    [SerializeField] private float startOffset = 0.3f;
    [Tooltip("렌더 정렬 순서(로봇/적보다 위).")]
    [SerializeField] private int sortingOrder = 20;

    private static Sprite quadSprite;
    private static Sprite ringSprite;

    /// <summary>공격 방향(전방)과 셀 크기를 받아 이펙트를 1회 생성한다.</summary>
    public void Play(Vector2 dir, float cellSize)
    {
        Vector2 d = dir.sqrMagnitude < 1e-6f ? Vector2.right : dir.normalized;
        var go = new GameObject("RobotAttackFx");
        var inst = go.AddComponent<AttackFxInstance>();

        if (type == FxType.CircleFlash)
        {
            float diameter = Mathf.Max(0.05f, forwardTiles * 2f * cellSize);
            go.transform.position = transform.position;
            inst.InitCircle(RingSprite(), color, diameter, duration, sortingOrder);
        }
        else
        {
            float length = Mathf.Max(0.02f, forwardTiles * cellSize);
            Vector3 start = transform.position + (Vector3)(d * startOffset);
            start.z = transform.position.z;
            inst.InitBeam(QuadSprite(), color, start, d, length, width, duration,
                          type == FxType.ShrinkingBeam, sortingOrder);
        }
    }

    // 1x1 월드 단위 흰색 사각 스프라이트(빔용). 스케일로 길이/두께를 만든다.
    private static Sprite QuadSprite()
    {
        if (quadSprite == null)
        {
            var tex = Texture2D.whiteTexture;
            quadSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                                       new Vector2(0.5f, 0.5f), tex.width);
        }
        return quadSprite;
    }

    // 부드러운 링(원형 레이저)용 1 월드 단위 스프라이트.
    private static Sprite RingSprite()
    {
        if (ringSprite == null)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            float r = size * 0.5f;
            float inner = r * 0.62f;
            float mid = (inner + r) * 0.5f;
            float half = (r - inner) * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 1f - Mathf.Clamp01(Mathf.Abs(dist - mid) / half); // 링 중앙 1 → 안팎 0
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
                                       new Vector2(0.5f, 0.5f), size);
        }
        return ringSprite;
    }
}

/// <summary>RobotAttackFx 가 생성하는 단발 이펙트. 스스로 애니메이션 후 소멸한다(로봇 수명과 무관).</summary>
public class AttackFxInstance : MonoBehaviour
{
    private enum Mode { Beam, ShrinkBeam, Circle }

    private Mode mode;
    private SpriteRenderer sr;
    private Color color;
    private float duration, elapsed;

    // beam
    private Vector3 start;
    private Vector2 dir;
    private float length, width;

    // circle
    private float diameter;

    public void InitBeam(Sprite sprite, Color color, Vector3 start, Vector2 dir,
                         float length, float width, float duration, bool shrink, int sortingOrder)
    {
        mode = shrink ? Mode.ShrinkBeam : Mode.Beam;
        Setup(sprite, color, duration, sortingOrder);
        this.start = start; this.dir = dir; this.length = length; this.width = width;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        ApplyBeam(length, color.a);   // 첫 프레임부터 보이도록
    }

    public void InitCircle(Sprite sprite, Color color, float diameter, float duration, int sortingOrder)
    {
        mode = Mode.Circle;
        Setup(sprite, color, duration, sortingOrder);
        this.diameter = diameter;
        transform.localScale = new Vector3(diameter * 0.8f, diameter * 0.8f, 1f);
    }

    private void Setup(Sprite sprite, Color color, float duration, int sortingOrder)
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        this.color = color;
        this.duration = Mathf.Max(0.01f, duration);
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float u = Mathf.Clamp01(elapsed / duration);

        switch (mode)
        {
            case Mode.Beam:
                ApplyBeam(length, color.a * (1f - u));           // 길이 유지, 서서히 페이드아웃
                break;
            case Mode.ShrinkBeam:
                ApplyBeam(Mathf.Lerp(length, 0f, u), color.a);   // 앞끝이 로봇 쪽으로 줄어듦
                break;
            case Mode.Circle:
                float a = Mathf.Sin(u * Mathf.PI);               // 0 → 1 → 0 번쩍
                float s = diameter * Mathf.Lerp(0.8f, 1.12f, u);
                transform.localScale = new Vector3(s, s, 1f);
                var c = color; c.a = color.a * a; sr.color = c;
                break;
        }

        if (elapsed >= duration) Destroy(gameObject);
    }

    // 빔: 근원(로봇 쪽)은 start 에 고정, 길이 len 으로 앞으로 뻗는다.
    private void ApplyBeam(float len, float alpha)
    {
        transform.localScale = new Vector3(len, width, 1f);
        transform.position = start + (Vector3)(dir * (len * 0.5f));
        var c = color; c.a = alpha; sr.color = c;
    }
}
