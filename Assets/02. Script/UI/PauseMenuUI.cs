using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// ESC 키로 열리는 일시정지 메뉴.
///
/// 나가기 흐름 (경고 방지):
///   InRoom  → LeaveRoom() → OnLeftRoom() 콜백 → Disconnect() → 씬 전환
///   연결만  → Disconnect() → 씬 전환
///   미연결  → 즉시 씬 전환
///
/// MonoBehaviourPunCallbacks 는 AddComponent 런타임 생성 시 OnEnable 타이밍이
/// 불안정해 콜백 미등록 문제가 발생할 수 있으므로, MonoBehaviour + IInRoomCallbacks
/// 조합으로 명시적으로 AddCallbackTarget / RemoveCallbackTarget 을 관리한다.
/// </summary>
public class PauseMenuUI : MonoBehaviour, IMatchmakingCallbacks
{
    public static PauseMenuUI Instance { get; private set; }
    public static bool IsPaused { get; private set; }

    private Canvas _canvas;
    private HowToPlayUI _howToPlayUI;
    private bool _isOpen;
    private bool _leavingToIntro;

    // DESIGN.md 팔레트
    private static readonly Color ColorBg        = new Color(0.06f, 0.09f, 0.08f, 0.88f);
    private static readonly Color ColorPanel     = new Color(0.09f, 0.13f, 0.12f, 0.97f);
    private static readonly Color ColorBorder    = new Color(0.18f, 0.23f, 0.21f, 1f);
    private static readonly Color ColorParchment = new Color(0.91f, 0.87f, 0.78f, 1f);
    private static readonly Color ColorSilver    = new Color(0.69f, 0.68f, 0.65f, 1f);
    private static readonly Color ColorDanger    = new Color(0.85f, 0.24f, 0.24f, 1f);
    private static readonly Color ColorFrost     = new Color(0.50f, 0.85f, 1.00f, 1f);

