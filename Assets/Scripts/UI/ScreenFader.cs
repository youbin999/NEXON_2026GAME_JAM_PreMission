using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 전환용 페이드 오버레이. 어디서든 <c>ScreenFader.Instance.FadeToScene("씬이름")</c> 으로 호출한다.
/// 최상단 오버레이 캔버스를 스스로 생성하고 DontDestroyOnLoad 로 씬 전환 중에도 살아남는다.
/// 전환 시: 검은색으로 페이드 아웃 → 씬 로드 → 검은색에서 페이드 인.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    private static ScreenFader instance;

    /// <summary>없으면 자동 생성해서 반환.</summary>
    public static ScreenFader Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("ScreenFader");
                instance = go.AddComponent<ScreenFader>();
            }
            return instance;
        }
    }

    [Tooltip("페이드 아웃/인 기본 시간(초).")]
    [SerializeField] private float defaultDuration = 0.6f;
    [SerializeField] private Color fadeColor = Color.black;

    private Image overlay;
    private bool transitioning;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        if (overlay == null) Build();
    }

    private void Build()
    {
        var canvasGO = new GameObject("FaderCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue; // 항상 최상단
        canvasGO.AddComponent<GraphicRaycaster>();

        var imgGO = new GameObject("Overlay");
        imgGO.transform.SetParent(canvasGO.transform, false);
        overlay = imgGO.AddComponent<Image>();
        overlay.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        overlay.raycastTarget = false;

        var rt = overlay.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>기본 시간으로 페이드 전환.</summary>
    public void FadeToScene(string sceneName) => FadeToScene(sceneName, defaultDuration, defaultDuration);

    /// <summary>페이드 아웃 → 씬 로드 → 페이드 인.</summary>
    public void FadeToScene(string sceneName, float outDuration, float inDuration)
    {
        if (transitioning) return;
        StartCoroutine(Transition(sceneName, outDuration, inDuration));
    }

    private IEnumerator Transition(string sceneName, float outDuration, float inDuration)
    {
        transitioning = true;
        if (overlay == null) Build();
        overlay.raycastTarget = true; // 전환 중 입력 차단

        yield return Fade(1f, outDuration);          // 검은 화면으로
        var op = SceneManager.LoadSceneAsync(sceneName);
        while (op != null && !op.isDone) yield return null;
        yield return null;                           // 새 씬 초기화 한 프레임 대기
        yield return Fade(0f, inDuration);           // 검은 화면에서 복귀

        overlay.raycastTarget = false;
        transitioning = false;
    }

    private IEnumerator Fade(float targetAlpha, float duration)
    {
        Color c = overlay.color;
        float startAlpha = c.a;
        if (duration <= 0f)
        {
            c.a = targetAlpha;
            overlay.color = c;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime; // timeScale 영향 없이 항상 진행
            c.a = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            overlay.color = c;
            yield return null;
        }
        c.a = targetAlpha;
        overlay.color = c;
    }
}
