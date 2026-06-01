#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 데모 — Player.prefab 의 PlayerLevel 컴포넌트 SerializeField 값을 데모 밸런스에 맞게 갱신.
/// 코드 기본값을 바꿔도 prefab 에 이전 값이 저장되어 있을 수 있어 강제 동기화 필요.
/// </summary>
public static class PlayerLevelDemoTune
{
    [MenuItem("Tools/Player/Demo Tune (Level Scaling 2.2)")]
    public static void TunePlayerLevel()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Player.prefab");
        if (prefab == null)
        {
            Debug.LogError("[PlayerLevelDemoTune] Player.prefab 못 찾음");
            return;
        }

        var pl = prefab.GetComponent<PlayerLevel>();
        if (pl == null)
        {
            Debug.LogError("[PlayerLevelDemoTune] PlayerLevel 컴포넌트 없음");
            return;
        }

        var so = new SerializedObject(pl);
        var dmgProp = so.FindProperty("damageScalingPerLevel");
        var spdProp = so.FindProperty("speedBonusPerLevel");
        var sizeProp = so.FindProperty("sizeBonusPerLevel");

        if (dmgProp == null || spdProp == null || sizeProp == null)
        {
            Debug.LogError("[PlayerLevelDemoTune] 일부 SerializeField 못 찾음");
            return;
        }

        float prevDmg = dmgProp.floatValue;
        float prevSpd = spdProp.floatValue;
        float prevSize = sizeProp.floatValue;

        dmgProp.floatValue = 2.2f;     // Lv3 = 4.84x → 화염 베이스 7 = 34, 빙결 6 = 29
        spdProp.floatValue = 0.08f;    // Lv5 = +32%
        sizeProp.floatValue = 0.06f;   // Lv5 = +24%

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(prefab);
        AssetDatabase.SaveAssets();

        Debug.Log($"[PlayerLevelDemoTune] ✅ Player.prefab 갱신:");
        Debug.Log($"  damageScalingPerLevel: {prevDmg} → 2.2");
        Debug.Log($"  speedBonusPerLevel:    {prevSpd} → 0.08");
        Debug.Log($"  sizeBonusPerLevel:     {prevSize} → 0.06");
    }
}
#endif
