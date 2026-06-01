using Photon.Pun;
using UnityEngine;

/// <summary>
/// 치유 주문(즉시 시전형). InstantiationData 로 keyword + casterViewID 를 받음.
/// IsMine 인스턴스가 시전자 PhotonView 에 RPC_Heal 을 RpcTarget.All 로 호출.
/// 종료 시 SFX 도 모든 클라이언트에 동기화 재생.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class HealSpell : MonoBehaviourPun
{
    [SerializeField] private int healAmount = 30;
    [SerializeField] private float duration = 0.8f;

    private int _casterViewId = -1;
    private float _spawnTime;
    private SpellEntry _entry;
    private string _keyword;
    private bool _appliedHeal;

    private void Awake()
    {
        _spawnTime = Time.time;

        var data = photonView != null ? photonView.InstantiationData : null;
        if (data != null)
        {
            if (data.Length >= 1 && data[0] is string s) _keyword = s;
            if (data.Length >= 2 && data[1] is int v1) _casterViewId = v1;
        }

        if (!string.IsNullOrEmpty(_keyword))
        {
            var db = SpellDatabase.GetRuntime();
            _entry = db != null ? db.FindByKeyword(_keyword) : null;
            if (_entry != null)
            {
                healAmount = _entry.healAmount;
                duration   = _entry.effectDuration > 0.1f ? _entry.effectDuration : 0.8f;
            }
        }
    }

    private void Start()
    {
        if (!photonView.IsMine) return;
        if (_appliedHeal) return;

        var casterView = PhotonView.Find(_casterViewId);
        if (casterView != null)
        {
            casterView.RPC("RPC_Heal", RpcTarget.All, healAmount);

            // 치유 SFX 도 RPC 로 동기화 (위치는 시전자 본인 위치)
            var sfx = casterView.GetComponent<SfxBroadcaster>();
            if (sfx != null && !string.IsNullOrEmpty(_keyword) && _entry != null && _entry.impactSfx != null)
                sfx.PlayImpactSfxAt(_keyword, casterView.transform.position);
        }

        _appliedHeal = true;
    }

    public void SetCaster(int casterPhotonViewId, int casterActorNumber)
    {
        _casterViewId = casterPhotonViewId;
    }

    private void Update()
    {
        if (!photonView.IsMine) return;
        if (Time.time - _spawnTime >= duration)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }
}
