using UnityEngine;

/// <summary>
/// 맵 거점 마커 — 슬라임 스폰존 + 시각 표시.
///
/// 동작:
/// - MapBuilder 가 맵 생성 시 거점 위치마다 이 컴포넌트 부착된 빈 GameObject 배치
/// - MonsterSpawner 가 모든 CapturePoint 찾아 각 위치 반경 spawnRadius 안에 슬라임 스폰
/// - tag = "CapturePoint" 로 검색 가능
///
/// 시각:
/// - Gizmos 로 씬 뷰에 색상 구체 + 영역 표시 (Editor 전용)
/// - Optional: 자식으로 머티리얼 인스턴스 + Cylinder 깃대 등 둘 수 있음 (MapBuilder 가 처리)
/// </summary>
public class CapturePoint : MonoBehaviour
{
    [Header("기본 설정")]
    [Tooltip("거점 식별자 (1, 2, 3...)")]
    [SerializeField] private int pointId = 1;

    [Tooltip("거점 색상 (시각 구분용)")]
    [SerializeField] private Color pointColor = Color.red;

    [Tooltip("슬라임 스폰존 반경")]
    [SerializeField] private float spawnRadius = 5f;

    public int PointId => pointId;
    public Color PointColor => pointColor;
    public float SpawnRadius => spawnRadius;

    public void Init(int id, Color color, float radius)
    {
        pointId = id;
        pointColor = color;
        spawnRadius = radius;
    }

    private void OnDrawGizmos()
    {
        // 거점 중심 구체 (반투명)
        Gizmos.color = new Color(pointColor.r, pointColor.g, pointColor.b, 0.4f);
        Gizmos.DrawSphere(transform.position + Vector3.up * 0.5f, 0.6f);

        // 스폰존 (와이어프레임)
        Gizmos.color = new Color(pointColor.r, pointColor.g, pointColor.b, 0.7f);
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
