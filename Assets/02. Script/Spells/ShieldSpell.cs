using Photon.Pun;
using UnityEngine;

/// <summary>
/// 방패 주문. 5초 동안 시전자를 따라다니며 피해를 1회 막는다.
/// 종료 SFX 는 caster 의 SfxBroadcaster RPC 로 동기화 재생.
/// </summary>
[RequireComponent(typeof(PhotonView))]
[RequireComponent(typeof(SphereCollider))]
public class ShieldSpell : MonoBehaviourPun
{
    [SerializeField] private float duration = 5f;
    [SerializeField] private int blockCount = 1;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 1f, 0f);

    private Transform _caster;
    private PlayerHealth _casterHealth;
    private float _spawnTime;
    private int _casterViewId = -1;
    private SpellEntry _entry;
    private string _keyword;
    private bool _isDestroyingAfterBlock;

    public int OwnerCasterViewId => _casterViewId;

    private void Awake()
    {
        _spawnTime = Time.time;

        var data = photonView != null ? photonView.InstantiationData : null;
        if (data != null)
        {
            if (data.Length >= 1 && data[0] is string s) _keyword = s;
            if (data.Length >= 2 && data[1] is int v1) _casterViewId = v1;
        }

        var casterView = _casterViewId >= 0 ? PhotonView.Find(_casterViewId) : null;
        if (casterView != null)
        {
            _caster = casterView.transform;
            _casterHealth = casterView.GetComponent<PlayerHealth>();
        }

        if (!string.IsNullOrEmpty(_keyword))
        {
            var db = SpellDatabase.GetRuntime();
            _entry = db != null ? db.FindByKeyword(_keyword) : null;
            if (_entry != null)
            {
                duration = _entry.effectDuration > 0.1f ? _entry.effectDuration : 4f;
            }
        }

        if (_casterHealth != null)
        {
            _casterHealth.ActivateDamageShield(duration, blockCount);
            _casterHealth.OnDamageShieldBlocked += HandleDamageShieldBlocked;
        }
    }

    private void OnDestroy()
    {
        if (_casterHealth != null)
            _casterHealth.OnDamageShieldBlocked -= HandleDamageShieldBlocked;
    }

    public void SetCaster(int casterPhotonViewId, int casterActorNumber)
    {
        _casterViewId = casterPhotonViewId;
        var v = PhotonView.Find(casterPhotonViewId);
        if (v != null)
        {
            _caster = v.transform;
            _casterHealth = v.GetComponent<PlayerHealth>();
        }
    }

    private void LateUpdate()
    {
        if (_caster != null)
        {
            transform.position = _caster.position + followOffset;
        }

        if (photonView.IsMine && Time.time - _spawnTime >= duration)
        {
            BroadcastImpactSfx(transform.position);
            PhotonNetwork.Destroy(gameObject);
        }
    }

    public bool TryBlockSpell(int attackerCasterViewId)
    {
        if (_casterViewId == attackerCasterViewId) return false;
        if (_casterHealth == null) return false;
        bool blocked = _casterHealth.TryConsumeDamageShieldBlock();
        if (blocked) RequestDestroyAfterBlock();
        return blocked;
    }

    private void HandleDamageShieldBlocked()
    {
        if (photonView.IsMine)
            RequestDestroyAfterBlock();
    }

    private void RequestDestroyAfterBlock()
    {
        if (_isDestroyingAfterBlock) return;
        _isDestroyingAfterBlock = true;
        photonView.RPC(nameof(RPC_DestroyAfterBlock), RpcTarget.All);
    }

    [PunRPC]
    private void RPC_DestroyAfterBlock()
    {
        _isDestroyingAfterBlock = true;

        if (!photonView.IsMine) return;

        BroadcastImpactSfx(transform.position);
        PhotonNetwork.Destroy(gameObject);
    }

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

        AudioSource.PlayClipAtPoint(_entry.impactSfx, pos, _entry.sfxVolume);
    }
}
