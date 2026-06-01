using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// Starter spell selection modal — shown once when MainScene starts (per local player).
///
/// GAME_DESIGN.md §6.3 spec:
/// - Two starter spells (Fire / Ice)
/// - Player picks one at round start
/// - Choice determines level-up option pool (LevelUpOptionUI reads PlayerLevel.StartingElement)
///
/// Design notes:
/// - Same code-built canvas + IsMine pattern as PlayerLevelUI / LevelUpOptionUI.
/// - PlayerLevel.OnEnable creates this UI for the local player only.
/// - User picks → PlayerLevel.RequestSetStartingElement(...) → RPC syncs to all clients.
/// - After selection, the canvas Destroys itself.
/// - v2 policy: this is a hard gate. SpellEntry.restrictedToStartingElement entries only cast
///   when their requiredStartingElement matches the selected starter spell.
///
/// Default behavior:
/// - Initial state: PlayerLevel._startingElement = Fire (set by field initializer).
/// - If user dismisses without selecting (e.g. modal not interacted with), they keep Fire.
/// - Keyboard shortcuts: 1 = Fire, 2 = Ice (also clickable).
///
/// English text — TMP default font lacks Korean glyphs (same constraint as LevelUpOptionUI).
/// </summary>
public class StartingSpellSelectUI : MonoBehaviour
{
    private static readonly Color DeepGrove = new Color32(16, 24, 22, 255);
    private static readonly Color BlackRoot = new Color32(9, 13, 12, 255);
    private static readonly Color MossShadow = new Color32(24, 34, 31, 255);
    private static readonly Color WarmCharcoal = new Color32(36, 42, 38, 255);
    private static readonly Color RuneBorder = new Color32(47, 58, 53, 255);
    private static readonly Color ParchmentText = new Color32(232, 221, 200, 255);
    private static readonly Color WarmSilver = new Color32(176, 174, 165, 255);
    private static readonly Color EmberOrange = new Color32(233, 91, 53, 255);
    private static readonly Color FrostCyan = new Color32(127, 216, 255, 255);
    private static readonly Color RuneGold = new Color32(201, 164, 91, 255);

    private struct ChoiceDef
    {
        public ESpellElement element;
        public string title;
        public string description;
        public ChoiceDef(ESpellElement e, string t, string d) { element = e; title = t; description = d; }
    }

    private static readonly ChoiceDef[] Choices = new[]
    {
        new ChoiceDef(ESpellElement.Fire, "화염", "'화염' 주문 사용 가능. \n지속 피해 장판과 3갈래 강화로 성장"),
        new ChoiceDef(ESpellElement.Ice,  "빙결", "'빙결' 주문 사용 가능. \n둔화, 빙결 장판, 중첩 둔화로 성장"),
    };

    private PlayerLevel _level;
    private GameObject _container;

    /// <summary>Build canvas + child UI for the local player.</summary>
    public static StartingSpellSelectUI CreateForLocalPlayer()
    {
        // ─── 1. Canvas ───
        var canvasGo = new GameObject("StartingSpellSelectUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;  // starter selection must sit above every combat HUD layer
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // EventSystem guard (same as LevelUpOptionUI — no StandaloneInputModule for Input System compat)
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Debug.Log("[StartingSpellSelectUI] EventSystem 자동 생성");
        }


        // ─── 2. Dim background (semi-transparent overlay) ───
        var bgGo = new GameObject("DimBg", typeof(RectTransform));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = WithAlpha(BlackRoot, 0.72f);
        bgImg.raycastTarget = false;
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        // ─── 3. Container (centered) ───
        var container = new GameObject("Container", typeof(RectTransform));
        container.transform.SetParent(canvasGo.transform, false);
        var rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(900f, 500f);

        var containerBg = container.AddComponent<Image>();
        containerBg.color = WithAlpha(MossShadow, 0.88f);
        containerBg.raycastTarget = false;
        var containerOutline = container.AddComponent<Outline>();
        containerOutline.effectColor = WithAlpha(RuneBorder, 0.9f);
        containerOutline.effectDistance = new Vector2(1f, -1f);

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(container.transform, false);
        var labelText = labelGo.AddComponent<TextMeshProUGUI>();
        labelText.text = "STARTER SPELL";
        labelText.fontSize = 13;
        // labelText.fontStyle = FontStyles.Bold;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = RuneGold;
        labelText.raycastTarget = false;
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(0f, 1f);
        labelRt.anchorMax = new Vector2(1f, 1f);
        labelRt.pivot = new Vector2(0.5f, 1f);
        labelRt.sizeDelta = new Vector2(0f, 26f);
        labelRt.anchoredPosition = new Vector2(0f, -24f);

        // ─── 4. Title text ───
        var titleGo = new GameObject("Title", typeof(RectTransform));
        titleGo.transform.SetParent(container.transform, false);
        var titleText = titleGo.AddComponent<TextMeshProUGUI>();
        titleText.text = "시작 마법 선택";
        titleText.fontSize = 34;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = ParchmentText;
        // titleText.fontStyle = FontStyles.Bold;
        titleText.raycastTarget = false;
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.sizeDelta = new Vector2(0f, 50f);
        titleRt.anchoredPosition = new Vector2(0f, -48f);

        var subtitleGo = new GameObject("Subtitle", typeof(RectTransform));
        subtitleGo.transform.SetParent(container.transform, false);
        var subtitleText = subtitleGo.AddComponent<TextMeshProUGUI>();
        subtitleText.text = "선택하지 않은 시작 주문은 이번 게임에서 사용할 수 없습니다";
        subtitleText.fontSize = 15;
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.color = WarmSilver;
        subtitleText.raycastTarget = false;
        var subtitleRt = subtitleGo.GetComponent<RectTransform>();
        subtitleRt.anchorMin = new Vector2(0f, 1f);
        subtitleRt.anchorMax = new Vector2(1f, 1f);
        subtitleRt.pivot = new Vector2(0.5f, 1f);
        subtitleRt.sizeDelta = new Vector2(0f, 28f);
        subtitleRt.anchoredPosition = new Vector2(0f, -94f);

        // ─── 5. Cards root (horizontal 2 cards) ───
        var cardsRoot = new GameObject("Cards", typeof(RectTransform));
        cardsRoot.transform.SetParent(container.transform, false);
        var cardsRt = cardsRoot.GetComponent<RectTransform>();
        cardsRt.anchorMin = Vector2.zero;
        cardsRt.anchorMax = Vector2.one;
        cardsRt.offsetMin = new Vector2(30f, 34f);
        cardsRt.offsetMax = new Vector2(-30f, -136f);  // below title/subtitle
        var layout = cardsRoot.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = true;

        // ─── 6. Build component + cards ───
        var ui = canvasGo.AddComponent<StartingSpellSelectUI>();
        ui._container = cardsRoot;
        for (int i = 0; i < Choices.Length; i++)
        {
            ui.CreateCard(Choices[i], i + 1);
        }

        return ui;
    }

