using UnityEngine;
using TMPro;

/// <summary>
/// GameState 에 누적된 '놓친 쓰레기' 총량을 이 오브젝트 위치(홀로 표지판 위)에 월드 텍스트로 표시한다.
/// TMP 월드 텍스트를 런타임에 생성하므로 별도 TMP 오브젝트 세팅이 필요 없다.
/// holo_sign 위에 둔 빈 오브젝트(또는 표지판 오브젝트)에 붙이면 된다.
/// GameState 는 씬 전환에도 유지되므로, 게임플레이에서 넘어오면 누적값이 그대로 표시된다.
/// </summary>
public class HoloTrashDisplay : MonoBehaviour
{
    [Header("표시 형식")]
    [SerializeField] private string prefix = "놓친 쓰레기: ";
    [SerializeField] private string suffix = "";

    [Header("텍스트 (비우면 자동 생성)")]
    [Tooltip("이미 배치한 TMP 텍스트가 있으면 지정. 비우면 자식으로 자동 생성.")]
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private float fontSize = 6f;
    [SerializeField] private Color color = new Color(0.4f, 1f, 0.9f, 1f);   // 홀로그램 청록
    [Tooltip("표지판 기준 텍스트 위치 오프셋(로컬).")]
    [SerializeField] private Vector3 localOffset = new Vector3(0f, 0f, -0.1f);
    [Tooltip("표지판 스프라이트보다 위에 그려지도록 정렬 순서.")]
    [SerializeField] private int sortingOrder = 10;

    private GameState gs;

    void Start()
    {
        gs = GameState.Instance;
        if (targetText == null) targetText = CreateText();
        Refresh(gs.Trash);
        gs.OnTrashChanged += OnTrashChanged;
    }

    void OnDestroy()
    {
        if (gs != null) gs.OnTrashChanged -= OnTrashChanged;
    }

    private void OnTrashChanged(int delta, int total) => Refresh(total);

    private void Refresh(int total)
    {
        if (targetText != null) targetText.text = prefix + total + suffix;
    }

    private TMP_Text CreateText()
    {
        var go = new GameObject("HoloTrashText");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localOffset;

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = "";
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;

        var r = tmp.GetComponent<MeshRenderer>();
        if (r != null) r.sortingOrder = sortingOrder;
        return tmp;
    }
}
