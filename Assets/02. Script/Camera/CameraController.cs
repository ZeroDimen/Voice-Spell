using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;

/// <summary>
/// 3인칭 궤도(Orbit) 카메라.
/// - 마우스 X로 좌우(yaw), 마우스 Y로 상하(pitch) 회전
/// - 플레이어 뒤·위에서 일정 거리만큼 따라감 (LateUpdate에서 부드럽게 보간)
/// - 카메라와 타겟 사이에 벽이 있으면 SphereCast로 가까이 당겨옴
/// - 로컬 플레이어를 자동 탐색 (Photon: photonView.IsMine, 단독플레이: 첫 PlayerController)
/// - 우클릭/좌클릭 없이 항상 마우스 회전, ESC로 커서 잠금 토글
/// 이 스크립트는 씬의 Main Camera에 부착합니다.
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("타겟")]
    [Tooltip("따라갈 대상. 비워두면 로컬 플레이어를 자동 탐색합니다.")]
    [SerializeField] private Transform target;
    [Tooltip("타겟의 발 위치가 아닌 가슴/머리 높이를 바라보도록 보정")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);

    [Header("거리/줌")]
    [SerializeField] private float distance = 4.5f;
    [SerializeField] private float minDistance = 1.5f;
    [SerializeField] private float maxDistance = 8f;
    [SerializeField] private float zoomSpeed = 2f;

    [Header("마우스 감도")]
    [SerializeField] private float mouseSensitivityX = 0.15f;
    [SerializeField] private float mouseSensitivityY = 0.12f;
    [SerializeField] private bool invertY = false;

    [Header("Pitch 제한 (도)")]
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 70f;

    [Header("부드러움")]
    [Tooltip("위치 따라가기 부드러움. 작을수록 빠르게 추적")]
    [SerializeField] private float positionSmoothTime = 0.05f;
    [Tooltip("거리 보정 부드러움(벽 충돌 시 줄어들 때)")]
    [SerializeField] private float distanceSmoothTime = 0.1f;

    [Header("벽 충돌 처리")]
    [SerializeField] private LayerMask collisionMask = ~0; // 기본 모든 레이어
    [SerializeField] private float collisionRadius = 0.25f;
    [SerializeField] private float collisionPadding = 0.15f; // 충돌점에서 살짝 떨어지기

    [Header("초기 상태")]
    [SerializeField] private float initialYaw = 0f;
    [SerializeField] private float initialPitch = 15f;
    [SerializeField] private bool lockCursorOnStart = true;

    // 내부 상태
    private float _yaw;
    private float _pitch;
    private float _currentDistance;
    private float _distanceVelocity;
    private Vector3 _positionVelocity;
    private bool _cursorLocked;

    // 자동 탐색 재시도용 타이머
    private float _findTargetCooldown;

    private void Awake()
    {
        _yaw = initialYaw;
        _pitch = initialPitch;
        _currentDistance = distance;
    }

    private void Start()
    {
        if (lockCursorOnStart) SetCursorLock(true);
    }

    private void OnEnable()
    {
        // 마우스가 비활성 상태에서 카메라가 켜져도 자연스럽게 시작
        _positionVelocity = Vector3.zero;
        _distanceVelocity = 0f;
    }

    private void Update()
    {
        // 타겟 자동 탐색 (Photon Instantiate가 늦게 일어나므로 주기적으로 재시도)
        if (target == null)
        {
            _findTargetCooldown -= Time.unscaledDeltaTime;
            if (_findTargetCooldown <= 0f)
            {
                _findTargetCooldown = 0.25f;
                target = FindLocalPlayer();
            }
        }

        HandleCursorToggle();
        HandleMouseLook();
        HandleZoom();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // 1) 회전 계산 (yaw·pitch → 쿼터니언)
        var rotation = Quaternion.Euler(_pitch, _yaw, 0f);

        // 2) 타겟 기준 피벗 위치 (어깨/가슴 높이)
        var pivot = target.position + targetOffset;

        // 3) 원하는 카메라 위치 = 피벗에서 회전 방향 뒤쪽으로 distance만큼
        // SphereCast로 벽이 있으면 거리를 줄임
        var desiredDistance = ResolveDistanceWithCollision(pivot, rotation);

        // 거리는 부드럽게 보간 (튀는 것 방지)
        _currentDistance = Mathf.SmoothDamp(_currentDistance, desiredDistance, ref _distanceVelocity, distanceSmoothTime);

        var desiredPosition = pivot - rotation * Vector3.forward * _currentDistance;

        // 4) 위치 부드럽게 추적
        // 위치는 즉시 적용 (마우스 관성/드리프트 제거)
        transform.position = desiredPosition;

        // 5) 회전은 즉시 적용 (지연되면 마우스 입력감이 둔해짐)
        transform.rotation = rotation;
    }

    // --- 입력 처리 ---

    private void HandleMouseLook()
    {
        if (Mouse.current == null) return;
        // 커서가 잠겨있지 않을 땐 회전 안 함 (UI 조작 중일 가능성)
        if (!_cursorLocked) return;

        var delta = Mouse.current.delta.ReadValue();
        _yaw += delta.x * mouseSensitivityX;
        var pitchDelta = delta.y * mouseSensitivityY;
        _pitch += invertY ? pitchDelta : -pitchDelta;
        _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
    }

    private void HandleZoom()
    {
        if (Mouse.current == null) return;
        var scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            // scroll은 보통 ±120 단위로 들어옴. 정규화.
            distance -= Mathf.Sign(scroll) * zoomSpeed * Time.unscaledDeltaTime * 10f;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }

