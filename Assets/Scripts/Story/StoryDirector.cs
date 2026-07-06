using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 셸터에서만 진행되는 스토리(대사) 연출.
///
/// [작동 방식]
///  - 셸터 씬에 이 컴포넌트를 가진 오브젝트 하나만 두면 된다.
///  - 셸터에 들어온 순간 RunProgress 의 스테이지 번호를 읽어, 그 번호와 같은
///    "재생 스테이지(playAtStage)" 를 가진 챕터를 자동으로 재생한다.
///  - 스테이지 번호의 의미(트리거 시점):
///        0 = 게임 시작 직후(튜토리얼 하기 전, 첫 셸터)
///        1 = 튜토리얼 클리어 직후
///        2 = 라운드1 클리어 직후
///        3 = 라운드2 클리어 직후
///        4 = 라운드3 클리어 직후(엔딩 직전)
///    → "게임 시작 후" / "라운드 클리어 직후" 같은 조건이 번호 하나로 표현된다.
///
/// [연출]
///  - story_bg 가 '컴퓨터가 켜지는 듯한' 효과로 나타난다.
///  - story_dialogue 그림 위로 흰 글씨가 한 글자씩 '입력되는' 효과로 찍힌다.
///  - 한 페이지가 다 나오면 story_next 가 대사창 오른쪽 아래에서 깜빡인다.
///  - 화면 아무 곳이나 클릭하면 다음으로 넘어간다.
///    (타이핑 도중 클릭하면 그 페이지가 즉시 모두 표시되고, 다시 클릭하면 다음 페이지)
///
/// [스토리 쓰는 법]
///  인스펙터의 chapters 리스트에 챕터를 추가하고,
///   - playAtStage : 위 표의 시점 번호
///   - pages       : 대사 페이지들(칸 하나 = 한 페이지. 클릭하면 다음 칸으로)
///  만 채우면 된다. UI 배선/폰트는 신경 쓸 필요 없다(코드가 알아서 만든다).
/// </summary>
public class StoryDirector : MonoBehaviour
{
    [System.Serializable]
    public class StoryChapter
    {
        [Tooltip("이 챕터가 재생되는 시점(셸터 입장 시 RunProgress 스테이지와 같으면 재생).\n" +
                 "0=게임 시작, 1=튜토리얼 클리어 후, 2=라운드1 클리어 후, 3=라운드2 클리어 후, 4=라운드3 클리어 후")]
        public int playAtStage = 0;

        [Tooltip("대사 페이지들. 한 칸이 한 페이지이며 클릭하면 다음 칸으로 넘어간다.")]
        [TextArea(2, 6)]
        public string[] pages = new string[0];
    }

    [Header("스프라이트")]
    [Tooltip("배경(컴퓨터 화면). story_bg")]
    [SerializeField] private Sprite bgSprite;
    [Tooltip("대사창. story_dialogue")]
    [SerializeField] private Sprite dialogueSprite;
    [Tooltip("다음 안내(깜빡이는 표시). story_next")]
    [SerializeField] private Sprite nextSprite;

    [Header("스토리 (여기만 채우면 됩니다)")]
    [SerializeField] private List<StoryChapter> chapters = new();

    [Header("타이핑 / 연출")]
    [Tooltip("초당 표시되는 글자 수(클수록 빠르게 찍힘).")]
    [SerializeField] private float charsPerSecond = 28f;
    [Tooltip("컴퓨터가 켜지는 연출 시간(초).")]
    [SerializeField] private float bootDuration = 0.5f;
    [Tooltip("story_next 가 한 번 깜빡이는 주기(초).")]
    [SerializeField] private float nextBlinkPeriod = 0.7f;
    [Tooltip("타이핑 한 글자마다 나는 소리(선택).")]
    [SerializeField] private AudioClip typeSound;

    [Header("배경 투명도 (셸터가 비쳐 보이게)")]
    [Tooltip("스토리 배경(story_bg)의 불투명도. 낮출수록 뒤의 셸터가 비친다.")]
    [Range(0f, 1f)][SerializeField] private float backgroundAlpha = 0.7f;
    [Tooltip("배경 뒤를 덮는 어둡게막 색/투명도(클릭 차단 겸용). 알파가 낮을수록 셸터가 밝게 비친다.")]
    [SerializeField] private Color backdropColor = new Color(0f, 0f, 0f, 0.35f);

    [Header("레이아웃")]
    [Tooltip("대사창 크기(1920x1080 기준).")]
    [SerializeField] private Vector2 dialogueSize = new Vector2(1600f, 340f);
    [Tooltip("대사창 위치(화면 하단 중앙 기준 오프셋).")]
    [SerializeField] private Vector2 dialogueOffset = new Vector2(0f, 40f);
    [Tooltip("대사창 안쪽 글자 여백(왼,위,오,아래).")]
    [SerializeField] private Vector4 textPadding = new Vector4(90f, 60f, 90f, 70f);
    [SerializeField] private float textFontSize = 40f;
    [SerializeField] private Color textColor = Color.white;
    [Tooltip("대사에 쓸 한글 폰트(비우면 TMP 기본 폰트). 셋업 메뉴가 자동으로 연결한다.")]
    [SerializeField] private TMP_FontAsset bodyFont;
    [Tooltip("story_next 크기.")]
    [SerializeField] private Vector2 nextSize = new Vector2(72f, 72f);
    [Tooltip("story_next 위치(대사창 오른쪽 아래 기준 오프셋).")]
    [SerializeField] private Vector2 nextOffset = new Vector2(-40f, 30f);

