using Photon.Pun;
using UnityEngine;

/// <summary>
/// 시전/충돌 SFX 를 모든 클라이언트에 동기화하여 재생하는 게이트웨이.
/// 발사체가 PhotonNetwork.Destroy 로 즉시 사라지더라도, RPC 송출은 항상 살아있는
/// 시전자(Player) 의 PhotonView 에서 하므로 RPC 가 누락되지 않는다.
///
/// 거리 기반 감쇠:
/// - 받는 쪽이 AudioSource.PlayClipAtPoint(clip, pos, vol) 로 3D 임시 AudioSource 를 만들어 재생
/// - 임시 AudioSource 는 spatialBlend=1 (3D), 기본 rolloff 로 거리에 따라 자연스럽게 작아짐
/// - maxAudibleDistance 를 넘으면 RPC 도착해도 무시(불필요한 처리 절약)
///
/// 사용:
/// VoiceSpellCaster:  caster.SfxBroadcaster.PlayCastSfxAt(keyword, pos);
/// Fireball:          caster.SfxBroadcaster.PlayImpactSfxAt(keyword, pos);
/// </summary>
[RequireComponent(typeof(PhotonView))]
public class SfxBroadcaster : MonoBehaviourPun
{
    [Header("거리 감쇠")]
    [Tooltip("이 거리(m) 보다 멀면 SFX 를 재생하지 않는다. 0 이면 거리 무시.")]
    [SerializeField] private float maxAudibleDistance = 40f;

    [Tooltip("PlayClipAtPoint 대신 직접 AudioSource 를 만들어 더 정밀하게 제어")]
    [SerializeField] private bool useCustomAudioSource = true;

    [Header("3D 음원 설정 (useCustomAudioSource=true 일 때)")]
    [SerializeField] private float minDistance = 2f;
    [SerializeField] private float maxDistance = 30f;
    [SerializeField] private AudioRolloffMode rolloff = AudioRolloffMode.Linear;

    /// <summary>VoiceSpellCaster 가 자기 시전 SFX 를 모두에게 보낸다.</summary>
    public void PlayCastSfxAt(string keyword, Vector3 worldPos)
    {
        photonView.RPC(nameof(RPC_PlayCastSfx), RpcTarget.All, keyword, worldPos);
    }

    /// <summary>Fireball/HealSpell/ShieldSpell 등이 caster 의 SfxBroadcaster 로 호출한다.</summary>
    public void PlayImpactSfxAt(string keyword, Vector3 worldPos)
    {
        photonView.RPC(nameof(RPC_PlayImpactSfx), RpcTarget.All, keyword, worldPos);
    }

    [PunRPC]
    public void RPC_PlayCastSfx(string keyword, Vector3 worldPos)
    {
        var entry = GetEntry(keyword);
        if (entry == null) return;
        Play(entry.castSfx, worldPos, entry.sfxVolume);
    }

    [PunRPC]
    public void RPC_PlayImpactSfx(string keyword, Vector3 worldPos)
    {
        var entry = GetEntry(keyword);
        if (entry == null) return;
        Play(entry.impactSfx, worldPos, entry.sfxVolume);
    }

    private static SpellEntry GetEntry(string keyword)
    {
        var db = SpellDatabase.GetRuntime();
        return db != null ? db.FindByKeyword(keyword) : null;
    }

    private void Play(AudioClip clip, Vector3 pos, float volume)
    {
        if (clip == null) return;

        // 거리 컷오프 (들리지도 않을 위치는 처리 생략)
        var listener = Camera.main != null ? Camera.main.transform.position
                                           : Vector3.zero;
        if (maxAudibleDistance > 0f &&
            Vector3.Distance(listener, pos) > maxAudibleDistance)
            return;

        if (!useCustomAudioSource)
        {
            AudioSource.PlayClipAtPoint(clip, pos, volume);
            return;
        }

        // 직접 임시 GameObject + AudioSource 를 만들어 더 정밀한 3D 설정 사용
        var go = new GameObject("SFX_OneShot_" + clip.name);
        go.transform.position = pos;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.spatialBlend = 1f;             // 완전 3D
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.rolloffMode = rolloff;
        src.dopplerLevel = 0f;
        src.playOnAwake = false;
        src.Play();
        Object.Destroy(go, clip.length + 0.2f);
    }
}
