using System.Collections;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// 라운드 종료 화면 — Ended 상태일 때 표시. 승자 + Restart 안내.
///
/// 설계:
/// - 씬에 1개 (모든 클라가 자기 화면에 표시)
/// - GameManager.OnGameStateChanged 구독 → Ended 진입 시 표시
/// - 승자: GameManager.WinnerActorNumber 로 PhotonNetwork.PlayerList 에서 NickName 조회
/// - Restart 입력 (Enter 키): MasterClient 만 (D13 일관성)
///   - GameManager.RestartRound() (부활 + 새 라운드 자동 시작)
///
/// PlayerLevelUI / RoundStartUI / CountdownUI 와 같은 코드 빌드 캔버스 패턴. 영문.
/// RoundStartUI 와 동일한 Enter 키 입력 방식.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    private Canvas _canvas;
    private TextMeshProUGUI _winnerText;
    private GameObject _hostHintGo;     // Master 전용: "Press Enter to Restart"
    private GameObject _guestHintGo;    // Guest 전용: "Waiting for host..."
    private bool _isEnded;               // 현재 Ended 상태인지 (Update 입력 가드용)

    public static GameOverUI CreateForScene()
    {
        var canvasGo = new GameObject("GameOverUI_Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // ─── Dim background ───
        var bgGo = new GameObject("DimBg", typeof(RectTransform));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.5f);
        bgImg.raycastTarget = false;
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        // ─── Container ───
        var container = new GameObject("Container", typeof(RectTransform));
        container.transform.SetParent(canvasGo.transform, false);
        var rt = container.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(720f, 400f);

        // ─── Title ───
        var titleGo = new GameObject("Title", typeof(RectTransform));
        titleGo.transform.SetParent(container.transform, false);
        var titleText = titleGo.AddComponent<TextMeshProUGUI>();
        titleText.text = "라운드 종료";
        titleText.fontSize = 60;
        // titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.9f, 0.6f);
        titleText.raycastTarget = false;
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.65f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;

        // ─── Winner ───
        var winnerGo = new GameObject("Winner", typeof(RectTransform));
        winnerGo.transform.SetParent(container.transform, false);
        var winnerText = winnerGo.AddComponent<TextMeshProUGUI>();
        winnerText.text = "승자: ...";
        winnerText.fontSize = 36;
        winnerText.alignment = TextAlignmentOptions.Center;
        winnerText.color = new Color(1f, 1f, 1f);
        winnerText.raycastTarget = false;
        var winnerRt = winnerGo.GetComponent<RectTransform>();
        winnerRt.anchorMin = new Vector2(0f, 0.30f);
        winnerRt.anchorMax = new Vector2(1f, 0.65f);
        winnerRt.offsetMin = Vector2.zero;
        winnerRt.offsetMax = Vector2.zero;

        // ─── Host 안내: "Press Enter to Restart" ───
        var hostGo = new GameObject("HostHint", typeof(RectTransform));
        hostGo.transform.SetParent(container.transform, false);
        var hostText = hostGo.AddComponent<TextMeshProUGUI>();
        hostText.text = "Enter 키로 다시 시작";
        hostText.fontSize = 32;
        // hostText.fontStyle = FontStyles.Bold;
        hostText.alignment = TextAlignmentOptions.Center;
        hostText.color = new Color(0.7f, 1f, 0.7f);
        hostText.raycastTarget = false;
        var hostRt = hostGo.GetComponent<RectTransform>();
        hostRt.anchorMin = new Vector2(0f, 0f);
        hostRt.anchorMax = new Vector2(1f, 0.30f);
        hostRt.offsetMin = Vector2.zero;
        hostRt.offsetMax = Vector2.zero;

        // ─── Guest 안내: "Waiting for host to restart..." ───
        var guestGo = new GameObject("GuestHint", typeof(RectTransform));
        guestGo.transform.SetParent(container.transform, false);
        var guestText = guestGo.AddComponent<TextMeshProUGUI>();
        guestText.text = "호스트 대기 중...";
        guestText.fontSize = 26;
        guestText.alignment = TextAlignmentOptions.Center;
        guestText.color = new Color(0.9f, 0.9f, 0.7f, 0.9f);
        guestText.raycastTarget = false;
        var guestRt = guestGo.GetComponent<RectTransform>();
        guestRt.anchorMin = new Vector2(0f, 0f);
        guestRt.anchorMax = new Vector2(1f, 0.30f);
        guestRt.offsetMin = Vector2.zero;
        guestRt.offsetMax = Vector2.zero;

        var ui = canvasGo.AddComponent<GameOverUI>();
        ui._canvas = canvas;
        ui._winnerText = winnerText;
        ui._hostHintGo = hostGo;
        ui._guestHintGo = guestGo;

        canvas.enabled = false;
        return ui;
    }

    private void Start()
    {
        StartCoroutine(SubscribeWhenReady());
    }

    private IEnumerator SubscribeWhenReady()
    {
        while (GameManager.Instance == null) yield return null;
        GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

        // 이미 Ended 면 즉시 표시
        if (GameManager.Instance.CurrentState == EGameState.Ended)
            HandleGameStateChanged(EGameState.InProgress, EGameState.Ended);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
    }

    private void HandleGameStateChanged(EGameState oldState, EGameState newState)
    {
        if (newState == EGameState.Ended)
            ShowResult();
        else
            HideResult();
    }

    private void ShowResult()
    {
        if (_canvas != null) _canvas.enabled = true;
        _isEnded = true;

        // 승자 NickName 조회
        int winnerActor = GameManager.Instance != null ? GameManager.Instance.WinnerActorNumber : -1;
        string winnerName = "무승부";
        if (winnerActor > 0 && PhotonNetwork.IsConnected && PhotonNetwork.CurrentRoom != null)
        {
            var p = PhotonNetwork.CurrentRoom.GetPlayer(winnerActor);
            if (p != null && !string.IsNullOrEmpty(p.NickName)) winnerName = p.NickName;
            else winnerName = $"플레이어 {winnerActor}";
        }
        else if (winnerActor > 0)
        {
            winnerName = $"플레이어 {winnerActor}";
        }

        if (_winnerText != null) _winnerText.text = $"승자: {winnerName}";

        // 안내 텍스트 — Master / Guest 분기
        bool isMaster = !PhotonNetwork.IsConnected || PhotonNetwork.IsMasterClient;
        if (_hostHintGo != null) _hostHintGo.SetActive(isMaster);
        if (_guestHintGo != null) _guestHintGo.SetActive(!isMaster);
    }

    private void HideResult()
    {
        if (_canvas != null) _canvas.enabled = false;
        _isEnded = false;
    }

    private void Update()
    {
        // Ended 상태 + Master + Enter 키 입력 시 라운드 재시작
        if (!_isEnded) return;
        if (PhotonNetwork.IsConnected && !PhotonNetwork.IsMasterClient) return;
        if (Keyboard.current == null) return;

        bool enterPressed =
            (Keyboard.current.enterKey != null && Keyboard.current.enterKey.wasPressedThisFrame) ||
            (Keyboard.current.numpadEnterKey != null && Keyboard.current.numpadEnterKey.wasPressedThisFrame);

        if (enterPressed)
        {
            Debug.Log("[GameOverUI] Enter 입력 → RestartRound");
            if (GameManager.Instance != null) GameManager.Instance.RestartRound();
        }
    }
}