    private CanvasGroup group;
    private Image bgImg;
    private Image dialogueImg;
    private Image nextImg;
    private TMP_Text bodyText;
    private AudioSource audioSource;
    private bool playing;
    private bool externallyControlled;

    void Start()
    {
        // 라운드 씬 등에서 RoundBriefing 이 순서를 제어할 땐 자동 재생하지 않는다.
        if (externallyControlled) return;

        int stage = RunProgress.Instance != null ? RunProgress.Instance.Stage : 0;
        var chapter = FindChapter(stage);
        if (chapter == null || chapter.pages == null || chapter.pages.Length == 0) return;

        StartCoroutine(RunStoryRoutine(chapter, null));
    }

    /// <summary>현재 스테이지에 재생할 스토리(챕터)가 있는지.</summary>
    public bool WillPlayForCurrentStage()
    {
        int stage = RunProgress.Instance != null ? RunProgress.Instance.Stage : 0;
        var chapter = FindChapter(stage);
        return chapter != null && chapter.pages != null && chapter.pages.Length > 0;
    }

    /// <summary>Start 의 자동 재생을 끈다(외부에서 <see cref="Play"/> 로 순서를 제어할 때 사용).</summary>
    public void SuppressAutoPlay() => externallyControlled = true;

    /// <summary>현재 스테이지 스토리를 재생하고 끝나면 onComplete 를 호출한다(스토리가 없으면 즉시 호출).</summary>
    public void Play(System.Action onComplete)
    {
        int stage = RunProgress.Instance != null ? RunProgress.Instance.Stage : 0;
        var chapter = FindChapter(stage);
        if (chapter == null || chapter.pages == null || chapter.pages.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }
        StartCoroutine(RunStoryRoutine(chapter, onComplete));
    }

    private StoryChapter FindChapter(int stage)
    {
        foreach (var c in chapters)
            if (c != null && c.playAtStage == stage) return c;
        return null;
    }

    /// <summary>
    /// 대사에 쓸 한글 폰트를 찾는다.
    /// 1) 인스펙터에 지정한 bodyFont, 2) (에디터) 프로젝트의 한글 SDF 애셋,
    /// 3) TMP 기본 폰트 순으로 사용한다. 셋업을 안 돌려도 한글이 나오게 하기 위함.
    /// </summary>
    private TMP_FontAsset ResolveKoreanFont()
    {
        if (bodyFont != null) return bodyFont;
#if UNITY_EDITOR
        var f = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/DungGeunMo SDF.asset");
        if (f != null) { bodyFont = f; return f; }
#endif
        return TMP_Settings.defaultFontAsset;
    }

    // ---------------- 재생 흐름 ----------------

    private IEnumerator RunStoryRoutine(StoryChapter chapter, System.Action onComplete)
    {
        playing = true;
        BuildUI();

        yield return BootUp();          // 컴퓨터 켜지는 연출
        dialogueImg.gameObject.SetActive(true);

        foreach (var raw in chapter.pages)
        {
            string page = raw ?? string.Empty;
            yield return TypePage(page);     // 한 글자씩 찍기(도중 클릭 시 즉시 완성)
            yield return WaitForClickBlinking(); // 다 나오면 story_next 깜빡이며 클릭 대기
        }

        yield return FadeOutAndClose();
        playing = false;
        onComplete?.Invoke();               // 스토리 종료 후 다음 단계(브리핑 등)로
    }

    private IEnumerator TypePage(string page)
    {
        nextImg.gameObject.SetActive(false);
        bodyText.text = page;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;
        bodyText.maxVisibleCharacters = 0;

        float shown = 0f;
        int lastShown = 0;
        while (shown < total)
        {
            if (ClickPressed())                 // 도중 클릭 → 즉시 전부 표시
            {
                bodyText.maxVisibleCharacters = total;
                yield return null;              // 이 클릭이 '다음 페이지'로 이어지지 않도록 한 프레임 소비
                yield break;
            }
            shown += charsPerSecond * Time.unscaledDeltaTime;
            int now = Mathf.Min(total, Mathf.FloorToInt(shown));
            if (now != lastShown)
            {
                bodyText.maxVisibleCharacters = now;
                if (now > lastShown) PlayType();
                lastShown = now;
            }
            yield return null;
        }
        bodyText.maxVisibleCharacters = total;
    }

