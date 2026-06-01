using UnityEngine;

public class Constants
{
    public const float Gravity = -9.81f;
    
    // ----------------------------------------
    // Layer Mask
    public static LayerMask GroundLayerMask => LayerMask.GetMask("Ground");
    
    // Player 상태
    public enum EPlayerState
    {
        Idle,
        Move,
        Jump,
    }
    
    // 시작 마법 종류 (GAME_DESIGN.md §6.3)
    public enum ESpellElement
    {
        Fire,   // "불타라" — 화염구 계열
        Ice,    // "얼음" / "빙결" — 서릿볼트 계열 (명중 시 0.5초 둘화)
    }

    // 게임 라운드 상태 (GAME_DESIGN.md §6.4)
    public enum EGameState
    {
        Waiting,    // 입장 와료, MasterClient 의 시작 대기 (D9 단순화 - 돐다운도 아직)
        Countdown,  // "3..2..1..시작!" 카운트다운 중
        InProgress, // 실제 게임 진행 중
        Ended,      // 마지막 1명 생존 — 결과 화면 표시, 다시 하기 대기
    }
    // Player 애니메이터 파라미터
    public static readonly int PlayerAniParamIdle = Animator.StringToHash("idle");
    public static readonly int PlayerAniParamMove = Animator.StringToHash("move");
    public static readonly int PlayerAniParamJump = Animator.StringToHash("jump");
    public static readonly int PlayerAniParamMoveSpeed = Animator.StringToHash("move_speed");
    public static readonly int PlayerAniParamGroundDistance = Animator.StringToHash("ground_distance");
}