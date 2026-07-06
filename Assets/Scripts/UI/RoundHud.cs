using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 라운드 씬 좌측 상단 HUD.
/// - 윗줄: 현재 라운드 번호(ROUND N)
/// - 아랫줄: "기지내의 쓰레기 값: N" (GameState 누적 쓰레기, 변할 때마다 갱신)
///
/// 씬 배선이 필요 없다. 이름이 "round" 로 시작하는 씬이 로드되면 자동으로 생성된다.
/// (TrashOverflowWatcher 와 같은 부트스트랩 방식.)
/// </summary>
public class RoundHud : MonoBehaviour
{
    private const string RoundFormat = "ROUND {0}";
    private const string TrashPrefix = "기지내의 쓰레기 값: ";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded += (scene, mode) => TryCreateFor(scene);
        TryCreateFor(SceneManager.GetActiveScene()); // 이미 로드된 첫 씬(직접 Play) 대응
    }

    private static void TryCreateFor(UnityEngine.SceneManagement.Scene scene)
    {
        if (string.IsNullOrEmpty(scene.name) || !scene.name.StartsWith("round")) return;
        if (FindFirstObjectByType<RoundHud>() != null) return;
        new GameObject("RoundHud").AddComponent<RoundHud>();
    }

    private GameState gs;
    private TMP_Text trashText;

    void Start()
    {
        BuildHud();

        gs = GameState.Instance;
        if (gs != null)
        {
            UpdateTrash(gs.Trash);
            gs.OnTrashChanged += OnTrashChanged;
        }
    }

    void OnDestroy()
    {
        if (gs != null) gs.OnTrashChanged -= OnTrashChanged;
    }

    private void OnTrashChanged(int delta, int total) => UpdateTrash(total);

    private void UpdateTrash(int total)
    {
        if (trashText != null) trashText.text = TrashPrefix + total;
    }

    /// <summary>씬 이름(round_1 등)에서 라운드 번호를 얻는다. 실패 시 RunProgress 스테이지로 대체.</summary>
    private int ResolveRoundNumber()
    {
        string n = gameObject.scene.name ?? "";
        int us = n.LastIndexOf('_');
        if (us >= 0 && int.TryParse(n.Substring(us + 1), out int r)) return r;
        return RunProgress.Instance != null ? RunProgress.Instance.Stage : 0;
    }

    private void BuildHud()
    {
        var canvasGO = new GameObject("RoundHudCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150; // 게임 위, 브리핑(200)/스토리(500)보다는 아래
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var roundText = MakeText("Round", canvasGO.transform, string.Format(RoundFormat, ResolveRoundNumber()),
            56f, new Color(0.5f, 1f, 0.85f, 1f), FontStyles.Bold);
        Place(roundText.rectTransform, new Vector2(40f, -32f), new Vector2(760f, 76f));

        trashText = MakeText("Trash", canvasGO.transform, TrashPrefix + "0",
            34f, new Color(1f, 1f, 1f, 0.92f), FontStyles.Normal);
        Place(trashText.rectTransform, new Vector2(40f, -110f), new Vector2(1000f, 56f));
    }

    /// <summary>좌측 상단 기준으로 배치(피벗/앵커 = 좌상단).</summary>
    private static void Place(RectTransform rt, Vector2 anchoredPos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
    }

    private static TMP_Text MakeText(string name, Transform parent, string text, float size, Color color, FontStyles style)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.TopLeft; // 한글은 TMP 전역 폴백 폰트로 렌더링
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        return tmp;
    }
}
