using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// 타이틀 화면 메뉴. 시작 시 캔버스/이벤트시스템/버튼('시작하기','게임종료')을 코드로 생성한다.
/// '시작하기' → 페이드와 함께 shelter 씬으로, '게임종료' → 애플리케이션 종료.
/// (씬에는 이 컴포넌트를 가진 빈 오브젝트 하나만 있으면 된다.)
/// </summary>
public class TitleMenu : MonoBehaviour
{
    [Header("씬")]
    [Tooltip("'시작하기' 클릭 시 페이드와 함께 로드할 씬 이름.")]
    [SerializeField] private string startScene = "!shelter";

    [Header("버튼 모양")]
    [Tooltip("버튼 배경 이미지. 지정하면 단색 대신 이 스프라이트를 버튼 배경으로 사용한다.")]
    [SerializeField] private Sprite buttonSprite;
    [SerializeField] private Vector2 buttonSize = new Vector2(360f, 96f);
    [SerializeField] private float buttonSpacing = 28f;
    [SerializeField] private float fontSize = 40f;
    [SerializeField] private Color buttonColor = new Color(0.09f, 0.11f, 0.18f, 0.85f);
    [SerializeField] private Color textColor = Color.white;

    void Start()
    {
        EnsureEventSystem();

        var canvas = BuildCanvas();

        // 화면 하단 중앙에 세로로 두 버튼 배치.
        float y = -120f;
        MakeButton(canvas.transform, "START", new Vector2(0f, y), OnStart);
        y -= buttonSize.y + buttonSpacing;
        MakeButton(canvas.transform, "EXIT", new Vector2(0f, y), OnQuit);
    }

    private void OnStart()
    {
        // 새 런 시작: 이전 플레이의 쓰레기/진행도 초기화.
        GameState.Instance.ResetTrash();
        RunProgress.Instance.ResetProgress();
        ScreenFader.Instance.FadeToScene(startScene);
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    private Canvas BuildCanvas()
    {
        var go = new GameObject("TitleCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private void MakeButton(Transform parent, string label, Vector2 anchoredPos, UnityAction onClick)
    {
        var go = new GameObject(label + "Button");
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = buttonSize;
        rt.anchoredPosition = anchoredPos;

        var img = go.AddComponent<Image>();
        if (buttonSprite != null)
        {
            img.sprite = buttonSprite;      // 이미지 버튼: 스프라이트를 그대로 배경으로
            img.color = Color.white;         // 색 곱하기 없이 원본 색상 표시
            img.preserveAspect = true;       // 비율 유지(찌그러짐 방지)
        }
        else
        {
            img.color = buttonColor;         // 스프라이트 없으면 기존 단색 버튼
        }

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var trt = txtGO.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        var tmp = txtGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;                                  // 한글은 TMP 전역 폴백 폰트로 렌더링
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        tmp.color = textColor;
        tmp.raycastTarget = false;
    }
}