private void HandleCursorToggle()
    {
        if (Keyboard.current == null) return;
        // ESC 소유권은 PauseMenuUI 로 이전.
        // 싸싧 PauseMenuUI 가 Cursor.lockState 를 직접 관리하므로 여기선 제거.
        // 왼클릭으로 다시 잠글기 — PauseMenu 가 닫힐 뒤 커서를 잠그므로 여기선 유지
        if (!_cursorLocked && Mouse.current != null
            && Mouse.current.leftButton.wasPressedThisFrame
            && !PauseMenuUI.IsPaused)
        {
            SetCursorLock(true);
        }

        // PauseMenuUI 가 열린 동안은 _cursorLocked 를 false 로 유지
        if (PauseMenuUI.IsPaused && _cursorLocked)
        {
            _cursorLocked = false;
        }
        else if (!PauseMenuUI.IsPaused && !_cursorLocked)
        {
            // PauseMenu 닫힌 직후 야면 잠금 복원
            // (선택적으로: Resume() 에서 Cursor.lockState 를이미 Locked 으로 설정하므로
            //  한 프레임 다음 Update에 여기서 동기화)
            _cursorLocked = true;
        }
    }

    private void SetCursorLock(bool locked)
    {
        _cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // --- 충돌 처리 ---

    private float ResolveDistanceWithCollision(Vector3 pivot, Quaternion rotation)
    {
        var dir = -(rotation * Vector3.forward); // pivot에서 카메라 쪽으로 가는 방향
        if (Physics.SphereCast(pivot, collisionRadius, dir, out var hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            return Mathf.Max(minDistance, hit.distance - collisionPadding);
        }
        return distance;
    }

    // --- 타겟 탐색 ---

    private Transform FindLocalPlayer()
    {
        // 씬에 있는 모든 PlayerController 찾기 (활성화된 것만)
        var players = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (players == null || players.Length == 0) return null;

        // Photon 연결 중이면 IsMine만, 아니면 첫번째 (단독플레이)
        if (PhotonNetwork.IsConnected)
        {
            foreach (var p in players)
            {
                var pv = p.GetComponent<PhotonView>();
                if (pv != null && pv.IsMine) return p.transform;
            }
            return null;
        }
        return players[0].transform;
    }

    // 외부에서 타겟을 명시적으로 지정하고 싶을 때
    public void SetTarget(Transform t) => target = t;
}
