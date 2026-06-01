# Voice Spell v2 Work Plan

> 기준 문서: `CLAUDE.md`, `GAME_DESIGN.md`
> 목표: v1의 "음성으로 시전하는 PvPvE 성장 배틀로얄" 재미를 유지하면서, v2 확장 요소를 작은 단위로 순차 적용한다.

## v2 핵심 방향

- 새 기능은 항상 "음성으로 주문을 외치면 위치가 드러난다"는 정체성을 강화해야 한다.
- 자동 시전, 미니맵 위치 표시, 텍스트 백업 입력처럼 음성의 가치를 약하게 만드는 기능은 넣지 않는다.
- 한 단계가 끝날 때마다 컴파일 에러 0, 주요 런타임 에러 0, 혼자 테스트 가능한 상태를 만든 뒤 다음 단계로 넘어간다.
- 멀티플레이 상태는 Photon PUN 기준으로 `IsMine`, RPC, `Resources` 프리팹 규칙을 지킨다.
- UI는 기존처럼 TextMesh Pro 기반 코드 생성 패턴을 우선한다.

## 현재 기준선

### 이미 진행된 v2 관련 작업

- 새 키워드 학습 파이프라인
  - `SpellEntry.learningKey`, `learnedByDefault`
  - `SpellDatabase.FindBest(..., candidateFilter)`
  - `PlayerLevel`의 학습 상태와 `learn:<key>` 옵션
  - `VoiceSpellCaster`에서 미학습 주문 매칭 차단
- 시작 스킬 하드 게이트
  - 시작 시 화염/빙결 중 선택
  - 선택하지 않은 시작 계열 주문은 시전 불가
- Photon Voice 거리 조정
  - `PhotonVoiceDistanceLimiter`
  - Voice `AudioSource` 3D 감쇠, `MaxDistance = 15`

### 다음 작업 전 정리

- 현재 변경분에서 Unity 컴파일 에러가 없는지 확인한다.
- `Assets/_Recovery`와 `ProjectSettings/ProjectSettings.asset` 변경이 실제로 필요한지 별도 판단한다.
- v2 작업 시작 전 한 번 빌드 가능한 체크포인트를 만든다.

## 작업 순서

### V2-00. 기준선 안정화

**목표**: 지금까지 들어간 v2 선행 작업이 깨지지 않는지 확인하고, 이후 기능 작업의 출발점을 고정한다.

**작업**
- 새 키워드 학습, 시작 스킬 제한, Photon Voice 거리 제한을 Unity 에디터에서 재검증한다.
- `SpellDatabase.asset`의 각 주문 설정을 점검한다.
- `Player.prefab`의 Voice 관련 컴포넌트와 `PhotonVoiceDistanceLimiter` 부착 상태를 확인한다.
- 불필요한 복구 파일 또는 프로젝트 설정 변경이 있는지 분리한다.

**완료 기준**
- Unity 콘솔 컴파일 에러 0
- 혼자 플레이에서 화염 선택 시 빙결 시전 불가, 빙결 선택 시 화염 시전 불가
- 번개/방패는 레벨업에서 배운 뒤에만 시전 가능
- 멀리 떨어진 다른 플레이어 음성이 15m 기준으로 감쇠됨

### V2-01. 새 키워드 학습 UX 마무리

**목표**: 새 주문을 배웠다는 사실을 플레이어가 즉시 이해하게 만든다.

**작업**
- `PlayerLevel.OnSpellLearned`를 UI에 연결한다.
- 새 주문 학습 시 짧은 알림을 표시한다.
- 이미 배운 주문은 레벨업 옵션에 다시 나오지 않게 유지한다.
- 학습 가능한 주문 목록을 `SpellDatabase.asset` 기준으로 정리한다.

**대상 파일**
- `Assets/02. Script/Player/PlayerLevel.cs`
- `Assets/02. Script/UI/LevelUpOptionUI.cs`
- `Assets/02. Script/UI/VoiceFeedbackUI.cs` 또는 신규 UI
- `Assets/Resources/SpellDatabase.asset`

**완료 기준**
- 레벨업 옵션에서 `번개 습득`, `방패 습득` 선택 가능
- 선택 직후 해당 주문 음성 시전 가능
- 같은 학습 옵션이 중복 등장하지 않음
- 학습 알림이 본인 화면에만 표시됨

### V2-02. 시작 마법 4종 확장

**목표**: v2의 빌드 시작점을 화염, 빙결, 바람, 전기 4종으로 확장한다.

