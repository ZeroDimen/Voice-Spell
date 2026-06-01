using Photon.Pun;
using UnityEngine;

namespace VoiceSpell
{
    /// <summary>
    /// 발사체나 마법이 데미지를 입힐 수 있는 모든 객체가 구현하는 인터페이스.
    ///
    /// 구현체:
    /// - PlayerHealth (다른 플레이어)
    /// - Slime (몬스터)
    /// - 향후: 보스, 파괴 가능한 오브젝트 등
    ///
    /// 호출 패턴:
    ///   var dmg = collider.GetComponentInParent&lt;IDamageable&gt;();
    ///   if (dmg != null &amp;&amp; !dmg.IsDead)
    ///       dmg.RequestDamage(amount, attackerActorNumber, hitDirection);
    ///
    /// 구현체는 RequestDamage 안에서 자기 PhotonView 의 RpcTarget.All 로 RPC_TakeDamage
    /// 를 호출해 모든 클라이언트에 동기화한다. 직접 HP 차감은 하지 않는다.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>현재 사망 상태인지. true 면 추가 데미지 무시.</summary>
        bool IsDead { get; }

        /// <summary>
        /// 데미지 요청. 이 메서드는 (호출자) 클라이언트에서 호출되며,
        /// 구현체는 자기 PhotonView 의 RpcTarget.All 로 데미지 RPC 를 브로드캐스트해야 한다.
        /// </summary>
        /// <param name="damage">데미지량</param>
        /// <param name="attackerActorNumber">가해자 ActorNumber. 몬스터 등 NPC 면 -1.</param>
        /// <param name="hitDirection">피격 방향 (발사체 진행 방향). 넉백 계산에 사용. 기본 Vector3.zero.</param>
        void RequestDamage(int damage, int attackerActorNumber, Vector3 hitDirection = default);

        /// <summary>이 객체의 PhotonView (시전자 본인 식별 등에 사용).</summary>
        PhotonView PhotonView { get; }
    }
}
