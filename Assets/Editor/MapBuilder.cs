#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 맵 생성기 (Editor 전용).
///
/// 메뉴 "Tools/Map/Build 2P Map" 실행 시 MainScene 안에 "Map" 부모 GameObject 생성하고
/// 그 아래 바닥/외벽/오렌지 타워/거점/엄폐물/플레이어 스폰 포인트 등 모든 객체 배치.
///
/// 컨셉: TF2 cp_orange_x_7 미니 버전 (2인 FFA 용).
/// - 32m × 32m 아레나
/// - 중앙 오렌지 타워 (시그니처)
/// - 대각선 배치 거점 2개
/// - 사방 엄폐물 6개
///
/// 머티리얼 자동 생성: Assets/Resources/MapMat/
/// 기존 "Map" 부모가 있으면 통째 삭제 후 재생성 (덮어쓰기 안전).
///
/// 향후 확장:
/// - playerCount 파라미터로 4P / 6P 맵 분기 가능 (현재는 2P 전용)
/// </summary>
public static class MapBuilder
{
    // ─── 머티리얼 컬러 정의 ───
    private static readonly Color FloorColor   = new Color(0.7f, 0.7f, 0.72f);
    private static readonly Color WallColor    = new Color(0.55f, 0.55f, 0.58f);
    private static readonly Color TowerColor   = new Color(1f, 0.55f, 0.15f);   // 오렌지!
    private static readonly Color ObstacleColor = new Color(0.4f, 0.4f, 0.42f);
    private static readonly Color CP1Color     = new Color(0.85f, 0.25f, 0.25f); // RED
    private static readonly Color CP2Color     = new Color(0.25f, 0.45f, 0.9f);  // BLUE

    private const string MapMaterialFolder = "Assets/Resources/MapMat";

    [MenuItem("Tools/Map/Build 2P Map")]
    public static void Build2PMap()
    {
        // 1. 기존 Map 부모 정리
        var existing = GameObject.Find("Map");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
            Debug.Log("[MapBuilder] 기존 'Map' 통째 삭제");
        }

        // 2. 머티리얼 준비
        EnsureFolder(MapMaterialFolder);
        var floorMat   = GetOrCreateMaterial("Floor",   FloorColor);
        var wallMat    = GetOrCreateMaterial("Wall",    WallColor);
        var towerMat   = GetOrCreateMaterial("Tower",   TowerColor, emissive: true);
        var obstMat    = GetOrCreateMaterial("Obstacle", ObstacleColor);
        var cp1Mat     = GetOrCreateMaterial("CP_Red",  CP1Color, emissive: true);
        var cp2Mat     = GetOrCreateMaterial("CP_Blue", CP2Color, emissive: true);

        // 3. Map 부모
        var mapRoot = new GameObject("Map");

        // 4. 바닥 (80m × 80m, Y=0)
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(mapRoot.transform, false);
        floor.transform.localScale = new Vector3(80f, 0.4f, 80f);
        floor.transform.localPosition = new Vector3(0f, -0.2f, 0f);
        floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

        // 5. 외벽 4개 (두께 1m, 높이 4m, 길이 81m)
        var wallsRoot = new GameObject("Walls");
        wallsRoot.transform.SetParent(mapRoot.transform, false);
        CreateWall(wallsRoot, "Wall_North", new Vector3(0, 2, 39.5f),  new Vector3(81f, 4f, 1f), wallMat);
        CreateWall(wallsRoot, "Wall_South", new Vector3(0, 2, -39.5f), new Vector3(81f, 4f, 1f), wallMat);
        CreateWall(wallsRoot, "Wall_East",  new Vector3(39.5f, 2, 0),  new Vector3(1f, 4f, 80f), wallMat);
        CreateWall(wallsRoot, "Wall_West",  new Vector3(-39.5f, 2, 0), new Vector3(1f, 4f, 80f), wallMat);

        // 6. 중앙 오렌지 타워 (시그니쳐)
        var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tower.name = "OrangeTower";
        tower.transform.SetParent(mapRoot.transform, false);
        tower.transform.localScale = new Vector3(8f, 6f, 8f);
        tower.transform.localPosition = new Vector3(0, 3, 0);
        tower.GetComponent<MeshRenderer>().sharedMaterial = towerMat;

        // 7. 엄폐물 12개 (1.5m³, 사방 분산)
        var obstaclesRoot = new GameObject("Obstacles");
        obstaclesRoot.transform.SetParent(mapRoot.transform, false);
        Vector3[] obstaclePositions = new[]
        {
            // 안쪽 4개 (타워 근처)
            new Vector3(-18f, 0.75f, +18f),
            new Vector3(+18f, 0.75f, +18f),
            new Vector3(-18f, 0.75f, -18f),
            new Vector3(+18f, 0.75f, -18f),
            // 외공 4개 (외벽 근처 면 별)
            new Vector3(-30f, 0.75f, 0f),
            new Vector3(+30f, 0.75f, 0f),
            new Vector3(0f,   0.75f, +30f),
            new Vector3(0f,   0.75f, -30f),
            // 중간 4개
            new Vector3(-15f, 0.75f, 0f),
            new Vector3(+15f, 0.75f, 0f),
            new Vector3(0f,   0.75f, +15f),
            new Vector3(0f,   0.75f, -15f),
        };
        for (int i = 0; i < obstaclePositions.Length; i++)
        {
            var ob = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ob.name = $"Obstacle_{i + 1}";
            ob.transform.SetParent(obstaclesRoot.transform, false);
            ob.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            ob.transform.localPosition = obstaclePositions[i];
            ob.GetComponent<MeshRenderer>().sharedMaterial = obstMat;
        }