**작업**
- `Constants.ESpellElement`에 Wind, Lightning 계열을 추가한다.
- `StartingSpellSelectUI`를 4개 카드 선택 UI로 확장한다.
- 전기 시작 주문과 바람 시작 주문의 최소 구현을 추가한다.
- 선택한 시작 계열만 기본 주문으로 사용 가능하게 제한한다.
- 레벨업 옵션 풀을 시작 계열별로 분기한다.

**대상 파일**
- `Assets/02. Script/Common/Constants.cs`
- `Assets/02. Script/UI/StartingSpellSelectUI.cs`
- `Assets/02. Script/UI/LevelUpOptionUI.cs`
- `Assets/02. Script/Voice/SpellEntry.cs`
- `Assets/02. Script/Spells/`
- `Assets/Resources/SpellDatabase.asset`

**완료 기준**
- 라운드 시작 전 4개 시작 마법 중 1개 선택 가능
- 선택하지 않은 3개 시작 주문은 시전 불가
- 선택 계열에 맞는 레벨업 텍스트와 옵션이 표시됨
- 최소 1인 테스트에서 4개 시작 계열 모두 시전 성공

### V2-03. 주문 밸런스 1차 정리

**목표**: 새 주문이 추가된 상태에서 전투 시간이 너무 짧거나 길지 않게 1차 밸런스를 맞춘다.

**작업**
- 화염, 빙결, 번개, 방패, 바람 계열의 데미지, 마나, 쿨다운성 비용을 비교한다.
- 학습 주문은 기본 시작 주문보다 강하지만, 획득 전까지는 사용할 수 없게 유지한다.
- 주문별 SFX와 3D 거리 감쇠를 확인한다.
- 발사체 프리팹의 PhotonView, PhotonTransformView, ObservedComponents를 점검한다.

**대상 파일**
- `Assets/02. Script/Spells/`
- `Assets/02. Script/Voice/SpellDatabase.cs`
- `Assets/Resources/SpellDatabase.asset`
- `Assets/Resources/*.prefab`

**완료 기준**
- 어떤 시작 마법도 명백히 버려지는 선택지가 아님
- 번개/방패 같은 학습 주문은 획득 보상이 느껴짐
- 주문 추가 후 Unity 콘솔 에러 0

### V2-04. 다양한 잡몹 1차

**목표**: 슬라임만 반복 사냥하는 단조로움을 줄이고, PvE 선택지를 늘린다.

**작업**
- 기존 `Slime`을 기준으로 2-3종 몬스터를 추가한다.
- 후보:
  - 빠른 근접형: HP 낮음, 속도 빠름
  - 탱커형: HP 높음, 느림, XP 많음
  - 원거리형: 약한 투사체 공격
- `MonsterSpawner`가 몬스터 종류별 가중치를 지원하게 한다.
- 몬스터별 드롭 XP와 위험도를 다르게 설정한다.

**대상 파일**
- `Assets/02. Script/Monsters/Slime.cs`
- `Assets/02. Script/Monsters/MonsterSpawner.cs`
- `Assets/Resources/`

**완료 기준**
- 한 라운드에서 최소 3종 몬스터가 자연스럽게 등장
- 몬스터 종류별로 대응 방식이 다름
- 사냥 루프가 끊기지 않고 XP 획득 가능

### V2-05. 보스 몬스터와 쟁탈 이벤트

**목표**: 중반 이후 플레이어가 자연스럽게 한 지점으로 모이는 충돌 이유를 만든다.

**작업**
- 보스 스폰 타이머와 경고 UI를 만든다.
- 보스 몬스터를 추가한다.
- 보스 보상은 강하지만 과하지 않게 설정한다.
- 보스 위치는 직접 미니맵 표시 없이, 사운드/텍스트 경고 정도로만 알린다.
- 보스 전투 중 음성 주문이 많이 발생해 다른 플레이어가 접근할 수 있게 만든다.

**대상 파일**
- `Assets/02. Script/Monsters/`
- `Assets/02. Script/Common/GameManager.cs`
- `Assets/02. Script/UI/`
- `Assets/Resources/`

**완료 기준**
- 일정 시간 뒤 보스가 스폰됨
- 보스 처치 보상이 레벨업 또는 새 키워드 학습과 연결됨
- 보스 주변에서 PvP가 자연스럽게 발생할 가능성이 생김

### V2-06. 자기장 시스템

**목표**: 후반부에 라운드가 늘어지지 않도록 전장 크기를 시간에 따라 줄인다.

