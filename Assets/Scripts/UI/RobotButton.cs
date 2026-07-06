using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UI 패널의 로봇 버튼(1/2/3/4).
/// 버튼을 누른 채 필드로 드래그하면 해당 로봇의 배치가 시작되고, 놓는 순간 그 위치에 배치를 확정한다.
/// 비활성(available=false) 상태에서는 회색으로 표시되고 드래그(선택)가 막힌다.
/// </summary>
public class RobotButton : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("이 버튼이 배치할 로봇의 인덱스(UIPanelController.robotPrefabs 기준, 0~3).")]
    [SerializeField] private int robotIndex;

    [Tooltip("회색 처리할 아이콘 이미지(비우면 이 오브젝트의 Image 사용).")]
    [SerializeField] private Image icon;
    [SerializeField] private Color availableColor = Color.white;
    [SerializeField] private Color disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);

    private UIPanelController panel;
    private Button button;
    private bool available = true;

    public int RobotIndex => robotIndex;
    public bool Available => available;

    void Awake()
    {
        panel = GetComponentInParent<UIPanelController>();
        button = GetComponent<Button>();
        if (icon == null) icon = GetComponent<Image>();
    }

    /// <summary>사용 가능 여부 설정: false 면 회색 + 선택 불가.</summary>
    public void SetAvailable(bool value)
    {
        available = value;
        if (icon != null) icon.color = value ? availableColor : disabledColor;
        if (button != null) button.interactable = value;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!available || panel == null) return;
        panel.Placer.BeginPlace(panel.GetPrefab(robotIndex));
        panel.Placer.UpdateGhost(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!available || panel == null) return;
        panel.Placer.UpdateGhost(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!available || panel == null) return;
        panel.Placer.Confirm(eventData.position);
    }
}
