#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fireball.prefab 의 머티리얼을 빨간 발광 머티리얼로 변경.
/// 새 머티리얼 생성 (Assets/Resources/MapMat/Fireball_Red.mat) → prefab 에 할당.
/// 기존 머티리얼은 보존 (다른 곳에서 사용 가능성).
/// </summary>
public static class FireballMaterialTune
{
    private const string MaterialPath = "Assets/Resources/MapMat/Fireball_Red.mat";
    private const string PrefabPath = "Assets/Resources/Fireball.prefab";

    [MenuItem("Tools/Spells/Fix Fireball Color (Red)")]
    public static void FixFireballColor()
    {
        // 1. URP/Lit 셰이더 찾기 (URP 환경) → 없으면 Standard 폴백
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null)
        {
            Debug.LogError("[FireballMaterialTune] Lit / Standard 셰이더 못 찾음");
            return;
        }

        // 2. 머티리얼 생성 또는 갱신
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MaterialPath);
            Debug.Log($"[FireballMaterialTune] 새 머티리얼 생성: {MaterialPath}");
        }
        else
        {
            mat.shader = shader;
            Debug.Log($"[FireballMaterialTune] 기존 머티리얼 갱신: {MaterialPath}");
        }

        // 3. 빨간색 + 강한 발광 (불 같은 색감)
        Color fireRed = new Color(1f, 0.25f, 0.05f, 1f);        // 진한 빨간-오렌지
        Color emissive = new Color(1f, 0.4f, 0.1f, 1f) * 2.5f;  // HDR 발광

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fireRed);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", fireRed);
        mat.color = fireRed;

        // 발광 활성화 (URP/Standard 양쪽 호환)
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emissive);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        // 4. Fireball.prefab 의 MeshRenderer 에 할당
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError($"[FireballMaterialTune] {PrefabPath} 못 찾음");
            return;
        }

        var renderer = prefab.GetComponent<MeshRenderer>();
        if (renderer == null)
        {
            Debug.LogError("[FireballMaterialTune] Fireball.prefab 에 MeshRenderer 없음");
            return;
        }

        // sharedMaterials 배열로 설정 (slot 0)
        var mats = renderer.sharedMaterials;
        if (mats == null || mats.Length == 0) mats = new Material[] { mat };
        else mats[0] = mat;
        renderer.sharedMaterials = mats;

        EditorUtility.SetDirty(prefab);
        AssetDatabase.SaveAssets();

        Debug.Log($"[FireballMaterialTune] ✅ Fireball.prefab MeshRenderer 머티리얼 → Fireball_Red");
        Debug.Log($"  BaseColor = {fireRed}");
        Debug.Log($"  EmissionColor = {emissive}");
    }
}
#endif
