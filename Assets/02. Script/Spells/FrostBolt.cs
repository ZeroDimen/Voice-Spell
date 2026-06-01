using Photon.Pun;
using UnityEngine;
using VoiceSpell;

/// <summary>
/// 발사체형 얼음 주문 (FrostBolt).
/// Fireball 의 거의 복사본 + 명중 시 PlayerController 에 슬로우 적용.
///
/// SpellDatabase 의 entry 에서 damage / projectileSpeed / projectileLifetime / impactSfx 를 받음.
/// 충돌 SFX 는 caster 의 SfxBroadcaster 를 통해 모든 클라이언트에 RPC 로 동기화 재생.
///
/// InstantiationData 형식: [string keyword, int casterPhotonViewID, int casterActorNumber]
///
/// GAME_DESIGN.md §6.3 사양:
/// - 명중 시 0.5초간 50% 둔화 (PlayerController.RequestApplySlow 호출)
/// - 슬라임에는 슬로우 효과 없음 (PlayerController 컴포넌트 없으니 자연스럽게 무시)
///
/// v2 회고 메모:
/// - Fireball 과 90% 중복. 발사체 3+개 되면 ProjectileSpell base class 추출 권장.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class FrostBolt : MonoBehaviourPun
{
    private const string FrostAreaPrefabName = "FrostArea";

    [Header("기본값 (SpellDatabase 미발견 시 폴백)")]
    [SerializeField] private float speed = 25f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private int damage = 20;

    [Header("슬로우 효과 (FrostBolt 고유)")]
    [Tooltip("명중 시 적용할 슬로우 지속 시간(초)")]
    [SerializeField] private float slowDuration = 0.5f;

    [Tooltip("슬로우 배수 (0.5 = 절반 속도, 1 = 정상, 0 = 완전 정지)")]
    [SerializeField] private float slowMultiplier = 0.5f;

    [Tooltip("빙결 심화 선택 시 피해마다 추가되는 둔화량. 0.1 = 10%")]
    [SerializeField] private float stackingSlowIncrement = 0.1f;

    [Tooltip("빙결 심화 최대 둔화량. 0.8 = 최대 80% 둔화")]
    [SerializeField] private float maxStackingSlowPercent = 0.8f;

    [Tooltip("스폰 후 이 시간 동안 충돌 무시(자기 몸과의 충돌 방지)")]
    [SerializeField] private float ownerIgnoreSeconds = 0.15f;

    private Rigidbody _rb;
    private float _spawnTime;
    private int _casterViewId = -1;
    private int _casterActorNumber = -1;
    private SpellEntry _entry;
    private bool _hasHit;            // 첨 충돌 후 다시 트리거 되는 것을 막아 데미지 이중 적용 방지
    private string _keyword;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _spawnTime = Time.time;

        var data = photonView != null ? photonView.InstantiationData : null;
        if (data != null)
        {
            if (data.Length >= 1 && data[0] is string s) _keyword = s;
            if (data.Length >= 2 && data[1] is int v1) _casterViewId = v1;
            if (data.Length >= 3 && data[2] is int v2) _casterActorNumber = v2;
        }

        if (!string.IsNullOrEmpty(_keyword))
        {
            var db = SpellDatabase.GetRuntime();
            _entry = db != null ? db.FindByKeyword(_keyword) : null;
            if (_entry != null)
            {
                speed    = _entry.projectileSpeed;
                lifetime = _entry.projectileLifetime;
                damage   = _entry.damage;

                // PlayerLevel 모디파이어 적용 — 시전자의 BonusDamage / RangeMultiplier / SizeMultiplier
                // 모든 클라이언트가 같은 PlayerLevel 값을 보므로 결과 일관성 있음
                if (_casterViewId > 0)
                {
                    var casterPV = PhotonView.Find(_casterViewId);
                    if (casterPV != null)
                    {
                        var casterLevel = casterPV.GetComponent<PlayerLevel>();
                        if (casterLevel != null)
                        {
                damage   += casterLevel.BonusDamage;
                damage    = Mathf.RoundToInt(damage * casterLevel.LevelDamageMultiplier);   // 레벨 스케일링
                            lifetime *= casterLevel.RangeMultiplier;
                            transform.localScale *= casterLevel.SizeMultiplier;
                        }
                    }
                }
            }
        }
    }

    private void Start()
    {
        if (_rb != null)
        {
            _rb.useGravity = false;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if (photonView.IsMine)
        {
            if (_rb != null) _rb.linearVelocity = transform.forward * speed;
        }
        else
        {
            if (_rb != null) _rb.isKinematic = true;
        }
    }

    public void SetCaster(int casterPhotonViewId, int casterActorNumber)
    {
        _casterViewId = casterPhotonViewId;
        _casterActorNumber = casterActorNumber;
    }

    private void Update()
    {
        if (!photonView.IsMine) return;
        if (Time.time - _spawnTime >= lifetime)
        {
            BroadcastImpactSfx(transform.position);
            PhotonNetwork.Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other) => TryHit(other);
    private void OnCollisionEnter(Collision collision) => TryHit(collision.collider);

    private void TryHit(Collider other)
    {
        if (!photonView.IsMine) return;
        if (Time.time - _spawnTime < ownerIgnoreSeconds) return;
        if (_hasHit) return;       // 이미 충돌 처리됨 — OnTriggerEnter + OnCollisionEnter 이중 호출 차단
        if (other == null) return;

        // 시전자 본인 무시
        var otherPv = other.GetComponentInParent<PhotonView>();
        if (otherPv != null && _casterViewId >= 0 && otherPv.ViewID == _casterViewId)
            return;

        // 다른 발사체와 충돌 무시 (Fireball / FrostBolt 둘 다)
        if (other.GetComponentInParent<Fireball>() != null) return;
        if (other.GetComponentInParent<FrostBolt>() != null) return;
        if (other.GetComponentInParent<LightningSpell>() != null) return;

        _hasHit = true;

        // 방패가 막아주면 데미지 없이 발사체만 소멸
        var shield = other.GetComponentInParent<ShieldSpell>();
        if (shield != null && shield.TryBlockSpell(_casterViewId))
        {
            BroadcastImpactSfx(transform.position);
            PhotonNetwork.Destroy(gameObject);
            return;
        }

        // IDamageable 이면 데미지 (PlayerHealth, Slime, 향후 보스 등 모두 해당)
        var dmg = other.GetComponentInParent<IDamageable>();
        if (dmg != null && !dmg.IsDead)
        {
            dmg.RequestDamage(damage, _casterActorNumber);

            // FrostBolt 고유 효과: 명중 대상이 PlayerController 면 슬로우 적용 (슬라임은 PlayerController 없으니 이 경로 안 탄)
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc != null) ApplyFrostSlow(pc);
        }

        if (CasterHasAreaEffectUpgrade())
            SpawnAreaEffect(transform.position);

        BroadcastImpactSfx(transform.position);
        PhotonNetwork.Destroy(gameObject);
    }

    private bool CasterHasAreaEffectUpgrade()
    {
        if (_casterViewId <= 0) return false;
        var casterView = PhotonView.Find(_casterViewId);
        if (casterView == null) return false;
        var casterLevel = casterView.GetComponent<PlayerLevel>();
        return casterLevel != null && casterLevel.HasAreaEffectUpgrade;
    }

    private void ApplyFrostSlow(PlayerController target)
    {
        if (target == null) return;

        var casterLevel = GetCasterLevel();
        if (casterLevel != null && casterLevel.HasFrostStackingSlowUpgrade)
        {
            target.RequestApplyStackingSlow(slowDuration, stackingSlowIncrement, maxStackingSlowPercent);
            return;
        }

        target.RequestApplySlow(slowDuration, slowMultiplier);
    }

    private PlayerLevel GetCasterLevel()
    {
        if (_casterViewId <= 0) return null;
        var casterView = PhotonView.Find(_casterViewId);
        return casterView != null ? casterView.GetComponent<PlayerLevel>() : null;
    }

    private void SpawnAreaEffect(Vector3 pos)
    {
        var initData = new object[] { _keyword, _casterViewId, _casterActorNumber };
        PhotonNetwork.Instantiate(FrostAreaPrefabName, pos, Quaternion.identity, 0, initData);
    }

    /// <summary>
    /// 충돌 SFX 를 caster 의 SfxBroadcaster 를 거쳐 RpcTarget.All 로 송출.
    /// caster 가 끊어졌으면 로컬에서만 재생(폴백).
    /// </summary>
    private void BroadcastImpactSfx(Vector3 pos)
    {
        if (_entry == null || _entry.impactSfx == null || string.IsNullOrEmpty(_keyword)) return;

        var casterView = _casterViewId >= 0 ? PhotonView.Find(_casterViewId) : null;
        if (casterView != null)
        {
            var sfx = casterView.GetComponent<SfxBroadcaster>();
            if (sfx != null)
            {
                sfx.PlayImpactSfxAt(_keyword, pos);
                return;
            }
        }

        // 폴백: 본인 화면에서만이라도 재생
        AudioSource.PlayClipAtPoint(_entry.impactSfx, pos, _entry.sfxVolume);
    }
}
