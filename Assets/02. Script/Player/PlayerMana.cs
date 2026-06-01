using System;
using Photon.Pun;
using UnityEngine;

/// <summary>
/// 플레이어 마나 관리.
/// - 기본값 100 / 100
/// - 회복 속도: 초당 5  (0.5초 간격으로 +2.5 씩 증가하여 평균 초당 5 = 사용자 요청)
/// - 시전 시 TrySpend(cost) 로 차감. 부족하면 false 반환.
/// - 본인 클라이언트(IsMine)만 마나를 시뮬레이션. RPC 동기화는 안 한다 (시각/UI 는 본인만 봄).
///
/// 사용 흐름:
/// 1) Player 프리팹에 PhotonView, PlayerHealth 와 함께 부착
/// 2) PlayerHealth.OnEnable 가 본인 한정으로 PlayerHealthUI 를 만들 때 PlayerMana 도 같이 바인딩
/// 3) VoiceSpellCaster 가 시전 직전 TrySpend(entry.manaCost) 호출
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class PlayerMana : MonoBehaviourPun
{
    [Header("마나")]
    [SerializeField] private int maxMana = 100;
    [SerializeField] private float currentMana = 100f;

    [Header("회복")]
    [Tooltip("초당 회복량 (예: 5 → 1초마다 5 회복)")]
    [SerializeField] private float regenPerSecond = 10f;

    [Tooltip("회복이 적용되는 간격(초). 0.5 → 0.5초마다 regenPerSecond * 0.5 만큼 가산")]
    [SerializeField] private float regenInterval = 0.5f;

    public int MaxMana => maxMana;
    public int CurrentMana => Mathf.FloorToInt(currentMana);
    public bool HasEnough(int cost) => CurrentMana >= cost;

    /// <summary>(current, max) 가 변할 때마다 호출.</summary>
    public event Action<int, int> OnManaChanged;

    private float _regenTimer;

    private void OnEnable()
    {
        currentMana = maxMana;
        _regenTimer = 0f;
        OnManaChanged?.Invoke(CurrentMana, maxMana);
    }

    private void Update()
    {
        if (!photonView.IsMine) return;
        if (currentMana >= maxMana) return;

        _regenTimer += Time.deltaTime;
        if (_regenTimer >= regenInterval)
        {
            int prev = CurrentMana;

            // 0.5초 동안 쌓은 정확한 양을 반영 (deltaTime 정확도 보존)
            currentMana = Mathf.Min(maxMana, currentMana + regenPerSecond * _regenTimer);
            _regenTimer = 0f;

            if (CurrentMana != prev)
                OnManaChanged?.Invoke(CurrentMana, maxMana);
        }
    }

    /// <summary>
    /// 시도하여 충분하면 차감하고 true. 부족하면 false.
    /// 본인(IsMine)만 호출 의미가 있다 (UI 는 본인 것만 표시).
    /// </summary>
    public bool TrySpend(int cost)
    {
        if (cost <= 0) return true;
        if (CurrentMana < cost) return false;
        currentMana = Mathf.Max(0f, currentMana - cost);
        OnManaChanged?.Invoke(CurrentMana, maxMana);
        return true;
    }
}
