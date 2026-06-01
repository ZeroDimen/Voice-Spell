using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 음성 입력 시각 피드백 — 좌하단 표시.
///
/// 표시 흐름:
/// 1. 우클릭 누름 → "🎤 마법 영창 중..." (빨간 점 펄스)
/// 2. 우클릭 떼면 → "✨ 마법 구현 중..." (파란 점)
/// 3. STT 결과 수신 → 결과 텍스트 1.5초 (회색)
/// 4a. 시전 성공 → "✓ keyword" (밝은 색, 우선순위 ↑)
/// 4b. 매칭 실패 → "✗ 마법 구현 실패" (붉은색)
///
/// VoiceSpellCaster 의 static 이벤트 구독 → 본인 클라이언트만 자연스럽게 작동.
/// </summary>
public class VoiceFeedbackUI : MonoBehaviour
{
    private const float DisplayDuration = 1.5f;

    private Canvas _canvas;
    private GameObject _statusDot;
    private Image _statusDotImage;
    private TextMeshProUGUI _statusText;
    private TextMeshProUGUI _resultText;
    private GameObject _container;
    private Coroutine _resultCoroutine;
    private float _dotPulseTime;

    private static readonly Color BlackRoot = new Color32(9, 13, 12, 255);
    private static readonly Color MossShadow = new Color32(24, 34, 31, 255);
    private static readonly Color RuneBorder = new Color32(47, 58, 53, 255);
    private static readonly Color ParchmentText = new Color32(232, 221, 200, 255);
    private static readonly Color WarmSilver = new Color32(176, 174, 165, 255);
    private static readonly Color EmberOrange = new Color32(233, 91, 53, 255);
    private static readonly Color FrostCyan = new Color32(127, 216, 255, 255);
    private static readonly Color SlimeGreen = new Color32(142, 207, 89, 255);
    private static readonly Color DamageRed = new Color32(216, 61, 61, 255);

    private static readonly Color RecordingColor = EmberOrange;
    private static readonly Color InferenceColor = FrostCyan;
    private static readonly Color RecordingTextColor = ParchmentText;
    private static readonly Color InferenceTextColor = ParchmentText;
    private static readonly Color ResultGray = WarmSilver;
    private static readonly Color SuccessGreen = SlimeGreen;
    private static readonly Color FailRed = DamageRed;

    public static VoiceFeedbackUI CreateForScene()
    {
        var canvasGo = new GameObject("VoiceFeedbackUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 6;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // ─── 좌하단 컨테이너: HP/MP 우상단 패널과 절대 겹치지 않도록 작고 낮게 배치 ───
        var container = new GameObject("Container", typeof(RectTransform));
        container.transform.SetParent(canvasGo.transform, false);
        var rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.sizeDelta = new Vector2(420f, 82f);
        rt.anchoredPosition = new Vector2(32f, 132f);

        var panel = container.AddComponent<Image>();
        panel.color = WithAlpha(BlackRoot, 0.36f);
        panel.raycastTarget = false;
        var outline = container.AddComponent<Outline>();
        outline.effectColor = WithAlpha(RuneBorder, 0.62f);
        outline.effectDistance = new Vector2(1f, -1f);

        // ─── 상태 점 (펄스 애니메이션, 색은 상태에 따라 갱신) ───
        var dotGo = new GameObject("StatusDot", typeof(RectTransform));
        dotGo.transform.SetParent(container.transform, false);
        var dotImg = dotGo.AddComponent<Image>();
        dotImg.color = RecordingColor;
        dotImg.raycastTarget = false;
        var dotRt = dotGo.GetComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0f, 0f);
        dotRt.anchorMax = new Vector2(0f, 0f);
        dotRt.pivot = new Vector2(0f, 0.5f);
        dotRt.sizeDelta = new Vector2(14f, 14f);
        dotRt.anchoredPosition = new Vector2(18f, 54f);

        // ─── 상태 텍스트 ───
        var statusGo = new GameObject("StatusText", typeof(RectTransform));
        statusGo.transform.SetParent(container.transform, false);
        var statusText = statusGo.AddComponent<TextMeshProUGUI>();
        statusText.text = "마법 영창 중";
        statusText.fontSize = 19;
        // statusText.fontStyle = FontStyles.Bold;
        statusText.alignment = TextAlignmentOptions.Left;
        statusText.color = RecordingTextColor;
        statusText.raycastTarget = false;
        var statusRt = statusGo.GetComponent<RectTransform>();
        statusRt.anchorMin = new Vector2(0f, 0f);
        statusRt.anchorMax = new Vector2(1f, 0f);
        statusRt.pivot = new Vector2(0f, 0.5f);
        statusRt.sizeDelta = new Vector2(0f, 30f);
        statusRt.anchoredPosition = new Vector2(42f, 54f);

        // ─── 결과 텍스트 ───
        var resultGo = new GameObject("ResultText", typeof(RectTransform));
        resultGo.transform.SetParent(container.transform, false);
        var resultText = resultGo.AddComponent<TextMeshProUGUI>();
        resultText.text = "";
        resultText.fontSize = 17;
        resultText.alignment = TextAlignmentOptions.Left;
        resultText.color = ResultGray;
        resultText.raycastTarget = false;
        var resultRt = resultGo.GetComponent<RectTransform>();
        resultRt.anchorMin = new Vector2(0f, 0f);
        resultRt.anchorMax = new Vector2(1f, 0f);
        resultRt.pivot = new Vector2(0f, 0.5f);
        resultRt.sizeDelta = new Vector2(0f, 30f);
        resultRt.anchoredPosition = new Vector2(18f, 22f);

        var ui = canvasGo.AddComponent<VoiceFeedbackUI>();
        ui._canvas = canvas;
        ui._container = container;
        ui._statusDot = dotGo;
        ui._statusDotImage = dotImg;
        ui._statusText = statusText;
        ui._resultText = resultText;

        // 초기: 점 + 상태 숨김
        dotGo.SetActive(false);
        statusGo.SetActive(false);
        container.SetActive(false);

        return ui;
    }

