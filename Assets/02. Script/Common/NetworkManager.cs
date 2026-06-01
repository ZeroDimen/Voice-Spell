using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    private string gameVersion = "1";

    void Awake()
    {
        Screen.SetResolution(1920, 1080, false); // 해상도 설정
        PhotonNetwork.SendRate = 60; // 내 컴퓨터 게임 정보에 대한 전송률
        PhotonNetwork.SerializationRate = 30; // Photon View 관측 중인 대상에 대한 전송률
        PhotonNetwork.GameVersion = gameVersion; // 버전 설정
    }

    public void OnMaltiPlayButton()
    {
        PhotonNetwork.ConnectUsingSettings();
        Debug.Log("멀티 플레이");
    }

        public override void OnConnectedToMaster()
    {
        // IntroScene 에서만 방 입장 시도.
        // 나가기 등으로 MainScene 에서 Disconnect 후 재접속되면
        // OnConnectedToMaster 가 다시 발생하는데, 이때 방 재입장을 막아
        // MainScene 강제 진입 루프를 방지한다.
        if (SceneManager.GetActiveScene().name != "IntroScene") return;
        PhotonNetwork.JoinOrCreateRoom("Room", new RoomOptions { MaxPlayers = 20 }, null);
        Debug.Log("서버 접속 완료");
    }


    public override void OnJoinedRoom()
    {
        PhotonNetwork.LoadLevel(1);
        Debug.Log("씬 전환");
    }
}