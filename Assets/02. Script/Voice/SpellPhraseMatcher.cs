using UnityEngine;

/// <summary>
/// STT(음성 인식) 결과 문장 안에 주문 키워드가 충분히 가깝게 들어 있는지를 판정한다.
///
/// 동작:
/// 1) 키워드와 문장을 모두 자모 단위로 분해
/// 2) 정확 포함이면 즉시 통과
/// 3) 슬라이딩 윈도우로 다양한 길이의 부분 시퀀스를 잘라
///    Levenshtein 거리가 maxDistance 이하인 구간이 하나라도 있으면 매칭 성공
///
/// 예) "화염구를 시전한다" → "화염구" 통과
///     "화염공!"            → 자모 거리 1 → 통과
///     "하염구"              → 자모 거리 1 → 통과
///     "감자튀김"            → 통과 안 됨
/// </summary>
public static class SpellPhraseMatcher
{
    /// <summary>
    /// transcript 안에 target과 자모 거리 maxDistance 이하인 부분 문자열이 있으면 true.
    /// </summary>
    public static bool IsMatch(string transcript, string target, int maxDistance = 2)
    {
        if (string.IsNullOrEmpty(transcript) || string.IsNullOrEmpty(target))
            return false;

        string targetJamo = HangulUtil.Decompose(target);
        string inputJamo = HangulUtil.Decompose(transcript);

        if (string.IsNullOrEmpty(targetJamo) || string.IsNullOrEmpty(inputJamo))
            return false;

        // 1) 정확 포함 시 즉시 통과
        if (inputJamo.Contains(targetJamo)) return true;

        // 2) 길이가 ±maxDistance 인 모든 윈도우에서 최소 거리 탐색
        int targetLen = targetJamo.Length;
        int minWin = Mathf.Max(1, targetLen - maxDistance);
        int maxWin = targetLen + maxDistance;

        for (int winLen = minWin; winLen <= maxWin && winLen <= inputJamo.Length; winLen++)
        {
            for (int start = 0; start + winLen <= inputJamo.Length; start++)
            {
                int dist = HangulUtil.LevenshteinDistance(
                    targetJamo,
                    inputJamo.Substring(start, winLen));
                if (dist <= maxDistance) return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 디버그용: 가장 가까운 윈도우의 자모 편집 거리를 반환.
    /// </summary>
    public static int BestDistance(string transcript, string target)
    {
        string targetJamo = HangulUtil.Decompose(target);
        string inputJamo = HangulUtil.Decompose(transcript);

        if (string.IsNullOrEmpty(targetJamo) || string.IsNullOrEmpty(inputJamo))
            return int.MaxValue;
        if (inputJamo.Contains(targetJamo)) return 0;

        int best = int.MaxValue;
        int targetLen = targetJamo.Length;
        int minWin = Mathf.Max(1, targetLen - 4);
        int maxWin = targetLen + 4;

        for (int winLen = minWin; winLen <= maxWin && winLen <= inputJamo.Length; winLen++)
        {
            for (int start = 0; start + winLen <= inputJamo.Length; start++)
            {
                int d = HangulUtil.LevenshteinDistance(
                    targetJamo,
                    inputJamo.Substring(start, winLen));
                if (d < best) best = d;
            }
        }
        return best;
    }
}
