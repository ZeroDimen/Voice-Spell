#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 데모 — 슬라임 HP를 베이스 데미지에 맞게 조정.
/// 화염 5데미지 → 슬라임 HP 5 (한 방 컷 가능, 빙결은 4데미지+슬로우라 거의 한 방)
/// </summary>
public static class SlimeDemoTune
{
    [MenuItem("Tools/Monsters/Demo Tune (Slime HP=5)")]
    public static void TuneSlimeHp()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Slime.prefab");
        if (prefab == null)
        {
            Debug.LogError("[SlimeDemoTune] Slime.prefab 못 찾음");
            return;
        }

        var slime = prefab.GetComponent<Slime>();
        if (slime == null)
        {
            Debug.LogError("[SlimeDemoTune] Slime 컴포넌트 없음");
            return;
        }

        var so = new SerializedObject(slime);
        var hpProp = so.FindProperty("maxHealth");
        if (hpProp == null)
        {
            Debug.LogError("[SlimeDemoTune] maxHealth 필드 못 찾음");
            return;
        }

        int prev = hpProp.intValue;
        hpProp.intValue = 5;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(prefab);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SlimeDemoTune] ✅ Slime.prefab maxHealth: {prev} → 5");
    }
}
#endif