    private IEnumerator WaitForClickBlinking()
    {
        nextImg.gameObject.SetActive(true);
        float t = 0f;
        while (!ClickPressed())
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.PingPong(t / Mathf.Max(0.05f, nextBlinkPeriod), 1f);
            var c = nextImg.color;
            c.a = Mathf.Lerp(0.15f, 1f, a);
            nextImg.color = c;
            yield return null;
        }
        nextImg.gameObject.SetActive(false);
        yield return null; // 클릭 프레임 소비
    }

    // ---------------- 컴퓨터 켜지는 연출 ----------------

    private IEnumerator BootUp()
    {
        bgImg.gameObject.SetActive(true);
        var rt = bgImg.rectTransform;

        // 흰 섬광 오버레이(연출 후 제거).
        var flash = MakeImage("BootFlash", group.transform, new Color(1f, 1f, 1f, 0f), null);
        Stretch(flash.rectTransform);
        flash.transform.SetAsLastSibling();

        // 1단계: 가로 한 줄에서 세로로 펼쳐지며 켜짐.
        float d1 = Mathf.Max(0.05f, bootDuration * 0.45f);
        float t = 0f;
        while (t < d1)
        {
            t += Time.unscaledDeltaTime;
            float k = EaseOut(t / d1);
            rt.localScale = new Vector3(1f, Mathf.Lerp(0.015f, 1f, k), 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;

        // 2단계: 짧은 섬광 + 살짝 깜빡임(브라운관 켜지는 느낌).
        float d2 = Mathf.Max(0.05f, bootDuration * 0.55f);
        t = 0f;
        while (t < d2)
        {
            t += Time.unscaledDeltaTime;
            float k = t / d2;
            var fc = flash.color; fc.a = Mathf.Lerp(0.6f, 0f, k); flash.color = fc;
            float flick = (k < 0.6f && Random.value < 0.25f) ? 0.85f : 1f; // 미세 깜빡임
            var bc = bgImg.color; bc.a = flick * backgroundAlpha; bgImg.color = bc;
            yield return null;
        }
        var final = bgImg.color; final.a = backgroundAlpha; bgImg.color = final;
        Destroy(flash.gameObject);
    }

    private IEnumerator FadeOutAndClose()
    {
        float d = 0.4f;
        float t = 0f;
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(1f, 0f, t / d);
            yield return null;
        }
        Destroy(group.gameObject);
    }

    // ---------------- UI 구성 ----------------

    private void BuildUI()
    {
        EnsureEventSystem();

        var canvasGO = new GameObject("StoryCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // 셸터 UI 보다 위
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        group = canvasGO.AddComponent<CanvasGroup>();

        // 반투명 어둡게막 겸 클릭 차단막(셸터 버튼이 눌리지 않도록 raycastTarget=true).
        var blocker = MakeImage("Blocker", canvasGO.transform, backdropColor, null);
        blocker.raycastTarget = true;
        Stretch(blocker.rectTransform);

        // 배경(컴퓨터 화면).
        bgImg = MakeImage("Background", canvasGO.transform, Color.white, bgSprite);
        Stretch(bgImg.rectTransform);
        bgImg.gameObject.SetActive(false);

        // 대사창.
        dialogueImg = MakeImage("Dialogue", canvasGO.transform,
            dialogueSprite != null ? Color.white : new Color(0f, 0f, 0f, 0.85f), dialogueSprite);
        var drt = dialogueImg.rectTransform;
        drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0f);
        drt.pivot = new Vector2(0.5f, 0f);
        drt.sizeDelta = dialogueSize;
        drt.anchoredPosition = dialogueOffset;
        dialogueImg.gameObject.SetActive(false);

        // 대사 텍스트(대사창 안쪽 여백만큼 들여서).
        bodyText = MakeText("Body", dialogueImg.transform, "", textFontSize, textColor,
            TextAlignmentOptions.TopLeft, FontStyles.Normal);
        var font = ResolveKoreanFont();
        if (font != null) bodyText.font = font; // 한글 폰트 직접 지정(기본 폰트 깨짐 방지)
        var trt = bodyText.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(textPadding.x, textPadding.w);   // 왼, 아래
        trt.offsetMax = new Vector2(-textPadding.z, -textPadding.y); // 오, 위

        // 다음 안내(대사창 오른쪽 아래).
        nextImg = MakeImage("Next", dialogueImg.transform,
            nextSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.9f), nextSprite);
        var nrt = nextImg.rectTransform;
        nrt.anchorMin = nrt.anchorMax = new Vector2(1f, 0f);
        nrt.pivot = new Vector2(1f, 0f);
        nrt.sizeDelta = nextSize;
        nrt.anchoredPosition = nextOffset;
        nextImg.preserveAspect = true;
        nextImg.gameObject.SetActive(false);

        if (typeSound != null)
        {
            audioSource = canvasGO.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }

    private void PlayType()
    {
        if (audioSource != null && typeSound != null)
            audioSource.PlayOneShot(typeSound, 0.5f);
    }

    // ---------------- 입력 ----------------

    private bool ClickPressed()
    {
        if (!playing) return false;
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) return true;
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) return true;
        var k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return true;
        return false;
#else
        return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    // ---------------- 헬퍼 ----------------

    private static float EaseOut(float x) => 1f - (1f - x) * (1f - x);

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    private static Image MakeImage(string name, Transform parent, Color color, Sprite sprite)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private static TMP_Text MakeText(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions align, FontStyles style)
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
}
