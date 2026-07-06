using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 디자이너가 씬에서 직접 지정하는 적 이동 경로.
/// waypoints 목록(없으면 자식 Transform 순서)을 따라 누적 거리 기반으로 위치를 계산한다.
/// Scene 뷰에 Gizmo 로 경로를 그려서 시각적으로 배치할 수 있다.
/// </summary>
public class EnemyPath : MonoBehaviour
{
    [Tooltip("경로 지점들(진행 순서대로). 비워두면 이 오브젝트의 자식 Transform 을 순서대로 사용한다.")]
    [SerializeField] private List<Transform> waypoints = new();

    private readonly List<Transform> childCache = new();

    private List<Transform> Points
    {
        get
        {
            if (waypoints != null && waypoints.Count > 0) return waypoints;
            childCache.Clear();
            for (int i = 0; i < transform.childCount; i++) childCache.Add(transform.GetChild(i));
            return childCache;
        }
    }

    public int Count => Points.Count;

    public Vector3 StartPosition
    {
        get
        {
            var pts = Points;
            return pts.Count > 0 && pts[0] != null ? pts[0].position : transform.position;
        }
    }

    public float TotalLength
    {
        get
        {
            var pts = Points;
            float len = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                if (pts[i] == null || pts[i - 1] == null) continue;
                len += Vector3.Distance(pts[i - 1].position, pts[i].position);
            }
            return len;
        }
    }

    /// <summary>경로 시작점에서 distance 만큼 진행한 월드 위치. 범위를 벗어나면 양끝으로 클램프.</summary>
    public Vector3 GetPositionAtDistance(float distance)
    {
        var pts = Points;
        if (pts.Count == 0) return transform.position;
        if (pts.Count == 1) return pts[0] != null ? pts[0].position : transform.position;
        if (distance <= 0f) return pts[0].position;

        float remaining = distance;
        for (int i = 1; i < pts.Count; i++)
        {
            if (pts[i] == null || pts[i - 1] == null) continue;
            float seg = Vector3.Distance(pts[i - 1].position, pts[i].position);
            if (remaining <= seg || i == pts.Count - 1)
            {
                float t = seg > 0.0001f ? Mathf.Clamp01(remaining / seg) : 1f;
                return Vector3.Lerp(pts[i - 1].position, pts[i].position, t);
            }
            remaining -= seg;
        }
        return pts[pts.Count - 1].position;
    }

    public bool ReachedEnd(float distance) => distance >= TotalLength;

    /// <summary>월드 좌표에서 가장 가까운 경로 위 지점의 누적 거리를 반환한다(넉백 후 재부착용).</summary>
    public float GetNearestDistance(Vector3 world)
    {
        var pts = Points;
        if (pts.Count < 2) return 0f;

        float best = 0f;
        float bestSqr = float.MaxValue;
        float cum = 0f;
        for (int i = 1; i < pts.Count; i++)
        {
            if (pts[i] == null || pts[i - 1] == null) continue;
            Vector3 a = pts[i - 1].position;
            Vector3 ab = pts[i].position - a;
            float len = ab.magnitude;
            float t = len > 0.0001f ? Mathf.Clamp01(Vector3.Dot(world - a, ab) / (len * len)) : 0f;
            Vector3 proj = a + ab * t;
            float sqr = (world - proj).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = cum + len * t;
            }
            cum += len;
        }
        return best;
    }

    void OnDrawGizmos()
    {
        var pts = Points;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < pts.Count; i++)
        {
            if (pts[i] == null) continue;
            Gizmos.DrawWireSphere(pts[i].position, 0.15f);
            if (i > 0 && pts[i - 1] != null)
                Gizmos.DrawLine(pts[i - 1].position, pts[i].position);
        }
    }
}
