using Photon.Pun;
using TMPro;
using UnityEngine;

/// <summary>
/// 플레이어 머리 위에 떠 있는 닉네임 라벨.
/// - photonView.Owner.NickName 을 자동으로 가져와 텍스트로 표시
/// - 매 프레임 메인 카메라 쪽으로 회전(빌보드)
/// - 본인 캐릭터의 텍스트도 동일하게 보임 (원하면 IsMine 인 경우 비활성도 가능)
///
/// 권장 배치:
///   Player 프리팹의 자식 GameObject "NameTag" 에 World Space Canvas 를 넣고
///   그 자식으로 TextMeshProUGUI 를 둔 뒤, NameTag 루트 또는 Canvas 에 본 컴포넌트를 부착.
/// </summary>
public class PlayerNameTag : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    [Tooltip("이 컴포넌트가 회전시킬 트랜스폼. 비워두면 자기 자신.")]
    [SerializeField] private Transform billboardTarget;
    [Tooltip("카메라 정면을 보는 대신 카메라 forward 와 동일 방향으로 정렬 (글자 뒤집힘 방지).")]
    [SerializeField] private bool alignWithCameraForward = true;
    [Tooltip("본인 (IsMine) 캐릭터의 이름에 적용할 스케일 배율. 본인 화면에서 자기 이름이 자축 더 작게 보이도록 하는 데 사용.")]
    [SerializeField, Range(0.1f, 1f)] private float localPlayerScale = 0.55f;


    private PhotonView _ownerView;
    private Camera _cam;

    private void Awake()
    {
        if (billboardTarget == null) billboardTarget = transform;
        _ownerView = GetComponentInParent<PhotonView>();

        // 본인 (IsMine) 캴프롌트면 이름 태그를 상대적으로 작게 조정
        if (_ownerView != null && _ownerView.IsMine)
        {
            billboardTarget.localScale = billboardTarget.localScale * localPlayerScale;
        }
    }

    private void OnEnable()
    {
        UpdateLabel();
    }

    private void Start()
    {
        UpdateLabel();
    }

    private void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        // 빌보드: 카메라가 보는 방향과 같게 회전 → 글자가 항상 정면으로 보임
        if (alignWithCameraForward)
        {
            billboardTarget.rotation = Quaternion.LookRotation(_cam.transform.forward, Vector3.up);
        }
        else
        {
            // 정확히 카메라 위치를 향하게
            var dir = billboardTarget.position - _cam.transform.position;
            if (dir.sqrMagnitude > 0.0001f)
                billboardTarget.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        // 닉네임이 늦게 들어오는 경우 대비 (룸 입장 직후 첫 몇 프레임)
        if (label != null && string.IsNullOrEmpty(label.text))
            UpdateLabel();
    }

    private void UpdateLabel()
    {
        if (label == null) return;

        string nick = "Player";
        if (_ownerView != null && _ownerView.Owner != null
            && !string.IsNullOrEmpty(_ownerView.Owner.NickName))
        {
            nick = _ownerView.Owner.NickName;
        }
        label.text = nick;
    }
}
