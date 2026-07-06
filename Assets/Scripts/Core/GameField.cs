using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 게임 필드 중앙 관리 싱글턴.
/// Grid / Tilemap_Ground 참조, 좌표 변환, 셀 점유 상태를 한 곳에서 관리한다.
/// 로봇 / 적 / 배치기는 모두 GameField.Instance 를 통해 필드에 접근한다.
/// </summary>
public class GameField : MonoBehaviour
{
    public static GameField Instance { get; private set; }

    [Header("Grid References")]
    [SerializeField] private Grid grid;
    [Tooltip("바닥(설치 가능) 타일맵. 이름 예: Tilemap_Ground")]
    [SerializeField] private Tilemap ground;

    [Header("Enemy Travel")]
    [Tooltip("적 진행 기본 방향(경로가 없을 때 참고용). 기지는 이 방향 끝에 있다.")]
    public Vector2 enemyDirection = Vector2.left;

    // 셀 -> 그 셀에 설치된 로봇
    private readonly Dictionary<Vector3Int, Robot> occupied = new();

    public Grid Grid => grid;
    public Tilemap Ground => ground;
    public float CellSize => grid != null ? grid.cellSize.x : 1f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[GameField] 이미 인스턴스가 존재합니다. 중복 오브젝트를 제거합니다.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (grid == null) grid = GetComponentInChildren<Grid>();
        if (ground == null && grid != null) ground = grid.GetComponentInChildren<Tilemap>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---- 좌표 변환 ----
    public Vector3Int WorldToCell(Vector3 world) => grid != null ? grid.WorldToCell(world) : Vector3Int.zero;
    public Vector3 CellCenter(Vector3Int cell) => grid != null ? grid.GetCellCenterWorld(cell) : Vector3.zero;

    // ---- 바닥 판정(구덩이 = 바닥 타일이 없는 칸) ----
    public bool IsGround(Vector3Int cell) => ground != null && ground.HasTile(cell);
    public bool IsGroundAtWorld(Vector3 world) => IsGround(WorldToCell(world));

    // ---- 셀 점유 ----
    public bool IsOccupied(Vector3Int cell) => occupied.TryGetValue(cell, out var r) && r != null;

    public Robot GetRobot(Vector3Int cell) => occupied.TryGetValue(cell, out var r) ? r : null;

    public bool TryOccupy(Vector3Int cell, Robot robot)
    {
        if (IsOccupied(cell)) return false;
        occupied[cell] = robot;
        return true;
    }

    public void Free(Vector3Int cell)
    {
        if (occupied.ContainsKey(cell)) occupied.Remove(cell);
    }
}
