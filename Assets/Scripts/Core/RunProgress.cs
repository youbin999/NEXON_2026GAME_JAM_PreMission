using UnityEngine;

/// <summary>
/// 런(run) 진행도. 다음에 플레이할 스테이지 인덱스를 씬 전환에도 유지한다.
/// 스테이지: 0 = 튜토리얼, 1~3 = 라운드, 마지막 = 엔딩.
/// shelter 컴퓨터가 이 값을 읽어 '다음 라운드 번호'를 표시하고, 클릭 시 해당 씬을 로드한다.
/// 라운드를 클리어하면 <see cref="Advance"/> 로 1 증가하고 shelter 로 복귀한다.
/// 없으면 접근 시 자동 생성되며 DontDestroyOnLoad 로 살아남는다.
/// </summary>
public class RunProgress : MonoBehaviour
{
    private static RunProgress instance;

    public static RunProgress Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("RunProgress");
                instance = go.AddComponent<RunProgress>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    [Tooltip("스테이지 순서대로의 씬 이름. 0=튜토리얼, 1~3=라운드, 마지막=게임 클리어. 모두 Build Settings 에 있어야 함.")]
    [SerializeField]
    private string[] stageScenes = { "0tutorier", "round_1", "round_2", "round_3", "ENDING" };

    [Tooltip("다음에 플레이할 스테이지 인덱스(자동 관리).")]
    [SerializeField] private int stage = 0;

    /// <summary>다음에 플레이할 스테이지 인덱스.</summary>
    public int Stage => stage;

    /// <summary>다음 스테이지가 마지막(게임 클리어)인지.</summary>
    public bool IsEnding => stage >= stageScenes.Length - 1;

    /// <summary>다음 스테이지의 씬 이름.</summary>
    public string NextScene =>
        (stageScenes != null && stage >= 0 && stage < stageScenes.Length) ? stageScenes[stage] : "";

    /// <summary>컴퓨터에 표시할 라벨. 0~3 은 숫자, 마지막(모든 라운드 클리어 후)은 "클리어".</summary>
    public string NextLabel => IsEnding ? "클리어" : stage.ToString();

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>다음 스테이지로 진행(엔딩에서 멈춤).</summary>
    public void Advance()
    {
        if (stage < stageScenes.Length - 1) stage++;
    }

    /// <summary>
    /// 스테이지를 지정 값으로 설정(0~마지막 범위로 클램프).
    /// 라운드 클리어가 '몇 번째 라운드였는지'로 다음 스테이지를 절대 지정할 때 사용한다.
    /// 진입 경로(튜토리얼 스킵/특정 라운드 직접 플레이 등)와 무관하게 진행도가 어긋나지 않는다.
    /// </summary>
    public void SetStage(int value)
    {
        if (stageScenes == null || stageScenes.Length == 0) { stage = 0; return; }
        stage = Mathf.Clamp(value, 0, stageScenes.Length - 1);
    }

    /// <summary>처음(튜토리얼)부터 다시 시작.</summary>
    public void ResetProgress() => stage = 0;
}
