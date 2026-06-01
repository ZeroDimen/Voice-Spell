using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// 카운트다운 UI — Countdown 상태일 때 화면 중앙에 "3 → 2 → 1 → GO!" 표시.
///
/// 설계:
/// - 씬에 1개 (모든 클라가 자기 화면에 표시)
/// - GameManager.OnGameStateChanged 구독 → Countdown 진입 시 표시, 다른 상태로 변하면 숨김
/// - 자체 코루틴으로 숫자 갱신 (3초 동안 1초씩)
///
/// PlayerLevelUI / GameOverUI 와 같은 코드 빌드 캔버스 패턴.
/// 영문 — TMP 기본 폰트가 한글 글리프 미보유 (LevelUpOptionUI 와 동일 제약).
/// </summary>
public class CountdownUI : MonoBehaviour
{
    private TextMeshProUGUI _text;
    private Coroutine _countdownCoroutine;
    private Canvas _canvas;

    /// <summary>씬 시작 시 GameManager.Start 에서 호출.</summary>
    public static CountdownUI CreateForScene()
    {
        var canvasGo = new GameObject("CountdownUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8;  // above XP bar (5), below crosshair (10)
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // Center text
        var textGo = new GameObject("CountdownText", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = "";
        text.fontSize = 200;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.95f, 0.6f);
        text.raycastTarget = false;
        var rt = textGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(800f, 400f);

        var ui = canvasGo.AddComponent<CountdownUI>();
        ui._canvas = canvas;
        ui._text = text;

        // 초기 상태: 숨김
        canvas.enabled = false;

        return ui;
    }

    private void Start()
    {
        // GameManager 가 먼저 Awake 되었어야 — yield return null 한 프레임 후 GameManager.Instance 보장
        StartCoroutine(SubscribeWhenReady());
    }

    private IEnumerator SubscribeWhenReady()
    {
        // GameManager.Instance 가 설정될 때까지 대기 (보통 1프레임)
        while (GameManager.Instance == null) yield return null;
        GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

        // 이미 Countdown 상태로 들어와 있으면 즉시 시작
        if (GameManager.Instance.CurrentState == EGameState.Countdown)
        {
            HandleGameStateChanged(EGameState.Waiting, EGameState.Countdown);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
    }

    private void HandleGameStateChanged(EGameState oldState, EGameState newState)
    {
        if (newState == EGameState.Countdown)
        {
            if (_countdownCoroutine != null) StopCoroutine(_countdownCoroutine);
            _countdownCoroutine = StartCoroutine(RunCountdown());
        }
        else
        {
            if (_countdownCoroutine != null) { StopCoroutine(_countdownCoroutine); _countdownCoroutine = null; }
            if (_canvas != null) _canvas.enabled = false;
        }
    }

    private IEnumerator RunCountdown()
    {
        if (_canvas != null) _canvas.enabled = true;

        // 3 → 2 → 1 (각 1초)
        for (int i = 3; i >= 1; i--)
        {
            if (_text != null) _text.text = i.ToString();
            yield return new WaitForSeconds(1f);
        }

        // GO! (짧게 표시 후 자동 숨김 — 어차피 InProgress 전환 시 OnGameStateChanged 가 숨김)
        if (_text != null)
        {
            _text.text = "시작!";
            _text.color = new Color(0.7f, 1f, 0.7f);
        }
        yield return new WaitForSeconds(0.4f);

        // 색 복원 (다음 라운드 위해)
        if (_text != null) _text.color = new Color(1f, 0.95f, 0.6f);
        if (_canvas != null) _canvas.enabled = false;
        _countdownCoroutine = null;
    }
}
