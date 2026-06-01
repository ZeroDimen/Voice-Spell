using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

/// <summary>
/// Level-up option cards (3 cards) + timer + keyboard shortcut UI.
///
/// GAME_DESIGN.md §6.6 spec:
/// - No pause on level-up
/// - Options shown on the right side, 15s timer
/// - If no selection, random option auto-applied
/// - Pool: damage / speed / mana / range / size / learn:<keyword>
/// - Pool is split per starter spell (demo uses fire only → all options available)
///
/// Design notes:
/// - Same "code-built canvas + IsMine only" pattern as PlayerLevelUI / PlayerHealthUI.
/// - Subscribes to PlayerLevel.OnLevelUp.
/// - Multiple level-ups queued (e.g. picking up many crystals at once) handled by _pendingLevels.
/// - Cards clickable via mouse + selectable via Number/NumPad keys 1, 2, 3.
///
/// English text (TextMesh Pro default font lacks Korean glyphs).
/// To localize back to Korean: import a Korean TMP font asset, then change title/description
/// strings in FirePool[] below and rebuild card text.
/// </summary>
public class LevelUpOptionUI : MonoBehaviour
{
    private const float SelectionWindow = 15f;

    private static readonly Color DeepGrove = new Color32(16, 24, 22, 255);
    private static readonly Color BlackRoot = new Color32(9, 13, 12, 255);
    private static readonly Color MossShadow = new Color32(24, 34, 31, 255);
    private static readonly Color WarmCharcoal = new Color32(36, 42, 38, 255);
    private static readonly Color RuneBorder = new Color32(47, 58, 53, 255);
    private static readonly Color ParchmentText = new Color32(232, 221, 200, 255);
    private static readonly Color WarmSilver = new Color32(176, 174, 165, 255);
    private static readonly Color EmberOrange = new Color32(233, 91, 53, 255);
    private static readonly Color FrostCyan = new Color32(127, 216, 255, 255);
    private static readonly Color ManaBlue = new Color32(90, 124, 255, 255);
    private static readonly Color SlimeGreen = new Color32(142, 207, 89, 255);
    private static readonly Color RuneGold = new Color32(201, 164, 91, 255);
    private static readonly Color WarningOrange = new Color32(243, 164, 59, 255);

    /// <summary>Single option definition. id MUST match PlayerLevel.RPC_ApplyOption.</summary>
    private struct OptionDef
    {
        public string id;
        public string title;
        public string description;
        public OptionDef(string i, string t, string d) { id = i; title = t; description = d; }
    }

    // Fire pool (demo). Frost/ice pool will be added in action 4.
    private static readonly OptionDef[] FirePool = new[]
    {
        new OptionDef("damage",           "공격력 증가",     "화염 데미지 +5"),
        new OptionDef("speed",            "신속",            "이동 속도 +20%"),
        new OptionDef("mana",             "마나 효율",       "화염 마나 비용 -3"),
        new OptionDef("range",            "사거리 증가",     "발사체 사거리 +30%"),
        new OptionDef("size",             "확장",            "발사체 크기 +30%"),
        new OptionDef("area_effect",      "화염 장판",       "화염 적중 지점에 2m 장판 생성"),
        new OptionDef("triple_shot",      "3갈래 화염",      "화염을 3갈래로 발사"),
        new OptionDef("learn:lightning",  "번개 습득",       "새 주문 '번개' 사용 가능"),
        new OptionDef("learn:shield",     "방패 습득",       "새 주문 '방패' 사용 가능"),
    };

    // Ice 풀 (StartingElement 가 Ice 일 때 사용).
    private static readonly OptionDef[] IcePool = new[]
    {
        new OptionDef("damage",              "공격력 증가",   "얼음 데미지 +5"),
        new OptionDef("speed",               "신속",          "이동 속도 +20%"),
        new OptionDef("mana",                "마나 효율",     "얼음 마나 비용 -3"),
        new OptionDef("range",               "사거리 증가",   "발사체 사거리 +30%"),
        new OptionDef("size",                "확장",          "발사체 크기 +30%"),
        new OptionDef("area_effect",         "빙결 장판",     "빙결 적중 지점에 2m 둔화 장판 생성"),
        new OptionDef("triple_shot",         "3갈래 빙결",    "빙결을 3갈래로 발사"),
        new OptionDef("frost_stacking_slow", "빙결 심화",     "빙결 피해마다 둔화 +10%, 최대 80%"),
        new OptionDef("learn:lightning",     "번개 습득",     "새 주문 '번개' 사용 가능"),
        new OptionDef("learn:shield",        "방패 습득",     "새 주문 '방패' 사용 가능"),
    };