    public void Bind(PlayerLevel level)
    {
        _level = level;
    }

    private void Update()
    {
        // Keyboard shortcut: 1 = Fire, 2 = Ice (digit + numpad)
        if (Keyboard.current == null) return;

        if (IsPressed(Keyboard.current.digit1Key) || IsPressed(Keyboard.current.numpad1Key))
        {
            Pick(ESpellElement.Fire);
        }
        else if (IsPressed(Keyboard.current.digit2Key) || IsPressed(Keyboard.current.numpad2Key))
        {
            Pick(ESpellElement.Ice);
        }
    }

    private static bool IsPressed(KeyControl key)
    {
        return key != null && key.wasPressedThisFrame;
    }

    private void CreateCard(ChoiceDef choice, int displayNumber)
    {
        var cardGo = new GameObject($"Card_{displayNumber}_{choice.element}", typeof(RectTransform));
        cardGo.transform.SetParent(_container.transform, false);

        Color accent = GetChoiceAccent(choice.element);

        var bg = cardGo.AddComponent<Image>();
        bg.color = WithAlpha(WarmCharcoal, 0.94f);
        bg.raycastTarget = true;

        var outline = cardGo.AddComponent<Outline>();
        outline.effectColor = WithAlpha(accent, 0.85f);
        outline.effectDistance = new Vector2(1f, -1f);

        var layoutElement = cardGo.AddComponent<LayoutElement>();
        layoutElement.minWidth = 360f;
        layoutElement.preferredWidth = 410f;
        layoutElement.flexibleWidth = 1f;
        layoutElement.minHeight = 300f;

        var btn = cardGo.AddComponent<Button>();
        btn.targetGraphic = bg;
        var colors = btn.colors;
        colors.normalColor = WithAlpha(WarmCharcoal, 0.94f);
        colors.highlightedColor = WithAlpha(MossShadow, 1f);
        colors.pressedColor = WithAlpha(DeepGrove, 1f);
        colors.selectedColor = WithAlpha(MossShadow, 1f);
        colors.disabledColor = WithAlpha(WarmCharcoal, 0.35f);
        btn.colors = colors;

        var capturedElement = choice.element;
        btn.onClick.AddListener(() => Pick(capturedElement));

        var stripeGo = new GameObject("AccentStripe", typeof(RectTransform));
        stripeGo.transform.SetParent(cardGo.transform, false);
        var stripe = stripeGo.AddComponent<Image>();
        stripe.color = accent;
        stripe.raycastTarget = false;
        var stripeRt = stripeGo.GetComponent<RectTransform>();
        stripeRt.anchorMin = new Vector2(0f, 1f);
        stripeRt.anchorMax = new Vector2(1f, 1f);
        stripeRt.pivot = new Vector2(0.5f, 1f);
        stripeRt.sizeDelta = new Vector2(0f, 7f);
        stripeRt.anchoredPosition = Vector2.zero;

        var badgeGo = new GameObject("NumberBadge", typeof(RectTransform));
        badgeGo.transform.SetParent(cardGo.transform, false);
        var badgeBg = badgeGo.AddComponent<Image>();
        badgeBg.color = WithAlpha(accent, 0.18f);
        badgeBg.raycastTarget = false;
        var badgeOutline = badgeGo.AddComponent<Outline>();
        badgeOutline.effectColor = WithAlpha(accent, 0.9f);
        badgeOutline.effectDistance = new Vector2(1f, -1f);
        var badgeRt = badgeGo.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 1f);
        badgeRt.anchorMax = new Vector2(0f, 1f);
        badgeRt.pivot = new Vector2(0f, 1f);
        badgeRt.sizeDelta = new Vector2(48f, 38f);
        badgeRt.anchoredPosition = new Vector2(20f, -24f);

