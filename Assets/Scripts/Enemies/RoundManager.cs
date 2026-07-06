using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 라운드(웨이브) 기반 적 스폰 관리자.
/// - 라운드 리스트를 인스펙터에서 구성한다.
/// - 각 라운드는 여러 "스폰 그룹"으로 이루어지고, 그룹은 3~5마리씩 무리지어 스폰된다.
/// - 라운드 시작 후 지연(startDelay)과 그룹별 지연으로 등장 타이밍을 조절한다.
/// - autoAdvance 시 라운드의 모든 적이 처치되면 다음 라운드로 넘어간다.
/// </summary>
public class RoundManager : MonoBehaviour
{
    /// <summary>한 번에 무리지어 스폰되는 적 그룹.</summary>
    [Serializable]
    public class SpawnGroup
    {
        [Tooltip("스폰할 적 프리팹")]
        public Enemy enemyPrefab;

        [Tooltip("이동 경로(EnemyPath)")]
        public EnemyPath path;

        [Tooltip("무리 개체 수 (3~5 권장)")]
        [Min(1)] public int count = 4;

        [Tooltip("무리 내 개체 간 스폰 간격(초). 0이면 동시에 전부 스폰.")]
        [Min(0f)] public float memberInterval = 0.35f;

        [Tooltip("라운드 시작 후 이 무리가 나오기까지 추가 지연(초).")]
        [Min(0f)] public float startDelay = 0f;
    }

    /// <summary>하나의 라운드.</summary>
    [Serializable]
    public class Round
    {
        [Tooltip("라운드 이름(식별용).")]
        public string name = "Round";

        [Tooltip("라운드 시작 후 스폰이 시작되기까지의 대기(초). 각 그룹의 startDelay는 여기에 더해진다.")]
        [Min(0f)] public float startDelay = 2f;

        [Tooltip("이 라운드에 등장하는 스폰 그룹들.")]
        public List<SpawnGroup> groups = new();

        [Tooltip("이 라운드에 사용 가능한 로봇 인덱스(UI 버튼 0~3 기준). 비우면 전부 사용 가능.")]
        public List<int> availableRobots = new();
    }

    [Header("Rounds")]
    [SerializeField] private List<Round> rounds = new();

    [Header("Flow")]
    [Tooltip("씬 시작 시 자동으로 첫 라운드를 시작한다.")]
    [SerializeField] private bool autoStart = true;

    [Tooltip("라운드의 모든 적이 처치되면 자동으로 다음 라운드로 넘어간다.")]
    [SerializeField] private bool autoAdvance = true;

    [Tooltip("다음 라운드로 넘어가기 전 대기(초).")]
    [Min(0f)] [SerializeField] private float betweenRoundsDelay = 3f;

    [Tooltip("마지막 라운드 이후 처음부터 반복한다.")]
    [SerializeField] private bool loop = false;

    [Tooltip("모든 라운드를 끝내면 LevelFlow 로 다음 맵(씬)을 로드한다.")]
    [SerializeField] private bool advanceLevelOnFinish = true;

    // ---- 상태 / 이벤트 ----
    public int CurrentRoundIndex { get; private set; } = -1;
    public bool RoundInProgress { get; private set; }
    public int RoundCount => rounds.Count;

    /// <summary>씬 시작 시 자동으로 첫 라운드를 시작할지. 브리핑(RoundBriefing)이 런타임에 끈다.</summary>
    public bool AutoStart { get => autoStart; set => autoStart = value; }

    /// <summary>모든 라운드 종료 후 LevelFlow 로 다음 맵을 로드할지. 허브 방식에선 끈다.</summary>
    public bool AdvanceLevelOnFinish { get => advanceLevelOnFinish; set => advanceLevelOnFinish = value; }

    /// <summary>브리핑을 닫고 라운드를 시작할 때 호출(첫 라운드부터).</summary>
    public void StartRun() => StartRound(0);

    /// <summary>해당 라운드에서 특정 로봇(인덱스)이 사용 가능한지. 라운드 정보가 없거나 목록이 비면 전부 허용.</summary>
    public bool IsRobotAvailable(int roundIndex, int robotIndex)
    {
        if (roundIndex < 0 || roundIndex >= rounds.Count) return true;
        var list = rounds[roundIndex].availableRobots;
        if (list == null || list.Count == 0) return true;
        return list.Contains(robotIndex);
    }

