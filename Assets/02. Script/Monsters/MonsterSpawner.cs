using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using static Constants;

/// <summary>
/// 몬스터 스포너 — 거점(CapturePoint)별 고정 구성 유지.
///
/// 스폰 구성 (CapturePoint 1개당):
/// - 일반 슬라임 normalSlimesPerZone 마리 (기본 4)
/// - 마마 슬라임 mamaSlimesPerZone 마리  (기본 1)
///
/// 예: CapturePoint 2개 (파란 거점 + 빨간 거점) → 전체 10마리 (일반 8 + 마마 2)
///
/// 동작:
/// 1. InProgress 진입 시 각 거점을 순회하며 부족한 슬라임 즉시 충원
/// 2. checkInterval 마다 거점별 생존자 재확인
///    - 일반 슬라임 부족 → respawnDelay 후 일반 슬라임 스폰
///    - 마마 슬라임 부족 → respawnDelay 후 마마 슬라임 스폰
/// 3. 거점 소속은 Slime.HomePosition ↔ CapturePoint 위치 거리로 판정
///
/// 네트워크: MasterClient 단독 실행.
/// </summary>
public class MonsterSpawner : MonoBehaviour
{
    [Header("스폰 대상")]
    [Tooltip("Resources 폴더 안의 슬라임 프리팹 이름 (확장자 제외)")]
    [SerializeField] private string monsterPrefabName = "Slime";

    [Header("거점별 스폰 구성")]
    [Tooltip("거점 1개당 유지할 일반 슬라임 수")]
    [SerializeField] private int normalSlimesPerZone = 4;
    [Tooltip("거점 1개당 유지할 마마 슬라임 수")]
    [SerializeField] private int mamaSlimesPerZone = 1;

    [Header("스폰 영역")]
    [SerializeField] private float spawnY = 0.5f;
    [Tooltip("슬라임 거점 행동 반경")]
    [SerializeField] private float slimePatrolRadius = 12f;
    [Tooltip("플레이어와 최소 이격 거리")]
    [SerializeField] private float minDistanceFromPlayers = 5f;
    [SerializeField] private int maxSpawnAttempts = 8;

    [Header("타이밍")]
    [SerializeField] private float checkInterval = 0.5f;
    [SerializeField] private float respawnDelay = 5f;
    [SerializeField] private float startupDelay = 1f;

    [Header("거점 소속 판정")]
    [Tooltip("이 반경 이내면 해당 거점 소속으로 판정")]
    [SerializeField] private float zoneOwnershipRadius = 18f;

    private float _checkTimer;
    // 거점별 마지막 스폰 시각 (key: CapturePoint instanceID)
    private readonly Dictionary<int, float> _lastSpawnTime = new Dictionary<int, float>();
    private bool _initialFillDone;

    // ─────────────────────────────────────────
    //  MonoBehaviour
    // ─────────────────────────────────────────
    private void Start()
    {
        _checkTimer = startupDelay;
        StartCoroutine(SubscribeWhenReady());
    }

