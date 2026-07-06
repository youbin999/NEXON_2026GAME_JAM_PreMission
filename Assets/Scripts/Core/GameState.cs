using UnityEngine;

/// <summary>
/// 씬 전환에도 유지되는 런(run) 전역 상태. 여러 맵(씬)에 걸쳐 '쓰레기' 값을 누적한다.
/// DontDestroyOnLoad 로 살아남으며, 없으면 접근 시 자동 생성된다.
/// 엔딩은 이 값(Trash)으로 분기한다.
/// </summary>
public class GameState : MonoBehaviour
{
    private static GameState instance;

    public static GameState Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("GameState");
                instance = go.AddComponent<GameState>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    [Tooltip("여러 맵에 걸쳐 누적된 쓰레기 총량(엔딩에 영향).")]
    [SerializeField] private int trash;

    public int Trash => trash;

    /// <summary>쓰레기 값 변화 알림: (이번에 더해진 양, 누적 총량). UI/엔딩이 구독.</summary>
    public event System.Action<int, int> OnTrashChanged;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void AddTrash(int amount)
    {
        if (amount <= 0) return;
        trash += amount;
        OnTrashChanged?.Invoke(amount, trash);
    }

    /// <summary>새 게임 시작 시 초기화.</summary>
    public void ResetTrash()
    {
        trash = 0;
        OnTrashChanged?.Invoke(0, trash);
    }
}
