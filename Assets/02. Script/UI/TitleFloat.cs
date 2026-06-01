using UnityEngine;

/// <summary>
/// 타이틀 부유 — anchoredPosition 을 사인 곡선으로 미세하게 움직여 떠 있는 느낌.
/// 글씨 크기에 영향 X (anchoredPosition만 수정 → CanvasScaler 가 알아서 스케일 적응).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class TitleFloat : MonoBehaviour
{
    [Tooltip("부유 진폭 (px, 1920x1080 기준)")]
    public float amplitude = 8f;

    [Tooltip("부유 주파수 (rad/s)")]
    public float frequency = 1.2f;

    [Tooltip("시작 위상 (rad)")]
    public float phaseOffset = 0f;

    private RectTransform _rt;
    private Vector2 _basePosition;

    private void Awake()
    {
        _rt = GetComponent<RectTransform>();
        _basePosition = _rt.anchoredPosition;
    }

    private void Update()
    {
        float offset = Mathf.Sin(Time.time * frequency + phaseOffset) * amplitude;
        _rt.anchoredPosition = _basePosition + new Vector2(0f, offset);
    }
}
