#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 1920x1080 기준으로 모든 Canvas 와 PlayerSettings 를 일괄 정합.
/// 화면비가 바뀌어도 (예: 1280x720, 2560x1440, 4K) UI 가 자동 적응 되도록.
/// </summary>
public static class UIConsistencyFix
{
    private const float MatchValue = 0.5f;   // 너비/높이 50:50 균형 — 가로/세로 양쪽 적응

    [MenuItem("Tools/UI/Show PlayerSettings Resolution")]
    public static void ShowPlayerSettings()
    {
        Debug.Log($"[UIFix] PlayerSettings.defaultScreenWidth = {PlayerSettings.defaultScreenWidth}");
        Debug.Log($"[UIFix] PlayerSettings.defaultScreenHeight = {PlayerSettings.defaultScreenHeight}");
        Debug.Log($"[UIFix] PlayerSettings.fullScreenMode = {PlayerSettings.fullScreenMode}");
        Debug.Log($"[UIFix] PlayerSettings.resizableWindow = {PlayerSettings.resizableWindow}");
    }

    [MenuItem("Tools/UI/Fix All Canvas to 1920x1080 (active scene)")]
    public static void FixAllCanvasInActiveScene()
    {
        // 1. PlayerSettings 1920x1080 설정
        if (PlayerSettings.defaultScreenWidth != 1920 || PlayerSettings.defaultScreenHeight != 1080)
        {
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            Debug.Log("[UIFix] PlayerSettings 기본 해상도 → 1920x1080");
        }
        // 창모드 + 리사이즈 허용 (설정창에서 화면비 변경 대비)
        if (PlayerSettings.fullScreenMode != FullScreenMode.Windowed)
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            Debug.Log("[UIFix] fullScreenMode → Windowed");
        }
        if (!PlayerSettings.resizableWindow)
        {
            PlayerSettings.resizableWindow = true;
            Debug.Log("[UIFix] resizableWindow → true");
        }

        // 2. 활성 씬 모든 Canvas 의 CanvasScaler 수정
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int fixedCount = 0;
        foreach (var c in canvases)
        {
            var scaler = c.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = c.gameObject.AddComponent<CanvasScaler>();
                Debug.Log($"[UIFix] Canvas '{c.name}' 에 CanvasScaler 추가");
            }

            bool modified = false;
            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                modified = true;
            }
            if (scaler.referenceResolution != new Vector2(1920, 1080))
            {
                scaler.referenceResolution = new Vector2(1920, 1080);
                modified = true;
            }
            if (Mathf.Abs(scaler.matchWidthOrHeight - MatchValue) > 0.001f)
            {
                scaler.matchWidthOrHeight = MatchValue;
                modified = true;
            }
            if (scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight)
            {
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                modified = true;
            }

            if (modified)
            {
                EditorUtility.SetDirty(c);
                fixedCount++;
                Debug.Log($"[UIFix] Canvas '{c.name}' CanvasScaler 1920x1080 적용 (match={MatchValue})");
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[UIFix] ✅ 완료 — Canvas {fixedCount}개 수정");
    }
}
#endif
