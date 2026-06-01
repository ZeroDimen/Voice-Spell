using System.Collections;
using System.Linq;
using Photon.Pun;
using UnityEngine;
using VoiceSpell;

/// <summary>
/// 번개 주문. 투사체가 아니라 시전 즉시 직선 레이저를 쏘는 히트스캔 주문이다.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class LightningSpell : MonoBehaviourPun
{
    [Header("히트스캔")]
    [SerializeField] private float maxDistance = 35f;
    [SerializeField] private int damage = 12;
    [SerializeField] private float visualDuration = 0.12f;
    [SerializeField] private float beamWidth = 0.08f;

    [Header("레이어")]
    [SerializeField] private LayerMask hitMask = ~0;

    private int _casterViewId = -1;
    private int _casterActorNumber = -1;
    private string _keyword;
    private SpellEntry _entry;
    private LineRenderer _line;

    private void Awake()
    {
        var data = photonView != null ? photonView.InstantiationData : null;
        if (data != null)
        {
            if (data.Length >= 1 && data[0] is string s) _keyword = s;
            if (data.Length >= 2 && data[1] is int v1) _casterViewId = v1;
            if (data.Length >= 3 && data[2] is int v2) _casterActorNumber = v2;
        }

        ConfigureFromSpellDatabase();
        EnsureLineRenderer();
    }

    private void Start()
    {
        if (!photonView.IsMine) return;

        var start = transform.position;
        var end = ResolveHit(start, transform.forward);
        photonView.RPC(nameof(RPC_ShowBeam), RpcTarget.All, start, end);
        StartCoroutine(DestroyAfterVisual());
    }

    private void ConfigureFromSpellDatabase()
    {
        if (string.IsNullOrEmpty(_keyword)) return;

        var db = SpellDatabase.GetRuntime();
        _entry = db != null ? db.FindByKeyword(_keyword) : null;
        if (_entry == null) return;

        damage = _entry.damage;
        maxDistance = Mathf.Max(maxDistance, _entry.projectileSpeed);

        if (_casterViewId <= 0) return;

        var casterView = PhotonView.Find(_casterViewId);
        if (casterView == null) return;

        var casterLevel = casterView.GetComponent<PlayerLevel>();
        if (casterLevel == null) return;

        damage += casterLevel.BonusDamage;
        damage = Mathf.RoundToInt(damage * casterLevel.LevelDamageMultiplier);
        maxDistance *= casterLevel.RangeMultiplier;
    }

    private Vector3 ResolveHit(Vector3 start, Vector3 direction)
    {
        var end = start + direction * maxDistance;
        var hits = Physics.RaycastAll(start, direction, maxDistance, hitMask, QueryTriggerInteraction.Collide)
            .OrderBy(hit => hit.distance);

        foreach (var hit in hits)
        {
            var hitTransform = hit.collider.transform;
            var hitPv = hit.collider.GetComponentInParent<PhotonView>();

            if (hitPv != null && hitPv.ViewID == _casterViewId) continue;
            if (hit.collider.GetComponentInParent<Fireball>() != null) continue;
            if (hit.collider.GetComponentInParent<FrostBolt>() != null) continue;
            if (hit.collider.GetComponentInParent<LightningSpell>() != null) continue;
            if (hitTransform.IsChildOf(transform)) continue;

            var shield = hit.collider.GetComponentInParent<ShieldSpell>();
            if (shield != null && shield.TryBlockSpell(_casterViewId))
                return hit.point;

            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null && !damageable.IsDead)
                damageable.RequestDamage(damage, _casterActorNumber);

            return hit.point;
        }

        return end;
    }

    [PunRPC]
    private void RPC_ShowBeam(Vector3 start, Vector3 end)
    {
        EnsureLineRenderer();
        _line.SetPosition(0, start);
        _line.SetPosition(1, end);
    }

    private void EnsureLineRenderer()
    {
        if (_line != null) return;

        _line = GetComponent<LineRenderer>();
        if (_line == null) _line = gameObject.AddComponent<LineRenderer>();

        _line.positionCount = 2;
        _line.useWorldSpace = true;
        _line.startWidth = beamWidth;
        _line.endWidth = beamWidth;

        var material = new Material(Shader.Find("Sprites/Default"));
        material.color = new Color(0.45f, 0.9f, 1f, 1f);
        _line.material = material;
        _line.startColor = new Color(0.6f, 0.95f, 1f, 1f);
        _line.endColor = new Color(0.15f, 0.55f, 1f, 0.6f);
    }

    private IEnumerator DestroyAfterVisual()
    {
        yield return new WaitForSeconds(visualDuration);
        PhotonNetwork.Destroy(gameObject);
    }
}
