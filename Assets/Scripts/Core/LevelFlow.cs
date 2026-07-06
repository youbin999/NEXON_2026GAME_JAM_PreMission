using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 맵(씬) 진행 흐름 관리. 진행 순서대로의 씬 이름 리스트를 갖고, 한 맵을 끝내면 다음 씬을 로드한다.
/// DontDestroyOnLoad 로 유지되어 진행 인덱스가 씬 전환에도 이어진다.
/// 첫 번째 레벨 씬에 하나만 두면 됨(다른 씬에 중복이 있어도 자동 제거되고 진행도는 유지).
/// 라운드 완료는 RoundManager 가 알려준다(RoundManager.advanceLevelOnFinish).
/// </summary>
public class LevelFlow : MonoBehaviour
{
    public static LevelFlow Instance { get; private set; }

    [Tooltip("진행 순서대로의 맵 씬 이름들. 각 씬은 Build Settings(File > Build Profiles/Settings)에 추가되어 있어야 함.")]
    [SerializeField] private List<string> levelScenes = new();

    [Tooltip("모든 레벨을 끝낸 뒤 로드할 엔딩 씬 이름(비우면 마지막 레벨 유지).")]
    [SerializeField] private string endingScene = "";

    [Tooltip("씬 전환 전 지연(초).")]
    [SerializeField] private float loadDelay = 1f;

    [Tooltip("현재 진행 인덱스(자동 관리).")]
    [SerializeField] private int currentIndex = 0;

    public int CurrentIndex => currentIndex;
    public int LevelCount => levelScenes.Count;
    public bool IsLastLevel => currentIndex >= levelScenes.Count - 1;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>다음 레벨로 진행. 남은 레벨이 없으면 엔딩 씬(있으면)으로.</summary>
    public void LoadNextLevel()
    {
        int next = currentIndex + 1;
        if (next < levelScenes.Count)
        {
            currentIndex = next;
            StartCoroutine(LoadAfterDelay(levelScenes[next]));
        }
        else if (!string.IsNullOrEmpty(endingScene))
        {
            StartCoroutine(LoadAfterDelay(endingScene));
        }
        // 다음 레벨도 엔딩도 없으면 현재 씬 유지.
    }

    /// <summary>특정 인덱스의 레벨을 로드.</summary>
    public void LoadLevel(int index)
    {
        if (index < 0 || index >= levelScenes.Count) return;
        currentIndex = index;
        StartCoroutine(LoadAfterDelay(levelScenes[index]));
    }

    /// <summary>처음부터 다시 시작(쓰레기 값도 초기화).</summary>
    public void RestartRun()
    {
        currentIndex = 0;
        GameState.Instance.ResetTrash();
        if (levelScenes.Count > 0) StartCoroutine(LoadAfterDelay(levelScenes[0]));
    }

    private IEnumerator LoadAfterDelay(string sceneName)
    {
        if (loadDelay > 0f) yield return new WaitForSeconds(loadDelay);
        SceneManager.LoadScene(sceneName);
    }
}
