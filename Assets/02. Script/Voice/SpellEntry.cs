using UnityEngine;

/// <summary>
/// 음성 주문 한 개 항목.
/// 디자이너가 인스펙터에서 각 주문의 매칭/효과/마나/SFX 를 모두 여기서 조정한다.
/// 발사체/즉시시전형 모두 공통 필드로 다루되, 사용 안 하는 필드는 무시된다.
/// </summary>
[System.Serializable]
public class SpellEntry
{
    [Header("활성화")]
    [Tooltip("false 로 설정하면 이 주문이 STT 매칭에서 완전히 제외됩니다 (v1 미사용 스킬 비활성화 등).")]
    public bool isEnabled = true;
    
    [Header("매칭")]
    [Tooltip("음성으로 발화할 한국어 키워드 (예: 화염구, 치유, 방패, 번개)")]
    public string keyword = "화염구";

    [Tooltip("Resources 폴더 안에 들어 있는 프리팹 이름 (확장자 제외)")]
    public string prefabName = "Fireball";

    [Tooltip("이 주문에만 다른 자모 거리 허용치를 쓰고 싶을 때 0 이상으로 설정. " +
             "0 이면 VoiceSpellCaster 의 기본값을 사용한다.")]
    [Range(0, 5)] public int matchMaxDistanceOverride = 0;

    [Header("스폰 방식")]
    [Tooltip("true 면 카메라 정면으로 발사되는 발사체. false 면 시전자 위치에 즉시 스폰.")]
    public bool isProjectile = true;

    [Tooltip("true 면 PlayerLevel.HasEnhancedKeyword == true 인 시전자만 이 주문 사용 가능. " +
             "강화 키워드(예: \"전부 불타라\")에 체크하면, 그 옵션을 아직 안 얻은 플레이어가 외쳐도 매칭 안 됨.")]
    public bool requiresEnhancedKeyword = false;

    [Header("시작 마법 제한")]
    [Tooltip("true 면 라운드 시작 시 고른 시작 마법 계열과 같을 때만 사용 가능.")]
    public bool restrictedToStartingElement = false;

    [Tooltip("restrictedToStartingElement 가 true 일 때 필요한 시작 마법 계열.")]
    public Constants.ESpellElement requiredStartingElement = Constants.ESpellElement.Fire;

    [Header("학습")]
    [Tooltip("true 면 라운드 시작부터 사용 가능. false 면 PlayerLevel 이 learningKey 를 배워야 매칭/시전 가능.")]
    public bool learnedByDefault = true;

    [Tooltip("레벨업 옵션 learn:<키> 와 연결되는 학습 ID. 비워두면 keyword 를 그대로 사용한다.")]
    public string learningKey = "";

    /// <summary>PlayerLevel 이 학습 여부를 추적할 때 쓰는 키. 비어 있으면 keyword 사용.</summary>
    public string LearningKey => string.IsNullOrEmpty(learningKey) ? keyword : learningKey;

    [Header("리소스 비용")]
    [Tooltip("이 주문 시전에 필요한 마나량")]
    [Min(0)] public int manaCost = 20;

    [Header("게임플레이 수치")]
    [Tooltip("[발사체 전용] 적중 시 가하는 데미지")]
    [Min(0)] public int damage = 25;

    [Tooltip("[발사체 전용] 직선 비행 속도 (m/s)")]
    [Min(0f)] public float projectileSpeed = 20f;

    [Tooltip("[발사체 전용] 자동 소멸까지 시간(초)")]
    [Min(0.1f)] public float projectileLifetime = 5f;

    [Tooltip("[치유 전용] 시전 시 회복량")]
    [Min(0)] public int healAmount = 30;

    [Tooltip("[방패 전용] 효과 지속 시간(초)")]
    [Min(0.1f)] public float effectDuration = 4f;

    [Header("효과음 (선택)")]
    [Tooltip("시전 순간 재생되는 SFX (시전자 위치)")]
    public AudioClip castSfx;

    [Tooltip("발사체가 충돌했을 때 또는 즉시시전형이 종료될 때 재생되는 SFX")]
    public AudioClip impactSfx;

    [Tooltip("SFX 볼륨 (0~1)")]
    [Range(0f, 1f)] public float sfxVolume = 1f;
}
