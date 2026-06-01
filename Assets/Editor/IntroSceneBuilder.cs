#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// IntroScene 의 인트로 화면 (타이틀 / 부제 / 배경 효과 / 버전) 일괄 생성 도구.
/// 기존 [Panel] / [InputField] PlayerName / [Button] Play / [Button] HowToPlay 는
/// 유지하면서 시각 요소만 추가 / 갱신 한다.
/// </summary>
public static class IntroSceneBuilder
{
    // DESIGN.md — 밤의 룬 아레나 팔레트
    private static readonly Color DeepGrove = new Color32(16, 24, 22, 255);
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
    private static readonly Color RuneGold = new Color32(201, 164, 91, 255);
    private static readonly Color VersionColor = new Color32(176, 174, 165, 150);

    private const string MarkerName = "[IntroBuilder]";  // 생성된 요소 부모 컨테이너

    [MenuItem("Tools/UI/Build Intro Screen")]
    public static void BuildIntro()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("[IntroSceneBuilder] Canvas GameObject 못 찾음");
            return;
        }

        // 0. 기존 [IntroBuilder] 컨테이너 있으면 제거 (재실행 안전)
        var existing = canvas.transform.Find(MarkerName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
            Debug.Log("[IntroSceneBuilder] 기존 컨테이너 삭제");
        }

        // 1. 새 컨테이너 (전경 요소들의 부모, sibling 0 으로 보내 [Panel] 보다 위에 그리지만
        //    이름 입력/버튼 보다는 아래에 배치)
        var container = new GameObject(MarkerName, typeof(RectTransform));
        container.transform.SetParent(canvas.transform, false);
        var containerRt = container.GetComponent<RectTransform>();
        containerRt.anchorMin = Vector2.zero;
        containerRt.anchorMax = Vector2.one;
        containerRt.offsetMin = Vector2.zero;
        containerRt.offsetMax = Vector2.zero;

        // 컨테이너를 [Panel] 바로 다음 (인덱스 1) 으로 → InputField/버튼 보다 뒤
        var panel = canvas.transform.Find("[Panel]");
        if (panel != null)
        {
            container.transform.SetSiblingIndex(panel.GetSiblingIndex() + 1);
        }

        // 2. [Panel] 배경 적용
        if (panel != null)
        {
            var panelImg = panel.GetComponent<Image>();
            if (panelImg != null)
            {
                panelImg.color = BlackRoot;
            }
        }

        // 3. 다크 그로브 배경
        BuildGradientBackground(container.transform);

        // 4. 별 장식 (배경 위 작은 점들)
        BuildStarryDecor(container.transform);

        // 5. 타이틀 "Voice Spell"
        BuildTitle(container.transform);

        // 6. 부제 "목소리로 펼치는 마법"
        BuildSubtitle(container.transform);

        // 7. 하단 버전 라벨
        BuildVersionLabel(container.transform);

        // 8. 기존 InputField + 버튼들 위치 재조정 (중앙 아래로)
        RepositionInteractiveElements(canvas.transform);

        // 저장
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[IntroSceneBuilder] ✅ 인트로 화면 생성 완료");
        Debug.Log("[IntroSceneBuilder]   - 다크 그로브 배경 + 룬 장식");
        Debug.Log("[IntroSceneBuilder]   - 타이틀 'Voice Spell' (룬 골드/엠버)");
        Debug.Log("[IntroSceneBuilder]   - 부제 '목소리로 펼치는 밤의 룬 아레나'");
        Debug.Log("[IntroSceneBuilder]   - 버전 라벨");
    }

    /// <summary>다크 그로브 배경 — 어두운 상/하 레이어와 중앙 안개 패널.</summary>
    private static void BuildGradientBackground(Transform parent)
    {
        var top = new GameObject("GradientTop", typeof(RectTransform));
        top.transform.SetParent(parent, false);
        var topRt = top.GetComponent<RectTransform>();
        topRt.anchorMin = new Vector2(0, 0.5f);
        topRt.anchorMax = new Vector2(1, 1);
        topRt.offsetMin = Vector2.zero;
        topRt.offsetMax = Vector2.zero;
        var topImg = top.AddComponent<Image>();
        topImg.color = DeepGrove;
        topImg.raycastTarget = false;

        var bot = new GameObject("GradientBottom", typeof(RectTransform));
        bot.transform.SetParent(parent, false);
        var botRt = bot.GetComponent<RectTransform>();
        botRt.anchorMin = new Vector2(0, 0);
        botRt.anchorMax = new Vector2(1, 0.5f);
        botRt.offsetMin = Vector2.zero;
        botRt.offsetMax = Vector2.zero;
        var botImg = bot.AddComponent<Image>();
        botImg.color = BlackRoot;
        botImg.raycastTarget = false;

        var mist = new GameObject("CenterMist", typeof(RectTransform));
        mist.transform.SetParent(parent, false);
        var mistRt = mist.GetComponent<RectTransform>();
        mistRt.anchorMin = new Vector2(0.5f, 0.5f);
        mistRt.anchorMax = new Vector2(0.5f, 0.5f);
        mistRt.pivot = new Vector2(0.5f, 0.5f);
        mistRt.sizeDelta = new Vector2(980f, 560f);
        mistRt.anchoredPosition = new Vector2(0f, -16f);
        var mistImg = mist.AddComponent<Image>();
        mistImg.color = WithAlpha(MossShadow, 0.36f);
        mistImg.raycastTarget = false;
        var mistOutline = mist.AddComponent<Outline>();
        mistOutline.effectColor = WithAlpha(RuneBorder, 0.56f);
        mistOutline.effectDistance = new Vector2(1f, -1f);
    }

    /// <summary>룬/먼지 장식 — 작은 마나빛 점들을 무작위 위치에 배치.</summary>
    private static void BuildStarryDecor(Transform parent)
    {
        var starsRoot = new GameObject("Stars", typeof(RectTransform));
        starsRoot.transform.SetParent(parent, false);
        var srt = starsRoot.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = Vector2.zero;
        srt.offsetMax = Vector2.zero;

        // 시드 고정으로 매 빌드마다 같은 별 패턴 (재생성해도 비슷한 모양)
        var prevState = Random.state;
        Random.InitState(2026);
        for (int i = 0; i < 30; i++)
        {
            var star = new GameObject($"RuneDust_{i}", typeof(RectTransform));
            star.transform.SetParent(starsRoot.transform, false);
            var rt = star.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(Random.value, Random.value);
            rt.anchorMax = rt.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            float size = Random.Range(2f, 4.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;
            var img = star.AddComponent<Image>();
            float alpha = Random.Range(0.3f, 0.9f);
            img.color = Color.Lerp(FrostCyan, RuneGold, Random.value);
            img.color = WithAlpha(img.color, alpha);
            img.raycastTarget = false;

            // 애니메이션: 별마다 다른 위상/주파수로 깜빡임
            var twinkle = star.AddComponent<StarTwinkle>();
            twinkle.baseAlpha = alpha;
            twinkle.amplitude = Random.Range(0.2f, 0.45f);
            twinkle.frequency = Random.Range(1.0f, 2.5f);
            twinkle.phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }
        Random.state = prevState;
    }

    /// <summary>타이틀 "Voice Spell" — 큰 글씨 + 그림자/외곽선 효과.</summary>
    private static void BuildTitle(Transform parent)
    {
        // 타이틀 그림자 (먼저, 살짝 오프셋된 어두운 색)
        var shadow = new GameObject("TitleShadow", typeof(RectTransform));
        shadow.transform.SetParent(parent, false);
        var shadowRt = shadow.GetComponent<RectTransform>();
        shadowRt.anchorMin = new Vector2(0.5f, 0.5f);
        shadowRt.anchorMax = new Vector2(0.5f, 0.5f);
        shadowRt.pivot = new Vector2(0.5f, 0.5f);
        shadowRt.sizeDelta = new Vector2(1100f, 200f);
        shadowRt.anchoredPosition = new Vector2(8f, 165f);  // 본 타이틀보다 위 + 오른쪽
        var shadowText = shadow.AddComponent<TextMeshProUGUI>();
        shadowText.text = "Voice Spell";
        shadowText.fontSize = 130;
        shadowText.fontStyle = FontStyles.Bold;
        shadowText.alignment = TextAlignmentOptions.Center;
        shadowText.color = WithAlpha(BlackRoot, 0.78f);
        shadowText.raycastTarget = false;

        // 애니메이션: 그림자도 같이 부유 (동기화)
        var float0 = shadow.AddComponent<TitleFloat>();
        float0.amplitude = 8f;
        float0.frequency = 1.2f;

        // 메인 타이틀
        var title = new GameObject("Title_VoiceSpell", typeof(RectTransform));
        title.transform.SetParent(parent, false);
        var rt = title.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1100f, 200f);
        rt.anchoredPosition = new Vector2(0f, 170f);
        var text = title.AddComponent<TextMeshProUGUI>();
        text.text = "Voice Spell";
        text.fontSize = 130;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = RuneGold;
        text.enableVertexGradient = true;
        text.colorGradient = new VertexGradient(ParchmentText, RuneGold, EmberOrange, FrostCyan);
        text.outlineWidth = 0.12f;
        text.outlineColor = BlackRoot;
        text.raycastTarget = false;

        // 애니메이션: 타이틀 부유 (상하 미세 움직임)
        var float1 = title.AddComponent<TitleFloat>();
        float1.amplitude = 8f;
        float1.frequency = 1.2f;
    }

    /// <summary>부제 — 게임 슬로건.</summary>
    private static void BuildSubtitle(Transform parent)
    {
        var sub = new GameObject("Subtitle", typeof(RectTransform));
        sub.transform.SetParent(parent, false);
        var rt = sub.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(900f, 50f);
        rt.anchoredPosition = new Vector2(0f, 75f);
        var text = sub.AddComponent<TextMeshProUGUI>();
        text.text = "목소리로 펼치는 밤의 룬 아레나";
        text.fontSize = 28;
        text.fontStyle = FontStyles.Italic;
        text.alignment = TextAlignmentOptions.Center;
        text.color = WarmSilver;
        text.raycastTarget = false;
    }

    /// <summary>버전 라벨 — 우하단.</summary>
    private static void BuildVersionLabel(Transform parent)
    {
        var ver = new GameObject("Version", typeof(RectTransform));
        ver.transform.SetParent(parent, false);
        var rt = ver.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(300f, 30f);
        rt.anchoredPosition = new Vector2(-20f, 20f);
        var text = ver.AddComponent<TextMeshProUGUI>();
        text.text = $"v{Application.version} demo";
        text.fontSize = 18;
        text.alignment = TextAlignmentOptions.Right;
        text.color = VersionColor;
        text.raycastTarget = false;
    }

    /// <summary>InputField + 두 버튼 위치를 재조정 — 타이틀 아래 중앙에 정렬.</summary>
    private static void RepositionInteractiveElements(Transform canvas)
    {
        // InputField: 타이틀 아래
        var input = canvas.Find("[InputField] PlayerName");
        if (input != null)
        {
            var rt = input.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(420f, 60f);
            rt.anchoredPosition = new Vector2(0f, -30f);
            input.localScale = Vector3.one;
            StyleInput(input);
        }

        // Play 버튼: InputField 아래 왼쪽
        var play = canvas.Find("[Button] Play");
        if (play != null)
        {
            var rt = play.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(196f, 58f);
            rt.anchoredPosition = new Vector2(-110f, -130f);
            play.localScale = Vector3.one;
            StyleButton(play, "입장", EmberOrange, true);
        }

        // HowToPlay 버튼: InputField 아래 오른쪽
        var how = canvas.Find("[Button] HowToPlay");
        if (how != null)
        {
            var rt = how.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(196f, 58f);
            rt.anchoredPosition = new Vector2(110f, -130f);
            how.localScale = Vector3.one;
            StyleButton(how, "설명", WarmCharcoal, false);
        }
    }

    private static void StyleInput(Transform input)
    {
        var image = input.GetComponent<Image>();
        if (image != null) image.color = WithAlpha(BlackRoot, 0.72f);

        var outline = input.GetComponent<Outline>();
        if (outline == null) outline = input.gameObject.AddComponent<Outline>();
        outline.effectColor = WithAlpha(RuneBorder, 0.86f);
        outline.effectDistance = new Vector2(1f, -1f);

        var tmpInput = input.GetComponent<TMP_InputField>();
        if (tmpInput != null)
        {
            tmpInput.caretColor = FrostCyan;
            tmpInput.selectionColor = WithAlpha(FrostCyan, 0.35f);
            if (tmpInput.textComponent != null)
            {
                tmpInput.textComponent.fontSize = 22;
                tmpInput.textComponent.color = ParchmentText;
                tmpInput.textComponent.alignment = TextAlignmentOptions.Center;
            }
            if (tmpInput.placeholder is TextMeshProUGUI placeholder)
            {
                placeholder.text = "이름 입력";
                placeholder.fontSize = 20;
                placeholder.color = StoneMuted;
                placeholder.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    private static void StyleButton(Transform button, string label, Color color, bool primary)
    {
        var image = button.GetComponent<Image>();
        if (image != null) image.color = primary ? color : WithAlpha(color, 0.92f);

        var outline = button.GetComponent<Outline>();
        if (outline == null) outline = button.gameObject.AddComponent<Outline>();
        outline.effectColor = primary ? WithAlpha(EmberOrange, 0.9f) : WithAlpha(RuneBorder, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);

        var btn = button.GetComponent<Button>();
        if (btn != null)
        {
            var colors = btn.colors;
            colors.normalColor = primary ? color : WithAlpha(color, 0.92f);
            colors.highlightedColor = primary ? new Color32(255, 122, 69, 255) : WithAlpha(MossShadow, 1f);
            colors.pressedColor = primary ? new Color32(122, 36, 25, 255) : WithAlpha(DeepGrove, 1f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;
        }

        var text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.text = label;
            text.fontSize = 22;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = primary ? BlackRoot : ParchmentText;
            text.raycastTarget = false;
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
#endif
