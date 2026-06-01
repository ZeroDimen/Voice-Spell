using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 본인(IsMine) 화면 하단에 XP 진행 바 + 레벨 숫자를 띄운다.
///
/// GAME_DESIGN.md §6.9 사양:
/// - XP/레벨 바 — 화면 하단 가로 바 + 레벨 숫자
///
/// 디자인 패턴:
/// - PlayerHealthUI 와 같은 ""코드로 즉석 Canvas 생성"" 방식. 씬에 미리 두지 않음.
/// - PlayerLevel.OnEnable() 에서 본인 한정으로 인스턴스화 → Bind() 호출.
/// - PlayerLevel 이벤트(OnXpChanged, OnLevelUp) 구독으로 자동 갱신.
///
/// 레이아웃:
/// - 화면 하단 중앙, 가로 폭 60% 정도.
/// - 윗줄: ""Lv 1"" 텍스트
/// - 아랫줄: XP 진행 바 (Image fillAmount) + ""10 / 30"" 보조 텍스트
/// </summary>
public class PlayerLevelUI : MonoBehaviour
{
    private static readonly Color BlackRoot = new Color32(9, 13, 12, 255);
    private static readonly Color MossShadow = new Color32(24, 34, 31, 255);
    private static readonly Color RuneBorder = new Color32(47, 58, 53, 255);
    private static readonly Color ParchmentText = new Color32(232, 221, 200, 255);
    private static readonly Color WarmSilver = new Color32(176, 174, 165, 255);
    private static readonly Color ManaBlue = new Color32(90, 124, 255, 255);
    private static readonly Color SlimeGreen = new Color32(142, 207, 89, 255);
    private static readonly Color RuneGold = new Color32(201, 164, 91, 255);

    private TextMeshProUGUI _levelText;
    private TextMeshProUGUI _xpText;
    private Image _xpFill;

    private PlayerLevel _level;

    private float _highlightUntil;     // 레벨업 시 텍스트 색 깜빡 종료 시점
    private static readonly Color NormalColor = ParchmentText;
    private static readonly Color HighlightColor = RuneGold;

    /// <summary>
    /// 본인용 PlayerLevelUI 인스턴스를 코드로 만든다 (Canvas + 자식 UI 전체).
    /// PlayerHealthUI 의 CreateForLocalPlayer 와 같은 패턴.
    /// </summary>
    public static PlayerLevelUI CreateForLocalPlayer()
    {
        // ─── 1. Canvas ───
        var canvasGo = new GameObject("PlayerLevelUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // ─── 2. 컨테이너 (하단 중앙 앵커) ───
        var container = new GameObject("Container", typeof(RectTransform));
        container.transform.SetParent(canvasGo.transform, false);
        var rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 40f);  // 화면 하단에서 40px 위
        rt.sizeDelta = new Vector2(800f, 80f);

        var panel = container.AddComponent<Image>();
        panel.color = WithAlpha(BlackRoot, 0.34f);
        panel.raycastTarget = false;
        var outline = container.AddComponent<Outline>();
        outline.effectColor = WithAlpha(RuneBorder, 0.65f);
        outline.effectDistance = new Vector2(1f, -1f);

        // ─── 3. 레벨 텍스트 (Lv N) ───
        var levelGo = new GameObject("LevelText", typeof(RectTransform));
        levelGo.transform.SetParent(container.transform, false);
        var lvText = levelGo.AddComponent<TextMeshProUGUI>();
        lvText.text = "Lv 1";
        lvText.fontSize = 28;
        lvText.alignment = TextAlignmentOptions.Center;
        lvText.color = NormalColor;
        // lvText.fontStyle = FontStyles.Bold;
        lvText.raycastTarget = false;
        var lvRt = levelGo.GetComponent<RectTransform>();
        lvRt.anchorMin = new Vector2(0f, 0.55f);
        lvRt.anchorMax = new Vector2(1f, 1f);
        lvRt.offsetMin = Vector2.zero;
        lvRt.offsetMax = Vector2.zero;

        // ─── 4. XP 바 배경 (어두운 회색) ───
        var bgGo = new GameObject("XpBarBg", typeof(RectTransform));
        bgGo.transform.SetParent(container.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = WithAlpha(MossShadow, 0.9f);
        var bgOutline = bgGo.AddComponent<Outline>();
        bgOutline.effectColor = WithAlpha(RuneBorder, 0.85f);
        bgOutline.effectDistance = new Vector2(1f, -1f);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0f);
        bgRt.anchorMax = new Vector2(1f, 0.45f);
        bgRt.offsetMin = new Vector2(18f, 10f);
        bgRt.offsetMax = new Vector2(-18f, -2f);

        // ─── 5. XP 바 채움 ───
        var fillGo = new GameObject("XpBarFill", typeof(RectTransform));
        fillGo.transform.SetParent(bgGo.transform, false);
        var fillImg = fillGo.AddComponent<Image>();
        fillImg.color = SlimeGreen;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 0f;
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);

