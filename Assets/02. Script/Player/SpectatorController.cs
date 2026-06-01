using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// 관전 모드 컨트롤러.
///
/// GAME_DESIGN.md §6.1: "사망 시 관전 모드 (카메라가 살아있는 플레이어 자동 추적)"
///
/// 동작 흐름:
/// 1. 로컬 플레이어의 PlayerHealth.OnDied 구독
/// 2. 사망 시 → 다음 생존자로 CameraController.SetTarget() 전환
/// 3. Q / E 키로 생존자 순환
/// 4. 화면 상단 "SPECTATING <닉네임>" + Q/E 힌트 표시
/// 5. Ended 상태 진입 시 관전 종료 (GameOverUI가 표시됨)
///
/// 네트워크: 관전은 순수 로컬 처리. CameraController.SetTarget만 바꾸면 됨.
/// </summary>
public class SpectatorController : MonoBehaviour
{
    public static SpectatorController Instance { get; private set; }
    public bool IsSpectating { get; private set; }

    // ─── 내부 상태 ───
    private CameraController _cam;
    private PlayerHealth _localPlayerHealth;
    private List<PlayerHealth> _targets = new List<PlayerHealth>();
    private int _targetIndex;

    // ─── HUD ───
    private Canvas _hudCanvas;
    private TextMeshProUGUI _spectatingLabel;
    private TextMeshProUGUI _hintLabel;

    // DESIGN.md 팔레트
    private static readonly Color ColParchment = new Color(0.91f, 0.87f, 0.78f, 1f);
    private static readonly Color ColSilver    = new Color(0.69f, 0.68f, 0.65f, 1f);
    private static readonly Color ColBg        = new Color(0.06f, 0.09f, 0.08f, 0.62f);
    private static readonly Color ColDanger    = new Color(0.95f, 0.35f, 0.25f, 1f);

    // ─────────────────────────────────────────
    //  CreateForScene
    // ─────────────────────────────────────────
    public static SpectatorController CreateForScene()
    {
        // ─── 관전 HUD 캔버스 ───
        var canvasGo = new GameObject("SpectatorHUD_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 배경 바 (화면 상단)
        var bgGo = new GameObject("TopBar", typeof(RectTransform));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = ColBg;
        bgImg.raycastTarget = false;
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 1f);
        bgRt.anchorMax = new Vector2(1f, 1f);
        bgRt.pivot = new Vector2(0.5f, 1f);
        bgRt.sizeDelta = new Vector2(0f, 72f);
        bgRt.anchoredPosition = Vector2.zero;

        // "SPECTATING" 레이블
        var labelGo = new GameObject("SpectatingLabel", typeof(RectTransform));
        labelGo.transform.SetParent(bgGo.transform, false);
        var labelTmp = labelGo.AddComponent<TextMeshProUGUI>();
        labelTmp.text = "SPECTATING";
        labelTmp.fontSize = 28;
        labelTmp.fontStyle = FontStyles.Bold;
        labelTmp.alignment = TextAlignmentOptions.Center;
        labelTmp.color = ColDanger;
        labelTmp.raycastTarget = false;
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(0f, 0.55f);
        labelRt.anchorMax = new Vector2(1f, 1f);
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;

        // 관전 대상 닉네임
        var nameGo = new GameObject("TargetName", typeof(RectTransform));
        nameGo.transform.SetParent(bgGo.transform, false);
        var nameTmp = nameGo.AddComponent<TextMeshProUGUI>();
        nameTmp.text = "";
        nameTmp.fontSize = 22;
        nameTmp.fontStyle = FontStyles.Bold;
        nameTmp.alignment = TextAlignmentOptions.Center;
        nameTmp.color = ColParchment;
        nameTmp.raycastTarget = false;
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0f, 0f);
        nameRt.anchorMax = new Vector2(1f, 0.55f);
        nameRt.offsetMin = Vector2.zero;
        nameRt.offsetMax = Vector2.zero;

        // Q/E 힌트 (화면 하단 중앙)
        var hintGo = new GameObject("Hint", typeof(RectTransform));
        hintGo.transform.SetParent(canvasGo.transform, false);
        var hintTmp = hintGo.AddComponent<TextMeshProUGUI>();
        hintTmp.text = "[ Q ] 이전   [ E ] 다음";
        hintTmp.fontSize = 18;
        hintTmp.alignment = TextAlignmentOptions.Center;
        hintTmp.color = new Color(ColSilver.r, ColSilver.g, ColSilver.b, 0.75f);
        hintTmp.raycastTarget = false;
        var hintRt = hintGo.GetComponent<RectTransform>();
        hintRt.anchorMin = new Vector2(0.5f, 0f);
        hintRt.anchorMax = new Vector2(0.5f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.sizeDelta = new Vector2(400f, 40f);
        hintRt.anchoredPosition = new Vector2(0f, 40f);

        canvas.enabled = false;

        // ─── 컨트롤러 컴포넌트 ───
        var ctrl = canvasGo.AddComponent<SpectatorController>();
        ctrl._hudCanvas       = canvas;
        ctrl._spectatingLabel = nameTmp;   // 닉네임 표시 TMP
        ctrl._hintLabel       = hintTmp;

        return ctrl;
    }