    private void Update()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (!PhotonNetwork.IsConnected) return;
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.CurrentState != EGameState.InProgress) return;

        _checkTimer -= Time.deltaTime;
        if (_checkTimer > 0f) return;
        _checkTimer = checkInterval;

        TickAllZones();
    }

    // ─────────────────────────────────────────
    //  거점별 틱
    // ─────────────────────────────────────────
    private void TickAllZones()
    {
        var zones = FindObjectsByType<CapturePoint>(FindObjectsSortMode.None);
        if (zones == null || zones.Length == 0)
        {
            // 폴백: CapturePoint 없을 때 구버전 동작
            TickFallback();
            return;
        }

        var allSlimes = FindObjectsByType<Slime>(FindObjectsSortMode.None);

        if (!_initialFillDone)
        {
            // 최초 충원: 모든 거점 즉시 채우기
            foreach (var zone in zones)
                FillZone(zone, allSlimes, instant: true);

            _initialFillDone = true;
            Debug.Log($"[MonsterSpawner] 초기 충원 완료 — {zones.Length}개 거점 × (일반{normalSlimesPerZone} + 마마{mamaSlimesPerZone})");
            return;
        }

        // 유지 모드: 거점별 respawnDelay 체크
        foreach (var zone in zones)
            FillZone(zone, allSlimes, instant: false);
    }

    /// <summary>
    /// 하나의 거점에 대해 부족한 슬라임(일반/마마)을 스폰.
    /// instant=true 면 respawnDelay 무시.
    /// </summary>
    private void FillZone(CapturePoint zone, Slime[] allSlimes, bool instant)
    {
        int id = zone.GetInstanceID();
        if (!_lastSpawnTime.ContainsKey(id))
            _lastSpawnTime[id] = -999f;

        // respawnDelay 체크
        if (!instant && Time.time - _lastSpawnTime[id] < respawnDelay)
            return;

        // 이 거점에 속한 슬라임 카운트
        CountZoneSlimes(zone, allSlimes, out int aliveNormal, out int aliveMama);

        int needNormal = normalSlimesPerZone - aliveNormal;
        int needMama   = mamaSlimesPerZone   - aliveMama;

        if (needNormal <= 0 && needMama <= 0) return;  // 이미 충원됨

        // instant(초기 충원)면 한번에, 유지모드면 1마리씩
        if (instant)
        {
            for (int i = 0; i < needNormal; i++)
                TrySpawnInZone(zone, isMama: false);
            for (int i = 0; i < needMama; i++)
                TrySpawnInZone(zone, isMama: true);
        }
        else
        {
            // 유지모드: 마마 우선 (마마가 더 귀하니까), 없으면 일반
            if (needMama > 0)
                TrySpawnInZone(zone, isMama: true);
            else if (needNormal > 0)
                TrySpawnInZone(zone, isMama: false);
        }

        _lastSpawnTime[id] = Time.time;
    }

    /// <summary>
    /// 거점 소속 슬라임 수를 센다.
    /// Slime.HomePosition 이 거점 중심에서 zoneOwnershipRadius 이내면 해당 거점 소속.
    /// </summary>
    private void CountZoneSlimes(CapturePoint zone, Slime[] allSlimes,
        out int aliveNormal, out int aliveMama)
    {
        aliveNormal = 0;
        aliveMama   = 0;
        float sqrRadius = zoneOwnershipRadius * zoneOwnershipRadius;
        var zonePos = zone.transform.position;

        foreach (var s in allSlimes)
        {
            if (s == null || s.IsDead) continue;

            // HomePosition 이 이 거점 반경 안에 있으면 소속
            float sqrDist = (s.HomePosition - zonePos).sqrMagnitude;
            if (sqrDist > sqrRadius) continue;

            if (s.IsMama) aliveMama++;
            else          aliveNormal++;
        }
    }

    // ─────────────────────────────────────────
    //  스폰
    // ─────────────────────────────────────────
    private bool TrySpawnInZone(CapturePoint zone, bool isMama)
    {
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            var r   = Random.insideUnitCircle * zone.SpawnRadius;
            var pos = new Vector3(
                zone.transform.position.x + r.x,
                spawnY,
                zone.transform.position.z + r.y);

            if (IsTooCloseToAnyPlayer(pos)) continue;

            var c = zone.PointColor;

            // 마마 슬라임은 항상 보라색
            float colR = isMama ? 0.55f : c.r;
            float colG = isMama ? 0.15f : c.g;
            float colB = isMama ? 0.78f : c.b;

            // InstantiationData: [colorR, colorG, colorB, homeX, homeZ, homeRadius, isMama]
            object[] initData = new object[]
            {
                colR, colG, colB,
                zone.transform.position.x,
                zone.transform.position.z,
                slimePatrolRadius,
                isMama ? 1.0f : 0.0f
            };

            PhotonNetwork.Instantiate(monsterPrefabName, pos, Quaternion.identity, 0, initData);

            Debug.Log($"[MonsterSpawner] {(isMama ? "★마마" : "일반")} 슬라임 스폰 " +
                      $"— 거점 '{zone.name}' ({zone.PointColor}) pos={pos}");
            return true;
        }

        Debug.LogWarning($"[MonsterSpawner] 거점 '{zone.name}' 에서 적합한 위치 못 찾음");
        return false;
    }

    private bool IsTooCloseToAnyPlayer(Vector3 pos)
    {
        var players = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
        float minSqr = minDistanceFromPlayers * minDistanceFromPlayers;
        foreach (var p in players)
        {
            if (p == null || p.IsDead) continue;
            if ((p.transform.position - pos).sqrMagnitude < minSqr) return true;
        }
        return false;
    }

    // ─────────────────────────────────────────
    //  폴백 (CapturePoint 없을 때 — 에디터 테스트용)
    // ─────────────────────────────────────────
    private int _fallbackTotal;
    private float _fallbackLastSpawn;

    private void TickFallback()
    {
        var slimes = FindObjectsByType<Slime>(FindObjectsSortMode.None);
        int alive = 0;
        foreach (var s in slimes) if (s != null && !s.IsDead) alive++;

        int total = (normalSlimesPerZone + mamaSlimesPerZone) * 2; // 거점 2개 기준
        if (alive >= total) return;

        if (!_initialFillDone)
        {
            for (int i = 0; i < total - alive; i++)
            {
                bool isMama = (_fallbackTotal % (normalSlimesPerZone + mamaSlimesPerZone))
                              >= normalSlimesPerZone;
                SpawnFallback(isMama);
                _fallbackTotal++;
            }
            _initialFillDone  = true;
            _fallbackLastSpawn = Time.time;
            return;
        }

        if (Time.time - _fallbackLastSpawn < respawnDelay) return;
        bool mama = (_fallbackTotal % (normalSlimesPerZone + mamaSlimesPerZone))
                    >= normalSlimesPerZone;
        SpawnFallback(mama);
        _fallbackTotal++;
        _fallbackLastSpawn = Time.time;
    }

    private void SpawnFallback(bool isMama)
    {
        var c = transform.position;
        var r = Random.insideUnitCircle * 20f;
        var pos = new Vector3(c.x + r.x, spawnY, c.z + r.y);

        object[] data = new object[]
        {
            isMama ? 0.55f : 0.5f,
            isMama ? 0.15f : 0.5f,
            isMama ? 0.78f : 0.5f,
            pos.x, pos.z, slimePatrolRadius,
            isMama ? 1.0f : 0.0f
        };
        PhotonNetwork.Instantiate(monsterPrefabName, pos, Quaternion.identity, 0, data);
    }

    // ─────────────────────────────────────────
    //  게임 상태 구독
    // ─────────────────────────────────────────
    private IEnumerator SubscribeWhenReady()
    {
        while (GameManager.Instance == null) yield return null;
        GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
        Debug.Log("[MonsterSpawner] GameManager 구독 완료");
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
    }

    private void HandleGameStateChanged(EGameState oldState, EGameState newState)
    {
        if (newState == EGameState.Countdown)
        {
            if (!PhotonNetwork.IsConnected || PhotonNetwork.IsMasterClient)
                ClearAllSlimes();
        }

        if (newState == EGameState.InProgress)
        {
            _initialFillDone = false;
            _lastSpawnTime.Clear();
            _fallbackTotal    = 0;
            _checkTimer       = 0.2f;
            Debug.Log("[MonsterSpawner] InProgress — 거점별 초기 충원 준비");
        }
    }

    private void ClearAllSlimes()
    {
        var slimes = FindObjectsByType<Slime>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var s in slimes)
        {
            if (s == null) continue;
            if (PhotonNetwork.IsConnected) PhotonNetwork.Destroy(s.gameObject);
            else Destroy(s.gameObject);
            count++;
        }
        if (count > 0)
            Debug.Log($"[MonsterSpawner] 슬라임 {count}마리 정리");
    }

    // ─────────────────────────────────────────
    //  디버그 기즈모
    // ─────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.85f, 0.3f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, zoneOwnershipRadius);
    }
}
