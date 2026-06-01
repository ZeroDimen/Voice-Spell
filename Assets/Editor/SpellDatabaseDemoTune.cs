#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 데모용 — SpellDatabase 의 화염/빙결 데미지 + 마나 값을 점진성 게임에 맞게 조정.
/// </summary>
public static class SpellDatabaseDemoTune
{
    [MenuItem("Tools/Spells/Demo Tune (Lower Base Damage)")]
    public static void TuneForDemo()
    {
        var db = AssetDatabase.LoadAssetAtPath<SpellDatabase>("Assets/Resources/SpellDatabase.asset");
        if (db == null)
        {
            Debug.LogError("[SpellDatabaseDemoTune] SpellDatabase.asset 못 찾음");
            return;
        }

        var so = new SerializedObject(db);
        var entries = so.FindProperty("spells");
        if (entries == null || !entries.isArray)
        {
            Debug.LogError("[SpellDatabaseDemoTune] 'spells' 배열 못 찾음");
            return;
        }

        for (int i = 0; i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            var keyword = entry.FindPropertyRelative("keyword")?.stringValue ?? "";
            var damageProp = entry.FindPropertyRelative("damage");
            var manaProp = entry.FindPropertyRelative("manaCost");

            if (keyword == "화염" && damageProp != null && manaProp != null)
            {
                int prevDmg = damageProp.intValue;
                int prevMana = manaProp.intValue;
                damageProp.intValue = 7;
                manaProp.intValue = 15;
                Debug.Log($"[SpellDatabaseDemoTune] 화염: dmg {prevDmg}→7, mana {prevMana}→15");
            }
            else if (keyword == "빙결" && damageProp != null && manaProp != null)
            {
                int prevDmg = damageProp.intValue;
                int prevMana = manaProp.intValue;
                damageProp.intValue = 6;
                manaProp.intValue = 18;
                Debug.Log($"[SpellDatabaseDemoTune] 빙결: dmg {prevDmg}→6, mana {prevMana}→18");
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        Debug.Log("[SpellDatabaseDemoTune] ✅ 완료");
    }
}
#endif
