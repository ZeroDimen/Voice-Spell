using Photon.Pun;
using TMPro;
using UnityEngine;

/// <summary>
/// IntroScene 의 이름 입력 UI. Play 버튼을 누르면:
/// 1) InputField 에서 이름을 받아 PhotonNetwork.NickName 에 설정
/// 2) PlayerPrefs 에 저장(다음 실행 때 자동 채움)
/// 3) NetworkManager.OnMaltiPlayButton() 호출 → 서버 접속 → MainScene 이동
///
/// 사용법: Play 버튼의 OnClick 을 NetworkManager.OnMaltiPlayButton 에서
///         IntroNameInput.CommitAndPlay 로 변경 (이 컴포넌트가 알아서 NetworkManager 호출).
/// </summary>
public class IntroNameInput : MonoBehaviour
{
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private NetworkManager networkManager;

    [Tooltip("PlayerPrefs 키 (다음 실행 시 자동 채움)")]
    [SerializeField] private string playerPrefsKey = "PlayerName";

    [Tooltip("이름 비어있을 때의 폴백")]
    [SerializeField] private string defaultName = "Player";

    [Tooltip("최대 글자 수")]
    [SerializeField] private int maxLength = 12;

    private void Start()
    {
        if (networkManager == null)
            networkManager = FindFirstObjectByType<NetworkManager>();

        if (nameInput != null)
        {
            nameInput.characterLimit = maxLength;
            string saved = PlayerPrefs.GetString(playerPrefsKey, "");
            if (!string.IsNullOrEmpty(saved))
            {
                nameInput.text = saved;
            }
        }
    }

    /// <summary>Play 버튼 OnClick 에서 호출.</summary>
    public void CommitAndPlay()
    {
        string n = nameInput != null ? nameInput.text : null;
        if (n != null) n = n.Trim();
        if (string.IsNullOrEmpty(n)) n = defaultName;
        if (n.Length > maxLength) n = n.Substring(0, maxLength);

        PhotonNetwork.NickName = n;
        PlayerPrefs.SetString(playerPrefsKey, n);
        PlayerPrefs.Save();

        Debug.Log($"[IntroNameInput] PlayerName 설정: \"{n}\" → 멀티 접속 시작");

        if (networkManager != null)
        {
            networkManager.OnMaltiPlayButton();
        }
        else
        {
            Debug.LogError("[IntroNameInput] NetworkManager 를 찾을 수 없습니다.");
        }
    }
}
