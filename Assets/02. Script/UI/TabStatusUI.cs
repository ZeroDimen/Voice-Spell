using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// TAB hold status overlay for the local player.
/// Shows selected starter spell, learned spells, applied upgrades, and current stats.
/// </summary>
public class TabStatusUI : MonoBehaviour
{
    private static readonly Color BlackRoot = new Color32(9, 13, 12, 255);
    private static readonly Color MossShadow = new Color32(24, 34, 31, 255);
    private static readonly Color WarmCharcoal = new Color32(36, 42, 38, 255);
    private static readonly Color RuneBorder = new Color32(47, 58, 53, 255);
    private static readonly Color ParchmentText = new Color32(232, 221, 200, 255);
    private static readonly Color WarmSilver = new Color32(176, 174, 165, 255);
    private static readonly Color StoneMuted = new Color32(125, 130, 120, 255);
    private static readonly Color EmberOrange = new Color32(233, 91, 53, 255);
    private static readonly Color FrostCyan = new Color32(127, 216, 255, 255);
    private static readonly Color ManaBlue = new Color32(90, 124, 255, 255);
    private static readonly Color SlimeGreen = new Color32(142, 207, 89, 255);
    private static readonly Color RuneGold = new Color32(201, 164, 91, 255);
    private static readonly Color DamageRed = new Color32(216, 61, 61, 255);

    private PlayerLevel _level;
    private PlayerHealth _health;
    private PlayerMana _mana;

    private GameObject _panelRoot;
    private TextMeshProUGUI _starterTitle;
    private TextMeshProUGUI _starterDesc;
    private TextMeshProUGUI _spellList;
    private TextMeshProUGUI _upgradeList;
    private TextMeshProUGUI _statsList;
    private bool _isVisible;