    // ─────────────────────────────────────────
    //  MonoBehaviour
    // ─────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Unsubscribe();
    }

    private void Start()
    {
        StartCoroutine(InitWhenReady());
    }

    private IEnumerator InitWhenReady()
    {
        // CameraController 확보
        while (_cam == null)
        {
            _cam = FindFirstObjectByType<CameraController>();
            yield return null;
        }

        // GameManager 이벤트 구독
        while (GameManager.Instance == null) yield return null;
        GameManager.Instance.OnGameStateChanged += OnGameStateChanged;

        // 로컬 PlayerHealth 확보 (Photon.Instantiate 지연 대비 재시도)
        yield return StartCoroutine(FindAndSubscribeLocalPlayer());
    }

    private IEnumerator FindAndSubscribeLocalPlayer()
    {
        while (_localPlayerHealth == null)
        {
            var all = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
            foreach (var h in all)
            {
                var pv = h.GetComponent<PhotonView>();
                bool isMine = pv == null || pv.IsMine;
                if (isMine) { _localPlayerHealth = h; break; }
            }
            if (_localPlayerHealth == null) yield return new WaitForSeconds(0.2f);
        }

        _localPlayerHealth.OnDied += OnLocalPlayerDied;
        Debug.Log("[SpectatorController] 로컬 PlayerHealth 구독 완료");
    }

    private void Unsubscribe()
    {
        if (_localPlayerHealth != null)
            _localPlayerHealth.OnDied -= OnLocalPlayerDied;
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
    }

    private void Update()
    {
        if (!IsSpectating) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame) CycleTarget(+1);
        if (Keyboard.current.qKey.wasPressedThisFrame) CycleTarget(-1);

        // 관전 대상이 사망하면 자동으로 다음 생존자로 전환
        if (_targets.Count > 0)
        {
            var cur = CurrentTarget();
            if (cur == null || cur.IsDead || !cur.gameObject.activeSelf)
                CycleTarget(+1);
        }
    }

    // ─────────────────────────────────────────
    //  이벤트 핸들러
    // ─────────────────────────────────────────
    private void OnLocalPlayerDied(int killerActorNr)
    {
        Debug.Log("[SpectatorController] 로컬 플레이어 사망 → 관전 모드 진입");
        StartCoroutine(EnterSpectatorDelayed(0.5f));
    }

    private void OnGameStateChanged(EGameState oldState, EGameState newState)
    {
        // 게임 종료 시 관전 모드 해제 (GameOverUI가 표시됨)
        if (newState == EGameState.Ended && IsSpectating)
            ExitSpectator();

        // 새 라운드 시작(Countdown)에 맞춰 초기화
        if (newState == EGameState.Countdown && IsSpectating)
            ExitSpectator();
    }

    // ─────────────────────────────────────────
    //  관전 진입 / 종료
    // ─────────────────────────────────────────

    /// <summary>사망 직후 0.5초 대기 후 진입 (사망 이펙트가 보이도록).</summary>
    private IEnumerator EnterSpectatorDelayed(float delay)
    {
        yield return new WaitForSeconds(delay);
        EnterSpectator();
    }

    private void EnterSpectator()
    {
        IsSpectating = true;

        // 생존자 목록 갱신
        RefreshTargets();

        if (_targets.Count == 0)
        {
            // 생존자 없음 = 라운드 막 끝났거나 자신이 마지막 — 대기
            Debug.Log("[SpectatorController] 생존자 없음 — 관전 스킵");
            IsSpectating = false;
            return;
        }

        _targetIndex = 0;
        ApplyTarget();

        if (_hudCanvas != null) _hudCanvas.enabled = true;
        Debug.Log($"[SpectatorController] 관전 시작 → {GetTargetName(CurrentTarget())}");
    }

    private void ExitSpectator()
    {
        IsSpectating = false;
        if (_hudCanvas != null) _hudCanvas.enabled = false;

        // 카메라를 로컬 플레이어로 복원 시도
        if (_cam != null && _localPlayerHealth != null)
            _cam.SetTarget(_localPlayerHealth.transform);

        Debug.Log("[SpectatorController] 관전 종료");
    }

    // ─────────────────────────────────────────
    //  타겟 순환
    // ─────────────────────────────────────────
    private void RefreshTargets()
    {
        _targets.Clear();
        var all = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
        foreach (var h in all)
        {
            if (h == null || h == _localPlayerHealth) continue;
            if (!h.gameObject.activeSelf || h.IsDead) continue;
            _targets.Add(h);
        }
    }

    private void CycleTarget(int direction)
    {
        RefreshTargets();
        if (_targets.Count == 0) return;

        _targetIndex = (_targetIndex + direction + _targets.Count) % _targets.Count;
        ApplyTarget();
    }

    private void ApplyTarget()
    {
        var target = CurrentTarget();
        if (target == null) return;

        if (_cam != null) _cam.SetTarget(target.transform);
        UpdateHUD(GetTargetName(target));
    }

    private PlayerHealth CurrentTarget()
    {
        if (_targets.Count == 0) return null;
        if (_targetIndex < 0 || _targetIndex >= _targets.Count) _targetIndex = 0;
        return _targets[_targetIndex];
    }

    private void UpdateHUD(string targetName)
    {
        if (_spectatingLabel != null)
            _spectatingLabel.text = targetName;
    }

    private static string GetTargetName(PlayerHealth h)
    {
        if (h == null) return "?";
        var pv = h.GetComponent<PhotonView>();
        if (pv != null && pv.Owner != null && !string.IsNullOrEmpty(pv.Owner.NickName))
            return pv.Owner.NickName;
        return $"플레이어 {(pv != null ? pv.OwnerActorNr.ToString() : "?")}";
    }
}
