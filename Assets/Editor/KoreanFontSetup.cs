using UnityEditor;
using UnityEngine;
using TMPro;

/// <summary>
/// 프로젝트의 Maplestory Light.ttf 로 '한글 지원' TMP 폰트 애셋을 만들고,
/// TMP 기본 폰트 + 전역 폴백으로 지정한다.
///  - 기본 폰트로 지정 → 새로 만드는 TMP 텍스트가 이 폰트를 사용.
///  - 전역 폴백으로 추가 → 씬에 이미 배치된(LiberationSans 참조) 텍스트도 폰트 참조를 안 바꿔도
///    한글 글리프가 이 폰트에서 채워진다.
/// 동적(Dynamic) 폰트라 한글 글리프는 사용될 때 아틀라스에 자동으로 추가된다.
///
/// 컴파일 후 자동 1회 실행되며(에셋이 없을 때만), 메뉴로도 재실행할 수 있다:
///   Tools > 한글 TMP 폰트 생성·적용
/// </summary>
[InitializeOnLoad]
public static class KoreanFontSetup
{
    private const string TtfPath = "Assets/DungGeunMo.otf";
    private const string OutPath = "Assets/Fonts/DungGeunMo SDF.asset";

    static KoreanFontSetup()
    {
        // 도메인 리로드(컴파일) 직후 AssetDatabase 준비가 끝난 뒤 실행.
        EditorApplication.delayCall += AutoSetupOnce;
    }

    private static void AutoSetupOnce()
    {
        // 이미 만들어 두었으면 재생성은 건너뛰되, TMP 설정(기본/폴백)이 이 폰트를
        // 가리키는지 확인해 필요 시 다시 적용한다(설정이 리셋되면 한글이 다시 깨지므로).
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OutPath);
        if (existing != null)
        {
            EnsureTmpSettings(existing);
            return;
        }
        CreateAndApply();
    }

    // 기본/폴백이 이미 이 폰트면 아무 것도 하지 않고, 아니면 다시 적용한다.
    private static void EnsureTmpSettings(TMP_FontAsset fontAsset)
    {
        var settings = TMP_Settings.instance;
        if (settings == null) return;

        var so = new SerializedObject(settings);
        var def = so.FindProperty("m_defaultFontAsset");
        bool defaultOk = def != null && def.objectReferenceValue == fontAsset;

        bool fallbackOk = false;
        var fallback = so.FindProperty("m_fallbackFontAssets");
        if (fallback != null)
            for (int i = 0; i < fallback.arraySize; i++)
                if (fallback.GetArrayElementAtIndex(i).objectReferenceValue == fontAsset) { fallbackOk = true; break; }

        if (defaultOk && fallbackOk) return; // 이미 올바르면 그대로 둔다.
        ApplyToTmpSettings(fontAsset);
        Debug.Log("[KoreanFontSetup] TMP 기본/폴백 폰트를 한글 폰트로 재적용함.");
    }

    [MenuItem("Tools/한글 TMP 폰트 생성·적용")]
    public static void CreateAndApply()
    {
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
        if (ttf == null)
        {
            Debug.LogError($"[KoreanFontSetup] 폰트를 찾을 수 없음: {TtfPath}");
            return;
        }

        // 동적 TMP 폰트 애셋 생성(한글 글리프는 사용 시 아틀라스에 채워짐).
        var fontAsset = TMP_FontAsset.CreateFontAsset(ttf);
        if (fontAsset == null)
        {
            Debug.LogError("[KoreanFontSetup] TMP 폰트 애셋 생성 실패");
            return;
        }
        fontAsset.name = "Maplestory Light SDF";

        if (!AssetDatabase.IsValidFolder("Assets/Fonts"))
            AssetDatabase.CreateFolder("Assets", "Fonts");

        AssetDatabase.DeleteAsset(OutPath);
        AssetDatabase.CreateAsset(fontAsset, OutPath);

        // 머티리얼/아틀라스를 서브 애셋으로 저장.
        if (fontAsset.material != null)
        {
            fontAsset.material.name = "Maplestory Light SDF Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }
        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = "Maplestory Light SDF Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(OutPath);

        ApplyToTmpSettings(fontAsset);

        Debug.Log("[KoreanFontSetup] 한글 TMP 폰트 생성·적용 완료: " + OutPath);
    }

    // TMP 기본 폰트로 지정하고, 전역 폴백 목록에도 추가한다.
    private static void ApplyToTmpSettings(TMP_FontAsset fontAsset)
    {
        var settings = TMP_Settings.instance;
        if (settings == null)
        {
            Debug.LogWarning("[KoreanFontSetup] TMP_Settings 를 찾지 못함(TMP Essential Resources 확인).");
            return;
        }

        var so = new SerializedObject(settings);

        var def = so.FindProperty("m_defaultFontAsset");
        if (def != null) def.objectReferenceValue = fontAsset;

        var fallback = so.FindProperty("m_fallbackFontAssets");
        if (fallback != null)
        {
            bool exists = false;
            for (int i = 0; i < fallback.arraySize; i++)
                if (fallback.GetArrayElementAtIndex(i).objectReferenceValue == fontAsset) { exists = true; break; }
            if (!exists)
            {
                fallback.arraySize += 1;
                fallback.GetArrayElementAtIndex(fallback.arraySize - 1).objectReferenceValue = fontAsset;
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }
}
