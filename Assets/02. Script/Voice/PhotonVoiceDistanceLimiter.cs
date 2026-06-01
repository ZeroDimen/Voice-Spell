using UnityEngine;
using Photon.Voice.Unity;

/// <summary>
/// Forces Photon Voice 2 speaker AudioSources to use 3D distance attenuation.
/// PhotonVoiceView links a Speaker during Start, so this runs earlier in Awake.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class PhotonVoiceDistanceLimiter : MonoBehaviour
{
    [Header("Photon Voice 3D Attenuation")]
    [Tooltip("Maximum voice hearing distance in meters.")]
    [SerializeField] private float maxVoiceDistance = 15f;

    [Tooltip("Voice is not attenuated within this distance.")]
    [SerializeField] private float minVoiceDistance = 1f;

    [Tooltip("Configure every AudioSource on each Photon Voice Speaker GameObject.")]
    [SerializeField] private bool configureAllSourcesOnSpeakerObject = true;

    private void Awake()
    {
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void Start()
    {
        Apply();
    }

    /// <summary>Reapply after inspector changes or runtime Speaker setup.</summary>
    public void Apply()
    {
        var speakers = GetComponentsInChildren<Speaker>(true);
        foreach (var speaker in speakers)
        {
            if (speaker == null) continue;

            if (configureAllSourcesOnSpeakerObject)
            {
                var sources = speaker.GetComponents<AudioSource>();
                foreach (var source in sources) ConfigureSource(source);
            }
            else
            {
                ConfigureSource(speaker.GetComponent<AudioSource>());
            }
        }
    }

    private void ConfigureSource(AudioSource source)
    {
        if (source == null) return;

        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = minVoiceDistance;
        source.maxDistance = maxVoiceDistance;
        source.dopplerLevel = 0f;
    }
}
