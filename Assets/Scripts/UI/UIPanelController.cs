using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 배치 UI 패널 컨트롤러.
/// 4개의 로봇 프리팹을 보유하고, RobotButton / 키보드 입력이 참조하는 진입점 역할을 한다.
/// RoundManager 의 현재 라운드에 따라 각 버튼의 사용 가능 여부(회색/선택 차단)를 갱신한다.
/// </summary>
public class UIPanelController : MonoBehaviour
{
    [Tooltip("배치 가능한 로봇 프리팹 4종(버튼 1~4 = 인덱스 0~3).")]
    [SerializeField] private Robot[] robotPrefabs = new Robot[4];
    [SerializeField] private RobotPlacer placer;
    [Tooltip("라운드별 사용 가능 로봇을 읽어올 RoundManager(비우면 자동 탐색).")]
    [SerializeField] private RoundManager roundManager;

    private RobotButton[] buttons;
    private int currentRoundIndex = -1;

    public RobotPlacer Placer => placer;

    public Robot GetPrefab(int index)
    {
        if (robotPrefabs == null || index < 0 || index >= robotPrefabs.Length) return null;
        return robotPrefabs[index];
    }

    void Awake()
    {
        buttons = GetComponentsInChildren<RobotButton>(true);
        if (roundManager == null) roundManager = Object.FindFirstObjectByType<RoundManager>();
    }

    void OnEnable()
    {
        if (roundManager != null) roundManager.OnRoundStarted += HandleRoundStarted;
    }

    void OnDisable()
    {
        if (roundManager != null) roundManager.OnRoundStarted -= HandleRoundStarted;
    }

    void Start()
    {
        // 초기 상태 반영(라운드가 아직 시작 전이면 0번 기준).
        int idx = roundManager != null && roundManager.CurrentRoundIndex >= 0 ? roundManager.CurrentRoundIndex : 0;
        RefreshForRound(idx);
    }

    private void HandleRoundStarted(int index) => RefreshForRound(index);

    private void RefreshForRound(int index)
    {
        currentRoundIndex = index;
        if (buttons == null) return;
        foreach (var b in buttons)
        {
            if (b == null) continue;
            b.SetAvailable(CanUse(b.RobotIndex));
        }
    }

    /// <summary>현재 라운드에서 해당 로봇을 사용할 수 있는지.</summary>
    public bool CanUse(int robotIndex)
    {
        if (roundManager == null) return true;
        return roundManager.IsRobotAvailable(currentRoundIndex, robotIndex);
    }

#if ENABLE_INPUT_SYSTEM
    void Update()
    {
        if (placer == null || Keyboard.current == null) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) TryKeyboard(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame) TryKeyboard(1);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame) TryKeyboard(2);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame) TryKeyboard(3);
    }

    private void TryKeyboard(int index)
    {
        if (CanUse(index)) placer.BeginPlaceFollowMouse(GetPrefab(index));
    }
#endif
}
