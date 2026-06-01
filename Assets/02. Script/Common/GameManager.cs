using System;
using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using static Constants;

/// <summary>
/// 게임 라운드 상태 FSM + Player 스폰 관리.
///
/// GAME_DESIGN.md §6.1:
/// - 종료 조건: 마지막 한 명 OR 5분 타임 시 HP 최고 우승
/// - 라운드 시작: MasterClient Enter 키 [D13]
/// - 사망: GameObject 비활성 [D14]
/// - 종료 후: 다시 하기 버튼 → 재시작 [D15]
///
/// 타이머 동기화:
/// - Time.time 은 클라이언트마다 다른 기준점을 가지므로 RPC 로 보내면 RTT 만큼 오차 발생.
/// - PhotonNetwork.Time (서버 기준 공유 시각, double 초 단위) 을 사용해 모든 클라이언트가
///   동일한 타이머를 보도록 한다. 오차 일반적으로 50ms 이하.
/// </summary>
public class GameManager : MonoBehaviourPunCallbacks
{
    public static GameManager Instance { get; private set; }

    [Header("라운드 설정")]
    [Tooltip("라운드 제한 시간 (초). 기본 300 = 5분.")]
    [SerializeField] private float roundDuration = 300f;

    private EGameState _gameState = EGameState.Waiting;
    public EGameState CurrentState => _gameState;

    // 서버 기준 시작 시각 (PhotonNetwork.Time, double)
    // -1 이면 미시작
    private double _roundServerStartTime = -1.0;
    private Coroutine _timerCoroutine;

    /// <summary>라운드 남은 시간 (초). 0 이하면 타임아웃.</summary>
    public float RoundTimerRemaining
    {
        get
        {
            if (_roundServerStartTime < 0) return roundDuration;
            double elapsed = PhotonNetwork.Time - _roundServerStartTime;
            return Mathf.Max(0f, roundDuration - (float)elapsed);
        }
    }

    public float RoundDuration => roundDuration;

    public event Action<EGameState, EGameState> OnGameStateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[GameManager] 이미 인스턴스가 있음 — 새 인스턴스 무시");
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ─── Photon 콜백 ───

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (_gameState != EGameState.InProgress) return;

        int remaining = PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.PlayerCount
            : CountAlivePlayers();

        Debug.Log($"[GameManager] 플레이어 퇴장 (ActorNr={otherPlayer.ActorNumber}), 방에 남은 인원={remaining}");

        if (remaining <= 1)
        {
            int winnerActorNr = -1;
            if (PhotonNetwork.CurrentRoom != null)
            {
                foreach (var kv in PhotonNetwork.CurrentRoom.Players)
                {
                    if (kv.Value.ActorNumber != otherPlayer.ActorNumber)
                    {
                        winnerActorNr = kv.Value.ActorNumber;
                        break;
                    }
                }
            }
            if (winnerActorNr == -1)
            {
                var w = FindLastAlivePlayer();
                winnerActorNr = w != null ? w.photonView.OwnerActorNr : -1;
            }

            Debug.Log($"[GameManager] 퇴장으로 라운드 종료 — 승자 ActorNr={winnerActorNr}");
            photonView.RPC(nameof(RPC_SetWinner), RpcTarget.All, winnerActorNr);
            RequestSetState(EGameState.Ended);
        }
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log($"[GameManager] 방장 교체 → ActorNr={newMasterClient.ActorNumber}");
        if (!PhotonNetwork.IsMasterClient) return;