    private void OnEnable()
    {
        VoiceSpellCaster.OnRecordingStarted += HandleRecordingStarted;
        VoiceSpellCaster.OnInferenceStarted += HandleInferenceStarted;
        VoiceSpellCaster.OnSttResult += HandleSttResult;
        VoiceSpellCaster.OnSpellCast += HandleSpellCast;
        VoiceSpellCaster.OnSpellMatchFailed += HandleSpellMatchFailed;
    }

    private void OnDisable()
    {
        VoiceSpellCaster.OnRecordingStarted -= HandleRecordingStarted;
        VoiceSpellCaster.OnInferenceStarted -= HandleInferenceStarted;
        VoiceSpellCaster.OnSttResult -= HandleSttResult;
        VoiceSpellCaster.OnSpellCast -= HandleSpellCast;
        VoiceSpellCaster.OnSpellMatchFailed -= HandleSpellMatchFailed;
    }

    /// <summary>녹음 시작 (RMB press) — "🎤 마법 영창 중..."</summary>
    private void HandleRecordingStarted()
    {
        SetStatus("마법 영창 중", RecordingColor, RecordingTextColor, true);
    }

    /// <summary>STT 추론 시작 (RMB release) — "✨ 마법 구현 중..."</summary>
    private void HandleInferenceStarted()
    {
        SetStatus("마법 구현 중", InferenceColor, InferenceTextColor, true);
    }

    /// <summary>STT 결과 수신 — 상태 숨김 + 결과 표시 (회색)</summary>
    private void HandleSttResult(string text)
    {
        SetStatus("", RecordingColor, RecordingTextColor, false);
        if (!string.IsNullOrEmpty(text))
        {
            ShowResult($"→ \"{text}\"", ResultGray);
        }
    }

    /// <summary>시전 성공 → "✓ 화염" (밝은 색)</summary>
    private void HandleSpellCast(string keyword)
    {
        ShowResult($"✓ {keyword}", SuccessGreen);
    }

    /// <summary>매칭 실패 → "✗ 마법 구현 실패" (붉은색)</summary>
    private void HandleSpellMatchFailed()
    {
        ShowResult("✗ 마법 구현 실패", FailRed);
    }

    private void SetStatus(string text, Color dotColor, Color textColor, bool active)
    {
        UpdateContainerVisibility(active || (_resultText != null && !string.IsNullOrEmpty(_resultText.text)));
        if (_statusDot != null) _statusDot.SetActive(active);
        if (_statusDotImage != null) _statusDotImage.color = dotColor;
        if (_statusText != null)
        {
            _statusText.gameObject.SetActive(active);
            if (active)
            {
                _statusText.text = text;
                _statusText.color = textColor;
            }
        }
    }

    private void ShowResult(string text, Color color)
    {
        if (_resultText == null) return;
        UpdateContainerVisibility(true);
        _resultText.text = text;
        _resultText.color = color;

        if (_resultCoroutine != null) StopCoroutine(_resultCoroutine);
        _resultCoroutine = StartCoroutine(HideResultAfterDelay());
    }

    private IEnumerator HideResultAfterDelay()
    {
        yield return new WaitForSeconds(DisplayDuration);
        if (_resultText != null) _resultText.text = "";
        bool hasActiveStatus = _statusText != null && _statusText.gameObject.activeSelf;
        UpdateContainerVisibility(hasActiveStatus);
        _resultCoroutine = null;
    }

    private void Update()
    {
        // 점 펄스 애니메이션 (활성일 때만)
        if (_statusDot != null && _statusDot.activeSelf)
        {
            _dotPulseTime += Time.deltaTime * 4f;
            float scale = 0.7f + Mathf.Sin(_dotPulseTime) * 0.3f;
            _statusDot.transform.localScale = Vector3.one * scale;
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private void UpdateContainerVisibility(bool visible)
    {
        if (_container != null) _container.SetActive(visible);
    }
}
