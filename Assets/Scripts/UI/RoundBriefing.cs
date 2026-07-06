using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 라운드 씬 진입 시 브리핑 화면을 띄우고, 클릭 전까지 게임을 멈춰 둔다.
/// prts 패널(화면을 꽉 채우지 않는 창) 위에 맵 사진 / 적 경로 / 추천 로봇을 표시한다.
/// 화면 아무 곳이나 클릭하면 브리핑을 닫고 라운드를 시작한다.
/// 모든 라운드를 클리어하면 진행도를 1 올리고 shelter 로 복귀한다.
///
/// 사용법: 라운드 씬에 이 컴포넌트를 가진 오브젝트 하나만 두고, 인스펙터에 이미지들을 넣으면 된다.
/// (RoundManager 는 자동으로 찾아 오토스타트를 끄고 게이트한다.)
/// </summary>
public class RoundBriefing : MonoBehaviour
{
    [Header("스테이지")]
    [Tooltip("표시할 라운드 번호. 음수면 RunProgress 의 현재 스테이지를 사용.")]
    [SerializeField] private int roundNumber = -1;
    [SerializeField] private string titleFormat = "ROUND {0}";
    [SerializeField] private string shelterScene = "!shelter";

    [Tooltip("끄면 브리핑/일시정지 없이 클리어 시 shelter 복귀만 처리(튜토리얼용).")]
    [SerializeField] private bool showBriefing = true;

    [Header("브리핑 이미지(비우면 자리표시자 표시)")]
    [Tooltip("브리핑 창 배경(prts.png).")]
    [SerializeField] private Sprite prtsSprite;
    [Tooltip("맵 사진.")]
    [SerializeField] private Sprite mapSprite;
    [Tooltip("적 경로 이미지.")]
    [SerializeField] private Sprite pathSprite;
    [Tooltip("추천(유용한) 로봇 아이콘들.")]
    [SerializeField] private Sprite[] recommendedRobots;

    [Header("모양")]
    [SerializeField] private Vector2 panelSize = new Vector2(1120f, 640f);
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.72f);
    [SerializeField] private Color panelColor = new Color(0.07f, 0.1f, 0.14f, 0.98f);
    [SerializeField] private Color accentColor = new Color(0.5f, 1f, 0.85f, 1f);
    [Tooltip("브리핑이 뜬 뒤 클릭 입력을 받기까지 지연(초, 잘못된 클릭 방지).")]
    [SerializeField] private float clickGuard = 0.25f;

    private RoundManager roundManager;
    private StoryDirector storyDirector;
    private GameObject overlay;
    private bool started;
    private bool willTellStory;   // 이번 씬에서 스토리를 먼저 재생하는지
    private bool briefingReady;    // 브리핑이 떠서 클릭 입력을 받을 수 있는지
    private float shownAt;

    void Awake()
    {
        roundManager = FindFirstObjectByType<RoundManager>();

        // 스토리가 있으면 브리핑보다 먼저 재생한다. 자동 재생을 끄고 이 컴포넌트가 순서를 제어.
        storyDirector = FindFirstObjectByType<StoryDirector>();
        if (storyDirector != null)
        {
            willTellStory = storyDirector.WillPlayForCurrentStage();
            storyDirector.SuppressAutoPlay();
        }

        if (roundManager != null)
        {
            // 브리핑을 보여주거나 스토리를 먼저 재생하는 동안엔 자동 시작을 막는다.
            if (showBriefing || willTellStory) roundManager.AutoStart = false;
            roundManager.AdvanceLevelOnFinish = false;        // 허브 방식: 종료 시 shelter 로 복귀
            roundManager.OnAllRoundsFinished += HandleAllRoundsFinished;
        }
    }

    void Start()
    {
        // 스토리도 브리핑도 없으면 기존 동작 유지(RoundManager 가 자동 시작).
        if (!showBriefing && !willTellStory) return;

        Time.timeScale = 0f; // 인트로(스토리/브리핑) 동안 화면 정지. 연출은 unscaled 시간으로 진행.

        if (willTellStory) storyDirector.Play(OnStoryFinished); // 스토리 → (끝나면) 브리핑
        else OnStoryFinished();                                 // 스토리 없으면 바로 브리핑
    }

    /// <summary>스토리가 끝난 뒤(또는 스토리가 없을 때) 맵 정보 브리핑을 띄우거나 라운드를 시작한다.</summary>
    private void OnStoryFinished()
    {
        if (showBriefing)
        {
            BuildOverlay();               // 맵/적 경로/추천 로봇 정보
            briefingReady = true;         // 이제부터 클릭하면 라운드 시작
            shownAt = Time.unscaledTime;
        }
        else
        {
            StartRoundNow();              // 브리핑 없이 스토리만: 바로 라운드 시작
        }
    }

    void Update()
    {
        if (!showBriefing || started || !briefingReady) return; // 스토리 재생 중엔 briefingReady=false
        if (Time.unscaledTime - shownAt < clickGuard) return;
        if (ClickDetected()) StartRoundNow();
    }

    private void StartRoundNow()
    {
        started = true;
        Time.timeScale = 1f;
        if (overlay != null) overlay.SetActive(false);
        if (roundManager != null) roundManager.StartRun();
    }

    private void HandleAllRoundsFinished()
    {
        if (roundManager != null) roundManager.OnAllRoundsFinished -= HandleAllRoundsFinished;

        // 이 씬의 라운드 번호(roundNumber)를 기준으로 '다음 스테이지'를 절대 지정한다.
        // 예) round_3(roundNumber=3) 클리어 → 스테이지 4 = 마지막(클리어). 진입 경로와 무관하게 정확.
        // roundNumber 를 비워둔(음수) 씬은 기존처럼 상대 증가.
        if (roundNumber >= 0) RunProgress.Instance.SetStage(roundNumber + 1);
        else RunProgress.Instance.Advance();

        ScreenFader.Instance.FadeToScene(shelterScene);
    }

    void OnDestroy()
    {
        if (roundManager != null) roundManager.OnAllRoundsFinished -= HandleAllRoundsFinished;
        if (Time.timeScale == 0f) Time.timeScale = 1f; // 정지 상태로 씬을 떠나지 않도록 방어
    }

    private bool ClickDetected()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) return true;
        var k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return true;
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) return true;
        return false;
