using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 본인(IsMine) 화면 정중앙에 작은 크로스헤어를 표시.
///
/// 디자인:
/// - PlayerLevelUI / PlayerHealthUI 와 같은 ""코드로 즉석 생성 + 본인 한정"" 패턴.
/// - 작은 흰 점 (지름 6px) + 살짝 큰 원형 외곽선으로 가시성 확보.
/// - VoiceSpellCaster 가 시전 방향을 ""화면 중앙 ray"" 로 결정하므로, 크로스헤어가
///   가리키는 곳이 곧 시전 도착 지점.
///
/// 호출 위치:
/// - VoiceSpellCaster.OnEnable 에서 IsMine 한정으로 CreateForLocalPlayer() 호출.
/// </summary>
public class CrosshairUI : MonoBehaviour
{
    private static readonly Color ParchmentText = new Color32(232, 221, 200, 255);
    private static readonly Color FrostCyan = new Color32(127, 216, 255, 255);

    /// <summary>
    /// 크로스헤어 Canvas + 자식 점을 코드로 생성.
    /// </summary>
    public static CrosshairUI CreateForLocalPlayer()
    {
        // ─── 1. Canvas ───
        var canvasGo = new GameObject("CrosshairUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;  // 다른 UI 보다 위 (HP/MP=기본, XP=5, 크로스헤어=10)
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        // GraphicRaycaster 는 일부러 안 추가 — 클릭/마우스 이벤트 가로채지 않도록

        // ─── 2. 얇은 룬 조준선 ───
        CreateTick(canvasGo.transform, "Top", new Vector2(0f, 13f), new Vector2(2f, 9f));
        CreateTick(canvasGo.transform, "Bottom", new Vector2(0f, -13f), new Vector2(2f, 9f));
        CreateTick(canvasGo.transform, "Left", new Vector2(-13f, 0f), new Vector2(9f, 2f));
        CreateTick(canvasGo.transform, "Right", new Vector2(13f, 0f), new Vector2(9f, 2f));

        // ─── 3. 가운데 점 ───
        var dotGo = new GameObject("Dot", typeof(RectTransform));
        dotGo.transform.SetParent(canvasGo.transform, false);
        var dotImg = dotGo.AddComponent<Image>();
        dotImg.color = WithAlpha(ParchmentText, 0.96f);
        dotImg.raycastTarget = false;
        var dotRt = dotGo.GetComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0.5f, 0.5f);
        dotRt.anchorMax = new Vector2(0.5f, 0.5f);
        dotRt.pivot = new Vector2(0.5f, 0.5f);
        dotRt.anchoredPosition = Vector2.zero;
        dotRt.sizeDelta = new Vector2(4f, 4f);

        return canvasGo.AddComponent<CrosshairUI>();
    }

    private static void CreateTick(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = WithAlpha(FrostCyan, 0.58f);
        img.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
