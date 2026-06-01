using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using static Constants;

/// <summary>
/// 플레이어의 XP / 레벨 / 레벨업 모디파이어를 관리한다.
///
/// GAME_DESIGN.md §6.6 사양:
/// - XP 곡선: 레벨 1→2 = 30, 2→3 = 60, 3→4 = 120, ... (2배씩)
/// - 레벨업 시 일시정지 안 함 (LevelUpOptionUI 가 5초 타이머로 처리)
/// - 옵션 풀: 데미지 +5, 속도 +20%, 마나 -3, 사거리 +30%, 크기 +30%, 새 키워드 학습
///
/// 모디파이어 적용 방식 (디자인 결정):
/// - PlayerLevel 이 BonusDamage / SpeedMultiplier / ManaCostReduction 등을 들고 있고,
///   VoiceSpellCaster 가 시전 직전에 SpellEntry 값을 기준으로 PlayerLevel 모디파이어를
///   곱/덧셈해서 적용한다 (액션 3.x 단계에서 VoiceSpellCaster 수정 예정).
/// - 이 방식이 단순하고 안전 — 새 옵션 추가 시 PlayerLevel 에 필드 하나 추가만으로 끝.
///
/// 네트워크:
/// - XP 변경은 RpcTarget.All 로 동기화 → 모든 클라이언트가 같은 레벨/모디파이어 본다.
/// - 레벨업 옵션 선택은 본인만 결정 → ApplyOption 도 RpcTarget.All 로 동기화.
/// - IsMine 가드: XP 추가 요청은 누구나 호출 가능(예: ManaCrystal 픽업), 모디파이어 변경은
///   본인 결정 후 RPC.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class PlayerLevel : MonoBehaviourPun
{
    [Header("초기 상태")]
    [Tooltip("시작 레벨 (1)")]
    [SerializeField] private int startingLevel = 1;

    [Tooltip("레벨 1→2 에 필요한 XP. 이후는 2배씩 증가.")]
    [SerializeField] private int baseXpForLevel2 = 20;

    [Tooltip("XP 곡선 배수 (1.0 = 동일, 2.0 = 매 레벨 2배)")]
    [SerializeField] private float xpCurveMultiplier = 1.5f;

    [Header("레벨 스케일링 (레벨이 올라갈수록 곱산적 증가)")]
    [Tooltip("레벨 당 데미지 배수 — LevelDamageMultiplier = damageScalingPerLevel^(레벨-1). 2.2 = Lv1=1.0, Lv2=2.2, Lv3=4.84, Lv4=10.65, Lv5=23.43. 화염(베이스7)xb7빙결(베이스6)이 Lv3에서 대강 3방/4방 소다주.")]
    [SerializeField] private float damageScalingPerLevel = 2.2f;

    [Tooltip("레벨 당 속도 가산 — SpeedMultiplier += (level-1) * 이 값. 0.08 = Lv5에서 +32%.")]
    [SerializeField] private float speedBonusPerLevel = 0.08f;

    [Tooltip("레벨 당 크기 가산 — SizeMultiplier += (level-1) * 이 값. 0.06 = Lv5에서 +24%.")]
    [SerializeField] private float sizeBonusPerLevel = 0.06f;

    [Header("디버그")]
    [SerializeField] private bool verbose = true;

    // ─── 상태 ───
    private int _currentLevel;
    private int _currentXp;       // 이번 레벨에서 누적된 XP (다음 레벨까지)

    // ─── 모디파이어 (레벨업 옵션이 누적) ───
    private int _bonusDamage;
    private float _speedMultiplier = 1f;
    private int _manaCostReduction;
    private float _rangeMultiplier = 1f;
    private float _sizeMultiplier = 1f;
    private bool _hasEnhancedKeyword;
    private bool _hasAreaEffectUpgrade;
    private bool _hasTripleShotUpgrade;
    private bool _hasFrostStackingSlowUpgrade;
    private readonly HashSet<string> _learnedSpellKeys = new HashSet<string>();
    private PlayerLevelUI _uiInstance;
    private LevelUpOptionUI _optionUIInstance;
    private StartingSpellSelectUI _starterSpellUI;
    private TabStatusUI _tabStatusUI;
    private ESpellElement _startingElement = ESpellElement.Fire;  // 기본값: 화염
    private bool _hasSelectedStartingElement;

    // ─── 외부 노출 ───
    public int CurrentLevel => _currentLevel;
    public int CurrentXp => _currentXp;
    public int XpForNextLevel => CalcXpForLevel(_currentLevel + 1);

    public int BonusDamage => _bonusDamage;
    /// <summary>본어 데미지 배율 — (BaseDamage + BonusDamage) 에 이 배율을 곱함. damageScalingPerLevel^(레벨-1).</summary>
    public float LevelDamageMultiplier => Mathf.Pow(damageScalingPerLevel, _currentLevel - 1);

    /// <summary>속도 배율 (레벨 + 옵션 합성). PlayerController 가 Animator.speed 에 곡하여 이동 속도 조절.</summary>
    public float SpeedMultiplier => _speedMultiplier * (1f + (_currentLevel - 1) * speedBonusPerLevel);

    /// <summary>크기 배율 (레벨 + 옵션 합성). Fireball/FrostBolt 가 transform.localScale 에 곱하여 발사체 크기 조절.</summary>
    public float SizeMultiplier => _sizeMultiplier * (1f + (_currentLevel - 1) * sizeBonusPerLevel);
    public int ManaCostReduction => _manaCostReduction;
    public float RangeMultiplier => _rangeMultiplier;
    public bool HasEnhancedKeyword => _hasEnhancedKeyword;
    public bool HasAreaEffectUpgrade => _hasAreaEffectUpgrade;
    public bool HasTripleShotUpgrade => _hasTripleShotUpgrade;
    public bool HasFrostStackingSlowUpgrade => _hasFrostStackingSlowUpgrade;
    public ESpellElement StartingElement => _startingElement;
    public bool HasSelectedStartingElement => _hasSelectedStartingElement;

    /// <summary>(currentXp, xpForNextLevel) — UI 가 구독해 XP 바 갱신.</summary>
    public event Action<int, int> OnXpChanged;

    /// <summary>(newLevel) — UI 가 구독해 레벨업 옵션 표시 트리거.</summary>
    public event Action<int> OnLevelUp;

    /// <summary>(learningKey) — 새 키워드 학습 UI/피드백용 이벤트.</summary>
    public event Action<string> OnSpellLearned;

    private void OnEnable()
    {
        // 본인(IsMine) 화면에만 XP 바 / 레벨 UI 생성
        if (photonView != null && photonView.IsMine && _uiInstance == null)
        {
            _uiInstance = PlayerLevelUI.CreateForLocalPlayer();
            _uiInstance.Bind(this);

            // 레벨업 옵션 UI (3개 카드 + 5초 타이머)
            _optionUIInstance = LevelUpOptionUI.CreateForLocalPlayer();
            _optionUIInstance.Bind(this);

            // 시작 마법 선택 모달 — 사용자가 고르면 자체 Destroy. 고르지 않으면 기본 Fire 유지.
            _starterSpellUI = StartingSpellSelectUI.CreateForLocalPlayer();
            _starterSpellUI.Bind(this);

            // TAB 홀드 상태 패널 — 선택 스킬 / 강화 / 현재 스펙 표시.
            _tabStatusUI = TabStatusUI.CreateForLocalPlayer();
            _tabStatusUI.Bind(this, GetComponent<PlayerHealth>(), GetComponent<PlayerMana>());
        }
    }

    private void Awake()
    {
        _currentLevel = startingLevel;
        _currentXp = 0;
    }

    private void Start()
    {
        // UI 바인딩이 OnEnable 이후 일어나도 초기 값을 받을 수 있도록 한 프레임 후 발사
        OnXpChanged?.Invoke(_currentXp, XpForNextLevel);
    }

    /// <summary>
    /// XP 추가 요청. 누구나 호출 가능 (예: ManaCrystal 픽업 시).
    /// 내부에서 RPC 로 모든 클라이언트에 전파 → 본인 화면에서도 RPC_AddXp 가 호출되어
    /// 일관된 상태 유지.
    /// </summary>
    public void RequestAddXp(int amount)
    {
        if (amount <= 0) return;
        photonView.RPC(nameof(RPC_AddXp), RpcTarget.All, amount);
    }

    [PunRPC]
    private void RPC_AddXp(int amount)
    {
        _currentXp += amount;
        if (verbose) Debug.Log($"[PlayerLevel] +{amount} XP → Lv{_currentLevel} ({_currentXp}/{XpForNextLevel})");

        // 레벨업 처리 (한 번에 여러 레벨 가능)
        while (_currentXp >= XpForNextLevel)
        {
            _currentXp -= XpForNextLevel;
            _currentLevel++;
            if (verbose) Debug.Log($"[PlayerLevel] 레벨업! → Lv{_currentLevel}");

            // OnLevelUp 은 본인 화면에서만 실제 옵션 UI 띄움 (LevelUpOptionUI 가 IsMine 체크)
            OnLevelUp?.Invoke(_currentLevel);
        }

        OnXpChanged?.Invoke(_currentXp, XpForNextLevel);
    }

    /// <summary>
    /// 레벨업 옵션 선택 결과 적용. 본인이 선택 → 모든 클라이언트로 RPC.
    /// LevelUpOption 은 enum 으로 정의되어 있지 않고 string 으로 받아서 확장성 유지.
    /// </summary>
    public void RequestApplyOption(string optionId)
    {
        photonView.RPC(nameof(RPC_ApplyOption), RpcTarget.All, optionId);
    }

    [PunRPC]
    private void RPC_ApplyOption(string optionId)
    {
        if (TryApplyLearnSpellOption(optionId)) return;

        switch (optionId)
        {
            case "damage":
                _bonusDamage += 5;
                break;
            case "speed":
                _speedMultiplier += 0.2f;
                break;
            case "mana":
                _manaCostReduction += 3;
                break;
            case "range":
                _rangeMultiplier += 0.3f;
                break;
            case "size":
                _sizeMultiplier += 0.3f;
                break;
            case "enhanced_keyword":
                _hasEnhancedKeyword = true;
                break;
            case "area_effect":
                _hasAreaEffectUpgrade = true;
                break;
            case "triple_shot":
                _hasTripleShotUpgrade = true;
                break;
            case "frost_stacking_slow":
                _hasFrostStackingSlowUpgrade = true;
                break;
            default:
                Debug.LogWarning($"[PlayerLevel] 알 수 없는 옵션: '{optionId}' — 무시");
                return;
        }
        if (verbose) Debug.Log($"[PlayerLevel] 옵션 적용: {optionId}");
    }

    /// <summary>SpellEntry 가 현재 플레이어에게 매칭/시전 가능한지 판단한다.</summary>
    public bool CanCastSpell(SpellEntry entry)
    {
        if (entry == null) return false;
        if (entry.requiresEnhancedKeyword && !_hasEnhancedKeyword) return false;
        if (entry.restrictedToStartingElement && entry.requiredStartingElement != _startingElement) return false;
        if (entry.learnedByDefault) return true;
        return HasLearnedSpellKey(entry.LearningKey);
    }

    /// <summary>learningKey 를 이미 배웠는지 반환. LevelUpOptionUI 의 중복 옵션 제거에도 사용.</summary>
    public bool HasLearnedSpellKey(string learningKey)
    {
        var normalized = SpellDatabase.NormalizeKeyword(learningKey);
        return !string.IsNullOrEmpty(normalized) && _learnedSpellKeys.Contains(normalized);
    }

    private bool TryApplyLearnSpellOption(string optionId)
    {
        const string prefix = "learn:";
        if (string.IsNullOrEmpty(optionId) || !optionId.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        var learningKey = optionId.Substring(prefix.Length);
        LearnSpellLocal(learningKey);
        if (verbose) Debug.Log($"[PlayerLevel] 새 키워드 학습: {learningKey}");
        return true;
    }

    private void LearnSpellLocal(string learningKey)
    {
        var normalized = SpellDatabase.NormalizeKeyword(learningKey);
        if (string.IsNullOrEmpty(normalized)) return;
        if (!_learnedSpellKeys.Add(normalized)) return;
        OnSpellLearned?.Invoke(normalized);
    }

    /// <summary>
    /// 시작 마법 설정. GameManager / StartingSpellSelectUI 에서 호출.
    /// 모든 클라이언트에 동기화 — LevelUpOptionUI 가 이 값을 보고 옵션 풀을 선택.
    /// </summary>
    public void RequestSetStartingElement(ESpellElement element)
    {
        photonView.RPC(nameof(RPC_SetStartingElement), RpcTarget.All, (int)element);
    }

    [PunRPC]
    private void RPC_SetStartingElement(int elementValue)
    {
        _startingElement = (ESpellElement)elementValue;
        _hasSelectedStartingElement = true;
        if (verbose) Debug.Log($"[PlayerLevel] 시작 마법 설정: {_startingElement}");
    }

    /// <summary>
    /// 라운드 재시작 시 호출 — 레벨/XP/모디파이어 모두 초기 상태로 리셋.
    /// StartingElement 는 유지 (첫 라운드에서 고른 마법 그대로).
    /// _uiInstance 등 UI 인스턴스도 그대로 유지 (UI 가 새 XP/레벨 값을 다시 그린다).
    /// GameManager.RestartRound 에서 RPC 로 모든 클라이언트 동기화.
    /// </summary>
    public void ResetForNewRound()
    {
        _currentLevel = startingLevel;
        _currentXp = 0;
        _bonusDamage = 0;
        _speedMultiplier = 1f;
        _manaCostReduction = 0;
        _rangeMultiplier = 1f;
        _sizeMultiplier = 1f;
        _hasEnhancedKeyword = false;
        _hasAreaEffectUpgrade = false;
        _hasTripleShotUpgrade = false;
        _hasFrostStackingSlowUpgrade = false;
        _learnedSpellKeys.Clear();

        // UI 갱신 — XP 바˘ 레벨 표시 재그려지게
        OnXpChanged?.Invoke(_currentXp, XpForNextLevel);
        if (verbose) Debug.Log($"[PlayerLevel] 라운드 재시작 — Lv1/XP0/모디파이어 기본값으로 리셋");
    }

    // ─── 도우미 ───

    /// <summary>레벨 N 에 도달하기 위해 필요한 XP (누적이 아니라 N-1→N 한 번에 필요한 양).</summary>
    public int CalcXpForLevel(int level)
    {
        if (level <= 1) return 0;
        // baseXpForLevel2 * multiplier^(level-2)
        int exp = level - 2;
        return Mathf.RoundToInt(baseXpForLevel2 * Mathf.Pow(xpCurveMultiplier, exp));
    }
}
