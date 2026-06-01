using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 별 점박이 깜빡임 — 알파 값을 부드럽게 펄스시켜 우주 느낌.
/// 각 별마다 무작위 위상 / 주파수 / 진폭으로 서로 다른 박자.
/// IntroSceneBuilder 가 모든 Star_N GameObject 에 자동 부착.
/// </summary>
[RequireComponent(typeof(Image))]
public class StarTwinkle : MonoBehaviour
{
    [Tooltip("기본 알파 (펄스 중심값)")]
    [Range(0f, 1f)] public float baseAlpha = 0.6f;

    [Tooltip("펄스 진폭 (기본 알파를 중심으로 ± 이 값)")]
    [Range(0f, 1f)] public float amplitude = 0.4f;

    [Tooltip("펄스 주파수 (rad/s)")]
    public float frequency = 1.5f;

    [Tooltip("시작 위상 (rad). 각 별마다 다르게 해 동기화 방지.")]
    public float phaseOffset = 0f;

    private Image _img;
    private Color _baseColor;

    private void Awake()
    {
        _img = GetComponent<Image>();
        _baseColor = _img.color;
    }

    private void Update()
    {
        float t = Time.time * frequency + phaseOffset;
        float alpha = baseAlpha + Mathf.Sin(t) * amplitude;
        alpha = Mathf.Clamp01(alpha);
        var c = _baseColor;
        c.a = alpha;
        _img.color = c;
    }
}
