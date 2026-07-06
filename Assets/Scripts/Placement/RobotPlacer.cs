using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 로봇 배치 처리기.
/// - 배치 중에는 스냅된 셀 위에 반투명 고스트를 띄운다(유효=초록 / 무효=빨강).
/// - 유효 조건: 해당 셀이 바닥 타일(Tilemap_Ground)이고 비어 있어야 한다.
/// - 배치 중 WASD 로 "적을 밀 방향"을 선택하며, dir_down 화살표를 90°씩 회전해 미리보기/배치 로봇 바닥에 표시.
/// 입력은 두 경로를 지원한다:
///  1) UI 버튼 드래그: RobotButton 이 스크린 좌표를 넘겨준다(주 경로).
///  2) 키보드 1~4: 마우스를 따라다니다 좌클릭으로 배치(선택, 새 Input System 필요).
/// </summary>
public class RobotPlacer : MonoBehaviour
{
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.3f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.5f);

    [Header("Direction Arrow")]
    [Tooltip("방향 화살표 스프라이트(dir_down 을 할당). 아래(-Y)를 가리키는 기준으로 90°씩 회전됨.")]
    [SerializeField] private Sprite directionArrowSprite;
    [Tooltip("화살표의 월드 크기(대략).")]
    [SerializeField] private float arrowWorldSize = 0.5f;

    private Robot currentPrefab;
    private SpriteRenderer ghost;
    private SpriteRenderer arrow;
    private bool placing;
    private bool followMouse;                     // 키보드 선택 모드(마우스 추종)
    private Vector2 pendingDirection = Vector2.right;  // WASD로 선택한 밀 방향(마지막 값 유지)

    private Sprite centeredArrow;
    private bool arrowWarned;

    public bool IsPlacing => placing;

    void Awake()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        CreateGhost();
    }

    private void CreateGhost()
    {
        var go = new GameObject("PlacementGhost");
        go.transform.SetParent(transform);
        ghost = go.AddComponent<SpriteRenderer>();
        ghost.sortingOrder = 1000;
        ghost.enabled = false;

        var ago = new GameObject("PlacementArrow");
        ago.transform.SetParent(transform);
        arrow = ago.AddComponent<SpriteRenderer>();
        arrow.sortingOrder = 1001;
        arrow.sprite = GetCenteredArrow();
        arrow.color = new Color(1f, 1f, 1f, 0.9f);
        ago.transform.localScale = Vector3.one * ArrowScale(1f);
        arrow.enabled = false;
    }

    // ---- 배치 시작 ----

    /// <summary>UI 드래그용: 이후 스크린 좌표는 RobotButton 이 넘겨준다.</summary>
    public void BeginPlace(Robot prefab)
    {
        StartPlacement(prefab);
        followMouse = false;
    }

    /// <summary>키보드용: 마우스를 따라다니며 좌클릭으로 배치.</summary>
    public void BeginPlaceFollowMouse(Robot prefab)
    {
        StartPlacement(prefab);
        followMouse = placing;
    }

    private void StartPlacement(Robot prefab)
    {
        currentPrefab = prefab;
        placing = prefab != null;
        if (ghost != null && prefab != null)
        {
            var prefabSr = prefab.GetComponentInChildren<SpriteRenderer>();
            ghost.sprite = prefabSr != null ? prefabSr.sprite : null;
            ghost.transform.localScale = prefab.transform.localScale;
            ghost.enabled = true;
            if (arrow != null && arrow.sprite != null) arrow.enabled = true;
        }
    }

#if ENABLE_INPUT_SYSTEM
    void Update()
    {
        if (!placing) return;

        ReadDirectionInput();

        if (followMouse && Mouse.current != null)
        {
            Vector2 mp = Mouse.current.position.ReadValue();
            UpdateGhost(mp);
            if (Mouse.current.leftButton.wasPressedThisFrame) { Confirm(mp); return; }
            if (Mouse.current.rightButton.wasPressedThisFrame) { Cancel(); return; }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { Cancel(); return; }
        }

        PositionArrow();
    }

    private void ReadDirectionInput()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (k.wKey.wasPressedThisFrame) pendingDirection = Vector2.up;
        else if (k.sKey.wasPressedThisFrame) pendingDirection = Vector2.down;
        else if (k.aKey.wasPressedThisFrame) pendingDirection = Vector2.left;
        else if (k.dKey.wasPressedThisFrame) pendingDirection = Vector2.right;
    }
