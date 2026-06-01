using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// 라운드 시작 안내 UI — Waiting 상태일 때 표시.
///
/// 입력 방식:
/// - Master: Enter 키 (Numpad Enter 포함) → GameManager.BeginRound()
/// - 다른 클라: 안내문만 ("Waiting for host...")
///
/// 방장 교체 시 OnMasterClientSwitched 로 Host/Guest 안내 텍스트 즉시 갱신.
/// </summary>
public class RoundStartUI : MonoBehaviourPunCallbacks
{
    private Canvas _canvas;
    private GameObject _hostHintGo;
    private GameObject _guestHintGo;
    private bool _isWaiting;

    public static RoundStartUI CreateForScene()
    {
        var canvasGo = new GameObject("RoundStartUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 7;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // Master 안내
        var hostGo = new GameObject("HostHint", typeof(RectTransform));
        hostGo.transform.SetParent(canvasGo.transform, false);
        var hostText = hostGo.AddComponent<TextMeshProUGUI>();
        hostText.text = "Enter 키로 라운드 시작";
        hostText.fontSize = 36;
        // hostText.fontStyle = FontStyles.Bold;
        hostText.alignment = TextAlignmentOptions.Center;
        hostText.color = new Color(1f, 0.95f, 0.6f);
        hostText.raycastTarget = false;
        var hostRt = hostGo.GetComponent<RectTransform>();
        hostRt.anchorMin = new Vector2(0.5f, 0f);
        hostRt.anchorMax = new Vector2(0.5f, 0f);
        hostRt.pivot = new Vector2(0.5f, 0f);
        hostRt.sizeDelta = new Vector2(700f, 70f);
        hostRt.anchoredPosition = new Vector2(0f, 100f);

        // Guest 안내
        var guestGo = new GameObject("GuestHint", typeof(RectTransform));
        guestGo.transform.SetParent(canvasGo.transform, false);
        var guestText = guestGo.AddComponent<TextMeshProUGUI>();
        guestText.text = "호스트 대기 중...";
        guestText.fontSize = 28;
        guestText.alignment = TextAlignmentOptions.Center;
        guestText.color = new Color(0.9f, 0.9f, 0.7f, 0.9f);
        guestText.raycastTarget = false;
        var guestRt = guestGo.GetComponent<RectTransform>();
        guestRt.anchorMin = new Vector2(0.5f, 0f);
        guestRt.anchorMax = new Vector2(0.5f, 0f);
        guestRt.pivot = new Vector2(0.5f, 0f);
        guestRt.sizeDelta = new Vector2(600f, 50f);
        guestRt.anchoredPosition = new Vector2(0f, 100f);

        var ui = canvasGo.AddComponent<RoundStartUI>();
        ui._canvas = canvas;
        ui._hostHintGo = hostGo;
        ui._guestHintGo = guestGo;

        canvas.enabled = false;
        return ui;
    }

    // ─── MonoBehaviour ───

    private void Start()
    {
        StartCoroutine(SubscribeWhenReady());
    }

    private IEnumerator SubscribeWhenReady()
    {
        while (GameManager.Instance == null) yield return null;
        GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

        if (GameManager.Instance.CurrentState == EGameState.Waiting)
            HandleGameStateChanged(EGameState.Waiting, EGameState.Waiting);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
    }

    // ─── Photon 콜백 ───

    /// <summary>
    /// 방장이 바뀌면 Host/Guest 안내 텍스트를 즉시 갱신.
    /// 새 방장에게는 "Enter 키로 라운드 시작", 나머지에게는 "호스트 대기 중..." 표시.
    /// </summary>
    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log($"[RoundStartUI] 방장 교체 → ActorNr={newMasterClient.ActorNumber}");
        if (_isWaiting) ShowForCurrentRole();
    }

    // ─── 게임 상태 핸들러 ───

    private void HandleGameStateChanged(EGameState oldState, EGameState newState)
    {
        if (newState == EGameState.Waiting)
            ShowForCurrentRole();
        else
            HideAll();
    }

    private void ShowForCurrentRole()
    {
        if (_canvas != null) _canvas.enabled = true;
        _isWaiting = true;

        bool isMaster = !PhotonNetwork.IsConnected || PhotonNetwork.IsMasterClient;
        if (_hostHintGo != null) _hostHintGo.SetActive(isMaster);
        if (_guestHintGo != null) _guestHintGo.SetActive(!isMaster);
    }

    private void HideAll()
    {
        if (_canvas != null) _canvas.enabled = false;
        _isWaiting = false;
    }

    // ─── 입력 ───

    private void Update()
    {
        if (!_isWaiting) return;
        if (PhotonNetwork.IsConnected && !PhotonNetwork.IsMasterClient) return;
        if (Keyboard.current == null) return;

        bool enterPressed =
            (Keyboard.current.enterKey != null && Keyboard.current.enterKey.wasPressedThisFrame) ||
            (Keyboard.current.numpadEnterKey != null && Keyboard.current.numpadEnterKey.wasPressedThisFrame);

        if (enterPressed)
        {
            Debug.Log("[RoundStartUI] Enter 입력 → BeginRound");
            if (GameManager.Instance != null) GameManager.Instance.BeginRound();
        }
    }
}
