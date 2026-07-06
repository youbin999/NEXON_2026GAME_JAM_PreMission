using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// EnemyPath 를 따라 이동하는 적.
/// - 밀치기/당기기: 경로 누적 거리를 조절(뒤로/앞으로).
/// - 정지: 일정 시간 이동 멈춤.
/// - 구덩이 낙하: 현재 셀에 바닥 타일이 없으면 낙하 처치(핵심 처치 방식).
/// - 접촉 데미지: 로봇과 같은 셀에 머무는 동안 주기적으로 로봇 HP를 깎는다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Enemy : MonoBehaviour
{
    /// <summary>현재 살아있는 모든 적(로봇 타겟팅용 레지스트리, 물리 콜라이더 불필요).</summary>
    public static readonly List<Enemy> All = new();

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.5f;

    [Header("Knockback")]
    [Tooltip("넉백/당김 1회가 완료되기까지의 트윈 시간(초).")]
    [SerializeField] private float knockbackTweenTime = 0.15f;

    [Header("Contact Damage (로봇을 공격)")]
    [SerializeField] private float contactDamageInterval = 1f;
    [SerializeField] private int contactDamage = 1;

    [Header("Base (기지 도달)")]
    [Tooltip("이 적이 기지에 도달하면 더해지는 쓰레기 값.")]
    [SerializeField] private int trashValue = 1;
    [SerializeField] public AudioClip trash_sound;
    [SerializeField] public AudioClip fall_sound;
    AudioSource aud;

    [Header("Sprites (선택)")]
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite surprisedSprite;

    [Header("Facing (선택)")]
    [Tooltip("이동 방향에 따라 스프라이트를 좌우 반전한다.")]
    [SerializeField] private bool flipByDirection = false;
    [Tooltip("원본 스프라이트가 왼쪽을 바라보고 있으면 체크(기본 적 진행 방향).")]
    [SerializeField] private bool spriteFacesLeft = true;
    

    private EnemyPath path;
    private float distance;          // 경로 누적 거리
    private bool tweening;           // 넉백 트윈 중
    private float stopTimer;         // 정지 남은 시간
    private float contactTimer;      // 접촉 데미지 누적
    private bool dead;
    private float lastX;
    private bool lastXInit;

    private SpriteRenderer sr;
    private SpriteAnimator animator;
    private Sprite walkSprite;       // 이동 중 표시할 기본 스프라이트(놀람 해제 시 복원용)

    public bool IsAlive => !dead;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        animator = GetComponent<SpriteAnimator>();
        if (sr != null) walkSprite = sr.sprite;   // 프리팹 기본(이동) 스프라이트를 기억
        this.aud = GetComponent<AudioSource>();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    /// <summary>스포너가 호출: 이동할 경로를 주입하고 시작 위치로 배치.</summary>
    public void Init(EnemyPath assignedPath)
    {
        path = assignedPath;
        distance = 0f;
        if (path != null) transform.position = ApplyZ(path.GetPositionAtDistance(0f));
        PlayWalk();
    }

    void Update()
    {
        if (dead || path == null) return;

        // 정지 상태
        if (stopTimer > 0f)
        {
            stopTimer -= Time.deltaTime;
            if (stopTimer <= 0f) PlayWalk();
            CheckPit();
            if (dead) return;
            CheckBase();
            if (dead) return;
            CheckContact();
            UpdateFacing();
            return;
        }

        // 넉백 중이 아니면 경로를 따라 전진
        if (!tweening)
        {
            distance += moveSpeed * Time.deltaTime;
            transform.position = ApplyZ(path.GetPositionAtDistance(distance));
            if (path.ReachedEnd(distance)) { ReachBase(); return; }
        }

        CheckPit();
        if (dead) return;
        CheckBase();
        if (dead) return;
        CheckContact();
        UpdateFacing();
    }

    private Vector3 ApplyZ(Vector3 p) { p.z = transform.position.z; return p; }

    private void UpdateFacing()
    {
        if (!flipByDirection || sr == null) return;
        float x = transform.position.x;
        if (!lastXInit) { lastX = x; lastXInit = true; return; }
        float dx = x - lastX;
        lastX = x;
        if (Mathf.Abs(dx) < 0.0001f) return;
        bool movingRight = dx > 0f;
        sr.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    /// <summary>
    /// 지정한 월드 방향으로 적을 민다(칸 단위). 방향은 로봇마다 배치 시 WASD로 정한다.
    /// tiles &gt; 0 : 지정 방향으로, tiles &lt; 0 : 반대 방향으로 이동.
    /// 밀린 경로 상에 바닥 없는 칸(구덩이)이 있으면 낙하 처치된다.
    /// 살아남으면 밀린 위치에서 경로에 다시 붙어 진행을 이어간다.
    /// </summary>
    public void ApplyKnockback(Vector2 worldDir, int tiles)
    {
        if (dead || tiles == 0 || worldDir == Vector2.zero) return;
        float cell = GameField.Instance != null ? GameField.Instance.CellSize : 1f;
        Vector3 delta = (Vector3)worldDir.normalized * (tiles * cell);
        StopAllCoroutines();
        StartCoroutine(KnockbackRoutine(transform.position + delta));
    }

    private IEnumerator KnockbackRoutine(Vector3 targetPos)
    {
        tweening = true;
        Vector3 start = transform.position;
        targetPos.z = start.z;
        float t = 0f;
        float dur = Mathf.Max(0.01f, knockbackTweenTime);
        while (t < dur)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(start, targetPos, t / dur);
            CheckPit();
            if (dead) yield break;
            yield return null;
        }
        transform.position = targetPos;
        // 살아남았으면 밀린 위치에서 경로에 재투영해 진행도를 이어감
        if (path != null) distance = path.GetNearestDistance(transform.position);
        tweening = false;
    }

    /// <summary>지정 시간 동안 이동을 멈춘다(중첩 시 더 긴 쪽 유지).</summary>
    public void Stop(float duration)
    {
        if (dead) return;
        stopTimer = Mathf.Max(stopTimer, duration);
        if (surprisedSprite != null)
        {
            if (animator != null) animator.SetSprite(surprisedSprite);
            else if (sr != null) sr.sprite = surprisedSprite;
        }
    }

    private void CheckPit()
    {
        if (dead || GameField.Instance == null) return;
        var cell = GameField.Instance.WorldToCell(transform.position);
        if (!GameField.Instance.IsGround(cell)) FallIntoPit();
    }

    /// <summary>
    /// 사망시 처리: 낙하 애니메이션 재생 후 소멸.
    /// 오디오 처리
    /// </summary>
    private void FallIntoPit()
    {
        if (dead) return;
        dead = true;
        StopAllCoroutines();

        if (animator != null && sr != null) animator.SetSprite(sr.sprite);
        StartCoroutine(FallRoutine());
        this.aud.PlayOneShot(this.fall_sound);

    }

    private IEnumerator FallRoutine()
    {
        float t = 0f;
        const float dur = 0.6f;
        const float totalSpin = 540f;   // 낙하 중 총 회전 각도(도)
        const float fallSpeed = 2.5f;   // 아래로 떨어지는 속도

        Vector3 startScale = transform.localScale;   // 확대 없이 현재 크기에서 시작
        float startZ = transform.eulerAngles.z;
        Color c = sr != null ? sr.color : Color.white;

        while (t < dur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / dur);   // 0 → 1
            float k = 1f - u;                    // 1 → 0

            transform.localScale = startScale * k;                                  // 점차 작아짐
            transform.rotation = Quaternion.Euler(0f, 0f, startZ - totalSpin * u);  // 회전
            transform.position += Vector3.down * (fallSpeed * Time.deltaTime);      // 낙하
            if (sr != null) { c.a = k; sr.color = c; }                              // 페이드아웃
            yield return null;
        }
        Destroy(gameObject);
    }

    /// <summary>경로 끝 도달 = 기지 도달로 취급.</summary>
    private void ReachBase()
    {
        ArriveAtBase();
    }

    /// <summary>기지 반경 안에 들어왔는지 확인하고, 도달했으면 쓰레기를 적립한다.</summary>
    private void CheckBase()
    {
        if (dead || HomeBase.Instance == null) return;
        float r = HomeBase.Instance.ReachRadius;
        if ((transform.position - HomeBase.Instance.Position).sqrMagnitude <= r * r)
        ArriveAtBase();
        

    }

    /// <summary>기지에 도달: 쓰레기 값을 더하고 소멸한다.</summary>
    private void ArriveAtBase()
    {
        this.aud.PlayOneShot(this.trash_sound);

        if (dead) return;
        dead = true;
        StopAllCoroutines();
        if (HomeBase.Instance != null) HomeBase.Instance.AddTrash(trashValue);
        Destroy(gameObject);
    }

    private void CheckContact()
    {
        if (dead || GameField.Instance == null) return;
        var cell = GameField.Instance.WorldToCell(transform.position);
        var robot = GameField.Instance.GetRobot(cell);
        if (robot == null) { contactTimer = 0f; return; }

        contactTimer += Time.deltaTime;
        if (contactTimer >= contactDamageInterval)
        {
            contactTimer = 0f;
            robot.TakeDamage(contactDamage);
        }
    }

    private void PlayWalk()
    {
        // 걷기 프레임이 지정돼 있으면 애니메이션 재생.
        if (animator != null && walkFrames != null && walkFrames.Length > 0)
        {
            animator.Play(walkFrames, true);
            return;
        }
        // 걷기 프레임이 없으면(이동을 단일 스프라이트로 표현) 놀람 스프라이트가 남지 않도록
        // 기억해 둔 이동용 기본 스프라이트로 되돌린다.
        if (sr != null && walkSprite != null)
        {
            if (animator != null) animator.SetSprite(walkSprite);
            else sr.sprite = walkSprite;
        }
    }
}