    private RectTransform _container;
    private GameObject _cardsRoot;
    private TextMeshProUGUI _timerText;

    private PlayerLevel _level;
    private readonly Queue<int> _pendingLevels = new Queue<int>();
    private float _timerEnd;
    private bool _isShowing;
    private OptionDef[] _currentOptions;

    /// <summary>Build canvas + child UI for the local player.</summary>
    public static LevelUpOptionUI CreateForLocalPlayer()
    {
        // ─── 1. Canvas ───
        var canvasGo = new GameObject("LevelUpOptionUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 12;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // ─── EventSystem 보장 (InputSystemUIInputModule 포함) ───
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Debug.Log("[LevelUpOptionUI] EventSystem 자동 생성 (InputSystemUIInputModule)");
        }

        // ─── 2. Container (right-center) ───
        var container = new GameObject("Container", typeof(RectTransform));
        container.transform.SetParent(canvasGo.transform, false);
        var rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-32f, 0f);
        rt.sizeDelta = new Vector2(408f, 620f);

        var containerBg = container.AddComponent<Image>();
        containerBg.color = WithAlpha(BlackRoot, 0.34f);
        containerBg.raycastTarget = false;
        var containerOutline = container.AddComponent<Outline>();
        containerOutline.effectColor = WithAlpha(RuneBorder, 0.75f);
        containerOutline.effectDistance = new Vector2(1f, -1f);

        container.SetActive(false);

        // ─── 3. Header + timer ───
        var headerGo = new GameObject("Header", typeof(RectTransform));
        headerGo.transform.SetParent(container.transform, false);
        var headerText = headerGo.AddComponent<TextMeshProUGUI>();
        headerText.text = "LEVEL UP";
        headerText.fontSize = 18;
        // headerText.fontStyle = FontStyles.Bold;
        headerText.alignment = TextAlignmentOptions.Center;
        headerText.color = RuneGold;
        headerText.raycastTarget = false;
        var headerRt = headerGo.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.sizeDelta = new Vector2(0f, 34f);
        headerRt.anchoredPosition = new Vector2(0f, -14f);

        var timerGo = new GameObject("Timer", typeof(RectTransform));
        timerGo.transform.SetParent(container.transform, false);
        var timerText = timerGo.AddComponent<TextMeshProUGUI>();
        timerText.text = SelectionWindow.ToString("0");
        timerText.fontSize = 44;
        timerText.alignment = TextAlignmentOptions.Center;
        timerText.color = RuneGold;
        timerText.fontStyle = FontStyles.Bold;
        var timerRt = timerGo.GetComponent<RectTransform>();
        timerRt.anchorMin = new Vector2(0.5f, 1f);
        timerRt.anchorMax = new Vector2(0.5f, 1f);
        timerRt.pivot = new Vector2(0.5f, 1f);
        timerRt.sizeDelta = new Vector2(96f, 64f);
        timerRt.anchoredPosition = new Vector2(0f, -46f);

        // ─── 4. Cards root (vertical 3 cards) ───
        var cardsRoot = new GameObject("Cards", typeof(RectTransform));
        cardsRoot.transform.SetParent(container.transform, false);
        var cardsRt = cardsRoot.GetComponent<RectTransform>();
        cardsRt.anchorMin = new Vector2(0f, 0f);
        cardsRt.anchorMax = new Vector2(1f, 1f);
        cardsRt.offsetMin = new Vector2(22f, 22f);
        cardsRt.offsetMax = new Vector2(-22f, -126f);
        var layout = cardsRoot.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = true;

        // ─── 5. Wire references ───
        var ui = canvasGo.AddComponent<LevelUpOptionUI>();
        ui._container = rt;
        ui._cardsRoot = cardsRoot;
        ui._timerText = timerText;

