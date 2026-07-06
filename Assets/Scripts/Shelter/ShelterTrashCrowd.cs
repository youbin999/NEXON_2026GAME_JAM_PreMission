using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 기지(shelter)에 쌓인 쓰레기 양(GameState.Trash)에 비례해, 바닥 타일 위를
/// 어슬렁거리는 쓰레기 NPC 무리를 런타임에 생성/관리한다.
///
/// - 프리팹을 쓰지 않고, 지정한 스프라이트(walkFrames)로 GameObject 를 직접 조립한다.
/// - 씬 시작 시와 쓰레기 값 변화(OnTrashChanged) 시 개체 수를 자동으로 맞춘다.
/// - NPC 끼리 물리 없음(콜라이더/리지드바디 미부착) → 서로 겹쳐 지나갈 수 있다.
///
/// 사용법: shelter 씬의 빈 오브젝트에 붙이고, walkFrames 에 trash_small_walk_0~3 등을 넣는다.
/// (ground 를 비워두면 씬에서 이름에 'ground' 가 들어간 Tilemap 을 자동으로 찾는다.)
/// </summary>
public class ShelterTrashCrowd : MonoBehaviour, ShelterWanderNpc.IWanderArea
{
    [Header("바닥 영역")]
    [Tooltip("NPC 가 돌아다닐 바닥 타일맵. 비우면 씬에서 이름에 'ground' 가 들어간 Tilemap 을 찾는다.")]
    [SerializeField] private Tilemap ground;
    [Tooltip("이 타일맵 위(예: 벽)는 이동 금지 구역으로 제외한다. 선택.")]
    [SerializeField] private Tilemap blocked;

    [Header("스프라이트 (프리팹 대신 사용)")]
    [Tooltip("걷기 애니메이션 프레임(예: trash_small_walk_0~3). 최소 1개 필요.")]
    [SerializeField] private Sprite[] walkFrames;
    [Tooltip("걷기 애니메이션 재생 속도(fps).")]
    [SerializeField] private float animationFps = 8f;
    [Tooltip("SpriteRenderer 정렬 순서(바닥 타일보다 위로).")]
    [SerializeField] private int sortingOrder = 5;
    [Tooltip("원본 스프라이트가 왼쪽을 보고 있으면 체크.")]
    [SerializeField] private bool spriteFacesLeft = true;
    [Tooltip("NPC 스프라이트 크기 배율.")]
    [SerializeField] private float scale = 1f;

    [Header("개체 수 (쓰레기 연동)")]
    [Tooltip("쓰레기 몇 개당 NPC 1마리를 둘지.")]
    [Min(1)] [SerializeField] private int trashPerNpc = 1;
    [Tooltip("쓰레기가 0이어도 항상 유지할 최소 개체 수.")]
    [Min(0)] [SerializeField] private int minNpc = 0;
    [Tooltip("최대 개체 수 상한.")]
    [Min(1)] [SerializeField] private int maxNpc = 10;

    [Header("이동")]
    [SerializeField] private float moveSpeed = 1.2f;
    [Tooltip("한 번 멈출 때 대기 시간 범위(초).")]
    [SerializeField] private Vector2 pauseRange = new Vector2(0.4f, 1.8f);
    [Tooltip("다음 목표점을 현재 위치 기준 이 반경 안에서 고른다.")]
    [SerializeField] private float wanderRadius = 2.5f;

    private readonly List<ShelterWanderNpc> npcs = new();
    private readonly List<Vector3> groundPoints = new();
    private float halfCell = 0.5f;
    private GameState gs;

    void Start()
    {
        if (ground == null) ground = FindGroundTilemap();
        BuildGroundPoints();

        gs = GameState.Instance;
        gs.OnTrashChanged += OnTrashChanged;
        SyncCount();
    }

    void OnDestroy()
    {
        if (gs != null) gs.OnTrashChanged -= OnTrashChanged;
    }

    private void OnTrashChanged(int delta, int total) => SyncCount();

    // ---- 개체 수 관리 ----

    private int DesiredCount()
    {
        int byTrash = gs != null ? gs.Trash / Mathf.Max(1, trashPerNpc) : 0;
        return Mathf.Clamp(Mathf.Max(minNpc, byTrash), 0, maxNpc);
    }

    private void SyncCount()
    {
        npcs.RemoveAll(n => n == null);   // 파괴된 참조 정리

        int want = DesiredCount();
        while (npcs.Count < want) SpawnOne();
        while (npcs.Count > want) RemoveOne();
    }

    private void SpawnOne()
    {
        if (groundPoints.Count == 0) return;

        var go = new GameObject("ShelterTrashNpc");
        go.transform.SetParent(transform, false);
        go.transform.position = RandomPoint();
        go.transform.localScale = Vector3.one * scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        if (walkFrames != null && walkFrames.Length > 0) sr.sprite = walkFrames[0];

        // 걷기 애니메이션(프레임이 2개 이상일 때만 실제 순환 재생).
        var anim = go.AddComponent<SpriteAnimator>();
        anim.Play(walkFrames, true, animationFps);

        var npc = go.AddComponent<ShelterWanderNpc>();
        npc.Init(this, moveSpeed, pauseRange, wanderRadius, spriteFacesLeft);
        npcs.Add(npc);
    }

    private void RemoveOne()
    {
        int last = npcs.Count - 1;
        if (last < 0) return;
        var npc = npcs[last];
        npcs.RemoveAt(last);
        if (npc != null) Destroy(npc.gameObject);
    }

    // ---- 바닥 영역(IWanderArea) ----

    /// <summary>바닥 타일맵의 모든 유효 셀 중심을 월드 좌표로 미리 모아둔다.</summary>
    private void BuildGroundPoints()
    {
        groundPoints.Clear();
        if (ground == null)
        {
            Debug.LogWarning("[ShelterTrashCrowd] 바닥 타일맵(ground)을 찾지 못했습니다.", this);
            return;
        }

        var gridSize = ground.layoutGrid != null ? ground.layoutGrid.cellSize : Vector3.one;
        halfCell = Mathf.Min(gridSize.x, gridSize.y) * 0.5f;

        var bounds = ground.cellBounds;
        foreach (var cell in bounds.allPositionsWithin)
        {
            if (!ground.HasTile(cell)) continue;
            if (blocked != null && blocked.HasTile(cell)) continue;
            groundPoints.Add(ground.GetCellCenterWorld(cell));
        }
    }

    public bool Contains(Vector3 world)
    {
        if (ground == null) return false;
        var cell = ground.WorldToCell(world);
        if (!ground.HasTile(cell)) return false;
        if (blocked != null && blocked.HasTile(cell)) return false;
        return true;
    }

    public Vector3 RandomPoint()
    {
        if (groundPoints.Count == 0) return transform.position;

        Vector3 p = groundPoints[Random.Range(0, groundPoints.Count)];
        // 셀 중앙에 딱 서지 않도록 살짝 흩뿌린다.
        float h = halfCell * 0.6f;
        p += new Vector3(Random.Range(-h, h), Random.Range(-h, h), 0f);
        return p;
    }

    private static Tilemap FindGroundTilemap()
    {
        var all = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        foreach (var t in all)
            if (t.name.ToLower().Contains("ground")) return t;
        return all.Length > 0 ? all[0] : null;
    }
}
