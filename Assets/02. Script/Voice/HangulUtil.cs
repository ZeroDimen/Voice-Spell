using System.Text;
using UnityEngine;

/// <summary>
/// 한글 문자열을 원자 자모 단위로 분해하고, 자모 시퀀스 사이의 편집 거리를 계산한다.
/// 음성 인식 결과(오타·발음 차이가 잦음)와 주문 키워드를 유사도 기반으로 매칭하기 위해 사용.
/// 예) "화염구" → ㅎㅗㅏㅇㅕㅁㄱㅜ  (복모음 ㅘ 도 ㅗ+ㅏ 로 분해)
/// </summary>
public static class HangulUtil
{
    private const int HangulBase = 0xAC00;
    private const int HangulLast = 0xD7A3;

    // 초성 19개 (분해 불필요)
    private static readonly char[] Cho =
    {
        'ㄱ','ㄲ','ㄴ','ㄷ','ㄸ','ㄹ','ㅁ','ㅂ','ㅃ','ㅅ',
        'ㅆ','ㅇ','ㅈ','ㅉ','ㅊ','ㅋ','ㅌ','ㅍ','ㅎ'
    };

    // 중성 21개 — 복모음은 단모음 시퀀스로 분해
    private static readonly string[] JungDecomposed =
    {
        "ㅏ","ㅐ","ㅑ","ㅒ","ㅓ","ㅔ","ㅕ","ㅖ","ㅗ",
        "ㅗㅏ","ㅗㅐ","ㅗㅣ", // ㅘ ㅙ ㅚ
        "ㅛ","ㅜ",
        "ㅜㅓ","ㅜㅔ","ㅜㅣ", // ㅝ ㅞ ㅟ
        "ㅠ","ㅡ",
        "ㅡㅣ",                 // ㅢ
        "ㅣ"
    };

    // 종성 28개 (0번은 받침 없음) — 복합 자음은 분해
    private static readonly string[] JongDecomposed =
    {
        "",
        "ㄱ","ㄲ",
        "ㄱㅅ",        // ㄳ
        "ㄴ",
        "ㄴㅈ","ㄴㅎ", // ㄵ ㄶ
        "ㄷ","ㄹ",
        "ㄹㄱ","ㄹㅁ","ㄹㅂ","ㄹㅅ","ㄹㅌ","ㄹㅍ","ㄹㅎ", // ㄺ~ㅀ
        "ㅁ","ㅂ",
        "ㅂㅅ",        // ㅄ
        "ㅅ","ㅆ","ㅇ","ㅈ","ㅊ","ㅋ","ㅌ","ㅍ","ㅎ"
    };

    /// <summary>
    /// 한글 문자열을 원자 자모 시퀀스로 분해한다.
    /// 한글이 아닌 문자(공백, 구두점, 영문, 숫자 등)는 모두 무시된다.
    /// </summary>
    public static string Decompose(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;

        var sb = new StringBuilder(s.Length * 3);
        foreach (var ch in s)
        {
            int code = ch;
            if (code < HangulBase || code > HangulLast) continue;

            int idx = code - HangulBase;
            int cho = idx / (21 * 28);
            int jung = (idx / 28) % 21;
            int jong = idx % 28;

            sb.Append(Cho[cho]);
            sb.Append(JungDecomposed[jung]);
            sb.Append(JongDecomposed[jong]);
        }
        return sb.ToString();
    }

    /// <summary>
    /// 두 문자열의 Levenshtein 편집 거리(삽입·삭제·치환 횟수의 최솟값) 계산.
    /// </summary>
    public static int LevenshteinDistance(string a, string b)
    {
        if (string.IsNullOrEmpty(a)) return b?.Length ?? 0;
        if (string.IsNullOrEmpty(b)) return a.Length;

        int la = a.Length, lb = b.Length;
        var prev = new int[lb + 1];
        var curr = new int[lb + 1];

        for (int j = 0; j <= lb; j++) prev[j] = j;

        for (int i = 1; i <= la; i++)
        {
            curr[0] = i;
            for (int j = 1; j <= lb; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                curr[j] = Mathf.Min(
                    Mathf.Min(curr[j - 1] + 1, prev[j] + 1),
                    prev[j - 1] + cost);
            }
            (prev, curr) = (curr, prev);
        }
        return prev[lb];
    }
}