#else
        return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    // ---------- UI 구성 ----------

    private int ResolvedRoundNumber => roundNumber >= 0
        ? roundNumber
        : (RunProgress.Instance != null ? RunProgress.Instance.Stage : 0);

    private void BuildOverlay()
    {
        var canvasGO = new GameObject("BriefingCanvas");
        overlay = canvasGO;
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 배경 딤(화면 전체를 살짝 어둡게).
        var dim = MakeImage("Dim", canvasGO.transform, dimColor, null);
        Stretch(dim.rectTransform);

        // prts 패널(가운데, 화면을 꽉 채우지 않음).
        var panel = MakeImage("Panel", canvasGO.transform, prtsSprite != null ? Color.white : panelColor, prtsSprite);
        var prt = panel.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = panelSize;
        prt.anchoredPosition = Vector2.zero;

        // 제목.
        var title = MakeText("Title", panel.transform, string.Format(titleFormat, ResolvedRoundNumber), 56, accentColor, TextAlignmentOptions.Center, FontStyles.Bold);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(panelSize.x - 60, 80));

        float pad = 36f;
        float contentTop = -120f;
        float colW = (panelSize.x - pad * 3f) / 2f;
        float slotH = 300f;

        // 맵 사진(왼쪽).
        MakeSlot(panel.transform, "맵", mapSprite,
            new Vector2(0f, 1f), new Vector2(pad, contentTop), new Vector2(colW, slotH));

        // 적 경로(오른쪽).
        MakeSlot(panel.transform, "적 경로", pathSprite,
            new Vector2(0f, 1f), new Vector2(pad * 2f + colW, contentTop), new Vector2(colW, slotH));

        // 추천 로봇(하단 가로줄).
        BuildRobotRow(panel.transform, new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(panelSize.x - pad * 2f, 150f));

        // 시작 안내.
        var hint = MakeText("Hint", canvasGO.transform, "클릭하여 시작", 30, new Color(1, 1, 1, 0.85f), TextAlignmentOptions.Center, FontStyles.Normal);
        Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(600, 50));
    }

    /// <summary>라벨 + 이미지(또는 자리표시자) 슬롯.</summary>
    private void MakeSlot(Transform parent, string label, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var box = MakeImage(label + "Box", parent, new Color(1, 1, 1, 0.06f), null);
        Anchor(box.rectTransform, anchor, pos, size);

        if (sprite != null)
        {
            var img = MakeImage(label + "Img", box.transform, Color.white, sprite);
            img.preserveAspect = true;
            Stretch(img.rectTransform, 10f);
        }
        else
        {
            var ph = MakeText(label + "PH", box.transform, "(" + label + ")", 24, new Color(1, 1, 1, 0.35f), TextAlignmentOptions.Center, FontStyles.Normal);
            Stretch(ph.rectTransform);
        }

        var cap = MakeText(label + "Cap", box.transform, label, 24, accentColor, TextAlignmentOptions.Center, FontStyles.Bold);
        Anchor(cap.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 26), new Vector2(size.x, 34));
    }

    private void BuildRobotRow(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var row = MakeImage("RobotsBox", parent, new Color(1, 1, 1, 0.06f), null);
        Anchor(row.rectTransform, anchor, pos, size);

        var cap = MakeText("RobotsCap", row.transform, "추천 로봇", 24, accentColor, TextAlignmentOptions.Left, FontStyles.Bold);
        Anchor(cap.rectTransform, new Vector2(0f, 1f), new Vector2(20, 22), new Vector2(240, 30));

        int n = recommendedRobots != null ? recommendedRobots.Length : 0;
        if (n == 0)
        {
            var ph = MakeText("RobotsPH", row.transform, "(추천 로봇 아이콘)", 22, new Color(1, 1, 1, 0.35f), TextAlignmentOptions.Center, FontStyles.Normal);
            Stretch(ph.rectTransform);
            return;
        }

        float icon = Mathf.Min(size.y - 20f, 110f);
        float gap = 24f;
        float totalW = n * icon + (n - 1) * gap;
        float startX = -totalW / 2f + icon / 2f;
        for (int i = 0; i < n; i++)
        {
            if (recommendedRobots[i] == null) continue;
            var img = MakeImage("Robot" + i, row.transform, Color.white, recommendedRobots[i]);
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(icon, icon);
            rt.anchoredPosition = new Vector2(startX + i * (icon + gap), -6f);
        }
    }

    // ---------- 헬퍼 ----------

    private static Image MakeImage(string name, Transform parent, Color color, Sprite sprite)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false; // 클릭은 Update 에서 처리
        return img;
    }

    private static TMP_Text MakeText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, FontStyles style)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Stretch(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    /// <summary>부모 기준 앵커에 고정하고 위치/크기 지정(피벗은 앵커와 동일하게).</summary>
    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
    }
}