    public static TabStatusUI CreateForLocalPlayer()
    {
        var canvasGo = new GameObject("TabStatusUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 18;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var panelRoot = new GameObject("PanelRoot", typeof(RectTransform));
        panelRoot.transform.SetParent(canvasGo.transform, false);
        var rootRt = panelRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        var dim = panelRoot.AddComponent<Image>();
        dim.color = WithAlpha(BlackRoot, 0.54f);
        dim.raycastTarget = false;

        var shell = new GameObject("Shell", typeof(RectTransform));
        shell.transform.SetParent(panelRoot.transform, false);
        var shellRt = shell.GetComponent<RectTransform>();
        shellRt.anchorMin = new Vector2(0.5f, 0.5f);
        shellRt.anchorMax = new Vector2(0.5f, 0.5f);
        shellRt.pivot = new Vector2(0.5f, 0.5f);
        shellRt.sizeDelta = new Vector2(1280f, 640f);
        shellRt.anchoredPosition = Vector2.zero;
        var shellBg = shell.AddComponent<Image>();
        shellBg.color = WithAlpha(BlackRoot, 0.76f);
        shellBg.raycastTarget = false;
        var shellOutline = shell.AddComponent<Outline>();
        shellOutline.effectColor = WithAlpha(RuneBorder, 0.9f);
        shellOutline.effectDistance = new Vector2(1f, -1f);

        var label = CreateText(shell.transform, "Label", "TAB STATUS", 15, RuneGold, FontStyles.Normal, TextAlignmentOptions.Center);
        SetTopStretch(label.rectTransform, 0f, 24f, 0f, 26f);

        var title = CreateText(shell.transform, "Title", "현재 주문과 성장 상태", 34, ParchmentText, FontStyles.Normal, TextAlignmentOptions.Center);
        SetTopStretch(title.rectTransform, 0f, 54f, 0f, 48f);

        var subtitle = CreateText(shell.transform, "Subtitle", "TAB을 누르고 있는 동안만 표시됩니다", 15, WarmSilver, FontStyles.Normal, TextAlignmentOptions.Center);
        SetTopStretch(subtitle.rectTransform, 0f, 104f, 0f, 28f);

        var cards = new GameObject("Cards", typeof(RectTransform));
        cards.transform.SetParent(shell.transform, false);
        var cardsRt = cards.GetComponent<RectTransform>();
        cardsRt.anchorMin = Vector2.zero;
        cardsRt.anchorMax = Vector2.one;
        cardsRt.offsetMin = new Vector2(34f, 70f);
        cardsRt.offsetMax = new Vector2(-34f, -150f);
        var layout = cards.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = true;

        var spellCard = CreateCard(cards.transform, "SpellsCard", "SELECTED SPELLS", EmberOrange);
        var starterTitle = CreateText(spellCard, "StarterTitle", "화염", 32, ParchmentText, FontStyles.Normal, TextAlignmentOptions.Left);
        SetTopStretch(starterTitle.rectTransform, 22f, 64f, 44f, 44f);
        var starterDesc = CreateText(spellCard, "StarterDesc", "", 15, WarmSilver, FontStyles.Normal, TextAlignmentOptions.Left);
        starterDesc.enableWordWrapping = true;
        SetTopStretch(starterDesc.rectTransform, 22f, 112f, 44f, 48f);
        var spellList = CreateText(spellCard, "SpellList", "", 16, ParchmentText, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        spellList.enableWordWrapping = true;
        SetFullStretch(spellList.rectTransform, 22f, 24f, 22f, 176f);

        var upgradeCard = CreateCard(cards.transform, "UpgradesCard", "UPGRADES", SlimeGreen);
        var upgradeList = CreateText(upgradeCard, "UpgradeList", "", 16, ParchmentText, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        upgradeList.enableWordWrapping = true;
        SetFullStretch(upgradeList.rectTransform, 22f, 26f, 22f, 74f);

        var statsCard = CreateCard(cards.transform, "StatsCard", "PLAYER STATS", ManaBlue);
        var statsList = CreateText(statsCard, "StatsList", "", 17, ParchmentText, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        statsList.enableWordWrapping = true;
        SetFullStretch(statsList.rectTransform, 24f, 28f, 24f, 74f);

        var hint = CreateText(shell.transform, "Hint", "", 14, WarmSilver, FontStyles.Normal, TextAlignmentOptions.Left);
        SetBottomStretch(hint.rectTransform, 48f, 24f, 48f, 36f);

        var ui = canvasGo.AddComponent<TabStatusUI>();
        ui._panelRoot = panelRoot;
        ui._starterTitle = starterTitle;
        ui._starterDesc = starterDesc;
        ui._spellList = spellList;
        ui._upgradeList = upgradeList;
        ui._statsList = statsList;
        panelRoot.SetActive(false);
        return ui;
    }

    public void Bind(PlayerLevel level, PlayerHealth health, PlayerMana mana)
    {
        _level = level;
        _health = health;
        _mana = mana;
        Refresh();
    }

    private void Update()
    {
        bool canShow = _level != null && _level.HasSelectedStartingElement;
        bool shouldShow = canShow && Keyboard.current != null && Keyboard.current.tabKey.isPressed;
        if (shouldShow != _isVisible)
        {
            _isVisible = shouldShow;
            if (_panelRoot != null) _panelRoot.SetActive(_isVisible);
            if (_isVisible) Refresh();
        }

        if (_isVisible) Refresh();
    }

    private void Refresh()
    {
        if (_level == null) return;

        bool isIce = _level.StartingElement == ESpellElement.Ice;
        if (_starterTitle != null)
        {
            _starterTitle.text = isIce ? "빙결" : "화염";
            _starterTitle.color = isIce ? FrostCyan : EmberOrange;
        }
        if (_starterDesc != null)
        {
            _starterDesc.text = isIce
                ? "빙결 주문 사용 가능.\n선택하지 않은 화염 주문은 잠김"
                : "화염 주문 사용 가능.\n선택하지 않은 빙결 주문은 잠김";
        }
        if (_spellList != null) _spellList.text = BuildSpellList(isIce);
        if (_upgradeList != null) _upgradeList.text = BuildUpgradeList(isIce);
        if (_statsList != null) _statsList.text = BuildStatsList();
    }

    private string BuildSpellList(bool isIce)
    {
        string starter = isIce
            ? Colorize("● 빙결", FrostCyan) + "\n  기본 피해 6 / 둔화 적용"
            : Colorize("● 화염", EmberOrange) + "\n  기본 피해 7 / 장판 강화 가능";

        string locked = isIce
            ? Muted("○ 화염 잠김")
            : Muted("○ 빙결 잠김");

        string lightning = _level.HasLearnedSpellKey("lightning")
            ? Colorize("● 번개", ManaBlue) + "\n  히트스캔 레이저 / 피해 10"
            : Muted("○ 번개 미습득");

        string shield = _level.HasLearnedSpellKey("shield")
            ? Colorize("● 방패", RuneGold) + "\n  5초간 피해 1회 방어"
            : Muted("○ 방패 미습득");

        return $"{starter}\n\n{locked}\n\n{lightning}\n\n{shield}";
    }

    private string BuildUpgradeList(bool isIce)
    {
        string areaName = isIce ? "빙결 장판" : "화염 장판";
        string tripleName = isIce ? "3갈래 빙결" : "3갈래 화염";
        string areaState = _level.HasAreaEffectUpgrade ? OnText() : OffText();
        string tripleState = _level.HasTripleShotUpgrade ? OnText() : OffText();
        string frostState = _level.HasFrostStackingSlowUpgrade ? OnText() : (isIce ? OffText() : LockedText());

        return
            $"{Row("공격력 증가", _level.BonusDamage > 0 ? Colorize($"+{_level.BonusDamage}", EmberOrange) : OffText())}\n" +
            $"{Row("이동 속도", FormatSignedMultiplier(_level.SpeedMultiplier))}\n" +
            $"{Row("마나 효율", _level.ManaCostReduction > 0 ? Colorize($"-{_level.ManaCostReduction}", ManaBlue) : OffText())}\n" +
            $"{Row("사거리", FormatSignedMultiplier(_level.RangeMultiplier))}\n" +
            $"{Row("발사체 크기", FormatSignedMultiplier(_level.SizeMultiplier))}\n\n" +
            $"{Row(areaName, areaState)}\n" +
            $"{Row(tripleName, tripleState)}\n" +
            $"{Row("빙결 심화", frostState)}";
    }

    private string BuildStatsList()
    {
        int hpCurrent = _health != null ? _health.CurrentHealth : 0;
        int hpMax = _health != null ? _health.MaxHealth : 0;
        int mpCurrent = _mana != null ? _mana.CurrentMana : 0;
        int mpMax = _mana != null ? _mana.MaxMana : 0;

        return
            $"{Row("레벨", Colorize($"Lv {_level.CurrentLevel}", RuneGold))}\n" +
            $"{Row("XP", $"{_level.CurrentXp} / {_level.XpForNextLevel}")}\n" +
            $"{Row("체력", Colorize($"{hpCurrent} / {hpMax}", DamageRed))}\n" +
            $"{Row("마나", Colorize($"{mpCurrent} / {mpMax}", ManaBlue))}\n\n" +
            $"{Row("피해 배율", Colorize($"x{_level.LevelDamageMultiplier:0.##}", EmberOrange))}\n" +
            $"{Row("속도 배율", Colorize($"x{_level.SpeedMultiplier:0.##}", SlimeGreen))}\n" +
            $"{Row("사거리 배율", Colorize($"x{_level.RangeMultiplier:0.##}", FrostCyan))}\n" +
            $"{Row("크기 배율", Colorize($"x{_level.SizeMultiplier:0.##}", RuneGold))}";
    }

    private static Transform CreateCard(Transform parent, string name, string label, Color accent)
    {
        var card = new GameObject(name, typeof(RectTransform));
        card.transform.SetParent(parent, false);
        var bg = card.AddComponent<Image>();
        bg.color = WithAlpha(MossShadow, 0.9f);
        bg.raycastTarget = false;
        var outline = card.AddComponent<Outline>();
        outline.effectColor = WithAlpha(RuneBorder, 0.86f);
        outline.effectDistance = new Vector2(1f, -1f);
        var layout = card.AddComponent<LayoutElement>();
        layout.minWidth = 360f;
        layout.preferredWidth = 390f;
        layout.flexibleWidth = 1f;

        var stripe = new GameObject("AccentStripe", typeof(RectTransform));
        stripe.transform.SetParent(card.transform, false);
        var stripeImg = stripe.AddComponent<Image>();
        stripeImg.color = accent;
        stripeImg.raycastTarget = false;
        SetTopStretch(stripe.GetComponent<RectTransform>(), 0f, 0f, 0f, 7f);

        var labelText = CreateText(card.transform, "Label", label, 13, RuneGold, FontStyles.Normal, TextAlignmentOptions.Left);
        SetTopStretch(labelText.rectTransform, 22f, 26f, 22f, 24f);
        return card.transform;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color, FontStyles style, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void SetTopStretch(RectTransform rt, float left, float top, float right, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(left, -top - height);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void SetBottomStretch(RectTransform rt, float left, float bottom, float right, float height)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, bottom + height);
    }

    private static void SetFullStretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static string Row(string label, string value)
    {
        return $"{Colorize(label, WarmSilver)}  {value}";
    }

    private static string FormatSignedMultiplier(float value)
    {
        if (Mathf.Abs(value - 1f) < 0.01f) return OffText();
        return Colorize($"x{value:0.##}", SlimeGreen);
    }

    private static string OnText()
    {
        return Colorize("ON", SlimeGreen);
    }

    private static string OffText()
    {
        return Muted("OFF");
    }

    private static string LockedText()
    {
        return Muted("LOCK");
    }

    private static string Muted(string text)
    {
        return Colorize(text, StoneMuted);
    }

    private static string Colorize(string text, Color color)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