**작업**
- 안전 구역 중심과 반경을 관리하는 시스템을 추가한다.
- 시간 경과에 따라 안전 구역을 줄인다.
- 구역 밖 플레이어에게 지속 데미지를 적용한다.
- 화면 UI로 현재 안전/위험 상태를 알려준다.
- 시각 보조는 최소화하고, 음성 위치 추론 재미를 해치지 않게 한다.

**대상 파일**
- `Assets/02. Script/Map/`
- `Assets/02. Script/Common/GameManager.cs`
- `Assets/02. Script/Player/PlayerHealth.cs`
- `Assets/02. Script/UI/`

**완료 기준**
- 라운드 후반에 안전 구역이 줄어듦
- 구역 밖 데미지가 모든 클라이언트에서 일관됨
- 마지막 생존자 판정과 충돌하지 않음

### V2-07. 맵 2-3개 확장

**목표**: 반복 플레이에서 공간 경험을 늘린다.

**작업**
- 기존 맵을 기준으로 2개 이상의 맵 변형을 만든다.
- 각 맵마다 스폰 포인트, 몬스터 스폰 영역, 보스 스폰 후보, 자기장 중심 후보를 배치한다.
- 맵 선택은 우선 랜덤 또는 마스터 선택 중 하나로 단순하게 구현한다.

**대상 파일**
- `Assets/01. Scenes/`
- `Assets/02. Script/Common/GameManager.cs`
- `Assets/02. Script/Map/`

**완료 기준**
- 최소 2개 맵에서 라운드 시작 가능
- 각 맵에서 플레이어/몬스터/보스 스폰이 정상 동작
- 맵 전환 후 UI와 Photon Instantiate 흐름이 깨지지 않음

### V2-08. 관전/종료 흐름 v2 정리

**목표**: 보스, 자기장, 여러 맵이 들어간 뒤에도 한 판이 매끄럽게 시작하고 끝나게 한다.

**작업**
- 사망 후 관전 카메라가 살아있는 플레이어를 안정적으로 따라가게 한다.
- 라운드 종료 조건을 정리한다.
  - 마지막 생존자
  - 제한 시간 종료 시 HP 또는 점수 기준
- 결과 화면에 우승자, 레벨, 처치 수, 보스 처치 여부 정도를 표시한다.
- 재시작 시 레벨, 학습 주문, 몬스터, 보스, 자기장이 모두 초기화되는지 확인한다.

**대상 파일**
- `Assets/02. Script/Common/GameManager.cs`
- `Assets/02. Script/Camera/CameraController.cs`
- `Assets/02. Script/UI/GameOverUI.cs`
- `Assets/02. Script/Player/PlayerLevel.cs`

**완료 기준**
- 1인 테스트와 2인 테스트에서 라운드 재시작 가능
- 이전 라운드의 몬스터/보스/자기장 상태가 남지 않음
- 결과 화면 정보가 틀리지 않음

### V2-09. 밸런스/플레이테스트 계측

**목표**: 감이 아니라 플레이 기록으로 v2 밸런스를 조정한다.

**작업**
- 한 판 동안 주요 지표를 로그로 남긴다.
  - 평균 레벨
  - 주문 사용 횟수
  - 몬스터 처치 수
  - 플레이어 교전 발생 시간
  - 사망 시점
  - 보스 처치 여부
- 테스트 후 조정할 값 목록을 따로 만든다.

**대상 파일**
- `Assets/02. Script/Common/GameManager.cs`
- 신규 `MatchStats` 또는 간단한 로거

**완료 기준**
- 테스트 후 "왜 이겼는지/왜 지루했는지"를 숫자로 볼 수 있음
- 다음 밸런스 작업 항목이 명확히 정리됨

## 권장 진행 리듬

각 단계는 아래 순서로 끝낸다.

1. 구현
2. Unity refresh / compile 확인
3. 1인 플레이 테스트
4. 가능하면 2인 Photon 테스트
5. 콘솔 에러 확인
6. 변경 파일 정리
7. 다음 단계로 이동

## 우선순위 요약

1. `V2-00` 기준선 안정화
2. `V2-01` 새 키워드 학습 UX 마무리
3. `V2-02` 시작 마법 4종 확장
4. `V2-03` 주문 밸런스 1차 정리
5. `V2-04` 다양한 잡몹 1차
6. `V2-05` 보스 몬스터와 쟁탈 이벤트
7. `V2-06` 자기장 시스템
8. `V2-07` 맵 2-3개 확장
9. `V2-08` 관전/종료 흐름 v2 정리
10. `V2-09` 밸런스/플레이테스트 계측