        return ui;
    }

    public void Bind(PlayerLevel level)
    {
        _level = level;
        if (_level != null) _level.OnLevelUp += OnLevelUp;
    }

    private void OnDestroy()
    {
        if (_level != null) _level.OnLevelUp -= OnLevelUp;
    }

    private void OnLevelUp(int newLevel)
    {
        _pendingLevels.Enqueue(newLevel);
        if (!_isShowing) ShowNext();
    }

    private void ShowNext()
    {
        if (_pendingLevels.Count == 0)
        {
            _isShowing = false;
            if (_container != null) _container.gameObject.SetActive(false);
            return;
        }

        _isShowing = true;
        int level = _pendingLevels.Dequeue();
        var pool = FirePool;
        if (_level != null && _level.StartingElement == Constants.ESpellElement.Ice)
            pool = IcePool;
        _currentOptions = PickRandomOptions(pool, 3);
        if (_currentOptions == null || _currentOptions.Length == 0)
        {
            ShowNext();
            return;
        }
        BuildCards(_currentOptions);
        _timerEnd = Time.time + SelectionWindow;
        if (_container != null) _container.gameObject.SetActive(true);
        if (_timerText != null) _timerText.text = SelectionWindow.ToString("0");
    }

    private void Update()
    {
        if (!_isShowing) return;

        if (Keyboard.current != null && _currentOptions != null)
        {
            if (IsPressed(Keyboard.current.digit1Key) || IsPressed(Keyboard.current.numpad1Key))
            {
                ApplyByIndex(0); return;
            }
            if (IsPressed(Keyboard.current.digit2Key) || IsPressed(Keyboard.current.numpad2Key))
            {
                ApplyByIndex(1); return;
            }
            if (IsPressed(Keyboard.current.digit3Key) || IsPressed(Keyboard.current.numpad3Key))
            {
                ApplyByIndex(2); return;
            }
        }

        float remain = _timerEnd - Time.time;
        if (remain <= 0f)
        {
            int idx = Random.Range(0, _currentOptions.Length);
            ApplyAndAdvance(_currentOptions[idx].id, "[Auto]");
            return;
        }

        if (_timerText != null) _timerText.text = Mathf.CeilToInt(remain).ToString();
    }

    private static bool IsPressed(KeyControl key)
    {
        return key != null && key.wasPressedThisFrame;
    }

    private void ApplyByIndex(int index)
    {
        if (_currentOptions == null) return;
        if (index < 0 || index >= _currentOptions.Length) return;
        ApplyAndAdvance(_currentOptions[index].id, $"[Key {index + 1}]");
    }

    private OptionDef[] PickRandomOptions(OptionDef[] pool, int count)
    {
        var list = new List<OptionDef>();
        foreach (var opt in pool)
        {
            if (IsOptionAvailable(opt)) list.Add(opt);
        }

        var result = new List<OptionDef>();
        int take = Mathf.Min(count, list.Count);
        for (int i = 0; i < take; i++)
        {
            int r = Random.Range(0, list.Count);
            result.Add(list[r]);
            list.RemoveAt(r);
        }
        return result.ToArray();
    }

    private bool IsOptionAvailable(OptionDef option)
    {
        if (_level == null) return true;

        const string learnPrefix = "learn:";
        if (option.id != null && option.id.StartsWith(learnPrefix, System.StringComparison.Ordinal))
        {
            var learningKey = option.id.Substring(learnPrefix.Length);
            return !_level.HasLearnedSpellKey(learningKey);
        }

        if (option.id == "enhanced_keyword")  return !_level.HasEnhancedKeyword;
        if (option.id == "area_effect")       return !_level.HasAreaEffectUpgrade;
        if (option.id == "triple_shot")       return !_level.HasTripleShotUpgrade;
        if (option.id == "frost_stacking_slow") return !_level.HasFrostStackingSlowUpgrade;

        return true;
    }

    private void BuildCards(OptionDef[] options)
    {
        for (int i = _cardsRoot.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(_cardsRoot.transform.GetChild(i).gameObject);
        }

        for (int i = 0; i < options.Length; i++)
        {
            CreateCard(options[i], i + 1);
        }
    }

    private void CreateCard(OptionDef opt, int displayNumber)
    {
        var cardGo = new GameObject($"Card_{displayNumber}_{opt.id}", typeof(RectTransform));
        cardGo.transform.SetParent(_cardsRoot.transform, false);

        var bg = cardGo.AddComponent<Image>();
        bg.color = WithAlpha(MossShadow, 0.9f);
        bg.raycastTarget = true;

        var outline = cardGo.AddComponent<Outline>();
        outline.effectColor = RuneBorder;
        outline.effectDistance = new Vector2(1f, -1f);

        var layoutElement = cardGo.AddComponent<LayoutElement>();
        layoutElement.minHeight = 132f;
        layoutElement.preferredHeight = 146f;
        layoutElement.flexibleHeight = 1f;

        var btn = cardGo.AddComponent<Button>();
        btn.targetGraphic = bg;
        var colors = btn.colors;
        colors.normalColor      = WithAlpha(MossShadow, 0.9f);
        colors.highlightedColor = WithAlpha(WarmCharcoal, 0.96f);
        colors.pressedColor     = WithAlpha(DeepGrove, 0.98f);
        colors.selectedColor    = WithAlpha(WarmCharcoal, 0.96f);
        colors.disabledColor    = WithAlpha(WarmCharcoal, 0.35f);
        btn.colors = colors;

        string capturedId = opt.id;
        btn.onClick.AddListener(() => ApplyAndAdvance(capturedId, "[Click]"));

        Color accent = GetOptionAccent(opt);

        var stripeGo = new GameObject("AccentStripe", typeof(RectTransform));
        stripeGo.transform.SetParent(cardGo.transform, false);
        var stripe = stripeGo.AddComponent<Image>();
        stripe.color = accent;
        stripe.raycastTarget = false;
        var stripeRt = stripeGo.GetComponent<RectTransform>();
        stripeRt.anchorMin = new Vector2(0f, 1f);
        stripeRt.anchorMax = new Vector2(1f, 1f);
        stripeRt.pivot = new Vector2(0.5f, 1f);
        stripeRt.sizeDelta = new Vector2(0f, 6f);
        stripeRt.anchoredPosition = Vector2.zero;

        var numberGo = new GameObject("NumberBadge", typeof(RectTransform));
        numberGo.transform.SetParent(cardGo.transform, false);
        var numberBg = numberGo.AddComponent<Image>();
        numberBg.color = WithAlpha(accent, 0.18f);
        numberBg.raycastTarget = false;
        var numberOutline = numberGo.AddComponent<Outline>();
        numberOutline.effectColor = WithAlpha(accent, 0.85f);
        numberOutline.effectDistance = new Vector2(1f, -1f);
        var numberRt = numberGo.GetComponent<RectTransform>();
        numberRt.anchorMin = new Vector2(0f, 1f);
        numberRt.anchorMax = new Vector2(0f, 1f);
        numberRt.pivot = new Vector2(0f, 1f);
        numberRt.sizeDelta = new Vector2(42f, 34f);
        numberRt.anchoredPosition = new Vector2(16f, -20f);

        var numberTextGo = new GameObject("Number", typeof(RectTransform));
        numberTextGo.transform.SetParent(numberGo.transform, false);
        var numberText = numberTextGo.AddComponent<TextMeshProUGUI>();
        numberText.text = displayNumber.ToString();
        numberText.fontSize = 18;
        numberText.fontStyle = FontStyles.Bold;
        numberText.alignment = TextAlignmentOptions.Center;
        numberText.color = ParchmentText;
        numberText.raycastTarget = false;
        var numberTextRt = numberTextGo.GetComponent<RectTransform>();
        numberTextRt.anchorMin = Vector2.zero;
        numberTextRt.anchorMax = Vector2.one;
        numberTextRt.offsetMin = Vector2.zero;
        numberTextRt.offsetMax = Vector2.zero;

        var titleGo = new GameObject("Title", typeof(RectTransform));
        titleGo.transform.SetParent(cardGo.transform, false);
        var titleText = titleGo.AddComponent<TextMeshProUGUI>();
        titleText.text = opt.title;
        titleText.fontSize = 20;
        // titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Left;
        titleText.color = ParchmentText;
        titleText.raycastTarget = false;
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.58f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(72f, 4f);
        titleRt.offsetMax = new Vector2(-18f, -18f);

        var descGo = new GameObject("Desc", typeof(RectTransform));
        descGo.transform.SetParent(cardGo.transform, false);
        var descText = descGo.AddComponent<TextMeshProUGUI>();
        descText.text = opt.description;
        descText.fontSize = 14;
        descText.alignment = TextAlignmentOptions.TopLeft;
        descText.color = WarmSilver;
        descText.raycastTarget = false;
        descText.enableWordWrapping = true;
        var descRt = descGo.GetComponent<RectTransform>();
        descRt.anchorMin = new Vector2(0f, 0f);
        descRt.anchorMax = new Vector2(1f, 0.62f);
        descRt.offsetMin = new Vector2(18f, 16f);
        descRt.offsetMax = new Vector2(-18f, -4f);
    }

    private Color GetOptionAccent(OptionDef option)
    {
        if (option.id == null) return RuneGold;
        if (option.id.Contains("lightning")) return ManaBlue;
        if (option.id.Contains("shield")) return RuneGold;
        if (option.id.Contains("frost") || option.title.Contains("빙결") || option.title.Contains("얼음")) return FrostCyan;
        if (option.id.Contains("area") && _level != null && _level.StartingElement == Constants.ESpellElement.Ice) return FrostCyan;
        if (option.id.Contains("triple") && _level != null && _level.StartingElement == Constants.ESpellElement.Ice) return FrostCyan;
        if (option.id == "mana")  return ManaBlue;
        if (option.id == "speed") return SlimeGreen;
        if (option.id == "range") return WarningOrange;
        if (option.id == "size")  return RuneGold;
        return EmberOrange;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private void ApplyAndAdvance(string optionId, string source)
    {
        if (_level != null)
        {
            _level.RequestApplyOption(optionId);
            Debug.Log($"[LevelUpOptionUI] {source} applied option: {optionId}");
        }
        ShowNext();
    }
}
