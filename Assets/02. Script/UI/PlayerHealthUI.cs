using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 본인 플레이어 전용 HP 바 + MP 바 UI.
/// - 우측 상단 고정 (Screen Space - Overlay)
/// - 위쪽: 초록색 HP 바, 가운데에 "current / max" 텍스트
/// - 아래쪽: 파란색 MP 바, 가운데에 "current / max" 텍스트
///
/// 자동 생성 방식:
/// - PlayerHealth.OnEnable 에서 photonView.IsMine 인 경우에만 CreateForLocalPlayer() 호출
/// - PlayerHealth.Bind(...) 가 HP 와 MP 컴포넌트 둘 다 연결
/// - 별도 .prefab 자산 없이 코드로 즉석 생성
/// </summary>
public class PlayerHealthUI : MonoBehaviour
{
    private static readonly Color BlackRoot = new Color32(9, 13, 12, 255);
    private static readonly Color MossShadow = new Color32(24, 34, 31, 255);
    private static readonly Color RuneBorder = new Color32(47, 58, 53, 255);
    private static readonly Color ParchmentText = new Color32(232, 221, 200, 255);
    private static readonly Color WarmSilver = new Color32(176, 174, 165, 255);
    private static readonly Color DamageRed = new Color32(216, 61, 61, 255);
    private static readonly Color ManaBlue = new Color32(90, 124, 255, 255);

    [Header("HP")]
    [SerializeField] private Image hpFill;
    [SerializeField] private TextMeshProUGUI hpText;

    [Header("MP")]
    [SerializeField] private Image mpFill;
    [SerializeField] private TextMeshProUGUI mpText;

    private PlayerHealth _hp;
    private PlayerMana _mp;

    public void Bind(PlayerHealth hp, PlayerMana mp)
    {
        if (_hp != null) _hp.OnHealthChanged -= HandleHealth;
        _hp = hp;
        if (_hp != null)
        {
            _hp.OnHealthChanged += HandleHealth;
            HandleHealth(_hp.CurrentHealth, _hp.MaxHealth);
        }

        if (_mp != null) _mp.OnManaChanged -= HandleMana;
        _mp = mp;
        if (_mp != null)
        {
            _mp.OnManaChanged += HandleMana;
            HandleMana(_mp.CurrentMana, _mp.MaxMana);
        }
    }

    private void OnDestroy()
    {
        if (_hp != null) _hp.OnHealthChanged -= HandleHealth;
        if (_mp != null) _mp.OnManaChanged -= HandleMana;
    }

    private void HandleHealth(int current, int max)
    {
        if (hpFill != null) hpFill.fillAmount = max > 0 ? (float)current / max : 0f;
        if (hpText != null) hpText.text = $"{current} / {max}";
    }

    private void HandleMana(int current, int max)
    {
        if (mpFill != null) mpFill.fillAmount = max > 0 ? (float)current / max : 0f;
        if (mpText != null) mpText.text = $"{current} / {max}";
    }

    /// <summary>
    /// 우측 상단에 HP 바 + MP 바 (체력바 아래) 를 즉석 생성.
    /// </summary>
    public static PlayerHealthUI CreateForLocalPlayer()
    {
        // 1) Canvas
        var canvasGo = new GameObject("PlayerHealthUI_Canvas");
        Object.DontDestroyOnLoad(canvasGo);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // 2) Root container (우측 상단에 정렬, HP/MP 두 줄을 세로로 쌓음)
        var rootGo = new GameObject("StatusBars");
        var rootRT = rootGo.AddComponent<RectTransform>();
        rootRT.SetParent(canvasGo.transform, false);
        rootRT.anchorMin = new Vector2(1f, 1f);
        rootRT.anchorMax = new Vector2(1f, 1f);
        rootRT.pivot     = new Vector2(1f, 1f);
        rootRT.sizeDelta = new Vector2(340f, 106f);
        rootRT.anchoredPosition = new Vector2(-30f, -30f);

        var panel = rootGo.AddComponent<Image>();
        panel.color = WithAlpha(BlackRoot, 0.42f);
        panel.raycastTarget = false;
        var outline = rootGo.AddComponent<Outline>();
        outline.effectColor = WithAlpha(RuneBorder, 0.7f);
        outline.effectDistance = new Vector2(1f, -1f);

        // 3) HP 바
        var hpFill = CreateBar(rootRT, "HPBar",
            label: "HP",
            anchoredY: -12f,
            height: 38f,
            fillColor: DamageRed,
            out var hpText);

        // 4) MP 바 (체력바 아래, 약간 작게)
        var mpFill = CreateBar(rootRT, "MPBar",
            label: "MP",
            anchoredY: -58f,
            height: 34f,
            fillColor: ManaBlue,
            out var mpText);

        // 5) 컴포넌트 부착
        var ui = rootGo.AddComponent<PlayerHealthUI>();
        ui.hpFill = hpFill;
        ui.hpText = hpText;
        ui.mpFill = mpFill;
        ui.mpText = mpText;
        return ui;
    }

