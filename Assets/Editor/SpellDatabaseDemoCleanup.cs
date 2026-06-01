#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 데모 빌드용 SpellDatabase 정리 도구.
/// 화염 / 빙결 만 남기고 치유 / 방패 / 번개 등 다른 키워드 제거.
/// </summary>
public static class SpellDatabaseDemoCleanup
{
    private static readonly HashSet<string> DemoKeywords = new HashSet<string> { "화염", "빙결" };

    [MenuItem("Tools/Spells/Demo Cleanup (Keep Fire+Ice Only)")]
    public static void CleanupForDemo()
    {
        var db = AssetDatabase.LoadAssetAtPath<SpellDatabase>("Assets/Resources/SpellDatabase.asset");
        if (db == null)
        {
            Debug.LogError("[SpellDatabaseDemoCleanup] SpellDatabase.asset 못 찾음");
            return;
        }

        var so = new SerializedObject(db);
        var entriesProp = so.FindProperty("spells");
        if (entriesProp == null || !entriesProp.isArray)
        {
            Debug.LogError("[SpellDatabaseDemoCleanup] 'spells' 배열 못 찾음");
            return;
        }

        // 인덱스 역순으로 삭제
        int removed = 0;
        for (int i = entriesProp.arraySize - 1; i >= 0; i--)
        {
            var entry = entriesProp.GetArrayElementAtIndex(i);
            var keyword = entry.FindPropertyRelative("keyword")?.stringValue ?? "";
            if (!DemoKeywords.Contains(keyword))
            {
                Debug.Log($"[SpellDatabaseDemoCleanup] 제거: '{keyword}' (인덱스 {i})");
                entriesProp.DeleteArrayElementAtIndex(i);
                removed++;
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();

        // 잔존 키워드 출력
        var remaining = new List<string>();
        for (int i = 0; i < entriesProp.arraySize; i++)
        {
            var entry = entriesProp.GetArrayElementAtIndex(i);
            remaining.Add(entry.FindPropertyRelative("keyword")?.stringValue ?? "(none)");
        }
        Debug.Log($"[SpellDatabaseDemoCleanup] ✅ 완료 — 제거 {removed}개, 잔존: [{string.Join(", ", remaining)}]");
    }
}
#endif