    /// <summary>라운드 시작 시(인덱스). UI 표시 등에 사용.</summary>
    public event Action<int> OnRoundStarted;
    /// <summary>라운드 클리어 시(인덱스).</summary>
    public event Action<int> OnRoundCleared;
    /// <summary>모든 라운드 종료 시.</summary>
    public event Action OnAllRoundsFinished;

    private readonly List<Enemy> tracked = new();

    void Start()
    {
        if (autoStart) StartRound(0);
    }

    // ---- 외부 제어 API ----

    /// <summary>지정 인덱스의 라운드를 시작한다(진행 중인 라운드는 중단).</summary>
    public void StartRound(int index)
    {
        StopAllCoroutines();
        tracked.Clear();
        BeginRound(index);
    }

    /// <summary>다음 라운드를 시작한다. 없으면 loop 설정에 따라 처음으로 or 종료.</summary>
    public void StartNextRound()
    {
        int next = CurrentRoundIndex + 1;
        if (next < rounds.Count) StartRound(next);
        else if (loop) StartRound(0);
    }

    private void BeginRound(int index)
    {
        if (index < 0 || index >= rounds.Count)
        {
            FinishAllRounds();
            return;
        }
        StartCoroutine(RunRound(index));
    }

    /// <summary>모든 라운드 종료 처리: 이벤트 알림 + (설정 시) 다음 맵으로 진행.</summary>
    private void FinishAllRounds()
    {
        OnAllRoundsFinished?.Invoke();
        if (advanceLevelOnFinish && LevelFlow.Instance != null)
            LevelFlow.Instance.LoadNextLevel();
    }

    // ---- 라운드 실행 ----

    private IEnumerator RunRound(int index)
    {
        Round round = rounds[index];
        CurrentRoundIndex = index;
        RoundInProgress = true;
        tracked.Clear();
        OnRoundStarted?.Invoke(index);

        // 라운드 시작 후 지연
        if (round.startDelay > 0f) yield return new WaitForSeconds(round.startDelay);

        // 모든 그룹을 병렬로 스폰(각자 startDelay/무리 간격 적용)
        int groupsRunning = round.groups.Count;
        foreach (var group in round.groups)
        {
            StartCoroutine(RunGroup(group, () => groupsRunning--));
        }

        // 모든 그룹의 스폰이 끝날 때까지 대기
        while (groupsRunning > 0) yield return null;

        if (autoAdvance)
        {
            // 이 라운드에서 스폰된 적이 모두 사라질 때까지 대기
            while (AnyAlive()) yield return null;

            RoundInProgress = false;
            OnRoundCleared?.Invoke(index);

            if (betweenRoundsDelay > 0f) yield return new WaitForSeconds(betweenRoundsDelay);

            int next = index + 1;
            if (next < rounds.Count) BeginRound(next);
            else if (loop) BeginRound(0);
            else FinishAllRounds();
        }
        else
        {
            RoundInProgress = false;
        }
    }

    private IEnumerator RunGroup(SpawnGroup group, Action onComplete)
    {
        if (group.startDelay > 0f) yield return new WaitForSeconds(group.startDelay);

        for (int i = 0; i < group.count; i++)
        {
            Spawn(group);
            if (group.memberInterval > 0f && i < group.count - 1)
                yield return new WaitForSeconds(group.memberInterval);
        }

        onComplete?.Invoke();
    }

    private void Spawn(SpawnGroup group)
    {
        if (group.enemyPrefab == null || group.path == null)
        {
            Debug.LogWarning("[RoundManager] SpawnGroup 에 enemyPrefab 또는 path 가 비어 있습니다.", this);
            return;
        }
        var enemy = Instantiate(group.enemyPrefab, group.path.StartPosition, Quaternion.identity);
        enemy.Init(group.path);
        tracked.Add(enemy);
    }

    /// <summary>추적 중인 적 중 살아있는 것이 있는지(죽거나 파괴된 것은 목록에서 제거).</summary>
    private bool AnyAlive()
    {
        for (int i = tracked.Count - 1; i >= 0; i--)
        {
            var e = tracked[i];
            if (e == null || !e.IsAlive) tracked.RemoveAt(i);
        }
        return tracked.Count > 0;
    }
}
