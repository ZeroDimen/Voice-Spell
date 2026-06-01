# Style Directions: Voice Spell Multiplayer

> Phase 1 산출물. `GAME_DESIGN.md`와 `CLAUDE.md`를 기준으로 도출한 3가지 스타일 방향.
> 선택된 방향: **Direction A - 밤의 룬 아레나**.

**기획서 요약**: 약한 음성 마법 1개로 시작해 몬스터를 사냥하고, 레벨업으로 주문을 강화하며, 강해질수록 더 많이 외쳐 위치가 노출되는 4인 FFA 음성 마법 배틀로얄.

**타깃**: 친구 1-3명과 5분 데모를 즉시 플레이할 수 있는 PC 게이머. PvP 심리전, 음성 채팅, 가벼운 로그라이크 성장을 이해하는 유저.

**핵심 감정**: 어둠 속에서 귀를 기울이는 긴장감, 주문을 외치는 순간의 노출감, 크리스탈과 마법이 또렷하게 보이는 전투 가독성.

---

## Direction A: 밤의 룬 아레나 - 선택됨

| 항목 | 내용 |
|------|------|
| 한 줄 설명 | 어두운 숲/폐허 아레나 위에 화염, 얼음, 마나 크리스탈만 선명하게 빛나는 읽기 좋은 다크 판타지 |
| 핵심 키워드 | readable, dark fantasy, glowing magic, tactical, compact HUD |
| 컬러 무드 | 짙은 녹흑색 배경, 화염 주황, 얼음 청록, 마나 블루 |
| 타이포 | UI는 Pretendard/Noto Sans KR, 타이틀만 날카로운 세리프 또는 룬 느낌 |
| 레퍼런스 | Claude, Apple, NVIDIA (`design-library/ai-llm.md`, `design-library/media-consumer.md`) |
| 어울리는 점 | 음성 위치 추적과 PvP 가독성이 가장 좋고, Unity 데모 구현 부담이 낮다 |
| 리스크 | 아주 독특한 첫인상은 B/C보다 약할 수 있다 |
| 미리보기 한 줄 | "검은 풀밭 사이에서 푸른 크리스탈이 돌고, 멀리서 주황색 화염구 궤적이 한 줄로 지나간다." |

**팔레트 미리보기**
```text
#101816  Background
#E95B35  Fire Primary
#7FD8FF  Frost Accent
#5A7CFF  Mana Crystal
#E8DDC8  UI Text
```

---

## Direction B: 주파수 마법전

| 항목 | 내용 |
|------|------|
| 한 줄 설명 | 마법을 고대 주문이 아니라 "목소리 신호"로 해석한 네온 오컬트-테크 스타일 |
| 핵심 키워드 | voice waveform, neon occult, spectral, high contrast, unstable signal |
| 컬러 무드 | 거의 검은 배경, 보라/시안 네온, 음성 파형 그린, 위험 레드 |
| 타이포 | Space Grotesk/Rajdhani 계열의 각진 UI + 한글은 Pretendard |
| 레퍼런스 | Runway, x.ai, ElevenLabs (`design-library/ai-llm.md`) |
| 어울리는 점 | "음성 자체가 메커니즘"이라는 게임 정체성을 가장 강하게 시각화한다 |
| 리스크 | 판타지 배틀로얄보다 SF 실험작처럼 보일 수 있고, 네온 과다 시 피로도가 높다 |
| 미리보기 한 줄 | "주문을 외치면 HUD 가장자리에 파형이 번지고, 상대의 목소리는 거리별로 찢어진 원형 신호처럼 떠오른다." |

**팔레트 미리보기**
```text
#07070B  Background
#A855F7  Arcane Violet
#00D5FF  Voice Cyan
#B9FF3B  Signal Green
#FF3B5C  Threat Red
```

---

## Direction C: 잉크바운드 주문서

| 항목 | 내용 |
|------|------|
| 한 줄 설명 | 오래된 주문서, 손그림 룬, 잉크 번짐을 게임 UI와 마법 이펙트에 섞은 동화적이지만 어두운 판타지 |
| 핵심 키워드 | spellbook, ink, parchment, hand-drawn, ritual, eerie charm |
| 컬러 무드 | 먹색, 낡은 양피지, 산화된 금색, 탁한 청색, 붉은 봉인색 |
| 타이포 | 제목은 세리프/캘리그래픽, 본문 UI는 읽기 쉬운 산세리프 |
| 레퍼런스 | Claude, Notion, Magic Arena 감성 (`design-library/ai-llm.md`) |
| 어울리는 점 | "마법 키워드가 곧 효과"라는 컨셉이 가장 잘 살아난다 |
| 리스크 | 빠른 PvP와 헤드폰 심리전의 긴장감이 약간 부드러워질 수 있다 |
| 미리보기 한 줄 | "레벨업 카드가 주문서 페이지처럼 펼쳐지고, 새 키워드는 붉은 잉크 도장처럼 찍힌다." |

**팔레트 미리보기**
```text
#171411  Ink Black
#D8C6A3  Parchment
#B88A3B  Old Gold
#4D87A0  Muted Frost
#A83A32  Seal Red
```

---

## 비교 한눈에

| 기준 | A 밤의 룬 아레나 | B 주파수 마법전 | C 잉크바운드 주문서 |
|------|---|---|---|
| 안전도 | 높음 | 중간 | 중간 |
| 차별성 | 중간 | 매우 높음 | 높음 |
| 게임플레이 가독성 | 가장 좋음 | 좋지만 튜닝 필요 | 좋음 |
| 음성 메커니즘 표현 | 좋음 | 가장 강함 | 중간 |
| 판타지 감성 | 좋음 | 낮음 | 가장 강함 |
| 데모 구현 난이도 | 낮음 | 중간-높음 | 중간 |

## 선택 메모

v1 데모는 "친구가 5분 동안 바로 이해하고 재미를 느끼는 것"이 목표이므로, Direction A가 가장 적합하다. 어둠은 분위기를 만들고, 화염/얼음/마나/음성 신호는 정보로 읽히게 한다.
