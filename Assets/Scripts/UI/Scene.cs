using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// shelter 씬 컨트롤러.
/// - 컴퓨터(start 버튼) 화면 앞에 '다음 라운드 번호'(RunProgress)를 띄운다.
/// - 컴퓨터 클릭 → 페이드와 함께 다음 스테이지 씬으로 이동(라운드 씬에선 RoundBriefing 이 클릭 전까지 멈춘다).
/// - exit 버튼 → 페이드 아웃과 함께 타이틀로.
/// (start/exit 필드는 씬에서 각 Button 에 연결되어 있다.)
/// </summary>
public class Scene : MonoBehaviour
{
    [Tooltip("컴퓨터 버튼(클릭 시 다음 스테이지로 이동).")]
    [SerializeField] private Button start;
    [Tooltip("나가기 버튼(타이틀로).")]
    [SerializeField] private Button exit;

    [Header("씬")]
    [SerializeField] private string titleScene = "Title";

    [Header("컴퓨터에 띄우는 다음 라운드 번호")]
    [Tooltip("비우면 컴퓨터 버튼 위에 런타임으로 생성한다.")]
    [SerializeField] private TMP_Text roundLabel;
    [SerializeField] private float roundLabelFontSize = 44f;
    [SerializeField] private Color roundLabelColor = new Color(0.5f, 1f, 0.85f, 1f);
    [SerializeField] private Vector2 roundLabelOffset = new Vector2(0f, 0f);

    void Start()
    {
        if (start != null) start.onClick.AddListener(OnClickComputer);
        if (exit != null) exit.onClick.AddListener(OnClickexit);

        RefreshRoundLabel();
    }

    /// <summary>컴퓨터 화면 앞의 라운드 번호를 RunProgress 기준으로 갱신.</summary>
    private void RefreshRoundLabel()
    {
        if (roundLabel == null) roundLabel = CreateRoundLabel();
        if (roundLabel != null) roundLabel.text = RunProgress.Instance.NextLabel;
    }

    /// <summary>컴퓨터 버튼 위에 라운드 번호 TMP 를 생성.</summary>
    private TMP_Text CreateRoundLabel()
    {
        if (start == null) return null;

        var go = new GameObject("RoundLabel");
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(start.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = roundLabelOffset;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = roundLabelFontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = roundLabelColor;
        tmp.raycastTarget = false; // 버튼 클릭을 가로막지 않도록
        return tmp;
    }

    /// <summary>컴퓨터 클릭 → 다음 스테이지 씬으로.</summary>
    private void OnClickComputer()
    {
        var rp = RunProgress.Instance;
        string scene = rp.NextScene;
        if (string.IsNullOrEmpty(scene)) return;

        // 마지막 스테이지(모든 라운드 클리어)로 진입하는 경우 = 게임 클리어 화면.
        if (rp.IsEnding) EndingController.NextOutcome = EndingOutcome.Clear;

        ScreenFader.Instance.FadeToScene(scene);
    }

    private void OnClickexit()
    {
        ScreenFader.Instance.FadeToScene(titleScene);
    }
}
