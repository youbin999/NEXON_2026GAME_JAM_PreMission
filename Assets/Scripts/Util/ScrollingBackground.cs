using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 배경 스프라이트를 왼쪽으로 계속 스크롤하며 끊김 없이 반복시킨다.
/// 화면을 덮는 SpriteRenderer(bg_space_0 등)에 부착해 사용한다.
///
/// 카메라 뷰를 '중심 기준 좌우'로 모두 덮고, 화면 비율(aspect)이 커져도 매 프레임 타일을 보충해
/// 빈 화면이 뜨지 않도록 한다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ScrollingBackground : MonoBehaviour
{
    [Tooltip("초당 이동 속도(월드 단위). 양수면 왼쪽으로 스크롤한다.")]
    [SerializeField] private float speed = 1f;

    [Tooltip("화면 양옆으로 추가로 덮을 여유 타일 수(클수록 빈틈에 안전).")]
    [Min(0)][SerializeField] private int marginTiles = 1;

    private readonly List<Transform> tiles = new List<Transform>();
    private float tileWidth;
    private float baseY, baseZ;

    void Start()
    {
        var sr = GetComponent<SpriteRenderer>();
        tileWidth = sr.bounds.size.x;              // 스케일 반영된 실제 폭

        // 폭이 0이면(스프라이트 미지정 등) 무한 루프에 빠지므로 방어.
        if (tileWidth <= 0f)
        {
            enabled = false;
            return;
        }

        baseY = transform.position.y;
        baseZ = transform.position.z;

        tiles.Add(transform);
        Rebuild();                                 // 시작 즉시 화면 전체(좌우)를 덮는다.
    }

    void Update()
    {
        var cam = Camera.main;

        // 비율 변화로 화면이 넓어지면 오른쪽으로 타일을 이어붙여 빈틈을 막는다.
        if (cam != null) TopUpCoverage(cam);

        float dx = speed * Time.deltaTime;
        for (int i = 0; i < tiles.Count; i++)
            tiles[i].position += Vector3.left * dx;

        if (cam == null) return;
        float leftEdge = cam.transform.position.x - ViewHalfWidth(cam);

        // 타일 오른쪽 끝이 화면 왼쪽 경계를 완전히 지나면 맨 오른쪽 뒤로 재배치(연속 유지).
        for (int i = 0; i < tiles.Count; i++)
        {
            var t = tiles[i];
            if (t.position.x + tileWidth < leftEdge)
                t.position = new Vector3(RightMostX() + tileWidth, baseY, baseZ);
        }
    }

    /// <summary>카메라를 중심으로 좌우 여유까지 연속 배치(초기 커버리지).</summary>
    private void Rebuild()
    {
        var cam = Camera.main;
        float camX = cam != null ? cam.transform.position.x : 0f;
        float needSpanHalf = (cam != null ? ViewHalfWidth(cam) : tileWidth) + marginTiles * tileWidth;
        int needed = Mathf.CeilToInt((needSpanHalf * 2f) / tileWidth) + 1;

        while (tiles.Count < needed)
        {
            var copy = Instantiate(gameObject, transform.parent);
            Destroy(copy.GetComponent<ScrollingBackground>());  // 복제본엔 로직 불필요
            tiles.Add(copy.transform);
        }

        // 왼쪽 여유부터 오른쪽으로 빈틈 없이 배치.
        float firstCenterX = camX - needSpanHalf + tileWidth * 0.5f;
        for (int i = 0; i < tiles.Count; i++)
            tiles[i].position = new Vector3(firstCenterX + i * tileWidth, baseY, baseZ);
    }

    /// <summary>필요한 타일 수보다 적으면 오른쪽 끝에 이어붙인다(기존 타일 위치는 유지).</summary>
    private void TopUpCoverage(Camera cam)
    {
        float needSpanHalf = ViewHalfWidth(cam) + marginTiles * tileWidth;
        int needed = Mathf.CeilToInt((needSpanHalf * 2f) / tileWidth) + 1;
        while (tiles.Count < needed)
        {
            var copy = Instantiate(gameObject, transform.parent);
            Destroy(copy.GetComponent<ScrollingBackground>());
            copy.transform.position = new Vector3(RightMostX() + tileWidth, baseY, baseZ);
            tiles.Add(copy.transform);
        }
    }

    private float RightMostX()
    {
        float r = float.MinValue;
        for (int i = 0; i < tiles.Count; i++)
            if (tiles[i].position.x > r) r = tiles[i].position.x;
        return r;
    }

    private static float ViewHalfWidth(Camera cam) => cam.orthographicSize * cam.aspect;
}
