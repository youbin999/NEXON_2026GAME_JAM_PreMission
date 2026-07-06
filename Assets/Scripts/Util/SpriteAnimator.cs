using UnityEngine;

/// <summary>
/// 스프라이트 프레임 배열을 일정 fps 로 순환 재생하는 단순 애니메이터.
/// 4프레임짜리 walk / attack 시트 재생에 사용한다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float fps = 8f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnEnable = true;

    private SpriteRenderer sr;
    private float timer;
    private int index;
    private bool playing;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        if (playOnEnable) Play(frames, loop);
    }

    /// <summary>재생 속도(fps)까지 지정해 재생. 런타임 생성 NPC 등에서 사용.</summary>
    public void Play(Sprite[] newFrames, bool loopValue, float fpsValue)
    {
        if (fpsValue > 0f) fps = fpsValue;
        Play(newFrames, loopValue);
    }

    /// <summary>새 프레임 세트로 재생을 시작한다. newFrames 가 null 이면 기존 frames 사용.</summary>
    public void Play(Sprite[] newFrames, bool loopValue = true)
    {
        if (newFrames != null && newFrames.Length > 0) frames = newFrames;
        loop = loopValue;
        index = 0;
        timer = 0f;

        // 유효한(비어 있지 않은) 프레임이 2개 이상일 때만 애니메이션을 재생한다.
        // 프레임이 비었으면 SpriteRenderer에 이미 지정된 스프라이트를 그대로 둔다(null 로 덮어쓰지 않음).
        playing = CountValidFrames() >= 2;
        if (sr != null && frames != null && frames.Length > 0 && frames[0] != null)
            sr.sprite = frames[0];
    }

    private int CountValidFrames()
    {
        if (frames == null) return 0;
        int n = 0;
        foreach (var f in frames) if (f != null) n++;
        return n;
    }

    /// <summary>애니메이션을 멈추고 단일 스프라이트로 고정한다(예: surprised).</summary>
    public void SetSprite(Sprite s)
    {
        playing = false;
        if (s != null && sr != null) sr.sprite = s;
    }

    void Update()
    {
        if (!playing || frames == null || frames.Length < 2 || fps <= 0f) return;

        timer += Time.deltaTime;
        float frameTime = 1f / fps;
        while (timer >= frameTime)
        {
            timer -= frameTime;
            index++;
            if (index >= frames.Length)
            {
                if (loop) index = 0;
                else { index = frames.Length - 1; playing = false; }
            }
            if (frames[index] != null) sr.sprite = frames[index];
        }
    }
}