    // ─────────────────────────────────────────
    //  CreateForScene
    // ─────────────────────────────────────────
    public static PauseMenuUI CreateForScene()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
            Debug.Log("[PauseMenuUI] EventSystem 자동 생성");
        }

        var go = new GameObject("PauseMenuUI_Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        var bgGo = new GameObject("DimBg", typeof(RectTransform));
        bgGo.transform.SetParent(go.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = ColorBg;
        bgImg.raycastTarget = true;
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(go.transform, false);
        var panelImg = panel.AddComponent<Image>();
        panelImg.color = ColorPanel;
        panelImg.raycastTarget = false;
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot     = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(480f, 380f);

        var borderGo = new GameObject("Border", typeof(RectTransform));
        borderGo.transform.SetParent(panel.transform, false);
        var borderImg = borderGo.AddComponent<Image>();
        borderImg.color = ColorBorder;
        borderImg.raycastTarget = false;
        var borderRt = borderGo.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = new Vector2(-1f, -1f);
        borderRt.offsetMax = new Vector2( 1f,  1f);

        var titleGo = new GameObject("Title", typeof(RectTransform));
        titleGo.transform.SetParent(panel.transform, false);
        var titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "일시정지";
        titleTmp.fontSize = 42;
        // titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = ColorParchment;
        titleTmp.raycastTarget = false;
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.78f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;

        static (Button btn, TextMeshProUGUI label) MakeButton(
            Transform parent, string name, string text,
            Vector2 anchorMin, Vector2 anchorMax,
            Color bgColor, Color textColor)
        {
            var btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);
            var img = btnGo.AddComponent<Image>();
            img.color = bgColor;
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(40f, 4f);
            rt.offsetMax = new Vector2(-40f, -4f);
            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(btnGo.transform, false);
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 26;
            // tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;
            tmp.raycastTarget = false;
            var lRt = labelGo.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor      = bgColor;
            colors.highlightedColor = new Color(
                Mathf.Min(bgColor.r + 0.12f, 1f),
                Mathf.Min(bgColor.g + 0.10f, 1f),
                Mathf.Min(bgColor.b + 0.10f, 1f), bgColor.a);
            colors.pressedColor = new Color(
                bgColor.r * 0.8f, bgColor.g * 0.8f, bgColor.b * 0.8f, bgColor.a);
            colors.colorMultiplier = 1f;
            btn.colors = colors;
            return (btn, tmp);
        }

        var (btnResume, _) = MakeButton(panel.transform, "BtnResume", "계속하기",
            new Vector2(0f, 0.54f), new Vector2(1f, 0.73f),
            new Color(0.14f, 0.20f, 0.18f, 1f), ColorFrost);
        var (btnHow, _) = MakeButton(panel.transform, "BtnHowToPlay", "게임 설명",
            new Vector2(0f, 0.30f), new Vector2(1f, 0.49f),
            new Color(0.14f, 0.20f, 0.18f, 1f), ColorParchment);
        var (btnLeave, _) = MakeButton(panel.transform, "BtnLeave", "나가기",
            new Vector2(0f, 0.06f), new Vector2(1f, 0.25f),
            new Color(0.35f, 0.10f, 0.10f, 1f), ColorDanger);

        var hintGo = new GameObject("EscHint", typeof(RectTransform));
        hintGo.transform.SetParent(panel.transform, false);
        var hintTmp = hintGo.AddComponent<TextMeshProUGUI>();
        hintTmp.text = "ESC — 닫기";
        hintTmp.fontSize = 18;
        hintTmp.alignment = TextAlignmentOptions.Center;
        hintTmp.color = new Color(ColorSilver.r, ColorSilver.g, ColorSilver.b, 0.6f);
        hintTmp.raycastTarget = false;
        var hintRt = hintGo.GetComponent<RectTransform>();
        hintRt.anchorMin = new Vector2(0f, 0f);
        hintRt.anchorMax = new Vector2(1f, 0.06f);
        hintRt.offsetMin = Vector2.zero;
        hintRt.offsetMax = Vector2.zero;

        var ui = go.AddComponent<PauseMenuUI>();
        ui._canvas = canvas;
        btnResume.onClick.AddListener(ui.Resume);
        btnHow.onClick.AddListener(ui.ShowHowToPlay);
        btnLeave.onClick.AddListener(ui.LeaveToIntro);

        canvas.enabled = false;
        return ui;
    }

    // ─────────────────────────────────────────
    //  MonoBehaviour
    // ─────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        // IMatchmakingCallbacks 를 명시적으로 등록
        PhotonNetwork.AddCallbackTarget(this);
    }

    private void OnDisable()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
    }

    private void OnDestroy()
    {
        if (Instance == this) { Instance = null; IsPaused = false; }
    }

    private void Start()
    {
        _howToPlayUI = FindFirstObjectByType<HowToPlayUI>();
    }

    private void Update()
    {
        if (Keyboard.current == null) return;
        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (_howToPlayUI != null && _howToPlayUI.IsVisible)
        {
            _howToPlayUI.Hide();
            return;
        }
        Toggle();
    }

    // ─────────────────────────────────────────
    //  IMatchmakingCallbacks
    // ─────────────────────────────────────────
    public void OnLeftRoom()
    {
        if (!_leavingToIntro) return;
        _leavingToIntro = false;
        Debug.Log("[PauseMenuUI] OnLeftRoom → Disconnect 후 IntroScene 전환");

        if (PhotonNetwork.IsConnected)
            PhotonNetwork.Disconnect();

        UnityEngine.SceneManagement.SceneManager.LoadScene("IntroScene");
    }

    // IMatchmakingCallbacks 나머지 — 사용 안 함
    public void OnFriendListUpdate(System.Collections.Generic.List<FriendInfo> friendList) { }
    public void OnCreatedRoom() { }
    public void OnCreateRoomFailed(short returnCode, string message) { }
    public void OnJoinedRoom() { }
    public void OnJoinRoomFailed(short returnCode, string message) { }
    public void OnJoinRandomFailed(short returnCode, string message) { }
    public void OnLeftLobby() { }
    public void OnRoomListUpdate(System.Collections.Generic.List<RoomInfo> roomList) { }
    public void OnLobbyStatisticsUpdate(System.Collections.Generic.List<TypedLobbyInfo> lobbyStatistics) { }

    // ─────────────────────────────────────────
    //  공개 메서드
    // ─────────────────────────────────────────
    public void Toggle()
    {
        if (_isOpen) Resume();
        else         Open();
    }

    public void Open()
    {
        _isOpen  = true;
        IsPaused = true;
        if (_canvas != null) _canvas.enabled = true;
        ForceLocalPlayerIdle();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
        Debug.Log("[PauseMenuUI] 열림");
    }

    public void Resume()
    {
        _isOpen  = false;
        IsPaused = false;
        if (_canvas != null) _canvas.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
        Debug.Log("[PauseMenuUI] 닫힘");
    }

    public void ShowHowToPlay()
    {
        if (_howToPlayUI == null)
            _howToPlayUI = FindFirstObjectByType<HowToPlayUI>();
        if (_howToPlayUI != null) _howToPlayUI.Show();
        else Debug.LogWarning("[PauseMenuUI] HowToPlayUI 없음");
    }

    public void LeaveToIntro()
    {
        IsPaused = false;
        Debug.Log($"[PauseMenuUI] 나가기 클릭 — InRoom={PhotonNetwork.InRoom}, IsConnected={PhotonNetwork.IsConnected}, State={PhotonNetwork.NetworkClientState}");

        if (PhotonNetwork.InRoom)
        {
            // GameServer 에 있는 상태 → LeaveRoom 으로 방을 먼저 나간다.
            // InRoom 에서 Disconnect 를 바로 호출하면 Photon 내부가
            // MasterServer 에 LeaveRoom(254) 을 보내려다 실패해 경고가 발생한다.
            _leavingToIntro = true;
            PhotonNetwork.LeaveRoom();
            Debug.Log("[PauseMenuUI] LeaveRoom 호출 → OnLeftRoom 대기");
        }
        else if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
            UnityEngine.SceneManagement.SceneManager.LoadScene("IntroScene");
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("IntroScene");
        }
    }

    // ─────────────────────────────────────────
    //  내부 헬퍼
    // ─────────────────────────────────────────
    private static void ForceLocalPlayerIdle()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (players == null) return;
        foreach (var pc in players)
        {
            var pv = pc.GetComponent<PhotonView>();
            if (pv != null && !pv.IsMine) continue;
            if (pc.State != EPlayerState.Idle)
            {
                pc.SetState(EPlayerState.Idle);
                Debug.Log("[PauseMenuUI] 로컬 플레이어 → Idle");
            }
            break;
        }
    }
}
