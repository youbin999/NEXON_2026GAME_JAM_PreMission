using UnityEngine;

/// <summary>
/// 로봇의 공격(능력) 스크립트.
/// 능력은 두 개의 조절 가능한 필드로 통합된다:
///  - knockbackTiles: 양수=뒤로 밀기, 음수=앞으로 당기기, 0=밀지 않음 (밀치기 거리를 여기서 쉽게 조절)
///  - stopDuration : 적을 멈추는 시간(초), 0이면 멈춤 없음
///
/// 프리팹별 설정 예:
///  push  밀치기  : knockbackTiles = +1
///  charge 어깨빵  : knockbackTiles = +3
///  pull  일로와  : knockbackTiles = -2
///  stop  멈춰    : knockbackTiles =  0, stopDuration = 1
/// </summary>
public class RobotAttack : MonoBehaviour
{
    [Header("능력 파라미터")]
    [Tooltip("양수=뒤로 밀기(경로 역방향), 음수=앞으로 당기기(경로 순방향), 0=밀지 않음. 단위: 타일(칸).")]
    [SerializeField] private int knockbackTiles = 1;

    [Tooltip("적을 멈추는 시간(초). 0이면 멈춤 없음.")]
    [SerializeField] private float stopDuration = 0f;

    [Tooltip("적을 밀 월드 방향. 로봇 배치 직전 WASD로 설정된다(기본 오른쪽).")]
    [SerializeField] private Vector2 pushDirection = Vector2.right;

    public int KnockbackTiles { get => knockbackTiles; set => knockbackTiles = value; }
    public float StopDuration { get => stopDuration; set => stopDuration = value; }
    public Vector2 PushDirection { get => pushDirection; set => pushDirection = value; }

    private RobotAttackFx fx;

    void Awake()
    {
        fx = GetComponent<RobotAttackFx>();
    }

    /// <summary>대상 적에게 능력을 적용한다.</summary>
    public void Perform(Enemy enemy)
    {
        if (enemy == null || !enemy.IsAlive) return;
        if (knockbackTiles != 0) enemy.ApplyKnockback(pushDirection, knockbackTiles);
        if (stopDuration > 0f) enemy.Stop(stopDuration);
    }

    /// <summary>공격 확정 시 1회 호출: 전방(pushDirection)으로 레이저 이펙트를 그린다.</summary>
    public void PlayFx()
    {
        if (fx == null) return;
        float cell = GameField.Instance != null ? GameField.Instance.CellSize : 1f;
        fx.Play(pushDirection, cell);
    }
}
