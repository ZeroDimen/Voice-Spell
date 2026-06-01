using System;
using System.Threading.Tasks;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

#if WHISPER_UNITY
using Whisper;
#endif
#if PHOTON_VOICE_DEFINED
using Photon.Voice.Unity;
using Photon.Voice.PUN;
#endif

/// <summary>
/// 마우스 우클릭 홀드 → 마이크 녹음 + (PHOTON_VOICE_DEFINED 시) 보이스 송출.
/// 우클릭 떼는 순간 → STT 로 한국어 인식 → SpellDatabase 매칭 → 마나 체크 → 시전.
///
/// 본인(IsMine):
///   - whisper.cpp 로 STT 처리 → 매칭된 주문 시전 (마나 차감 + Cast SFX RPC + 발사체 Instantiate)
///   - 우클릭 동안 Recorder.TransmitEnabled=true 로 보이스가 다른 플레이어에게 송출됨
///
/// 다른 플레이어(IsMine == false):
///   - 본 컴포넌트는 disable. 그쪽에서는 PhotonVoiceView 가 자동으로 Speaker 를 통해
///     본인 PC 의 음성을 듣게 된다 (Photon Voice 가 알아서 처리).
///
/// 마이크 점유 충돌:
///   Recorder 가 SourceType=Microphone 으로 마이크를 잡고 있는 상태에서
///   추가로 Microphone.Start 를 부르면 Unity 는 같은 device 에 대해 보통 같은 audio
///   stream 을 두 핸들로 공유한다. 동작하지 않는 환경(드라이버 일부)에서는 STT 가
///   빈 클립을 받을 수 있다 — 이 경우 콘솔에 경고가 뜬다.
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class VoiceSpellCaster : MonoBehaviourPun
{
    private static readonly float[] TripleShotAngles = { -10f, 0f, 10f };

    // ─── UI 피드백용 이벤트 (본인 클라이언트 전용, RPC 불필요) ───
    public static event Action OnRecordingStarted;
    public static event Action<string> OnSttResult;       // STT 리턴 텍스트 (원본)
    public static event Action<string> OnSpellCast;       // 시전 성공한 키워드
    public static event Action OnInferenceStarted;        // STT 추론 시작 (녹음 종료 후)
    public static event Action OnSpellMatchFailed;        // STT 결과가 주문 매칭 실패

    [Header("주문 데이터베이스")]
    [SerializeField] private SpellDatabase spellDatabase;
    [SerializeField, Range(0, 5)] private int defaultMatchMaxDistance = 2;

    [Header("발사 위치")]
    [SerializeField] private float spawnForwardOffset = 1.5f;
    [SerializeField] private float spawnHeightOffset = 1.5f;

    [Header("녹음 설정")]
    [SerializeField] private int recordingFrequency = 16000;
    [SerializeField] private int maxRecordingSeconds = 3;
    [SerializeField] private float minRecordingSeconds = 0.3f;

    [Header("디버그")]
    [SerializeField] private bool verboseLogs = true;

    [Header("환각 필터 (Whisper STT 환각 제거)")]
    [Tooltip("STT 결과에 이 키워드가 포함되면 시전 무시 (환각로 간주). 인스펙터에서 자유롭게 추가 / 제거 가능.")]
    [SerializeField] private string[] hallucinationKeywords = new[]
    {
        "뉴스",         // MBC 뉴스, KBS 뉴스, YTN 뉴스 등
        "MBC", "KBS", "SBS", "YTN", "JTBC",
        "시청해 주셔서",   // "시청해 주셔서 감사합니다"
        "구독",          // "구독 좋아요 부탁드립니다"
        "제공",          // "이 영상은 ~에서 제공해 드렸습니다"
    };

#if WHISPER_UNITY
    private WhisperManager _whisper;
#endif
#if PHOTON_VOICE_DEFINED
    private Recorder _voiceRecorder;
#endif

    private PlayerMana _mana;
    private SfxBroadcaster _sfx;
    private PlayerLevel _level;

    private string _micDevice;
    private AudioClip _micClip;
    private bool _isRecording;
    private bool _isProcessing;
    private float _recordStartTime;
    private CrosshairUI _crosshair;

    private void Awake()
    {
        if (!photonView.IsMine) enabled = false;
    }

    private void OnEnable()
    {
        if (!photonView.IsMine) return;

        // 크로스헤어 — 본인 화면에만 1회 생성
        if (_crosshair == null) _crosshair = CrosshairUI.CreateForLocalPlayer();

        if (spellDatabase == null) spellDatabase = SpellDatabase.GetRuntime();
        if (spellDatabase == null)
        {
            Debug.LogError("[VoiceSpellCaster] SpellDatabase 없음 → 비활성화");
            enabled = false; return;
        }

        _mana = GetComponent<PlayerMana>();
        _sfx  = GetComponent<SfxBroadcaster>();
        _level = GetComponent<PlayerLevel>();

#if PHOTON_VOICE_DEFINED
        _voiceRecorder = GetComponent<Recorder>();
        if (_voiceRecorder != null)
        {
            // 시작 시 송출 차단. 우클릭 동안만 활성화.
            _voiceRecorder.TransmitEnabled = false;
            // RecordingEnabled 는 켜둠 → 마이크 캡처는 시작하되 송출만 막음.
            // (이렇게 하면 우클릭 직후 송출이 즉시 시작됨, 마이크 워밍업 지연 X)
            _voiceRecorder.RecordingEnabled = true;
            if (verboseLogs)
                Debug.Log("[VoiceSpellCaster] Photon Voice Recorder 감지 — 송출 토글 활성");
        }
        else if (verboseLogs)
        {
            Debug.LogWarning("[VoiceSpellCaster] Player 에 Recorder 가 없음 → 보이스 채팅 비활성");
        }
#endif

#if !WHISPER_UNITY
        Debug.LogError("[VoiceSpellCaster] WHISPER_UNITY define 없음");
        enabled = false; return;
#else
        _whisper = FindFirstObjectByType<WhisperManager>();
        if (_whisper == null) { Debug.LogError("[VoiceSpellCaster] 씬에 WhisperManager 없음"); enabled = false; return; }
        _whisper.language = "ko";
        _whisper.translateToEnglish = false;
        _whisper.noContext = true;
        _whisper.singleSegment = true;
        _whisper.enableTokens = false;
        _whisper.tokensTimestamps = false;
        _whisper.initialPrompt = "화염 빙결 번개 방패";

        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("[VoiceSpellCaster] 마이크 없음");
            enabled = false; return;
        }
        _micDevice = Microphone.devices[0];
        if (verboseLogs) Debug.Log($"[VoiceSpellCaster] STT 마이크: {_micDevice}");
#endif
    }

    private void OnDisable()
    {
        if (_isRecording && !string.IsNullOrEmpty(_micDevice))
        {
            Microphone.End(_micDevice);
            _isRecording = false;
        }
#if PHOTON_VOICE_DEFINED
        if (_voiceRecorder != null) _voiceRecorder.TransmitEnabled = false;
#endif
    }

    private void Update()
    {
        if (Mouse.current == null) return;
        // 일시정지 중 시전 차단
        if (PauseMenuUI.IsPaused) return;

        if (Mouse.current.rightButton.wasPressedThisFrame
            && !_isRecording && !_isProcessing)
        {
            StartRecording();
            return;
        }

        if (Mouse.current.rightButton.wasReleasedThisFrame && _isRecording)
        {
            _ = StopAndTranscribeAsync();
            return;
        }

        if (_isRecording && Time.time - _recordStartTime >= maxRecordingSeconds - 0.1f)
        {
            _ = StopAndTranscribeAsync();
        }
    }

    private void StartRecording()
    {
        _isRecording = true;
        _recordStartTime = Time.time;
        OnRecordingStarted?.Invoke();
        _micClip = Microphone.Start(_micDevice, false, maxRecordingSeconds, recordingFrequency);

#if PHOTON_VOICE_DEFINED
        // 다른 플레이어들에게 실시간 음성 송출 시작
        if (_voiceRecorder != null) _voiceRecorder.TransmitEnabled = true;
#endif
        if (verboseLogs) Debug.Log("[VoiceSpellCaster] 녹음 시작 (보이스 송출 ON)");
    }

    private async Task StopAndTranscribeAsync()
    {
        if (!_isRecording) return;
        _isRecording = false;
        _isProcessing = true;

#if PHOTON_VOICE_DEFINED
        if (_voiceRecorder != null) _voiceRecorder.TransmitEnabled = false;
#endif

        try
        {
            int recordedSamples = Microphone.GetPosition(_micDevice);
            Microphone.End(_micDevice);

            float duration = (float)recordedSamples / recordingFrequency;
            if (_micClip == null || recordedSamples <= 0 || duration < minRecordingSeconds)
            {
                if (verboseLogs)
                    Debug.LogWarning($"[VoiceSpellCaster] 녹음 너무 짧음 ({duration:0.00}s)");
                return;
            }

            int channels = _micClip.channels;
            var samples = new float[recordedSamples * channels];
            _micClip.GetData(samples, 0);

            if (verboseLogs)
                Debug.Log($"[VoiceSpellCaster] 녹음 종료. 길이={duration:0.00}s, samples={recordedSamples}");

#if WHISPER_UNITY
            string text = string.Empty;
            try
            {
                OnInferenceStarted?.Invoke();   // STT 추론 시작 — "마법 구현 중" UI 표시
                var result = await _whisper.GetTextAsync(samples, recordingFrequency, channels);
                text = result?.Result?.Trim() ?? string.Empty;
            }
            catch (Exception e)
            {
                Debug.LogError($"[VoiceSpellCaster] Whisper 실패: {e}");
                return;
            }

            if (verboseLogs) Debug.Log($"[VoiceSpellCaster] STT: \"{text}\"");
            OnSttResult?.Invoke(text);

            // ─── 환각 필터 ───
            float recordedSeconds = Time.time - _recordStartTime;
            if (recordedSeconds < minRecordingSeconds)
            {
                if (verboseLogs) Debug.Log($"[VoiceSpellCaster] 녹음 너무 짧음 ({recordedSeconds:F2}s < {minRecordingSeconds}s) — 시전 무시");
                return;
            }
            if (IsHallucinatedText(text))
            {
                if (verboseLogs) Debug.Log($"[VoiceSpellCaster] 환각 감지 — 시전 무시: \"{text}\"");
                return;
            }

            var entry = spellDatabase.FindBest(text, defaultMatchMaxDistance, CanUseSpellEntry);
            if (entry == null)
            {
                if (verboseLogs) Debug.Log("[VoiceSpellCaster] 매칭 실패");
                OnSpellMatchFailed?.Invoke();
                return;
            }

            // PlayerLevel 모디파이어: 마나 비용 감소
            int actualManaCost = entry.manaCost;
            if (_level != null && entry.manaCost > 0)
            {
                actualManaCost = Mathf.Max(0, entry.manaCost - _level.ManaCostReduction);
            }

            // 마나 체크
            if (_mana != null && actualManaCost > 0 && !_mana.HasEnough(actualManaCost))
            {
                if (verboseLogs)
                    Debug.Log($"[VoiceSpellCaster] 마나 부족 (필요 {actualManaCost}, 보유 {_mana.CurrentMana})");
                return;
            }

            // 마나 차감
            if (_mana != null && actualManaCost > 0) _mana.TrySpend(actualManaCost);

            // 시전 SFX — 모든 플레이어에 RPC 동기화 + 거리 감쇠
            if (_sfx != null && entry.castSfx != null)
            {
                _sfx.PlayCastSfxAt(entry.keyword, transform.position);
            }

            CastSpell(entry, actualManaCost);
#else
            await Task.Yield();
#endif
        }
        finally
        {
            _isProcessing = false;
        }
    }

    private void CastSpell(SpellEntry entry, int actualManaCost)
    {
        if (entry == null || string.IsNullOrEmpty(entry.prefabName)) return;

        var cam = Camera.main;
        Vector3 aimPoint;
        if (cam != null)
        {
            var screenCenter = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
            var ray = cam.ScreenPointToRay(screenCenter);

            float maxDistance = 1000f;
            if (Physics.Raycast(ray, out var hit, maxDistance, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(transform))
            {
                aimPoint = hit.point;
            }
            else
            {
                aimPoint = ray.origin + ray.direction * maxDistance;
            }
        }
        else
        {
            aimPoint = transform.position + transform.forward * 1000f;
        }

        Vector3 spawnPos;
        Quaternion spawnRot;
        if (entry.isProjectile)
        {
            spawnPos = transform.position + Vector3.up * spawnHeightOffset;
            var dir = (aimPoint - spawnPos).normalized;
            if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
            spawnRot = Quaternion.LookRotation(dir, Vector3.up);
        }
        else
        {
            spawnPos = transform.position;
            spawnRot = transform.rotation;
        }

        CastSpellInstances(entry, spawnPos, spawnRot);

        if (verboseLogs) Debug.Log($"[VoiceSpellCaster] '{entry.keyword}' 시전 (마나 -{actualManaCost})");
        OnSpellCast?.Invoke(entry.keyword);
    }

    private void CastSpellInstances(SpellEntry entry, Vector3 spawnPos, Quaternion spawnRot)
    {
        var initData = new object[]
        {
            entry.keyword,
            photonView.ViewID,
            photonView.OwnerActorNr
        };

        if (!ShouldUseTripleShot(entry))
        {
            PhotonNetwork.Instantiate(entry.prefabName, spawnPos, spawnRot, 0, initData);
            return;
        }

        var forward = spawnRot * Vector3.forward;
        foreach (float angle in TripleShotAngles)
        {
            var dir = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            var rot = Quaternion.LookRotation(dir, Vector3.up);
            PhotonNetwork.Instantiate(entry.prefabName, spawnPos, rot, 0, initData);
        }
    }

    private bool ShouldUseTripleShot(SpellEntry entry)
    {
        if (_level == null || !_level.HasTripleShotUpgrade) return false;
        if (entry == null) return false;
        return entry.prefabName == "Fireball" || entry.prefabName == "FrostBolt";
    }

    /// <summary>
    /// STT 결과가 Whisper 환각인지 판정. hallucinationKeywords 배열의 어느 하나라도 포함되면 true.
    /// 대소문자 무시하며 부분 매칭 ("MBC 뉴스 김지경입니다" 에서 "뉴스" 포함 감지).
    /// </summary>
    private bool IsHallucinatedText(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        if (hallucinationKeywords == null) return false;

        foreach (var kw in hallucinationKeywords)
        {
            if (string.IsNullOrEmpty(kw)) continue;
            if (text.IndexOf(kw, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    private bool CanUseSpellEntry(SpellEntry entry)
    {
        if (entry == null) return false;
        if (_level != null) return _level.CanCastSpell(entry);

        // PlayerLevel 이 없는 임시 테스트 오브젝트에서는 기본 주문만 허용한다.
        return entry.learnedByDefault && !entry.requiresEnhancedKeyword;
    }
}
