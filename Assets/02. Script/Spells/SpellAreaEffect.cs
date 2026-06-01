using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using VoiceSpell;

/// <summary>
/// 화염/빙결 투사체가 적중 지점에 남기는 2m 원형 장판.
/// Owner 클라이언트만 주기적으로 효과를 적용하고, 모든 클라이언트는 같은 프리팹을 시각화한다.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class SpellAreaEffect : MonoBehaviourPun
{
    private enum AreaKind
    {
        Fire,
        Frost,
    }

    [Header("장판")]
    [SerializeField] private AreaKind areaKind = AreaKind.Fire;
    [SerializeField] private float radius = 2f;
    [SerializeField] private float duration = 3f;
    [SerializeField] private float tickInterval = 0.5f;

    [Header("화염")]
    [SerializeField] private int damagePerTick = 2;

    [Header("빙결")]
    [SerializeField] private float slowDuration = 1f;
    [SerializeField] private float slowMultiplier = 0.5f;
    [SerializeField] private float stackingSlowIncrement = 0.1f;
    [SerializeField] private float maxStackingSlowPercent = 0.8f;

    [Header("시각 효과")]
    [SerializeField] private Color fireColor = new Color(1f, 0.25f, 0.05f, 0.32f);
    [SerializeField] private Color frostColor = new Color(0.2f, 0.75f, 1f, 0.32f);

    private readonly Collider[] _hits = new Collider[32];
    private readonly HashSet<int> _affectedThisTick = new HashSet<int>();
    private float _spawnTime;
    private float _nextTickTime;
    private int _casterViewId = -1;
    private int _casterActorNumber = -1;
    private string _keyword;

    private void Awake()
    {
        _spawnTime = Time.time;
        _nextTickTime = Time.time + tickInterval;

        var data = photonView != null ? photonView.InstantiationData : null;
        if (data != null)
        {
            if (data.Length >= 1 && data[0] is string s) _keyword = s;
            if (data.Length >= 2 && data[1] is int v1) _casterViewId = v1;
            if (data.Length >= 3 && data[2] is int v2) _casterActorNumber = v2;
        }

        ConfigureFromSpellDatabase();
        EnsureVisual();
    }

    private void Update()
    {
        if (photonView.IsMine)
        {
            if (Time.time >= _nextTickTime)
            {
                _nextTickTime = Time.time + tickInterval;
                ApplyTick();
            }

            if (Time.time - _spawnTime >= duration)
                PhotonNetwork.Destroy(gameObject);
        }
    }

    private void ConfigureFromSpellDatabase()
    {
        if (string.IsNullOrEmpty(_keyword)) return;

        var db = SpellDatabase.GetRuntime();
        var entry = db != null ? db.FindByKeyword(_keyword) : null;
        if (entry == null) return;

        if (entry.effectDuration > 0.1f) duration = entry.effectDuration;

        if (areaKind == AreaKind.Fire)
        {
            damagePerTick = Mathf.Max(1, damagePerTick);
        }
        else
        {
            damagePerTick = Mathf.Max(0, damagePerTick);
        }
    }

    private void ApplyTick()
    {
        _affectedThisTick.Clear();

        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            radius,
            _hits,
            ~0,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            var hit = _hits[i];
            if (hit == null) continue;

            var pv = hit.GetComponentInParent<PhotonView>();
            if (pv != null)
            {
                if (pv.ViewID == _casterViewId) continue;
                if (!_affectedThisTick.Add(pv.ViewID)) continue;
            }

            if (areaKind == AreaKind.Fire)
            {
                var damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable != null && !damageable.IsDead)
                    damageable.RequestDamage(damagePerTick, _casterActorNumber);
            }
            else
            {
                var damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable != null && !damageable.IsDead && damagePerTick > 0)
                    damageable.RequestDamage(damagePerTick, _casterActorNumber);

                var controller = hit.GetComponentInParent<PlayerController>();
                if (controller != null)
                    ApplyFrostSlow(controller);
            }
        }
    }

    private void ApplyFrostSlow(PlayerController target)
    {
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

    private void EnsureVisual()
    {
        transform.localScale = Vector3.one;

        var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = "AreaVisual";
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        visual.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);

        var collider = visual.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        var renderer = visual.GetComponent<Renderer>();
        if (renderer == null) return;

        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        var material = new Material(shader);

        var color = areaKind == AreaKind.Fire ? fireColor : frostColor;
        material.color = color;
        material.SetColor("_BaseColor", color);
        renderer.material = material;
    }
}
