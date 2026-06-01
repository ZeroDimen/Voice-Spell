using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 모든 주문 키워드와 시전 프리팹의 매핑을 보관하는 ScriptableObject.
/// 한 번 만들어 두고 VoiceSpellCaster 의 인스펙터에 드래그하면 끝.
/// 새 주문은 인스펙터의 Spells 배열에 항목을 추가하기만 하면 된다.
///
/// 만드는 법: Project 창에서 우클릭 → Create → Voice Spell → Spell Database
///
/// 런타임 사용:
/// - VoiceSpellCaster 가 STT 결과로 FindBest() 호출하여 시전할 entry 결정
/// - 발사체/주문 프리팹들은 Awake 에서 photonView.InstantiationData[0] 로 받은
///   keyword 를 FindByKeyword() 에 넣어 자기 수치(데미지/속도/SFX 등)를 적용
///
/// IMPORTANT: 모든 클라이언트가 동일한 SpellDatabase 에셋을 가져야 데미지/마나 수치가
/// 일관된다. SpellDatabase 는 Resources 폴더에 두는 것을 권장한다.
/// </summary>
[CreateAssetMenu(fileName = "SpellDatabase", menuName = "Voice Spell/Spell Database", order = 0)]
public class SpellDatabase : ScriptableObject
{
    [Tooltip("등록된 모든 음성 주문")]
    public List<SpellEntry> spells = new List<SpellEntry>();

    private static SpellDatabase _runtimeCache;

    /// <summary>
    /// 발사체 프리팹 등 SpellDatabase 참조가 인스펙터로 안 들어오는 곳에서 쓰는 헬퍼.
    /// Resources/SpellDatabase.asset 을 한 번 로드해서 캐시한다.
    /// </summary>
    public static SpellDatabase GetRuntime()
    {
        if (_runtimeCache != null) return _runtimeCache;
        _runtimeCache = Resources.Load<SpellDatabase>("SpellDatabase");
        if (_runtimeCache == null)
            Debug.LogError("[SpellDatabase] Resources/SpellDatabase.asset 을 찾을 수 없습니다.");
        return _runtimeCache;
    }

    /// <summary>
    /// keyword 로 정확 매칭(공백·구두점 무시)되는 첫 entry 를 반환.
    /// </summary>
    public SpellEntry FindByKeyword(string keyword)
    {
        if (string.IsNullOrEmpty(keyword) || spells == null) return null;
        var nk = SpellPhraseMatcher_NormalizeForLookup(keyword);
        foreach (var e in spells)
        {
            if (e == null) continue;
            if (SpellPhraseMatcher_NormalizeForLookup(e.keyword) == nk) return e;
        }
        return null;
    }

    /// <summary>
    /// 발화 텍스트를 기준으로 가장 잘 맞는 주문 항목을 찾는다.
    /// 자모 거리(편집 거리)가 작은 쪽을 우선한다.
    /// </summary>
    public SpellEntry FindBest(string transcript, int defaultMaxDistance, Func<SpellEntry, bool> candidateFilter = null)
    {
        if (string.IsNullOrEmpty(transcript) || spells == null || spells.Count == 0)
            return null;

        SpellEntry best = null;
        int bestDist = int.MaxValue;

        foreach (var entry in spells)
        {
            if (entry == null || string.IsNullOrEmpty(entry.keyword)) continue;
			if (!entry.isEnabled) continue;
            if (candidateFilter != null && !candidateFilter(entry)) continue;

            int allowed = entry.matchMaxDistanceOverride > 0
                ? entry.matchMaxDistanceOverride
                : defaultMaxDistance;

            int dist = SpellPhraseMatcher.BestDistance(transcript, entry.keyword);
            if (dist <= allowed && dist < bestDist)
            {
                best = entry;
                bestDist = dist;
            }
        }
        return best;
    }

    /// <summary>
    /// 학습 키/키워드 비교용 정규화. 공백·구두점을 무시해 인스펙터 입력 흔들림을 줄인다.
    /// </summary>
    public static string NormalizeKeyword(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (char.IsWhiteSpace(ch) || char.IsPunctuation(ch)) continue;
            sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString();
    }

    private static string SpellPhraseMatcher_NormalizeForLookup(string s)
    {
        return NormalizeKeyword(s);
    }
}
