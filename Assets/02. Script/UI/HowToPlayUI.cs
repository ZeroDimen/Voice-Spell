using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 게임 안내 모달 (How-to-Play).
///
/// 표시 시점:
/// - MainScene 진입 직후 자동 표시
/// - ESC 키로 토글 (게임 진행 중에도 다시 보기 가능)
/// - 닫기 버튼 또는 Enter / 마우스 클릭으로 닫기
///
/// 디자인:
/// - 어두운 반투명 배경 + 중앙 패널
/// - 좌측 정렬 텍스트, 한국어
/// - 게임 일시정지 안 함 (D9 일관)
/// - canvas.sortingOrder = 11 (최상위, 다른 UI 위)
/// </summary>
public class HowToPlayUI : MonoBehaviour
{
    private Canvas _canvas;

    private const string ContentText =
@"🎮 <b>Voice Spell</b>
━━━━━━━━━━━━━━━━━━━━━━━
🎤 <b>음성 명령</b> (마이크 필요)
   • 마우스 우클릭 길게 → 음성 시전
   • <color=#ff8855>""화염""</color>   →  화염구 (높은 데미지)
   • <color=#88aaff>""빙결""</color>   →  빙결탄 (둔화 효과)


⌨️ <b>키보드</b>
   • <b>Enter</b>     라운드 시작 / 다시 시작
   • <b>1, 2, 3</b>   선택지 카드 / 시작 마법 선택
   • <b>ESC</b>       도움말 다시 보기

🎯 <b>게임 규칙</b>
   4명 FFA 라스트맨스탠딩
   슬라임 잡아 레벨업 + 크리스탈 픽업
   마지막 1명 살아남으면 승리";

    public static HowToPlayUI CreateForScene()
    {
        var canvasGo = new GameObject("HowToPlayUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 20;  // PauseMenuUI(15) 위에 표시, GameOver=9)
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // ─── Dim background ───
        var bgGo = new GameObject("DimBg", typeof(RectTransform));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.65f);
        bgImg.raycastTarget = true;  // 클릭으로 닫기 받음
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        // ─── Container 패널 ───
        var container = new GameObject("Container", typeof(RectTransform));
        container.transform.SetParent(canvasGo.transform, false);
        var bg2 = container.AddComponent<Image>();
        bg2.color = new Color(0.12f, 0.12f, 0.18f, 0.96f);
        bg2.raycastTarget = false;
        var rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(900f, 760f);

        // ─── 본문 텍스트 ───
        var textGo = new GameObject("Content", typeof(RectTransform));
        textGo.transform.SetParent(container.transform, false);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = ContentText;
        text.fontSize = 26;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = new Color(0.95f, 0.95f, 0.95f);
        text.raycastTarget = false;
        text.richText = true;
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(40f, 70f);
        textRt.offsetMax = new Vector2(-40f, -30f);

        // ─── 닫기 안내 (하단) ───
        var hintGo = new GameObject("CloseHint", typeof(RectTransform));
        hintGo.transform.SetParent(container.transform, false);
        var hint = hintGo.AddComponent<TextMeshProUGUI>();
        hint.text = "ESC 또는 클릭으로 닫기";
        hint.fontSize = 22;
        hint.alignment = TextAlignmentOptions.Center;
        hint.color = new Color(0.7f, 0.85f, 1f, 0.9f);
        hint.raycastTarget = false;
        var hintRt = hintGo.GetComponent<RectTransform>();
        hintRt.anchorMin = new Vector2(0f, 0f);
        hintRt.anchorMax = new Vector2(1f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.sizeDelta = new Vector2(0f, 50f);
        hintRt.anchoredPosition = new Vector2(0f, 20f);

        var ui = canvasGo.AddComponent<HowToPlayUI>();
        ui._canvas = canvas;

        // 배경 클릭 시 닫기
        var bgBtn = bgGo.AddComponent<Button>();
        bgBtn.targetGraphic = bgImg;
        bgBtn.transition = Selectable.Transition.None;
        bgBtn.onClick.AddListener(ui.Hide);

        // 시작 시 자동 표시 (한 프레임 뒤 — 다른 UI 생성 후)
        // 자동 표시 제거 — IntroScene 버튼 또는 ESC 키로만 표시

        canvas.enabled = false;  // 시작 시 숨김 — PauseMenu "게임 설명" 버튼으로만 표시
        return ui;
        return ui;
    }

    private IEnumerator ShowAfterFrame()
    {
        yield return null;
        Show();
    }

    /// <summary>현재 캔버스가 활성화돼 있는지 (PauseMenuUI 가 ESC 우선순위 판단에 사용).</summary>
    public bool IsVisible => _canvas != null && _canvas.enabled;

    public void Show()
    {
        if (_canvas != null) _canvas.enabled = true;
    }

    public void Hide()
    {
        if (_canvas != null) _canvas.enabled = false;
    }

    public void Toggle()
    {
        if (_canvas == null) return;
        _canvas.enabled = !_canvas.enabled;
    }

private void Update()
    {
        // ESC 소유권은 PauseMenuUI 로 이전 — HowToPlayUI 는 ESC를 직접 처리하지 않음.
    }
}