        var badgeTextGo = new GameObject("Number", typeof(RectTransform));
        badgeTextGo.transform.SetParent(badgeGo.transform, false);
        var badgeText = badgeTextGo.AddComponent<TextMeshProUGUI>();
        badgeText.text = displayNumber.ToString();
        badgeText.fontSize = 20;
        // badgeText.fontStyle = FontStyles.Bold;
        badgeText.alignment = TextAlignmentOptions.Center;
        badgeText.color = ParchmentText;
        badgeText.raycastTarget = false;
        var badgeTextRt = badgeTextGo.GetComponent<RectTransform>();
        badgeTextRt.anchorMin = Vector2.zero;
        badgeTextRt.anchorMax = Vector2.one;
        badgeTextRt.offsetMin = Vector2.zero;
        badgeTextRt.offsetMax = Vector2.zero;

        var elementGo = new GameObject("ElementLabel", typeof(RectTransform));
        elementGo.transform.SetParent(cardGo.transform, false);
        var elementText = elementGo.AddComponent<TextMeshProUGUI>();
        elementText.text = choice.element == ESpellElement.Fire ? "EMBER PATH" : "FROST PATH";
        elementText.fontSize = 12;
        // elementText.fontStyle = FontStyles.Bold;
        elementText.alignment = TextAlignmentOptions.Left;
        elementText.color = accent;
        elementText.raycastTarget = false;
        var elementRt = elementGo.GetComponent<RectTransform>();
        elementRt.anchorMin = new Vector2(0f, 1f);
        elementRt.anchorMax = new Vector2(1f, 1f);
        elementRt.pivot = new Vector2(0.5f, 1f);
        elementRt.sizeDelta = new Vector2(0f, 26f);
        elementRt.anchoredPosition = new Vector2(72f, -26f);
        elementRt.offsetMax = new Vector2(-24f, elementRt.offsetMax.y);

        var titleGo = new GameObject("Title", typeof(RectTransform));
        titleGo.transform.SetParent(cardGo.transform, false);
        var titleText = titleGo.AddComponent<TextMeshProUGUI>();
        titleText.text = choice.title;
        titleText.fontSize = 32;
        // titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Left;
        titleText.color = ParchmentText;
        titleText.raycastTarget = false;
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.56f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(72f, 14f);
        titleRt.offsetMax = new Vector2(-24f, -56f);

        var descGo = new GameObject("Desc", typeof(RectTransform));
        descGo.transform.SetParent(cardGo.transform, false);
        var descText = descGo.AddComponent<TextMeshProUGUI>();
        descText.text = choice.description;
        descText.fontSize = 17;
        descText.alignment = TextAlignmentOptions.TopLeft;
        descText.color = WarmSilver;
        descText.raycastTarget = false;
        descText.enableWordWrapping = true;
        var descRt = descGo.GetComponent<RectTransform>();
        descRt.anchorMin = new Vector2(0f, 0f);
        descRt.anchorMax = new Vector2(1f, 0.48f);
        descRt.offsetMin = new Vector2(24f, 58f);
        descRt.offsetMax = new Vector2(-24f, -10f);

        var metaGo = new GameObject("Meta", typeof(RectTransform));
        metaGo.transform.SetParent(cardGo.transform, false);
        var metaText = metaGo.AddComponent<TextMeshProUGUI>();
        metaText.text = $"{displayNumber} 번 키로 선택";
        metaText.fontSize = 13;
        // metaText.fontStyle = FontStyles.Bold;
        metaText.alignment = TextAlignmentOptions.Left;
        metaText.color = WithAlpha(ParchmentText, 0.9f);
        metaText.raycastTarget = false;
        var metaRt = metaGo.GetComponent<RectTransform>();
        metaRt.anchorMin = new Vector2(0f, 0f);
        metaRt.anchorMax = new Vector2(1f, 0f);
        metaRt.pivot = new Vector2(0.5f, 0f);
        metaRt.sizeDelta = new Vector2(0f, 34f);
        metaRt.anchoredPosition = new Vector2(24f, 20f);
        metaRt.offsetMax = new Vector2(-24f, metaRt.offsetMax.y);
    }

    private static Color GetChoiceAccent(ESpellElement element)
    {
        return element == ESpellElement.Ice ? FrostCyan : EmberOrange;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private void Pick(ESpellElement element)
    {
        if (_level != null)
        {
            _level.RequestSetStartingElement(element);
            Debug.Log($"[StartingSpellSelectUI] Selected: {element}");
        }
        // Self-destroy — modal dismisses
        Destroy(gameObject);
    }
}
