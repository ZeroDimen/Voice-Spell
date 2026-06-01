using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using static Constants;

public class PlayerController : MonoBehaviourPun
{
    [Header("이동")] 
    [SerializeField] [Range(1, 5)] private float breakForce = 1f;
    public float BreakForce => breakForce;
    
    [SerializeField] private float jumpHeight = 2f;
    
    // 컴포넌트 캐싱
    private Animator _animator;
    private PlayerInput _playerInput;
    private CharacterController _characterController;
    
    // 상태 정보
    public EPlayerState State; 
    private Dictionary<EPlayerState,ICharacterState> _states;
    
    // 캐릭터 이동 정보
    private float _velocityY;

    // 슬로우 효과 (FrostBolt 명중 시 둘화 등)
    private float _slowMultiplier = 1f;
    private float _slowEndTime;
    private float _stackedSlowPercent;
    
    private void Awake()
    {
        // 컴포넌트 초기화
        _animator = GetComponent<Animator>();
        _playerInput = GetComponent<PlayerInput>();
        _characterController = GetComponent<CharacterController>();
        
        
        // 상태 객체 초기화
        var playerStateIdle = new PlayerStateIdle(this,  _animator, _playerInput);
        var playerStateMove = new PlayerStateMove(this,  _animator, _playerInput);
        var playerStateJump = new PlayerStateJump(this,  _animator, _playerInput);

        _states = new Dictionary<EPlayerState, ICharacterState>
        {
            { EPlayerState.Idle, playerStateIdle },
            { EPlayerState.Move, playerStateMove },
            { EPlayerState.Jump, playerStateJump },
        };
    }
    
    private void OnEnable()
    {
        // 상태 초기화
        State = EPlayerState.Idle;
        
        _playerInput.camera = Camera.main;
    }

    private void Update()
    {
        // 애니메이션 속도 합성은 모든 클라이언트에서 각자 갱신
        // — "A 가 B 를 볼 때 B 가 느려져 보여" 표시되면서
        // — _slowMultiplier 는 RPC 로 모두 동기화되어 있다.
        // PhotonAnimatorView 가 root motion 만 동기화하므로, 각 클라이언트가
        // 자기 화면에서 Animator.speed 를 독립 적용해야 다른 플레이어의
        // 느림 표현이 더 자연스럽게 나타난다.
        float slowFactor = (Time.time < _slowEndTime) ? _slowMultiplier : 1f;
        if (Time.time >= _slowEndTime && _stackedSlowPercent > 0f)
            _stackedSlowPercent = 0f;
        var pl = GetComponent<PlayerLevel>();
        if (_animator != null)
        {
            float baseSpeed = pl != null ? pl.SpeedMultiplier : 1f;
            _animator.speed = baseSpeed * slowFactor;
        }

        // 이동 입력 / 상태 처리는 본인만 (다른 플레이어는 PhotonView 로 동기화)
        if (photonView.IsMine)
        {
            // 카운트다운 중에만 입력 차단 — 공평한 라운드 시작. Waiting/InProgress/Ended 에서는 자유 이동 가능
            // 일시정지 중 입력 차단
            if (PauseMenuUI.IsPaused) return;
            // 카운트다운 중에만 입력 차단
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == EGameState.Countdown)
                return;
            _states[State].Update();
        }
    }
    
    // 새로운 상태를 할당하는 함수
    public void SetState(EPlayerState state)
    {
        if (State == state || !photonView.IsMine) return;
         _states[State].Exit();
        State = state;
         _states[State].Enter();
    }
    
    // 점프
    public void Jump()
    {
        if (!_characterController.isGrounded) return;
        _velocityY = Mathf.Sqrt(jumpHeight * -2f * Gravity);
    }
    
    private void OnAnimatorMove()
    {
        // 원격 클라이언트는 PhotonTransformView 가 위치를 동기화하므로
        // _characterController.Move 를 호출하면 Y축 동기화를 덮어쓰게 됨.
        // 점프 시 Y 변화가 원격 화면에 안 보이는 버그 원인.
        if (!photonView.IsMine) return;

        
        Vector3 movePosition;
        if (_characterController.isGrounded)
        {
            movePosition = _animator.deltaPosition;            
        }
        else
        {
            movePosition = _characterController.velocity * Time.deltaTime;
        }
        
        _velocityY += Gravity * Time.deltaTime;
        movePosition.y = _velocityY * Time.deltaTime;
        _characterController.Move(movePosition);
    }

    // ─── 슬로우 메카니즘 (FrostBolt 명중 시 둘화 등) ───

    /// <summary>
    /// 슬로우 적용 요청. 호출자 측에서 쓰며, 모든 클라이언트에 RPC 로 전파되어 일관성 유지.
    /// </summary>
    /// <summary>
    /// 위치 초기화 — CharacterController 는 transform.position 직접 설정이 무시되므로 토글 패턴.
    /// IsMine 흐름에서만 호출 (원경 함수 호출자가 이미 본인 클라이언트 제한 적용 설계).
    /// </summary>
    public void ResetPosition(Vector3 worldPosition)
    {
        if (_characterController != null)
        {
            _characterController.enabled = false;
            transform.position = worldPosition;
            _characterController.enabled = true;
        }
        else
        {
            transform.position = worldPosition;
        }
        Debug.Log($"[PlayerController] 위치 초기화 — ViewID={photonView.ViewID}, pos={worldPosition}");
    }

    public void RequestApplySlow(float duration, float multiplier)
    {
        photonView.RPC(nameof(RPC_ApplySlow), RpcTarget.All, duration, multiplier);
    }

    public void RequestApplyStackingSlow(float duration, float incrementPercent, float maxSlowPercent)
    {
        photonView.RPC(nameof(RPC_ApplyStackingSlow), RpcTarget.All, duration, incrementPercent, maxSlowPercent);
    }

    [PunRPC]
    private void RPC_ApplySlow(float duration, float multiplier)
    {
        // 이미 더 강한 슬로우 적용중이면 덮어쓰지 않음
        if (Time.time < _slowEndTime && multiplier >= _slowMultiplier) return;

        _slowMultiplier = Mathf.Clamp01(multiplier);
        _slowEndTime = Time.time + duration;
    }

    [PunRPC]
    private void RPC_ApplyStackingSlow(float duration, float incrementPercent, float maxSlowPercent)
    {
        if (Time.time >= _slowEndTime)
            _stackedSlowPercent = 0f;

        _stackedSlowPercent = Mathf.Min(maxSlowPercent, _stackedSlowPercent + incrementPercent);
        _slowMultiplier = Mathf.Clamp01(1f - _stackedSlowPercent);
        _slowEndTime = Time.time + duration;
    }
}