        // ─── 6. XP 텍스트 (10 / 30) ───
        var xpGo = new GameObject("XpText", typeof(RectTransform));
        xpGo.transform.SetParent(bgGo.transform, false);
        var xpText = xpGo.AddComponent<TextMeshProUGUI>();
        xpText.text = "0 / 30";
        xpText.fontSize = 16;
        xpText.alignment = TextAlignmentOptions.Center;
        xpText.color = new Color(0f, 0f, 0f);
        xpText.raycastTarget = false;
        var xpRt = xpGo.GetComponent<RectTransform>();
        xpRt.anchorMin = Vector2.zero;
        xpRt.anchorMax = Vector2.one;
        xpRt.offsetMin = Vector2.zero;
        xpRt.offsetMax = Vector2.zero;

        var sparkGo = new GameObject("XpSpark", typeof(RectTransform));
        sparkGo.transform.SetParent(bgGo.transform, false);
        var sparkImg = sparkGo.AddComponent<Image>();
        sparkImg.color = WithAlpha(ManaBlue, 0.55f);
        sparkImg.raycastTarget = false;
        var sparkRt = sparkGo.GetComponent<RectTransform>();
        sparkRt.anchorMin = new Vector2(1f, 0f);
        sparkRt.anchorMax = new Vector2(1f, 1f);
        sparkRt.pivot = new Vector2(1f, 0.5f);
        sparkRt.sizeDelta = new Vector2(4f, 0f);
        sparkRt.anchoredPosition = Vector2.zero;

        // ─── 7. 컴포넌트 부착 + 참조 연결 ───
        var ui = canvasGo.AddComponent<PlayerLevelUI>();
        ui._levelText = lvText;
        ui._xpText = xpText;
        ui._xpFill = fillImg;

        return ui;
    }

    /// <summary>
    /// PlayerLevel 과 바인딩. 이벤트 구독하고 초기 값으로 갱신.
    /// </summary>
    public void Bind(PlayerLevel level)
    {
        _level = level;
        if (_level == null) return;

        _level.OnXpChanged += OnXpChanged;
        _level.OnLevelUp += OnLevelUp;

        // 초기 표시
        OnXpChanged(_level.CurrentXp, _level.XpForNextLevel);
        UpdateLevelText(_level.CurrentLevel, false);
    }

    private void OnDestroy()
    {
        if (_level != null)
        {
            _level.OnXpChanged -= OnXpChanged;
            _level.OnLevelUp -= OnLevelUp;
        }
    }

    private void Update()
    {
        // 레벨업 깜빡 효과 종료 처리
        if (_levelText == null) return;
        if (_highlightUntil > 0f && Time.time >= _highlightUntil)
        {
            _highlightUntil = 0f;
            _levelText.color = NormalColor;
        }
    }

    private void OnXpChanged(int currentXp, int xpForNext)
    {
        if (_xpFill != null)
        {
            _xpFill.fillAmount = xpForNext > 0 ? (float)currentXp / xpForNext : 0f;
        }
        if (_xpText != null)
        {
            _xpText.text = $"{currentXp} / {xpForNext}";
        }
    }

    private void OnLevelUp(int newLevel)
    {
        UpdateLevelText(newLevel, true);
    }

    private void UpdateLevelText(int level, bool highlight)
    {
        if (_levelText == null) return;
        _levelText.text = $"Lv {level}";
        if (highlight)
        {
            _levelText.color = HighlightColor;
            _highlightUntil = Time.time + 1f;  // 1초 동안 노란색
        }
        else
        {
            _levelText.color = NormalColor;
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