    /// <summary>
    /// 가로 바 1개를 만든다. parent 의 우측 상단(1,1) 에 anchored 되어 있고
    /// anchoredY 만큼 아래로 내려간 위치에 배치한다.
    /// </summary>
    private static Image CreateBar(RectTransform parent, string name,
        string label, float anchoredY, float height, Color fillColor, out TextMeshProUGUI valueText)
    {
        var barGo = new GameObject(name);
        var barRT = barGo.AddComponent<RectTransform>();
        barRT.SetParent(parent, false);
        barRT.anchorMin = new Vector2(0f, 1f);
        barRT.anchorMax = new Vector2(1f, 1f);
        barRT.pivot     = new Vector2(0.5f, 1f);
        barRT.sizeDelta = new Vector2(-24f, height);
        barRT.anchoredPosition = new Vector2(0f, anchoredY);

        // 배경
        var bgGo = new GameObject("Background");
        var bgRT = bgGo.AddComponent<RectTransform>();
        bgRT.SetParent(barRT, false);
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero; bgRT.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = WithAlpha(MossShadow, 0.88f);
        var bgOutline = bgGo.AddComponent<Outline>();
        bgOutline.effectColor = WithAlpha(RuneBorder, 0.85f);
        bgOutline.effectDistance = new Vector2(1f, -1f);

        // Fill
        var fillGo = new GameObject("Fill");
        var fillRT = fillGo.AddComponent<RectTransform>();
        fillRT.SetParent(barRT, false);
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = new Vector2(2f, 2f);
        fillRT.offsetMax = new Vector2(-2f, -2f);
        var fillImg = fillGo.AddComponent<Image>();
        fillImg.color = fillColor;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;

        var labelGo = new GameObject("Label");
        var labelRT = labelGo.AddComponent<RectTransform>();
        labelRT.SetParent(barRT, false);
        labelRT.anchorMin = new Vector2(0f, 0f); labelRT.anchorMax = new Vector2(0f, 1f);
        labelRT.pivot = new Vector2(0f, 0.5f);
        labelRT.sizeDelta = new Vector2(48f, 0f);
        labelRT.anchoredPosition = new Vector2(12f, 0f);
        var labelTmp = labelGo.AddComponent<TextMeshProUGUI>();
        labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
        labelTmp.fontSize = height * 0.38f;
        // labelTmp.fontStyle = FontStyles.Bold;
        labelTmp.color = WarmSilver;
        labelTmp.text = label;
        labelTmp.raycastTarget = false;

        // 값 텍스트
        var textGo = new GameObject("Value");
        var textRT = textGo.AddComponent<RectTransform>();
        textRT.SetParent(barRT, false);
        textRT.anchorMin = Vector2.zero; textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero; textRT.offsetMax = Vector2.zero;
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = height * 0.48f;
        // tmp.fontStyle = FontStyles.Bold;
        tmp.color = ParchmentText;
        tmp.text = "0 / 0";
        tmp.outlineWidth = 0.18f;
        tmp.outlineColor = Color.black;

        valueText = tmp;
        return fillImg;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
