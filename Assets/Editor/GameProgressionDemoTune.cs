#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 데모 — 진행 페이스 가속화. XP 곡선 완만 + 마나 회복 빠름 + 크리스탈 드롭률↑.
/// 목표: Lv3 PvP까지 5 슬라임 (약 1분) 안에 도달.
/// </summary>
public static class GameProgressionDemoTune
{
    [MenuItem("Tools/Game/Demo Tune (Faster Progression)")]
    public static void TuneProgression()
    {
        // 1. PlayerLevel — XP 곡선 완만
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Player.prefab");
        if (playerPrefab != null)
        {
            var pl = playerPrefab.GetComponent<PlayerLevel>();
            if (pl != null)
            {
                var so = new SerializedObject(pl);
                var baseXp = so.FindProperty("baseXpForLevel2");
                var curve = so.FindProperty("xpCurveMultiplier");
                if (baseXp != null && curve != null)
                {
                    int prevBase = baseXp.intValue;
                    float prevCurve = curve.floatValue;
                    baseXp.intValue = 20;
                    curve.floatValue = 1.5f;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(playerPrefab);
                    Debug.Log($"[ProgressionTune] PlayerLevel: baseXpForLevel2 {prevBase}→20, xpCurveMultiplier {prevCurve}→1.5");
                }
            }

            // 2. PlayerMana — 회복 5/s → 10/s
            var pm = playerPrefab.GetComponent<PlayerMana>();
            if (pm != null)
            {
                var so = new SerializedObject(pm);
                var regen = so.FindProperty("regenPerSecond");
                if (regen != null)
                {
                    float prev = regen.floatValue;
                    regen.floatValue = 10f;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(playerPrefab);
                    Debug.Log($"[ProgressionTune] PlayerMana: regenPerSecond {prev}→10");
                }
            }
        }
        else Debug.LogWarning("[ProgressionTune] Player.prefab 못 찾음");

        // 3. Slime — 크리스탈 드롭률 50% → 70%
        var slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Slime.prefab");
        if (slimePrefab != null)
        {
            var slime = slimePrefab.GetComponent<Slime>();
            if (slime != null)
            {
                var so = new SerializedObject(slime);
                var drop = so.FindProperty("crystalDropChance");
                if (drop != null)
                {
                    float prev = drop.floatValue;
                    drop.floatValue = 0.7f;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(slimePrefab);
                    Debug.Log($"[ProgressionTune] Slime: crystalDropChance {prev}→0.7");
                }
            }
        }
        else Debug.LogWarning("[ProgressionTune] Slime.prefab 못 찾음");

        // 4. ManaCrystal — XP 보상 10 → 15
        var crystalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/ManaCrystal.prefab");
        if (crystalPrefab != null)
        {
            var crystal = crystalPrefab.GetComponent<ManaCrystal>();
            if (crystal != null)
            {
                var so = new SerializedObject(crystal);
                var xp = so.FindProperty("xpAmount");
                if (xp != null)
                {
                    int prev = xp.intValue;
                    xp.intValue = 15;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(crystalPrefab);
                    Debug.Log($"[ProgressionTune] ManaCrystal: xpAmount {prev}→15");
                }
            }
        }
        else Debug.LogWarning("[ProgressionTune] ManaCrystal.prefab 못 찾음");

        AssetDatabase.SaveAssets();
        Debug.Log("[ProgressionTune] ✅ 모든 진행 페이스 조정 완료");
    }
}
#endif
