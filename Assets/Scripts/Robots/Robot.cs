using UnityEngine;

/// <summary>
/// 배치되는 로봇. 모든 로봇 공통:
///  - HP = 3 (기본), 코스트(기본 1), 공격 쿨다운.
///  - 매 프레임 사거리(attackRange) 반경 내 가장 가까운 적을 찾아 쿨다운마다 RobotAttack.Perform 호출.
/// 실제 능력(밀치기 거리/정지)은 RobotAttack 에서 설정한다.
/// 4종 로봇은 이 컴포넌트 + RobotAttack 의 인스펙터 값과 스프라이트만 다른 프리팹 변형으로 만든다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(RobotAttack))]
public class Robot : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private int maxHp = 3;
    [Tooltip("설치 코스트(기본 1). 로봇마다 다르게 설정 가능.")]
    [SerializeField] private int cost = 1;

    [Header("Attack")]
    [Tooltip("감지/공격 대상: 바라보는 방향(PushDirection)으로 이 칸 수만큼 앞의 셀. 기본 1 = 바로 한 칸 앞.")]
    [Min(1)] [SerializeField] private int attackCellsAhead = 1;
    [SerializeField] private float attackCooldown = 1f;
    [Tooltip("적을 인지한 뒤 실제로 미는 데 걸리는 준비 시간(초).")]
    [SerializeField] private float attackDelay = 0.3f;

    [Header("Animation (선택)")]
    [SerializeField] private Sprite[] idleFrames;

    [Header("Sound)")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private AudioClip installSound;

    private int hp;
    private float cooldownTimer;
    private float windupTimer;   // 적 인지 후 공격까지의 준비 경과 시간
    private RobotAttack attack;
    private SpriteAnimator animator;
    private Vector3Int cell;
    private bool placed;

    public int Cost => cost;
    public int Hp => hp;
    public int MaxHp => maxHp;

    void Awake()
    {
        hp = maxHp;
        attack = GetComponent<RobotAttack>();
        animator = GetComponent<SpriteAnimator>();
    }

    void Start()
    {
        if (animator != null && idleFrames != null && idleFrames.Length > 0)
            animator.Play(idleFrames, true);
    }

    /// <summary>배치기가 호출: 점유한 셀을 기록한다(파괴 시 반납용). 방향 화살표는 RobotPlacer가 붙인다.</summary>
    public void OnPlaced(Vector3Int placedCell)
    {
        cell = placedCell;
        placed = true;
        GetComponent<AudioSource>().PlayOneShot(installSound);
    }

    void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
            return;
        }

        // 사거리 안에 적이 없으면 준비 시간 초기화.
        if (!HasEnemyInRange())
        {
            windupTimer = 0f;
            return;
        }

        // 적을 인지한 뒤 attackDelay 만큼 기다렸다가 공격(무리 전체를 한 번에).
        windupTimer += Time.deltaTime;
        if (windupTimer < attackDelay) return;

        windupTimer = 0f;
        if (AttackEnemiesInRange() > 0)
        {
            cooldownTimer = attackCooldown;
            attack.PlayFx();   // 공격 확정 순간 레이저 이펙트 1회
            GetComponent<AudioSource>().PlayOneShot(attackSound);
        }
    }

    /// <summary>바라보는 방향으로 한 칸 앞 셀(감지/공격 대상 셀).</summary>
    private Vector3Int TargetCell()
    {
        var gf = GameField.Instance;
        Vector3Int origin = placed ? cell : (gf != null ? gf.WorldToCell(transform.position) : Vector3Int.zero);
        return origin + FacingStep() * Mathf.Max(1, attackCellsAhead);
    }

    /// <summary>PushDirection 을 4방향 셀 스텝(정수)으로 변환한다.</summary>
    private Vector3Int FacingStep()
    {
        Vector2 d = attack != null ? attack.PushDirection : Vector2.right;
        if (Mathf.Abs(d.x) >= Mathf.Abs(d.y))
            return new Vector3Int(d.x >= 0f ? 1 : -1, 0, 0);
        return new Vector3Int(0, d.y >= 0f ? 1 : -1, 0);
    }

    /// <summary>대상 셀 안에 살아있는 적이 하나라도 있는지(준비 시간 게이팅용).</summary>
    private bool HasEnemyInRange()
    {
        var gf = GameField.Instance;
        if (gf == null) return false;
        Vector3Int target = TargetCell();
        var list = Enemy.All;
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || !e.IsAlive) continue;
            if (gf.WorldToCell(e.transform.position) == target) return true;
        }
        return false;
    }

    /// <summary>대상 셀 안의 모든 적(무리)에게 공격을 적용하고, 영향받은 수를 반환한다.</summary>
    private int AttackEnemiesInRange()
    {
        var gf = GameField.Instance;
        if (gf == null) return 0;
        int count = 0;
        Vector3Int target = TargetCell();
        var list = Enemy.All;
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || !e.IsAlive) continue;
            if (gf.WorldToCell(e.transform.position) == target)
            {
                attack.Perform(e);
                count++;
            }
        }
        return count;
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;
        hp -= amount;
        if (hp <= 0) Die();
    }

    private void Die()
    {
        FreeCell();
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        FreeCell();
    }

    private void FreeCell()
    {
        if (placed && GameField.Instance != null)
        {
            GameField.Instance.Free(cell);
            placed = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        // 바라보는 방향 한 칸 앞(대상 셀)을 표시.
        var gf = GameField.Instance;
        var atk = attack != null ? attack : GetComponent<RobotAttack>();
        Vector2 d = atk != null ? atk.PushDirection : Vector2.right;
        Vector3Int step = Mathf.Abs(d.x) >= Mathf.Abs(d.y)
            ? new Vector3Int(d.x >= 0f ? 1 : -1, 0, 0)
            : new Vector3Int(0, d.y >= 0f ? 1 : -1, 0);
        int ahead = Mathf.Max(1, attackCellsAhead);

        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
        if (gf != null)
        {
            Vector3Int origin = gf.WorldToCell(transform.position);
            Vector3 center = gf.CellCenter(origin + step * ahead);
            Gizmos.DrawWireCube(center, new Vector3(gf.CellSize, gf.CellSize, 0.1f));
        }
        else
        {
            Gizmos.DrawWireCube(transform.position + (Vector3)step * ahead, Vector3.one);
        }
    }
}
