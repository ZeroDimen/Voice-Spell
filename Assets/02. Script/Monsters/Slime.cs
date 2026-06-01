using System;
using Photon.Pun;
using UnityEngine;
using VoiceSpell;
using static Constants;

/// <summary>
/// 슬라임 몬스터 — v1 데모 기본 잡몹.
///
/// GAME_DESIGN.md §6.4:
/// - 일반 슬라임 HP 15, 접촉 데미지 5, 이동속도 50%
/// - 사망 시 넉백 후 0.5초 뒤 소멸
/// - 사망 시 50% 확률 마나 크리스탈 1개 드롭
///
/// 마마 슬라임 (InstantiationData[6] == 1.0f):
/// - HP 2배 (30), 스케일 1.8배, 보라색
/// - 사망 시 크리스탈 3개 확정 드롭 (3배 XP)
///
/// InstantiationData 포맷:
/// [0~2] colorR/G/B  [3~4] homeX/Z  [5] homeRadius  [6] isMama (0=일반, 1=마마)
/// </summary>
[RequireComponent(typeof(PhotonView))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class Slime : MonoBehaviourPun, IDamageable
{
    // ─── 기본 스탯 ───
    [Header("스탯")]
    [SerializeField] private int maxHealth = 15;
    [SerializeField] private int contactDamage = 5;
    [SerializeField] private float contactDamageCooldown = 1f;
    [SerializeField] private float contactDamageRange = 1.2f;

    // ─── 마마 슬라임 배율 ───
    [Header("마마 슬라임 배율")]
    [Tooltip("마마 슬라임의 HP 배율 (기본 2배)")]
    [SerializeField] private float mamaHealthMultiplier = 2f;
    [Tooltip("마마 슬라임의 스케일 배율 (기본 1.8배)")]
    [SerializeField] private float mamaScaleMultiplier = 1.8f;
    [Tooltip("마마 슬라임의 크리스탈 드롭 개수")]
    [SerializeField] private int mamaCrystalCount = 3;

    // ─── 이동 ───
    [Header("이동")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float retargetInterval = 0.25f;
    [SerializeField] private float aggroRange = 25f;

    // ─── 점프 공격 ───
    [Header("점프 공격")]
    [SerializeField] private float jumpAttackRange = 3.5f;
    [SerializeField] private float jumpAttackCooldown = 2.5f;
    [SerializeField] private float jumpAttackVerticalSpeed = 5f;
    [SerializeField] private float jumpAttackHorizontalSpeed = 4f;
    [SerializeField] private float jumpAttackAirTime = 1f;

    // ─── 사망 넉백 ───
    [Header("사망 넉백")]
    [SerializeField] private float deathKnockbackSpeed = 8f;
    [SerializeField] private float deathKnockbackUpSpeed = 4f;
    [SerializeField] private float deathDelay = 0.5f;

    // ─── 드롭 ───
    [Header("드롭")]
    [Range(0f, 1f)]
    [SerializeField] private float crystalDropChance = 0.7f;
    [SerializeField] private int crystalDropCount = 1;
    [SerializeField] private string crystalPrefabName = "ManaCrystal";

    // ─── 프로퍼티 ───
    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= 0;
    public bool IsMama { get; private set; }
    public Vector3 HomePosition => _homePosition;

    public event Action<int, int> OnHealthChanged;

    // ─── 내부 상태 ───
    private Rigidbody _rb;
    private Transform _target;
    private float _retargetTimer;
    private float _lastContactDamageTime;
    private int _lastContactTargetViewId = -1;
    private Vector3 _homePosition;
    private float _homeRadius;
    private Vector3 _patrolWaypoint;
    private float _patrolWaypointTimer;
    private float _nextJumpAttackTime;
    private float _jumpAttackEndTime;
    private bool _isDying;

    private const float PatrolWaypointInterval = 3f;
    private const float PatrolSpeedMultiplier = 0.5f;
    private const float PatrolWaypointRadius = 4f;

    // ─── 마마 슬라임 보라색 ───
    private static readonly Color MamaColor = new Color(0.55f, 0.15f, 0.78f, 1f);

    // ─────────────────────────────────────────
    //  초기화
    // ─────────────────────────────────────────
    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity = true;
        _rb.constraints = RigidbodyConstraints.FreezeRotation;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        var data = photonView != null ? photonView.InstantiationData : null;
        if (data != null && data.Length >= 6)
        {
            float r = ToFloat(data[0]);
            float g = ToFloat(data[1]);
            float b = ToFloat(data[2]);
            _homePosition = new Vector3(ToFloat(data[3]), 0f, ToFloat(data[4]));
            _homeRadius   = ToFloat(data[5]);

            // [6] isMama 플래그
            bool isMama = data.Length >= 7 && ToFloat(data[6]) >= 0.5f;
            ApplyVariant(isMama, new Color(r, g, b, 1f));
        }
    }

    /// <summary>일반/마마 슬라임 분기 적용 — Awake 에서 1회 호출.</summary>
    private void ApplyVariant(bool isMama, Color baseColor)
    {
        IsMama = isMama;

        if (isMama)
        {
            // ── 스탯 배율 ──
            maxHealth        = Mathf.RoundToInt(maxHealth * mamaHealthMultiplier);
            crystalDropChance = 1f;                  // 확정 드롭
            crystalDropCount  = mamaCrystalCount;    // 3개

            // ── 스케일 ──
            transform.localScale = Vector3.one * mamaScaleMultiplier;

            // ── 보라색 ──
            ApplyColorToRenderers(MamaColor);

            Debug.Log("[Slime] 마마 슬라임 생성 — HP=" + maxHealth + ", Scale=" + mamaScaleMultiplier);
        }
        else
        {
            ApplyColorToRenderers(baseColor);
        }
    }

    private void OnEnable()
    {
        CurrentHealth = maxHealth;
        _isDying = false;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    // ─────────────────────────────────────────
    //  AI Update
    // ─────────────────────────────────────────
    private void Update()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (IsDead || _isDying) return;

        _retargetTimer -= Time.deltaTime;
        if (_retargetTimer <= 0f)
        {
            _retargetTimer = retargetInterval;
            _target = FindClosestPlayer();
        }

        if (Time.time < _jumpAttackEndTime) return;

        if (_target != null)
        {
            float sqrToTarget = (_target.position - transform.position).sqrMagnitude;
            bool inJumpRange  = sqrToTarget <= jumpAttackRange * jumpAttackRange;
            bool offCooldown  = Time.time >= _nextJumpAttackTime;

            if (inJumpRange && offCooldown && IsGrounded())
                DoJumpAttack();
            else
            {
                ChaseTarget();
                TryContactDamage();
            }
        }
        else if (_homeRadius > 0f)
        {
            Patrol();
        }
    }

    // ─────────────────────────────────────────
    //  IDamageable
    // ─────────────────────────────────────────
    public void RequestDamage(int damage, int attackerActorNumber, Vector3 hitDirection = default)
    {
        photonView.RPC(nameof(RPC_TakeDamage), RpcTarget.All,
            damage, attackerActorNumber, hitDirection.x, hitDirection.z);
    }

    PhotonView IDamageable.PhotonView => photonView;

    [PunRPC]
    public void RPC_TakeDamage(int damage, int attackerActorNumber,
        float hitDirX, float hitDirZ, PhotonMessageInfo info)
    {
        if (IsDead || _isDying) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0)
            photonView.RPC(nameof(RPC_DeathKnockback), RpcTarget.All, hitDirX, hitDirZ);
    }

    // ─────────────────────────────────────────
    //  사망 넉백 RPC
    // ─────────────────────────────────────────
    [PunRPC]
    private void RPC_DeathKnockback(float hitDirX, float hitDirZ)
    {
        _isDying = true;

        var hitDir = new Vector3(hitDirX, 0f, hitDirZ);
        if (hitDir.sqrMagnitude < 0.001f) hitDir = -transform.forward;
        hitDir.Normalize();

        var knockback = -hitDir * deathKnockbackSpeed;
        knockback.y = deathKnockbackUpSpeed;
        if (_rb != null) _rb.linearVelocity = knockback;

        Debug.Log($"[Slime{(IsMama ? " (마마)" : "")}] 사망 넉백");

        if (PhotonNetwork.IsMasterClient)
        {
            TryDropCrystals();
            Invoke(nameof(DestroyAfterKnockback), deathDelay);
        }
    }

    private void DestroyAfterKnockback()
    {
        if (gameObject == null || !gameObject.activeInHierarchy) return;
        PhotonNetwork.Destroy(gameObject);
    }

    // ─────────────────────────────────────────
    //  AI 로직
    // ─────────────────────────────────────────
    private Transform FindClosestPlayer()
    {
        var healths = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
        Transform best = null;
        float bestSqr = aggroRange * aggroRange;
        var myPos = transform.position;
        foreach (var h in healths)
        {
            if (h == null || h.IsDead) continue;
            if (_homeRadius > 0f)
            {
                var d2h = (h.transform.position - _homePosition).sqrMagnitude;
                if (d2h > _homeRadius * _homeRadius) continue;
            }
            var d = (h.transform.position - myPos).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = h.transform; }
        }
        return best;
    }

    private void ChaseTarget()
    {
        Vector3 dir;
        if (_homeRadius > 0f)
        {
            float distFromHome = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(_homePosition.x, _homePosition.z));
            dir = distFromHome > _homeRadius
                ? _homePosition - transform.position
                : _target.position - transform.position;
        }
        else
        {
            dir = _target.position - transform.position;
        }

        dir.y = 0f;
        float dist = dir.magnitude;
        if (dist < 0.05f) return;
        dir /= dist;

        var v = _rb.linearVelocity;
        v.x = dir.x * moveSpeed;
        v.z = dir.z * moveSpeed;
        _rb.linearVelocity = v;

        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(dir, Vector3.up), 10f * Time.deltaTime);
    }

    private void Patrol()
    {
        _patrolWaypointTimer -= Time.deltaTime;

        float distFromHome = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(_homePosition.x, _homePosition.z));

        if (_patrolWaypointTimer <= 0f || distFromHome > _homeRadius)
        {
            _patrolWaypointTimer = PatrolWaypointInterval;
            var r = UnityEngine.Random.insideUnitCircle * PatrolWaypointRadius;
            _patrolWaypoint = new Vector3(_homePosition.x + r.x, transform.position.y, _homePosition.z + r.y);
        }

        var dir = _patrolWaypoint - transform.position;
        dir.y = 0f;
        float dist = dir.magnitude;
        if (dist < 0.3f)
        {
            _patrolWaypointTimer = Mathf.Min(_patrolWaypointTimer, 1f);
            var v0 = _rb.linearVelocity;
            v0.x = 0f; v0.z = 0f;
            _rb.linearVelocity = v0;
            return;
        }
        dir /= dist;

        var v = _rb.linearVelocity;
        v.x = dir.x * moveSpeed * PatrolSpeedMultiplier;
        v.z = dir.z * moveSpeed * PatrolSpeedMultiplier;
        _rb.linearVelocity = v;

        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(dir, Vector3.up), 5f * Time.deltaTime);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (IsDead || _isDying) return;

        var other = collision.collider.GetComponentInParent<PlayerHealth>();
        if (other == null || other.IsDead) return;

        var pv = (other as IDamageable).PhotonView;
        if (pv == null) return;

        if (pv.ViewID == _lastContactTargetViewId &&
            Time.time - _lastContactDamageTime < contactDamageCooldown) return;

        _lastContactTargetViewId = pv.ViewID;
        _lastContactDamageTime   = Time.time;
        ((IDamageable)other).RequestDamage(contactDamage, -1);
    }

    private void TryContactDamage()
    {
        if (_target == null) return;
        float sqr = (_target.position - transform.position).sqrMagnitude;
        if (sqr > contactDamageRange * contactDamageRange) return;

        var ph = _target.GetComponent<PlayerHealth>();
        if (ph == null || ph.IsDead) return;

        var pv = (ph as IDamageable).PhotonView;
        if (pv == null) return;

        if (pv.ViewID == _lastContactTargetViewId &&
            Time.time - _lastContactDamageTime < contactDamageCooldown) return;

        _lastContactTargetViewId = pv.ViewID;
        _lastContactDamageTime   = Time.time;
        ((IDamageable)ph).RequestDamage(contactDamage, -1);
    }

    private void DoJumpAttack()
    {
        if (_target == null) return;
        Vector3 toTarget = _target.position - transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;
        if (dist > 0.01f) toTarget /= dist;
        else toTarget = transform.forward;

        var v = _rb.linearVelocity;
        v.x = toTarget.x * jumpAttackHorizontalSpeed;
        v.z = toTarget.z * jumpAttackHorizontalSpeed;
        v.y = jumpAttackVerticalSpeed;
        _rb.linearVelocity = v;

        if (toTarget.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(toTarget, Vector3.up);

        _nextJumpAttackTime = Time.time + jumpAttackCooldown;
        _jumpAttackEndTime  = Time.time + jumpAttackAirTime;
    }

    private bool IsGrounded()
    {
        const float rayLength = 0.6f;
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        return Physics.Raycast(origin, Vector3.down, rayLength, GroundLayerMask,
            QueryTriggerInteraction.Ignore);
    }

    // ─────────────────────────────────────────
    //  드롭
    // ─────────────────────────────────────────

    /// <summary>
    /// 크리스탈 드롭 처리.
    /// - 일반 슬라임: crystalDropChance 확률로 1개
    /// - 마마 슬라임: 100% 확률로 mamaCrystalCount(3)개, 약간 분산해서 스폰
    /// </summary>
    private static bool _crystalMissingLogged;
    private void TryDropCrystals()
    {
        if (string.IsNullOrEmpty(crystalPrefabName)) return;

        // 확률 체크 (마마는 crystalDropChance = 1.0 으로 세팅됨)
        if (UnityEngine.Random.value >= crystalDropChance) return;

        var prefab = Resources.Load<GameObject>(crystalPrefabName);
        if (prefab == null)
        {
            if (!_crystalMissingLogged)
            {
                Debug.LogWarning($"[Slime] Resources/{crystalPrefabName}.prefab 없음");
                _crystalMissingLogged = true;
            }
            return;
        }

        int count = Mathf.Max(1, crystalDropCount);
        for (int i = 0; i < count; i++)
        {
            // 여러 개 드롭 시 위치 약간 분산 (겹치지 않게)
            Vector3 offset = count > 1
                ? new Vector3(
                    UnityEngine.Random.Range(-0.6f, 0.6f),
                    0f,
                    UnityEngine.Random.Range(-0.6f, 0.6f))
                : Vector3.zero;

            PhotonNetwork.Instantiate(crystalPrefabName,
                transform.position + Vector3.up * 0.3f + offset,
                Quaternion.identity);
        }

        if (IsMama)
            Debug.Log($"[Slime] 마마 슬라임 사망 — 크리스탈 {count}개 확정 드롭");
    }

    // ─────────────────────────────────────────
    //  헬퍼
    // ─────────────────────────────────────────
    private static float ToFloat(object o)
    {
        if (o is float f) return f;
        if (o is double d) return (float)d;
        if (o is int i) return i;
        return System.Convert.ToSingle(o);
    }

    private void ApplyColorToRenderers(Color color)
    {
        var renderers = GetComponentsInChildren<MeshRenderer>(true);
        foreach (var rd in renderers)
        {
            if (rd == null) continue;
            var mat = rd.material;
            if (mat == null) continue;
            mat.color = color;
            if (mat.HasProperty("_BaseColor"))  mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", color * (IsMama ? 0.5f : 0.3f));
        }
    }
}
