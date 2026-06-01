using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// 라운드 남은 시간 HUD — 화면 상단 중앙 표시.
///
/// GAME_DESIGN.md §6.1: 5분 타임아웃 시 HP 최고 우승.
///
/// 표시 규칙:
/// - InProgress 상태에서만 표시
/// - MM:SS 형식
/// - 30초 이하: 빨간색 + 크기 약간 키움 (경고)
/// - 10초 이하: 매초 깜빡임
/// </summary>
public class RoundTimerUI : MonoBehaviour
{
    private Canvas _canvas;
    private TextMeshProUGUI _timerText;
    private Image _bgImage;

    private static readonly Color ColorNormal  = new Color(0.91f, 0.87f, 0.78f, 1f);   // Parchment
    private static readonly Color ColorWarning = new Color(0.95f, 0.35f, 0.25f, 1f);   // Ember-red
    private static readonly Color ColorBg      = new Color(0.06f, 0.09f, 0.08f, 0.55f);
    private static readonly Color ColorBgWarn  = new Color(0.30f, 0.06f, 0.04f, 0.65f);

    private bool _isShowing;
    private float _blinkTimer;

    public static RoundTimerUI CreateForScene()
    {
        var go = new GameObject("RoundTimerUI_Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        // 배경 패널
        var bgGo = new GameObject("Bg", typeof(RectTransform));
        bgGo.transform.SetParent(go.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = ColorBg;
        bgImg.raycastTarget = false;
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0.5f, 1f);
        bgRt.anchorMax = new Vector2(0.5f, 1f);
        bgRt.pivot     = new Vector2(0.5f, 1f);
        bgRt.sizeDelta = new Vector2(180f, 64f);
        bgRt.anchoredPosition = new Vector2(0f, -16f);

        // 시간 텍스트
        var textGo = new GameObject("TimerText", typeof(RectTransform));
        textGo.transform.SetParent(bgGo.transform, false);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = "5:00";
        tmp.fontSize = 38;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = ColorNormal;
        tmp.raycastTarget = false;
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(8f, 4f);
        textRt.offsetMax = new Vector2(-8f, -4f);

        var ui = go.AddComponent<RoundTimerUI>();
        ui._canvas  = canvas;
        ui._timerText = tmp;
        ui._bgImage   = bgImg;

        canvas.enabled = false;
        return ui;
    }

    // ─── MonoBehaviour ───

    private void Start()
    {
        StartCoroutine(SubscribeWhenReady());
    }

    private IEnumerator SubscribeWhenReady()
    {
        while (GameManager.Instance == null) yield return null;
        GameManager.Instance.OnGameStateChanged += HandleStateChanged;

        // 이미 InProgress 상태라면 즉시 표시
        if (GameManager.Instance.CurrentState == EGameState.InProgress)
            Show();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(EGameState oldState, EGameState newState)
    {
        if (newState == EGameState.InProgress) Show();
        else                                   Hide();
    }

    private void Show()
    {
        _isShowing = true;
        if (_canvas != null) _canvas.enabled = true;
    }

    private void Hide()
    {
        _isShowing = false;
        if (_canvas != null) _canvas.enabled = false;
    }

    private void Update()
    {
        if (!_isShowing || GameManager.Instance == null) return;

        float remaining = GameManager.Instance.RoundTimerRemaining;
        UpdateDisplay(remaining);
    }

    private void UpdateDisplay(float remaining)
    {
        // MM:SS 포맷
        int totalSec = Mathf.CeilToInt(remaining);
        int min = totalSec / 60;
        int sec = totalSec % 60;
        string timeStr = $"{min}:{sec:D2}";

        bool isWarning = remaining <= 30f;
        bool isCritical = remaining <= 10f;

        if (_timerText != null)
        {
            _timerText.text = timeStr;

            if (isWarning)
            {
                // 10초 이하: 깜빡임
                if (isCritical)
                {
                    _blinkTimer += Time.deltaTime;
                    bool visible = Mathf.Sin(_blinkTimer * Mathf.PI * 2f) >= 0f;
                    _timerText.color = visible ? ColorWarning : new Color(ColorWarning.r, ColorWarning.g, ColorWarning.b, 0.2f);
                }
                else
                {
                    _timerText.color = ColorWarning;
                }

                _timerText.fontSize = 42f;  // 경고 시 약간 크게
            }
            else
            {
                _blinkTimer = 0f;
                _timerText.color = ColorNormal;
                _timerText.fontSize = 38f;
            }
        }

        if (_bgImage != null)
            _bgImage.color = isWarning ? ColorBgWarn : ColorBg;
    }
}
