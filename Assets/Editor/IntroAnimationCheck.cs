#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 인트로 애니메이션 동작 검증 — Play 모드에서 StarTwinkle/TitleFloat 의
/// 알파/위치가 시간에 따라 변하는지 두 번 샘플링.
/// </summary>
public static class IntroAnimationCheck
{
    [MenuItem("Tools/UI/Check Intro Animation (Play mode)")]
    public static void Check()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[IntroAnimCheck] ⚠️ Play 모드가 아님 — Play 모드에서 실행 권장");
        }

        var star = Object.FindFirstObjectByType<StarTwinkle>();
        var title = Object.FindFirstObjectByType<TitleFloat>();

        if (star == null) { Debug.LogError("[IntroAnimCheck] StarTwinkle 인스턴스 없음"); return; }
        if (title == null) { Debug.LogError("[IntroAnimCheck] TitleFloat 인스턴스 없음"); return; }

        var starImg = star.GetComponent<Image>();
        var titleRt = title.GetComponent<RectTransform>();

        float sa1 = starImg.color.a;
        float ty1 = titleRt.anchoredPosition.y;
        Debug.Log($"[IntroAnimCheck] sample1: star.alpha={sa1:F3}, title.y={ty1:F2}");

        // EditorApplication.delayCall + double 으로 약 0.5초 뒤 두 번째 샘플
        EditorApplication.update += SecondSampleAfterDelay;
        _startTime = (float)EditorApplication.timeSinceStartup;
        _firstSample = (sa1, ty1);
        _starRef = starImg;
        _titleRef = titleRt;
    }

    private static float _startTime;
    private static (float a, float y) _firstSample;
    private static Image _starRef;
    private static RectTransform _titleRef;

    private static void SecondSampleAfterDelay()
    {
        float elapsed = (float)EditorApplication.timeSinceStartup - _startTime;
        if (elapsed < 0.6f) return;
        EditorApplication.update -= SecondSampleAfterDelay;

        if (_starRef == null || _titleRef == null)
        {
            Debug.LogError("[IntroAnimCheck] 인스턴스 사라짐");
            return;
        }

        float sa2 = _starRef.color.a;
        float ty2 = _titleRef.anchoredPosition.y;
        Debug.Log($"[IntroAnimCheck] sample2: star.alpha={sa2:F3}, title.y={ty2:F2}  (Δt≈{elapsed:F2}초)");

        float starDelta = Mathf.Abs(sa2 - _firstSample.a);
        float titleDelta = Mathf.Abs(ty2 - _firstSample.y);
        Debug.Log($"[IntroAnimCheck] Δstar.alpha={starDelta:F3}, Δtitle.y={titleDelta:F2}");

        bool starAnimating  = starDelta > 0.001f;
        bool titleAnimating = titleDelta > 0.01f;

        Debug.Log($"[IntroAnimCheck] StarTwinkle  {(starAnimating ? "✅ 작동" : "❌ 정지")}");
        Debug.Log($"[IntroAnimCheck] TitleFloat   {(titleAnimating ? "✅ 작동" : "❌ 정지")}");
    }
}
#endif
