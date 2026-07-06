using UnityEngine;

/// <summary>
/// 기지에 누적된 쓰레기(GameState.Trash)가 임계치를 초과하면 엔딩 씬으로 전환한다.
/// 게임 시작 시 자동으로 하나 생성되어 런 내내 유지되며, 어떤 씬에서 쓰레기가 늘어도 감지한다.
/// (shelter 홀로의 "X/10" 게이지와 같은 누적값 기준.)
/// </summary>
public class TrashOverflowWatcher : MonoBehaviour
{
    private static TrashOverflowWatcher instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("TrashOverflowWatcher");
        instance = go.AddComponent<TrashOverflowWatcher>();
        DontDestroyOnLoad(go);
    }

    [Tooltip("이 값을 '초과'하면(>) 엔딩으로 전환. 기지 용량 10 기준.")]
    [SerializeField] private int threshold = 10;
    [SerializeField] private string endingScene = "ENDING";

    private GameState gs;
    private bool triggered;

    void Start()
    {
        gs = GameState.Instance;
        gs.OnTrashChanged += OnTrashChanged;
        if (gs.Trash > threshold) TriggerEnding();
    }

    void OnDestroy()
    {
        if (gs != null) gs.OnTrashChanged -= OnTrashChanged;
    }

    private void OnTrashChanged(int delta, int total)
    {
        if (total <= 0) triggered = false; // 새 런(리셋) 시 재무장
        if (total > threshold) TriggerEnding();
    }

    private void TriggerEnding()
    {
        if (triggered) return;
        triggered = true;
        EndingController.NextOutcome = EndingOutcome.Overflow; // 쓰레기 초과 = 엔딩(실패) 화면
        ScreenFader.Instance.FadeToScene(endingScene);
    }
}
