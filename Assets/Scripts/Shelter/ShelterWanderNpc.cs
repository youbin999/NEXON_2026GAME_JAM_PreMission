using UnityEngine;

/// <summary>
/// 기지(shelter) 바닥 타일 위를 어슬렁거리는 스프라이트 NPC.
/// 프리팹 없이 <see cref="ShelterTrashCrowd"/> 가 런타임에 스프라이트로 만들어 붙인다.
/// - 바닥 영역(IWanderArea) 안에서 임의의 목표점을 골라 걸어가고, 잠시 멈췄다 다시 이동한다.
/// - NPC 끼리 물리(콜라이더/리지드바디) 없음: 서로 통과하며 겹칠 수 있다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ShelterWanderNpc : MonoBehaviour
{
    /// <summary>NPC 가 돌아다닐 수 있는 바닥 영역 공급자(타일맵 등).</summary>
    public interface IWanderArea
    {
        /// <summary>해당 월드 좌표가 걸어다닐 수 있는 바닥인지.</summary>
        bool Contains(Vector3 world);
        /// <summary>영역 안의 임의 바닥 점.</summary>
        Vector3 RandomPoint();
    }

    private IWanderArea area;
    private float moveSpeed;
    private Vector2 pauseRange;   // (최소, 최대) 정지 대기 시간
    private float wanderRadius;   // 다음 목표를 현재 위치 기준 이 반경 안에서 고른다
    private bool spriteFacesLeft; // 원본 스프라이트가 왼쪽을 보고 있는지

    private SpriteRenderer sr;
    private Vector3 target;
    private float pauseTimer;
    private bool moving;

    /// <summary>스포너가 생성 직후 호출: 이동 파라미터와 배회 영역을 주입한다.</summary>
    public void Init(IWanderArea area, float moveSpeed, Vector2 pauseRange, float wanderRadius, bool spriteFacesLeft)
    {
        this.area = area;
        this.moveSpeed = moveSpeed;
        this.pauseRange = pauseRange;
        this.wanderRadius = wanderRadius;
        this.spriteFacesLeft = spriteFacesLeft;

        sr = GetComponent<SpriteRenderer>();
        PickNewTarget();

        // 무리가 동시에 출발하지 않도록 시작은 랜덤 대기부터.
        pauseTimer = Random.Range(0f, Mathf.Max(0.01f, pauseRange.y));
        moving = false;
    }

    void Update()
    {
        if (area == null) return;

        if (!moving)
        {
            pauseTimer -= Time.deltaTime;
            if (pauseTimer <= 0f) { PickNewTarget(); moving = true; }
            return;
        }

        Vector3 pos = transform.position;
        Vector3 to = target - pos; to.z = 0f;
        float dist = to.magnitude;

        if (dist <= 0.02f)
        {
            // 도착: 잠시 멈췄다가 다음 목표로.
            moving = false;
            pauseTimer = Random.Range(pauseRange.x, pauseRange.y);
            return;
        }

        Vector3 step = to / dist * (moveSpeed * Time.deltaTime);
        if (step.magnitude >= dist) transform.position = new Vector3(target.x, target.y, pos.z);
        else transform.position = pos + step;

        // 진행 방향에 따라 좌우 반전.
        if (Mathf.Abs(to.x) > 0.001f && sr != null)
        {
            bool movingRight = to.x > 0f;
            sr.flipX = spriteFacesLeft ? movingRight : !movingRight;
        }
    }

    /// <summary>현재 위치 주변 바닥에서 목표점을 고른다. 여러 번 실패하면 영역 전체에서 랜덤.</summary>
    private void PickNewTarget()
    {
        for (int i = 0; i < 12; i++)
        {
            Vector2 off = Random.insideUnitCircle * wanderRadius;
            Vector3 cand = transform.position + new Vector3(off.x, off.y, 0f);
            if (area.Contains(cand)) { cand.z = transform.position.z; target = cand; return; }
        }
        Vector3 p = area.RandomPoint();
        p.z = transform.position.z;
        target = p;
    }
}
