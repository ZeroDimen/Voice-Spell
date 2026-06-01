using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// IntroScene 의 "설명" 버튼 컴포넌트.
/// 버튼 클릭 시 HowToPlayUI 를 동적 생성/표시.
/// 두 번 누르면 기존 인스턴스 재사용 (중복 생성 방지).
/// </summary>
[RequireComponent(typeof(Button))]
public class IntroHowToPlayButton : MonoBehaviour
{
    private HowToPlayUI _ui;

    private void Awake()
    {
        var btn = GetComponent<Button>();
        btn.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        if (_ui == null)
        {
            _ui = HowToPlayUI.CreateForScene();
        }
        _ui.Show();
    }
}
