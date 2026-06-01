#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 1920x1080 UI 호환성 점검 도구.
/// - PlayerSettings 기본 해상도 확인
/// - 모든 씬의 Canvas / CanvasScaler 설정 검증
/// - 화면비 변경 시 자동 적응 가능 여부 진단
/// </summary>
public static class UIConsistencyChecker
{
    [MenuItem("Tools/UI/Check 1080p Consistency")]
    public static void CheckConsistency()
    {
        var sb = new StringBuilder();
        sb.AppendLine("===== UI 1920x1080 호환성 점검 =====\n");

        // 1. PlayerSettings
        sb.AppendLine("[1] PlayerSettings (Standalone)");
        sb.AppendLine($"  defaultScreenWidth  = {PlayerSettings.defaultScreenWidth}");
        sb.AppendLine($"  defaultScreenHeight = {PlayerSettings.defaultScreenHeight}");
        sb.AppendLine($"  fullScreenMode      = {PlayerSettings.fullScreenMode}");
        sb.AppendLine($"  resizableWindow     = {PlayerSettings.resizableWindow}");
        bool resOk = PlayerSettings.defaultScreenWidth == 1920 && PlayerSettings.defaultScreenHeight == 1080;
        sb.AppendLine($"  → {(resOk ? "✅ 1920x1080" : "⚠️ 1080p 아님")}");

        // 2. 활성 씬의 모든 Canvas 점검
        sb.AppendLine($"\n[2] 활성 씬: {EditorSceneManager.GetActiveScene().name}");
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (canvases.Length == 0)
        {
            sb.AppendLine("  Canvas 없음");
        }
        else
        {
            foreach (var c in canvases)
            {
                CheckCanvas(c, sb);
            }
        }

        // 3. 코드 기반 Canvas 생성기 정적 분석 (자주 보이는 패턴 검색)
        sb.AppendLine($"\n[3] 코드 기반 UI 생성기 점검 (런타임 생성)");
        CheckCodeGenerators(sb);

        Debug.Log(sb.ToString());
    }

    private static void CheckCanvas(Canvas canvas, StringBuilder sb)
    {
        sb.AppendLine($"\n  Canvas: {canvas.name}");
        sb.AppendLine($"    renderMode = {canvas.renderMode}");

        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            sb.AppendLine("    CanvasScaler 없음 ⚠️");
            return;
        }
        sb.AppendLine($"    CanvasScaler.uiScaleMode = {scaler.uiScaleMode}");
        if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            sb.AppendLine($"    referenceResolution      = {scaler.referenceResolution}");
            sb.AppendLine($"    matchWidthOrHeight       = {scaler.matchWidthOrHeight}");
            sb.AppendLine($"    screenMatchMode          = {scaler.screenMatchMode}");
            bool resOk = scaler.referenceResolution == new Vector2(1920, 1080);
            sb.AppendLine($"    → {(resOk ? "✅ 1920x1080" : "⚠️ 기준 해상도 다름")}");
        }
        else
        {
            sb.AppendLine($"    ⚠️ ScaleWithScreenSize 가 아님 — 화면비 변경에 적응 안 됨");
        }

        // 자식 UI 의 앵커 / 피벗 패턴 점검 (절대 위치 의존 = 위험)
        int absoluteCount = 0;
        int relativeCount = 0;
        var rectTransforms = canvas.GetComponentsInChildren<RectTransform>(true);
        foreach (var rt in rectTransforms)
        {
            if (rt == canvas.transform) continue;
            // 앵커가 (0,0)-(0,0) 또는 (1,1)-(1,1) 등 단일 코너 = 절대 위치
            bool isAbsoluteAnchor =
                rt.anchorMin == rt.anchorMax &&
                (rt.anchorMin == Vector2.zero || rt.anchorMin == Vector2.one ||
                 rt.anchorMin == new Vector2(0.5f, 0.5f) ||
                 rt.anchorMin == new Vector2(0, 0.5f) || rt.anchorMin == new Vector2(1, 0.5f) ||
                 rt.anchorMin == new Vector2(0.5f, 0) || rt.anchorMin == new Vector2(0.5f, 1));
            if (isAbsoluteAnchor) absoluteCount++;
            else relativeCount++;
        }
        sb.AppendLine($"    자식 RT: 단일앵커 {absoluteCount}개 / 스트레치 {relativeCount}개");
    }

    private static void CheckCodeGenerators(StringBuilder sb)
    {
        // 검색할 UI 생성기 파일들 + 각자의 CanvasScaler 설정 패턴
        string[] uiFiles = {
            "Assets/02. Script/UI/VoiceFeedbackUI.cs",
            "Assets/02. Script/UI/CrosshairUI.cs",
            "Assets/02. Script/UI/PlayerHealthUI.cs",
            "Assets/02. Script/UI/PlayerLevelUI.cs",
            "Assets/02. Script/UI/LevelUpOptionUI.cs",
            "Assets/02. Script/UI/RoundStartUI.cs",
            "Assets/02. Script/UI/GameOverUI.cs",
            "Assets/02. Script/UI/CountdownUI.cs",
            "Assets/02. Script/UI/HowToPlayUI.cs",
            "Assets/02. Script/UI/StartingSpellSelectUI.cs",
        };

        foreach (var path in uiFiles)
        {
            var fullPath = System.IO.Path.Combine(Application.dataPath, "..", path);
            if (!System.IO.File.Exists(fullPath))
            {
                sb.AppendLine($"  ✗ {path} — 파일 없음");
                continue;
            }

            string content = System.IO.File.ReadAllText(fullPath);
            bool hasCanvas = content.Contains("AddComponent<Canvas>") || content.Contains("new GameObject") && content.Contains("Canvas");
            bool hasScaler = content.Contains("CanvasScaler");
            bool hasScaleMode = content.Contains("ScaleWithScreenSize");
            bool hasRef1080 = content.Contains("1920") && content.Contains("1080");

            string status;
            if (!hasCanvas && !hasScaler)
                status = "ㅡ (자체 Canvas 안 만듦, 부모 Canvas 사용)";
            else if (hasScaler && hasScaleMode && hasRef1080)
                status = "✅ ScaleWithScreenSize + 1920x1080";
            else if (hasScaler && hasScaleMode)
                status = "⚠️ ScaleWithScreenSize 있지만 1920x1080 기준 아닐 수 있음";
            else if (hasScaler)
                status = "⚠️ CanvasScaler 있지만 ScaleWithScreenSize 아님";
            else if (hasCanvas)
                status = "⚠️ Canvas 만들지만 CanvasScaler 없음";
            else
                status = "ㅡ";

            sb.AppendLine($"  {System.IO.Path.GetFileName(path)}: {status}");
        }
    }
}
#endif