        if (_gameState != EGameState.InProgress)
        {
            Debug.Log("[GameManager] 새 방장 — Waiting 상태로 리셋");
            RequestSetState(EGameState.Waiting);
        }
    }

    // ─── 초기화 ───

    private IEnumerator Start()
    {
        yield return null;

        Vector3 spawnPos = GetPlayerSpawnPosition();
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Instantiate("Player", spawnPos, Quaternion.identity);
            Debug.Log($"[GameManager] 캐릭터 생성 (Photon) 위치={spawnPos}");
        }
        else
        {
            var prefab = Resources.Load<GameObject>("Player");
            Instantiate(prefab, spawnPos, Quaternion.identity);
            Debug.Log($"[GameManager] 캐릭터 생성 (오프라인) 위치={spawnPos}");
        }

        CountdownUI.CreateForScene();
        GameOverUI.CreateForScene();
        RoundStartUI.CreateForScene();
        VoiceFeedbackUI.CreateForScene();
        PauseMenuUI.CreateForScene();
        HowToPlayUI.CreateForScene();
        RoundTimerUI.CreateForScene();
        SpectatorController.CreateForScene();
    }

    // ─── 상태 변경 ───

    public void RequestSetState(EGameState newState)
    {
        if (!PhotonNetwork.IsMasterClient && PhotonNetwork.IsConnected)
        {
            Debug.LogWarning($"[GameManager] MasterClient 가 아닌데 RequestSetState({newState}) 호출 — 무시");
            return;
        }
        if (PhotonNetwork.IsConnected)
            photonView.RPC(nameof(RPC_SetState), RpcTarget.All, (int)newState);
        else
            ApplyStateChange(newState);
    }

    [PunRPC]
    private void RPC_SetState(int newStateValue)
    {
        ApplyStateChange((EGameState)newStateValue);
    }

    private void ApplyStateChange(EGameState newState)
    {
        if (_gameState == newState) return;
        var oldState = _gameState;
        _gameState = newState;
        Debug.Log($"[GameManager] 상태 변화: {oldState} → {newState}");

        if (oldState == EGameState.InProgress && newState != EGameState.InProgress)
        {
            if (_timerCoroutine != null) { StopCoroutine(_timerCoroutine); _timerCoroutine = null; }
            _roundServerStartTime = -1.0;
        }

        OnGameStateChanged?.Invoke(oldState, newState);
    }

    // ─── 사망 판정 ───

    private int _winnerActorNumber = -1;
    public int WinnerActorNumber => _winnerActorNumber;

    public void NotifyPlayerDied(int diedActorNumber)
    {
        if (PhotonNetwork.IsConnected && !PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning("[GameManager] NotifyPlayerDied 는 MasterClient 만 호출 가능");
            return;
        }

        if (_gameState != EGameState.InProgress) return;

        int alive = CountAlivePlayers();
        Debug.Log($"[GameManager] 사망 통지: ActorNr={diedActorNumber}, 남은 생존자={alive}");

        if (alive <= 1)
        {
            var winner = FindLastAlivePlayer();
            int winnerActorNr = winner != null ? winner.photonView.OwnerActorNr : -1;
            Debug.Log($"[GameManager] 라운드 종료 — 승자 ActorNr={winnerActorNr}");

            if (PhotonNetwork.IsConnected)
                photonView.RPC(nameof(RPC_SetWinner), RpcTarget.All, winnerActorNr);
            else
                _winnerActorNumber = winnerActorNr;

            RequestSetState(EGameState.Ended);
        }
    }

    [PunRPC]
    private void RPC_SetWinner(int winnerActorNr)
    {
        _winnerActorNumber = winnerActorNr;
        Debug.Log($"[GameManager] 승자 동기화: ActorNr={winnerActorNr}");
    }

    private int CountAlivePlayers()
    {
        var all = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var h in all)
            if (h != null && h.gameObject.activeSelf && !h.IsDead) count++;
        return count;
    }

    private PlayerHealth FindLastAlivePlayer()
    {
        var all = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
        foreach (var h in all)
            if (h != null && h.gameObject.activeSelf && !h.IsDead) return h;
        return null;
    }

    private PlayerHealth FindHighestHpPlayer()
    {
        var all = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
        PlayerHealth best = null;
        int bestHp = -1;
        int bestActorNr = int.MaxValue;

        foreach (var h in all)
        {
            if (h == null || !h.gameObject.activeSelf || h.IsDead) continue;
            int hp = h.CurrentHealth;
            int actorNr = h.photonView != null ? h.photonView.OwnerActorNr : int.MaxValue;
            if (hp > bestHp || (hp == bestHp && actorNr < bestActorNr))
            {
                bestHp = hp; bestActorNr = actorNr; best = h;
            }
        }
        return best;
    }

    // ─── 5분 타이머 ───

    private IEnumerator RoundTimerCoroutine()
    {
        Debug.Log($"[GameManager] 라운드 타이머 시작 ({roundDuration}초)");

        // PhotonNetwork.Time: Photon 서버가 관리하는 공유 시각 (double, 초 단위).
        // 모든 클라이언트가 동일한 값을 읽으므로 RTT 오차 없이 동기화된다.
        // Time.time 은 클라이언트마다 기준이 달라 RPC 로 보내면 수신 지연(RTT) 만큼 차이 발생.
        double serverStart = PhotonNetwork.Time;

        if (PhotonNetwork.IsConnected)
            photonView.RPC(nameof(RPC_SyncServerStartTime), RpcTarget.All, serverStart);
        else
            _roundServerStartTime = serverStart;

        while (true)
        {
            yield return new WaitForSeconds(1f);
            if (_gameState != EGameState.InProgress) yield break;

            if (_roundServerStartTime >= 0 &&
                PhotonNetwork.Time - _roundServerStartTime >= roundDuration)
            {
                Debug.Log("[GameManager] 5분 타임아웃 — HP 최고 플레이어 승자 결정");
                EndRoundByTimer();
                yield break;
            }
        }
    }

    /// <summary>
    /// 서버 기준 시작 시각을 전 클라이언트에 동기화.
    /// double 을 Photon RPC 로 직렬화하기 위해 long (ticks 변환 없이 BitConverter) 대신
    /// string 으로 전달한다 — Photon 은 double 직렬화를 기본 지원함.
    /// </summary>
    [PunRPC]
    private void RPC_SyncServerStartTime(double serverStartTime)
    {
        _roundServerStartTime = serverStartTime;
        Debug.Log($"[GameManager] 타이머 동기화: serverStart={serverStartTime:F2} " +
                  $"now={PhotonNetwork.Time:F2} " +
                  $"remaining≈{roundDuration - (PhotonNetwork.Time - serverStartTime):F1}s");
    }

    private void EndRoundByTimer()
    {
        if (_gameState != EGameState.InProgress) return;

        var winner = FindHighestHpPlayer();
        int winnerActorNr = winner != null ? winner.photonView.OwnerActorNr : -1;
        string winnerName = winner?.photonView?.Owner?.NickName ?? $"ActorNr {winnerActorNr}";

        Debug.Log($"[GameManager] 타임아웃 승자: {winnerName} (HP={winner?.CurrentHealth})");

        if (PhotonNetwork.IsConnected)
            photonView.RPC(nameof(RPC_SetWinner), RpcTarget.All, winnerActorNr);
        else
            _winnerActorNumber = winnerActorNr;

        RequestSetState(EGameState.Ended);
    }

    // ─── 라운드 시작 / 재시작 ───

    public void BeginRound()
    {
        if (PhotonNetwork.IsConnected && !PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning("[GameManager] BeginRound 는 MasterClient 만 호출 가능");
            return;
        }
        StartCoroutine(BeginRoundCoroutine());
    }

    private IEnumerator BeginRoundCoroutine()
    {
        Debug.Log("[GameManager] BeginRound — Countdown 진입");
        if (PhotonNetwork.IsConnected)
            photonView.RPC(nameof(RPC_ResetAllPlayerPositions), RpcTarget.All);
        else
            ResetAllPlayerPositionsLocal();

        RequestSetState(EGameState.Countdown);
        yield return new WaitForSeconds(3f);

        Debug.Log("[GameManager] BeginRound — InProgress 진입");
        RequestSetState(EGameState.InProgress);

        if (!PhotonNetwork.IsConnected || PhotonNetwork.IsMasterClient)
        {
            if (_timerCoroutine != null) StopCoroutine(_timerCoroutine);
            _timerCoroutine = StartCoroutine(RoundTimerCoroutine());
        }
    }

    public void RestartRound()
    {
        if (PhotonNetwork.IsConnected && !PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning("[GameManager] RestartRound 는 MasterClient 만 호출 가능");
            return;
        }

        Debug.Log("[GameManager] RestartRound — 모든 플레이어 부활 + 새 라운드");

        if (PhotonNetwork.IsConnected)
        {
            photonView.RPC(nameof(RPC_ReviveAll), RpcTarget.All);
            photonView.RPC(nameof(RPC_ResetAllPlayerLevels), RpcTarget.All);
        }
        else
        {
            ReviveAllLocal();
            ResetAllPlayerLevelsLocal();
        }

        BeginRound();
    }

    [PunRPC] private void RPC_ReviveAll() => ReviveAllLocal();

    private void ReviveAllLocal()
    {
        var all = FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int count = 0;
        foreach (var h in all)
            if (h != null && !h.gameObject.activeSelf) { h.gameObject.SetActive(true); count++; }
        Debug.Log($"[GameManager] {count}명 부활");
    }

    [PunRPC] private void RPC_ResetAllPlayerLevels() => ResetAllPlayerLevelsLocal();

    private void ResetAllPlayerLevelsLocal()
    {
        var all = FindObjectsByType<PlayerLevel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int count = 0;
        foreach (var l in all)
            if (l != null) { l.ResetForNewRound(); count++; }
        Debug.Log($"[GameManager] {count}명 PlayerLevel 리셋");
    }

    // ─── 스폰 위치 ───

    private Vector3 GetPlayerSpawnPosition()
    {
        int actorNr = PhotonNetwork.IsConnected ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
        return GetSpawnPositionByActor(actorNr);
    }

    private Vector3 GetSpawnPositionByActor(int actorNr)
    {
        var spawns = GameObject.FindGameObjectsWithTag("PlayerSpawn");
        if (spawns == null || spawns.Length == 0)
        {
            Debug.LogWarning("[GameManager] PlayerSpawn 태그 없음 — (0,1,0) 폴백");
            return Vector3.up;
        }
        int idx = (actorNr - 1) % spawns.Length;
        if (idx < 0) idx = 0;
        return spawns[idx].transform.position;
    }

    [PunRPC] private void RPC_ResetAllPlayerPositions() => ResetAllPlayerPositionsLocal();

    private void ResetAllPlayerPositionsLocal()
    {
        var all = FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int count = 0;
        foreach (var pc in all)
        {
            if (pc == null) continue;
            bool isMine = !PhotonNetwork.IsConnected || (pc.photonView != null && pc.photonView.IsMine);
            if (!isMine) continue;
            int actorNr = (PhotonNetwork.IsConnected && pc.photonView?.Owner != null)
                ? pc.photonView.Owner.ActorNumber : 1;
            pc.ResetPosition(GetSpawnPositionByActor(actorNr));
            count++;
        }
        Debug.Log($"[GameManager] {count}명 위치 초기화");
    }
}
