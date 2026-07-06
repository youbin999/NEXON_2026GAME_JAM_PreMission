using UnityEngine;

/// <summary>
/// 기지. 이 오브젝트를 원하는 위치에 두면 그곳이 기지가 된다(맵/씬마다 하나).
/// 적이 기지에 도달하면 그 적의 값(trashValue)만큼 '쓰레기'가 누적된다.
/// 누적 총량은 씬 전환에도 유지되도록 GameState 에 저장한다(엔딩 분기에 사용).
/// </summary>
public class HomeBase : MonoBehaviour
{
    public static HomeBase Instance { get; private set; }

    [Tooltip("적이 이 반경 안에 들어오면 기지에 도달한 것으로 간주(월드 단위).")]
    [SerializeField] private float reachRadius = 0.6f;

    public float ReachRadius => reachRadius;
    public Vector3 Position => transform.position;

    /// <summary>여러 맵에 걸친 쓰레기 총량(GameState 보관).</summary>
    public int Trash => GameState.Instance.Trash;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[HomeBase] 이미 기지가 존재합니다. 중복 오브젝트를 제거합니다.", this);
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>기지에 쓰레기를 누적한다(GameState 로 전달 → 씬 전환에도 유지).</summary>
    public void AddTrash(int amount)
    {
        GameState.Instance.AddTrash(amount);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, reachRadius);
    }
}
