using System;
using Photon.Pun;
using UnityEngine;
using VoiceSpell;

/// <summary>
/// 플레이어 체력 관리 + 데미지/회복 RPC.
/// 모든 클라이언트가 동일한 HP 상태를 갖도록 RpcTarget.All 로 변경을 브로드캐스트.
///
/// IDamageable 구현 — 발사체(Fireball 등)는 PlayerHealth/Slime/그 외 적 구분 없이
/// IDamageable.RequestDamage 만 호출하면 된다.
///
/// UI: 본인(IsMine) 인 경우에만 PlayerHealthUI 를 코드로 생성하고 PlayerMana 와 함께 Bind.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class PlayerHealth : MonoBehaviourPun, IDamageable
{
    [Header("체력")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth = 100;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public bool IsDead => currentHealth <= 0;

    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnDied;
    public event Action OnDamageShieldBlocked;

    private PlayerHealthUI _uiInstance;
    private int _damageShieldBlocks;
    private float _damageShieldExpiresAt;

    private void OnEnable()
    {
        currentHealth = maxHealth;
        _damageShieldBlocks = 0;
        _damageShieldExpiresAt = 0f;

        if (photonView.IsMine && _uiInstance == null)
        {
            _uiInstance = PlayerHealthUI.CreateForLocalPlayer();
            var mana = GetComponent<PlayerMana>();
            _uiInstance.Bind(this, mana);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    [PunRPC]
    public void RPC_TakeDamage(int damage, int attackerActorNumber, PhotonMessageInfo info)
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != Constants.EGameState.InProgress) return;
        if (currentHealth <= 0) return;
        if (TryConsumeDamageShieldBlock())
        {
            Debug.Log($"[PlayerHealth] {photonView.Owner?.NickName} 피해 1회 방어");
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log($"[PlayerHealth] {photonView.Owner?.NickName}({photonView.OwnerActorNr}) " +
                  $"가 {damage} 데미지 → HP {currentHealth}/{maxHealth} (가해자 ActorNr={attackerActorNumber})");

        if (currentHealth <= 0)
        {
            OnDied?.Invoke(attackerActorNumber);
            Debug.Log($"[PlayerHealth] 사망 — GameObject 비활성");
            gameObject.SetActive(false);

            if (PhotonNetwork.IsMasterClient && GameManager.Instance != null)
                GameManager.Instance.NotifyPlayerDied(photonView.OwnerActorNr);
        }
    }

    [PunRPC]
    public void RPC_Heal(int amount)
    {
        if (currentHealth <= 0) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        Debug.Log($"[PlayerHealth] +{amount} 회복 → HP {currentHealth}/{maxHealth}");
    }

    // ─── IDamageable 구현 ───

    /// <summary>
    /// 외부(발사체 등)에서 데미지 요청. hitDirection 은 PlayerHealth 에서는 사용하지 않고 무시.
    /// (플레이어 넉백은 별도 시스템으로 추후 추가 예정)
    /// </summary>
    public void RequestDamage(int damage, int attackerActorNumber, Vector3 hitDirection = default)
    {
        photonView.RPC("RPC_TakeDamage", RpcTarget.All, damage, attackerActorNumber);
    }

    /// <summary>방패 주문 활성화. duration 초 동안 blockCount 회 피해 무효화.</summary>
    public void ActivateDamageShield(float duration, int blockCount)
    {
        if (duration <= 0f || blockCount <= 0) return;
        _damageShieldBlocks = Mathf.Max(_damageShieldBlocks, blockCount);
        _damageShieldExpiresAt = Mathf.Max(_damageShieldExpiresAt, Time.time + duration);
        Debug.Log($"[PlayerHealth] 피해 방어 활성화: {_damageShieldBlocks}회 / {duration:0.0}s");
    }

    public bool TryConsumeDamageShieldBlock()
    {
        if (_damageShieldBlocks <= 0) return false;
        if (Time.time > _damageShieldExpiresAt) { _damageShieldBlocks = 0; return false; }
        _damageShieldBlocks--;
        OnDamageShieldBlocked?.Invoke();
        return true;
    }

    PhotonView IDamageable.PhotonView => photonView;
}
