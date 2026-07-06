using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

/// <summary>
/// 스토리 시스템을 씬에 한 번에 붙여 주는 에디터 도구.
///
/// 사용법:
///   - 셸터(!shelter) 씬에서  메뉴 Tools > 스토리 셋업 (셸터에 추가)
///   - 라운드 씬(round_1 등)에서  메뉴 Tools > 스토리 셋업 (현재 씬에 추가)
/// 를 누르면
///   - StoryDirector 오브젝트를 씬에 만들고(이미 있으면 재사용)
///   - story_bg / story_dialogue / story_next 스프라이트를 자동으로 연결하고
///   - 비어 있으면 예시 챕터를 하나 넣어 준다(playAtStage 는 씬에 맞게 설정됨).
/// 이후엔 그 오브젝트의 인스펙터에서 chapters 만 채우면 된다.
///
/// 라운드 씬에서는 RoundBriefing 이 스토리를 감지해
///   스토리 → 맵 정보 브리핑 → 게임 시작  순서로 자동 진행한다.
/// </summary>
public static class StorySetup
{
    private const string BgPath = "Assets/sprites/story_bg.png";
    private const string DialoguePath = "Assets/sprites/story_dialogue.png";
    private const string NextPath = "Assets/sprites/story_next.png";
    private const string FontPath = "Assets/Fonts/DungGeunMo SDF.asset";

    [MenuItem("Tools/스토리 셋업 (셸터에 추가)")]
    public static void SetupShelter() => SetupInActiveScene(0);

    [MenuItem("Tools/스토리 셋업 (현재 씬에 추가)")]
    public static void SetupCurrentScene() => SetupInActiveScene(InferStageFromActiveScene());

    /// <summary>현재 열린 씬에 StoryDirector 를 붙이고 스프라이트/폰트/예시 챕터를 채운다.</summary>
    private static void SetupInActiveScene(int exampleStage)
    {
        var existing = Object.FindFirstObjectByType<StoryDirector>();
        var director = existing != null ? existing : CreateDirector();

        var so = new SerializedObject(director);
        AssignSprite(so, "bgSprite", BgPath);
        AssignSprite(so, "dialogueSprite", DialoguePath);
        AssignSprite(so, "nextSprite", NextPath);
        AssignFont(so, "bodyFont", FontPath);

        var chapters = so.FindProperty("chapters");
        if (chapters != null && chapters.arraySize == 0)
            AddExampleChapter(chapters, exampleStage);

        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(director);
        EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
        Selection.activeObject = director.gameObject;

        Debug.Log($"[StorySetup] 스토리 셋업 완료(예시 playAtStage={exampleStage}). " +
                  "StoryDirector 인스펙터에서 chapters(pages) 를 채우세요.");
    }

    /// <summary>열린 씬 이름으로 재생 스테이지를 추정. 0tutorier=0, round_1~3=1~3, 그 외=0.</summary>
    private static int InferStageFromActiveScene()
    {
        string name = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name ?? "";
        if (name.Contains("round_1")) return 1;
        if (name.Contains("round_2")) return 2;
        if (name.Contains("round_3")) return 3;
        return 0; // 0tutorier / 셸터 등
    }

    private static StoryDirector CreateDirector()
    {
        var go = new GameObject("StoryDirector");
        return go.AddComponent<StoryDirector>();
    }

    private static void AssignSprite(SerializedObject so, string field, string path)
    {
        var prop = so.FindProperty(field);
        if (prop == null) return;
        if (prop.objectReferenceValue != null) return; // 이미 연결돼 있으면 유지
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning($"[StorySetup] 스프라이트를 찾을 수 없음: {path}");
            return;
        }
        prop.objectReferenceValue = sprite;
    }

    private static void AssignFont(SerializedObject so, string field, string path)
    {
        var prop = so.FindProperty(field);
        if (prop == null || prop.objectReferenceValue != null) return; // 이미 있으면 유지
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font == null)
        {
            Debug.LogWarning($"[StorySetup] 한글 폰트를 찾을 수 없음: {path}\n" +
                             "메뉴 Tools > 한글 TMP 폰트 생성·적용 을 먼저 실행하세요.");
            return;
        }
        prop.objectReferenceValue = font;
    }

    private static void AddExampleChapter(SerializedProperty chapters, int stage)
    {
        chapters.arraySize = 1;
        var ch = chapters.GetArrayElementAtIndex(0);
        ch.FindPropertyRelative("playAtStage").intValue = stage;

        var pages = ch.FindPropertyRelative("pages");
        pages.arraySize = 2;
        pages.GetArrayElementAtIndex(0).stringValue = "...시스템 부팅 중...\n낡은 단말기에 불이 들어온다.";
        pages.GetArrayElementAtIndex(1).stringValue = "여기가 마지막 대피소인가.\n밖의 쓰레기들을 막아내야 한다.";
    }
}
