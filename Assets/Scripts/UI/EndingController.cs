using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>ENDING 씬에 도착한 경로. 전환 직전에 설정해 '클리어' 화면과 '엔딩(실패)' 화면을 구분한다.</summary>
public enum EndingOutcome { Clear, Overflow }

/// <summary>
/// 엔딩 씬 컨트롤러. 도착 경로(<see cref="EndingOutcome"/>)에 따라 서로 다른 사진/문구를 보여준다.
/// - Clear   : 모든 라운드를 클리어하고 shelter 컴퓨터로 진입(게임 클리어).
/// - Overflow: 쓰레기가 임계치를 초과해 진입(엔딩/실패).
/// (선택) endings 등급을 채워 labelText 를 연결하면 쓰레기 총량 기반 등급 텍스트도 함께 표시한다.
/// </summary>
public class EndingController : MonoBehaviour
{
    [System.Serializable]
    public class EndingTier
    {
        public string label = "엔딩";
        [TextArea] public string description;
        [Tooltip("쓰레기 총량이 이 값 이상이면 이 엔딩 후보. 조건을 만족하는 것 중 minTrash 가 가장 큰 것이 채택.")]
        public int minTrash = 0;
        public Color labelColor = Color.white;
    }

    /// <summary>결과별 화면 구성(배경 사진 + 큰 제목 + 안내 문구).</summary>
    [System.Serializable]
    public class OutcomeView
    {
        [Tooltip("이 결과에서 보여줄 배경 사진. 비우면 씬의 기본 사진을 그대로 둔다.")]
        public Sprite image;
        [Tooltip("화면 중앙 큰 제목.")]
        public string title = "";
        [TextArea] [Tooltip("하단 안내 문구.")]
        public string message = "화면을 터치하면 타이틀로";
        public Color titleColor = Color.white;
    }

    /// <summary>다음 ENDING 진입이 '클리어'인지 '엔딩(쓰레기 초과)'인지. 전환 직전에 설정한다.</summary>
    public static EndingOutcome NextOutcome = EndingOutcome.Clear;

    [Header("엔딩 등급 (minTrash 오름차순 권장, 최소 하나는 minTrash=0)")]
    [SerializeField] private EndingTier[] endings;

    [Header("표시 대상 (TMP)")]
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text trashText;
    [SerializeField] private string trashPrefix = "쌓인 쓰레기: ";

    [Header("씬")]
    [SerializeField] private string titleScene = "Title";

    [Header("클릭하여 타이틀로")]
    [Tooltip("엔딩 표시 후 화면을 클릭/터치하기까지의 지연(초, 오클릭 방지).")]
    [SerializeField] private float clickGuard = 0.5f;

    [Header("결과별 화면 (사진 + 문구)")]
    [Tooltip("배경 사진을 바꿀 대상. 비우면 씬에서 SpriteRenderer 를 자동으로 찾는다.")]
    [SerializeField] private SpriteRenderer background;
    [Tooltip("labelText 를 씬에 연결하면 이 자동 배너는 뜨지 않는다.")]
    [SerializeField] private bool buildOutcomeBanner = true;
    [Tooltip("게임 클리어(승리) 화면.")]
    [SerializeField] private OutcomeView clearView = new OutcomeView
    {
        title = "게임 클리어",
        message = "화면을 터치하면 타이틀로",
        titleColor = new Color(0.5f, 1f, 0.85f, 1f),
    };
    [Tooltip("엔딩(쓰레기 초과/실패) 화면.")]
    [SerializeField] private OutcomeView overflowView = new OutcomeView
    {
        title = "엔딩",
        message = "화면을 터치하면 타이틀로",
        titleColor = new Color(1f, 0.55f, 0.45f, 1f),
    };
    [SerializeField] private float titleFontSize = 120f;
    [SerializeField] private float hintFontSize = 36f;

    private float shownAt;
    private bool leaving;

    void Start()
    {
        shownAt = Time.unscaledTime;
        int trash = GameState.Instance.Trash;
        if (trashText != null) trashText.text = trashPrefix + trash;

        var tier = PickEnding(trash);
        if (tier != null)
        {
            if (labelText != null) { labelText.text = tier.label; labelText.color = tier.labelColor; }
            if (descriptionText != null) descriptionText.text = tier.description;
        }

        // 등급 텍스트를 씬에서 연결하지 않았다면 도착 경로에 맞는 사진/문구 배너를 코드로 띄운다.
        if (buildOutcomeBanner && labelText == null) BuildOutcomeBanner(NextOutcome);
    }

    /// <summary>도착 경로(클리어/엔딩)에 맞춰 배경 사진을 교체하고 제목·안내 문구를 코드로 생성한다.</summary>
    private void BuildOutcomeBanner(EndingOutcome outcome)
    {
        var view = outcome == EndingOutcome.Clear ? clearView : overflowView;
        if (view == null) return;

        // 결과별 배경 사진 교체(지정된 경우에만; 없으면 씬 기본 사진 유지).
        if (view.image != null)
        {
            if (background == null) background = FindFirstObjectByType<SpriteRenderer>();
            if (background != null) background.sprite = view.image;
        }

        var canvasGO = new GameObject("OutcomeBanner");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (!string.IsNullOrEmpty(view.title))
            MakeBannerText("Title", canvas.transform, view.title, titleFontSize, view.titleColor,
                FontStyles.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1600f, 200f));
        if (!string.IsNullOrEmpty(view.message))
            MakeBannerText("Message", canvas.transform, view.message, hintFontSize, new Color(1f, 1f, 1f, 0.85f),
                FontStyles.Normal, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1400f, 120f));
    }

    private static void MakeBannerText(string name, Transform parent, string text, float size, Color color,
        FontStyles style, Vector2 anchor, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = anchoredPos;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false; // 클릭은 Update 에서 처리
    }

    void Update()
    {
        if (leaving) return;
        if (Time.unscaledTime - shownAt < clickGuard) return; // 진입 직후 오클릭 방지
        if (ClickDetected()) GoToTitle();
    }

    /// <summary>페이드 아웃 후 타이틀로 복귀.</summary>
    private void GoToTitle()
    {
        leaving = true;
        ScreenFader.Instance.FadeToScene(titleScene);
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

    private EndingTier PickEnding(int trash)
    {
        if (endings == null) return null;
        EndingTier best = null;
        foreach (var e in endings)
        {
            if (e == null || trash < e.minTrash) continue;
            if (best == null || e.minTrash > best.minTrash) best = e;
        }
        return best;
    }

    /// <summary>타이틀로 돌아가기 버튼 OnClick 에 연결(페이드 아웃 후 전환).</summary>
    public void BackToTitle()
    {
        GoToTitle();
    }

    /// <summary>다시 시작 버튼 OnClick 에 연결(첫 레벨부터, 쓰레기 초기화).</summary>
    public void Restart()
    {
        if (LevelFlow.Instance != null) LevelFlow.Instance.RestartRun();
        else GameState.Instance.ResetTrash();
    }
}