        // 8. 거점 2개 — NE / SW 대각선 (더 멀어진 위치로 이동)
        var capturePointsRoot = new GameObject("CapturePoints");
        capturePointsRoot.transform.SetParent(mapRoot.transform, false);
        CreateCapturePoint(capturePointsRoot, "CP1_Red",  new Vector3(+30f, 0f, +30f), 1, CP1Color, 5f, cp1Mat);
        CreateCapturePoint(capturePointsRoot, "CP2_Blue", new Vector3(-30f, 0f, -30f), 2, CP2Color, 5f, cp2Mat);

        // 9. 플레이어 스폰 포인트 — NW / SE 대각선 (거점과 반대편)
        EnsureTag("PlayerSpawn");
        var spawnsRoot = new GameObject("PlayerSpawns");
        spawnsRoot.transform.SetParent(mapRoot.transform, false);
        CreateSpawnPoint(spawnsRoot, "PlayerSpawn_1", new Vector3(-36f, 1f, +36f));
        CreateSpawnPoint(spawnsRoot, "PlayerSpawn_2", new Vector3(+36f, 1f, -36f));


        // 9.5. Ground 레이어 일괄 적용 (플레이어 점프 거리 계산에 필요)
        EnsureLayer("Ground");
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0)
        {
            int layerCount = 0;
            SetLayerRecursive(mapRoot, groundLayer, ref layerCount);
            Debug.Log($"[MapBuilder] Ground 레이어 적용: {layerCount}개 GameObject");
        }

        // 10. 씬 저장
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        Debug.Log("[MapBuilder] ✅ 2인 맵 생성 완료");
        Debug.Log("[MapBuilder]   - 외벽 80m × 80m");
        Debug.Log("[MapBuilder]   - 중앙 오렌지 타워 6m³");
        Debug.Log("[MapBuilder]   - 거점 2개 (CP1=NE에 RED, CP2=SW에 BLUE), 엄폐물 12개");
        Debug.Log("[MapBuilder]   - 플레이어 스폰 2개 (NW, SE) — 거점과 분리");
        Debug.Log("[MapBuilder]   - 플레이어 스폰 2개 (Tag=PlayerSpawn)");

        Selection.activeGameObject = mapRoot;
    }

    [MenuItem("Tools/Map/Delete Map")]
    public static void DeleteMap()
    {
        var existing = GameObject.Find("Map");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[MapBuilder] 'Map' 삭제 완료");
        }
        else
        {
            Debug.Log("[MapBuilder] 삭제할 'Map' 없음");
        }
    }

    // ─── 헬퍼 ───

    private static void CreateWall(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = name;
        w.transform.SetParent(parent.transform, false);
        w.transform.localScale = scale;
        w.transform.localPosition = pos;
        w.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void CreateCapturePoint(GameObject parent, string name, Vector3 pos, int id, Color color, float radius, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;

        var cp = go.AddComponent<CapturePoint>();
        cp.Init(id, color, radius);

        // 시각 마커: 깃대 (얇은 Cylinder)
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(go.transform, false);
        pole.transform.localScale = new Vector3(0.15f, 1.5f, 0.15f);
        pole.transform.localPosition = new Vector3(0, 1.5f, 0);
        pole.GetComponent<MeshRenderer>().sharedMaterial = mat;
        // 깃대 콜라이더 제거 (플레이어 통과 가능)
        var col = pole.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        // 거점 표시: 바닥 디스크 (얇은 Cylinder, 반경 = SpawnRadius)
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Disc";
        disc.transform.SetParent(go.transform, false);
        disc.transform.localScale = new Vector3(radius * 2f, 0.05f, radius * 2f);
        disc.transform.localPosition = new Vector3(0, 0.025f, 0);
        disc.GetComponent<MeshRenderer>().sharedMaterial = mat;
        var dCol = disc.GetComponent<Collider>();
        if (dCol != null) Object.DestroyImmediate(dCol);
    }

    private static void CreateSpawnPoint(GameObject parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.tag = "PlayerSpawn";
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
    }

    // ─── 머티리얼 / 폴더 / 태그 헬퍼 ───

    private static Material GetOrCreateMaterial(string name, Color color, bool emissive = false)
    {
        string path = $"{MapMaterialFolder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (emissive)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", color * 0.6f);
        }
        AssetDatabase.CreateAsset(mat, path);
        Debug.Log($"[MapBuilder] 머티리얼 생성: {path}");
        return mat;
    }

    private static void EnsureFolder(string fullPath)
    {
        if (AssetDatabase.IsValidFolder(fullPath)) return;
        var parts = fullPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static void SetLayerRecursive(GameObject go, int layer, ref int count)
    {
        if (go.layer != layer)
        {
            go.layer = layer;
            EditorUtility.SetDirty(go);
            count++;
        }
        for (int i = 0; i < go.transform.childCount; i++)
        {
            SetLayerRecursive(go.transform.GetChild(i).gameObject, layer, ref count);
        }
    }

    private static void EnsureLayer(string layerName)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (asset == null || asset.Length == 0) return;

        var so = new SerializedObject(asset[0]);
        var layers = so.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (p.stringValue == layerName) return;
        }
        for (int i = 8; i < layers.arraySize; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue))
            {
                p.stringValue = layerName;
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log($"[MapBuilder] 레이어 추가: {layerName} (index={i})");
                return;
            }
        }
        Debug.LogError($"[MapBuilder] 빈 레이어 슬롯 없음 — '{layerName}' 수동 생성 필요");
    }

    private static void EnsureTag(string tagName)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (asset == null || asset.Length == 0) return;

        var so = new SerializedObject(asset[0]);
        var tags = so.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tagName) return;
        }
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tagName;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log($"[MapBuilder] 태그 추가: {tagName}");
    }
}
#endif
