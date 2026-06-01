# Research Bundle: 밤의 룬 아레나

> Phase 2 산출물. 선택된 A 방향을 구체화하기 위한 로컬 레퍼런스 분석과 적용 원칙.

## Palette Candidates

| Role | Candidate 1 | Candidate 2 | Candidate 3 |
|------|-------------|-------------|-------------|
| World Background | `#101816` Deep Grove | `#141413` Warm Near Black | `#000000` Pure Black |
| Gameplay Surface | `#18221F` Moss Shadow | `#1A1A1A` Dark Surface | `#30302E` Warm Charcoal |
| Primary Text | `#E8DDC8` Parchment Text | `#FAF9F5` Ivory | `#FFFFFF` White |
| Secondary Text | `#B0AEA5` Warm Silver | `#A7A7A7` Tech Gray | `#87867F` Stone Gray |
| Fire Magic | `#E95B35` Ember Orange | `#C96442` Terracotta | `#FF8A3D` Hot Ember |
| Frost Magic | `#7FD8FF` Frost Cyan | `#9FE8FF` Ice Edge | `#4D87A0` Muted Frost |
| Mana / XP | `#5A7CFF` Mana Blue | `#6E8BFF` Crystal Blue | `#3898EC` Focus Blue |
| Poison / Slime | `#8ECF59` Slime Green | `#76B900` Signal Green | `#BFF230` Bright Lime |
| Danger / HP | `#D83D3D` Damage Red | `#B53333` Error Crimson | `#E52020` Critical Red |
| Border / Ring | `#2F3A35` Rune Border | `#5E5E5E` Gray Border | `#D1CFC5` Warm Ring |

**Adopted palette**: Candidate 1 중심. Claude의 따뜻한 중립색, Apple의 어두운 배경 절제, NVIDIA의 "액센트는 신호이지 표면이 아니다" 원칙을 합성한다.

## Typography Candidates

- Display / Title: `Cinzel`, `Cormorant Garamond`, or `Georgia`
- Body / UI: `Pretendard`, `Noto Sans KR`, `Inter`, system-ui
- Mono / Debug: `JetBrains Mono`, `Consolas`, monospace

**Adopted typography**: 게임 내 UI는 `Pretendard` 또는 `Noto Sans KR` 중심. 타이틀, 결과 화면, 큰 라운드 문구만 `Cinzel`/`Georgia` 계열 세리프를 쓴다. 빠른 전투 HUD에는 장식 글꼴을 쓰지 않는다.

## Reference Analysis

### Claude

- 재사용 원칙: 순수 검정보다 따뜻한 블랙과 중립색을 사용해 긴 플레이에도 눈이 덜 피로한 다크 톤을 만든다.
- 차용 요소: `#141413`, `#30302E`, `#E8E6DC`, `#B0AEA5`처럼 노란/갈색 기가 있는 뉴트럴. 부드러운 링 기반 보더.
- 변형 방식: 웹의 따뜻한 종이 느낌은 줄이고, 게임 월드에서는 녹흑색/흙색으로 변환한다.

### Apple

- 재사용 원칙: 화면은 최대한 물러나고, 플레이어가 봐야 하는 대상만 선명하게 만든다.
- 차용 요소: 높은 대비, 적은 장식, 넓은 배경 블록, 글래스 느낌의 상단 HUD.
- 변형 방식: Apple Blue 대신 마나 블루/화염 주황/얼음 청록을 기능별로 분리한다. 게임은 단일 액센트보다 마법 속성 식별이 중요하다.

### NVIDIA

- 재사용 원칙: 강한 색은 넓게 칠하지 않고 신호로만 쓴다. 액센트는 보더, 언더라인, 활성 상태, VFX 궤적에 집중한다.
- 차용 요소: 검은 배경 위 강한 포인트 컬러, 촘촘한 기술적 UI, 작은 반경, 선명한 활성 상태.
- 변형 방식: NVIDIA Green은 슬라임/획득 가능 오브젝트 계열에만 제한한다. 주요 마법 컬러는 Fire/Frost/Mana가 맡는다.

## Adopted Principles

- 어둠은 장식이 아니라 정보 대비를 위한 무대다.
- 화염, 얼음, 마나, 슬라임, HP는 서로 다른 색으로 즉시 구분되어야 한다.
- 마법 이펙트는 밝고 선명하지만, UI 패널은 낮은 채도와 반투명 어둠을 유지한다.
- 음성 위치 정보는 미니맵이 아니라 3D 사운드와 화면 가장자리의 아주 절제된 링/파형으로만 보조한다.
- 카드형 UI는 레벨업 선택, 시작 마법 선택, 결과 화면에만 사용한다. 전투 중 화면은 작고 밀도 있게 유지한다.
- 새 키워드/강화 키워드는 더 밝고 길어진 시각 흔적을 가져서 "강해질수록 노출된다"는 감정을 강화한다.

## Open Decisions

- 실제 Unity 폰트는 프로젝트에 무료 폰트 파일을 포함할지, OS 폴백을 쓸지 결정 필요.
- 월드 에셋은 로우폴리/미드폴리 중 선택 필요. v1 데모는 로우폴리 + 선명한 VFX 권장.
- 화면 가장자리 음성 링은 v1에서 구현하지 않아도 되며, 디자인 가이드에만 "허용되는 보조 표현"으로 둔다.
