using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 타이틀 씬 컨트롤러. 시작 버튼의 OnClick 에 StartGame() 을 연결한다.
/// 첫 레벨 씬을 로드하며, 이전 플레이가 있었다면 진행도/쓰레기를 초기화한다.
/// </summary>
public class TitleController : MonoBehaviour
{
    [Tooltip("시작 시 로드할 첫 레벨 씬 이름. LevelFlow.levelScenes[0] 과 같아야 함.")]
    [SerializeField] private string firstLevelScene = "Map1";

    [Tooltip("시작 시 쓰레기 값을 0으로 초기화.")]
    [SerializeField] private bool resetOnStart = true;

    /// <summary>시작 버튼 OnClick 에 연결.</summary>
    public void StartGame()
    {
        // 재시작(엔딩→타이틀→다시 시작)이면 LevelFlow 가 이미 살아 있으므로 인덱스/쓰레기 초기화.
        if (LevelFlow.Instance != null)
        {
            LevelFlow.Instance.RestartRun();
            return;
        }

        // 최초 시작: LevelFlow 는 첫 레벨 씬에 있으므로 여기서 직접 로드.
        if (resetOnStart) GameState.Instance.ResetTrash();
        SceneManager.LoadScene(firstLevelScene);
    }

    /// <summary>종료 버튼 OnClick 에 연결(선택).</summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
