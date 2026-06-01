#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class IntroStarsCheck
{
    [MenuItem("Tools/UI/Check Stars Phase Distribution")]
    public static void CheckStars()
    {
        var stars = Object.FindObjectsByType<StarTwinkle>(FindObjectsSortMode.None);
        if (stars.Length == 0)
        {
            Debug.LogError("[StarsCheck] StarTwinkle 없음");
            return;
        }

        // 현재 알파 값들 분포
        var alphas = stars.Select(s => s.GetComponent<Image>().color.a).OrderBy(a => a).ToArray();
        float min = alphas.First();
        float max = alphas.Last();
        float avg = alphas.Average();

        // 표준편차 (분산도 = 위상이 잘 흩어져 있는지)
        float sumSqDiff = alphas.Sum(a => (a - avg) * (a - avg));
        float stdDev = Mathf.Sqrt(sumSqDiff / alphas.Length);

        Debug.Log($"[StarsCheck] 별 {stars.Length}개 알파 분포: min={min:F3}, max={max:F3}, avg={avg:F3}, std={stdDev:F3}");
        Debug.Log($"[StarsCheck] {(stdDev > 0.05f ? "✅ 위상 잘 분산됨 (동시 깜빡임 X)" : "⚠️ 분산도 낮음 (대부분 같은 알파)")}");
    }
}
#endif
