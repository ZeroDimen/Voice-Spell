using Photon.Pun;
using UnityEngine;

/// <summary>
/// 마나 크리스탈 — 슬라임 처치 시 50% 확률로 드롭. 플레이어가 2m 이내 접근하면 자동 픽업.
///
/// GAME_DESIGN.md §6.5 사양:
/// - 줍기 범위 2m 자동 흡수
/// - XP +10
/// - 푸른색 빛나는 작은 큐브, 천천히 회전
///
/// 네트워크 모델 (디자인 결정):
/// - PhotonView 있음 (RPC 위해), 하지만 PhotonTransformView 불필요 (위치 변경 없음).
/// - **MasterClient 가 권위 — race condition 방지**:
///   매 0.1초마다 MasterClient 가 모든 플레이어 거리 계산 → 2m 이내 가장 가까운 플레이어
///   결정 → RPC_PickedBy 로 모든 클라이언트에 알림 → 모든 클라이언트가 같은 PlayerLevel 에
///   AddXp + Destroy.
/// - 단순 OnTriggerEnter 방식이면 두 플레이어 동시 진입 시 양쪽이 픽업하는 race 발생 가능 →
///   현재 방식이 더 안전.
///
/// 주의:
/// - 회전과 픽업 권위 체크는 분리. 회전(시각)은 모든 클라이언트가 매 프레임 자체 처리.
/// - PlayerLevel.RequestAddXp 가 자체 RPC 동기화 → 모든 클라이언트가 같은 XP 본다.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class ManaCrystal : MonoBehaviourPun
{
    [Header("픽업")]
    [Tooltip("픽업 범위(m). 플레이어가 이 거리 안에 들어오면 자동 흡수.")]
    [SerializeField] private float pickupRange = 2f;

    [Tooltip("이 크리스탈이 주는 XP 양")]
    [SerializeField] private int xpAmount = 15;

    [Tooltip("MasterClient 의 거리 점검 주기(초)")]
    [SerializeField] private float checkInterval = 0.1f;

    [Header("시각")]
    [Tooltip("초당 회전 각도(도). 천천히 떠 있는 느낌.")]
    [SerializeField] private float rotationSpeed = 90f;

    [Tooltip("위아래 떠다니는 진폭(m)")]
    [SerializeField] private float bobAmplitude = 0.15f;

    [Tooltip("위아래 떠다니는 주기(Hz)")]
    [SerializeField] private float bobFrequency = 1.5f;

    private float _checkTimer;
    private bool _pickedUp;
    private Vector3 _baseLocalPosition;

    private void Start()
    {
        _baseLocalPosition = transform.localPosition;
    }

    private void Update()
    {
        if (_pickedUp) return;

        // ─── 시각: 회전 + 떠다니기 (모든 클라이언트 자체 처리) ───
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        var bob = Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
        transform.localPosition = _baseLocalPosition + new Vector3(0f, bob, 0f);

        // ─── 픽업 권위 체크: MasterClient 만 ───
        if (!PhotonNetwork.IsMasterClient) return;
        if (!PhotonNetwork.IsConnected) return;

        _checkTimer -= Time.deltaTime;
        if (_checkTimer > 0f) return;
        _checkTimer = checkInterval;

        TryPickup();
    }

    private void TryPickup()
    {
        var players = FindObjectsByType<PlayerLevel>(FindObjectsSortMode.None);
        if (players == null || players.Length == 0) return;

        float minSqr = pickupRange * pickupRange;
        PlayerLevel closest = null;
        float closestSqr = float.MaxValue;

        foreach (var p in players)
        {
            if (p == null) continue;
            // 죽은 플레이어는 픽업 못 함
            var ph = p.GetComponent<PlayerHealth>();
            if (ph != null && ph.IsDead) continue;

            var sqr = (p.transform.position - transform.position).sqrMagnitude;
            if (sqr < minSqr && sqr < closestSqr)
            {
                closestSqr = sqr;
                closest = p;
            }
        }

        if (closest == null) return;

        var pv = closest.GetComponent<PhotonView>();
        if (pv == null) return;

        // 모든 클라이언트에 동시 통보
        photonView.RPC(nameof(RPC_PickedBy), RpcTarget.All, pv.ViewID, xpAmount);
    }

    [PunRPC]
    private void RPC_PickedBy(int playerViewId, int xp)
    {
        if (_pickedUp) return;  // 중복 RPC 방어
        _pickedUp = true;

        var pv = PhotonView.Find(playerViewId);
        if (pv != null)
        {
            var pl = pv.GetComponent<PlayerLevel>();
            if (pl != null)
            {
                // 본인만 XP 추가 RPC 발송 (PlayerLevel 자체가 All 로 전파)
                if (pv.IsMine) pl.RequestAddXp(xp);
                Debug.Log($"[ManaCrystal] 픽업: PlayerView {playerViewId} +{xp} XP");
            }
        }

        // MasterClient 가 PhotonNetwork.Destroy 로 모든 클라이언트에서 제거
        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }

    // ─── 디버그 시각화 ───
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, pickupRange);
    }
}