#endif

    // ---- 고스트 / 화살표 갱신 ----

    public void UpdateGhost(Vector2 screenPos)
    {
        if (!placing || GameField.Instance == null || worldCamera == null || ghost == null) return;
        Vector3 center = ResolveCell(screenPos, out _, out bool valid);
        ghost.transform.position = center;
        ghost.color = valid ? validColor : invalidColor;
        PositionArrow();
    }

    /// <summary>화살표를 고스트(로봇) 바닥에 두고 미는 방향으로 회전한다.</summary>
    private void PositionArrow()
    {
        if (arrow == null || !arrow.enabled || arrow.sprite == null || ghost == null) return;
        arrow.transform.position = ghost.transform.position;         // 로봇 발밑(하단 피벗 = 셀 중앙)
        arrow.transform.localScale = Vector3.one * ArrowScale(1f);   // 타일 1칸 크기
        arrow.transform.rotation = DirectionToRotation(pendingDirection);
    }

    // ---- 확정 ----

    public void Confirm(Vector2 screenPos)
    {
        if (placing && GameField.Instance != null && currentPrefab != null && worldCamera != null)
        {
            Vector3 center = ResolveCell(screenPos, out Vector3Int cell, out bool valid);
            if (valid)
            {
                var robot = Instantiate(currentPrefab, center, Quaternion.identity);
                var attack = robot.GetComponent<RobotAttack>();
                if (attack != null) attack.PushDirection = pendingDirection;   // WASD로 정한 방향 주입
                GameField.Instance.TryOccupy(cell, robot);
                robot.OnPlaced(cell);
                SpawnBaseArrow(robot, pendingDirection);                       // 로봇 바닥에 방향 화살표
            }
        }
        Cancel();
    }

    /// <summary>배치된 로봇의 바닥에 미는 방향 화살표를 자식으로 붙인다.</summary>
    private void SpawnBaseArrow(Robot robot, Vector2 dir)
    {
        var sprite = GetCenteredArrow();
        if (sprite == null) return;

        var rsr = robot.GetComponent<SpriteRenderer>();
        var go = new GameObject("DirArrow");
        go.transform.SetParent(robot.transform, false);

        var ar = go.AddComponent<SpriteRenderer>();
        ar.sprite = sprite;
        ar.sortingOrder = (rsr != null ? rsr.sortingOrder : 0) + 1;

        float parentScale = Mathf.Abs(robot.transform.localScale.x) > 0.0001f ? robot.transform.localScale.x : 1f;
        go.transform.localScale = Vector3.one * ArrowScale(parentScale);
        go.transform.localPosition = Vector3.zero;                   // 로봇 발밑(하단 피벗 = 셀 중앙)
        go.transform.localRotation = DirectionToRotation(dir);
    }

    public void Cancel()
    {
        placing = false;
        followMouse = false;
        currentPrefab = null;
        if (ghost != null) ghost.enabled = false;
        if (arrow != null) arrow.enabled = false;
        // pendingDirection 은 다음 배치를 위해 마지막 값 유지
    }

    private Vector3 ResolveCell(Vector2 screenPos, out Vector3Int cell, out bool valid)
    {
        float depth = worldCamera.orthographic ? -worldCamera.transform.position.z : worldCamera.nearClipPlane;
        Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        world.z = 0f;
        cell = GameField.Instance.WorldToCell(world);
        valid = GameField.Instance.IsGround(cell) && !GameField.Instance.IsOccupied(cell);
        return GameField.Instance.CellCenter(cell);
    }

    // ---- 화살표 유틸 ----

    /// <summary>dir_down(아래를 가리킴) 기준으로 방향 벡터에 맞는 회전을 구한다(90° 단위).</summary>
    private static Quaternion DirectionToRotation(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        // 기본 스프라이트가 -Y(아래)를 가리키므로 +90° 보정.
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
        return Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>dir_down 서브 스프라이트는 피벗이 (0,0)이라 중심 피벗 버전으로 재생성(중심 회전용).</summary>
    private Sprite GetCenteredArrow()
    {
        if (centeredArrow != null) return centeredArrow;
        if (directionArrowSprite == null)
        {
            if (!arrowWarned)
            {
                Debug.LogWarning("[RobotPlacer] directionArrowSprite(dir_down) 미할당 — 방향 화살표가 표시되지 않습니다.", this);
                arrowWarned = true;
            }
            return null;
        }
        var s = directionArrowSprite;
        centeredArrow = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
        centeredArrow.name = s.name + "_centered";
        return centeredArrow;
    }

    private float ArrowScale(float parentScale)
    {
        var s = GetCenteredArrow();
        float nativeSize = (s != null && s.pixelsPerUnit > 0.0001f) ? s.rect.height / s.pixelsPerUnit : 0.3f;
        float factor = nativeSize > 0.0001f ? ArrowTargetSize() / nativeSize : 1f;
        return factor / Mathf.Max(0.0001f, parentScale);
    }

    // 화살표 목표 크기 = 타일 1칸(CellSize). GameField 가 없으면 arrowWorldSize 로 폴백.
    private float ArrowTargetSize()
    {
        float cell = GameField.Instance != null ? GameField.Instance.CellSize : 0f;
        return cell > 0.0001f ? cell : arrowWorldSize;
    }
}
