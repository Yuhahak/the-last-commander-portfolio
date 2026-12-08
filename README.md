# 최후의 지휘관 (The Last Commander) — 핵심 코드 발췌

모바일 세로형 판타지 디펜스 RPG의 Unity 클라이언트 코드 중, 설계 의도를 보여주는 핵심 부분만 골라 정리한 저장소입니다.
전체 프로젝트(약 350개 스크립트, 6만 줄) 중 45개 파일, 약 4,900줄을 발췌했으며, 발췌 코드만으로는 빌드되지 않습니다.

| 항목 | 내용 |
|---|---|
| 엔진 | Unity 6 (6000.0.63f1), URP 2D |
| 플랫폼 | Apps in Toss (WebGL), 모바일 세로 1080×1920 |
| 기간 | 2026.06 – 2026.10 |
| 역할 | Unity 클라이언트 개발 |

## 스크립트 허브

파일 이름을 누르면 해당 스크립트로 이동합니다.

### Combat — 스킬·데미지 계산과 직업별 실행
- [`SkillCombatResolver.cs`](Scripts/Combat/SkillCombatResolver.cs)
- [`DamageContext.cs`](Scripts/Combat/DamageContext.cs)
- [`CombatTargeting.cs`](Scripts/Combat/CombatTargeting.cs)
- [`BasicAttackDamageRules.cs`](Scripts/Combat/BasicAttackDamageRules.cs)
- [`ProjectileCombatProfile.cs`](Scripts/Combat/ProjectileCombatProfile.cs)
- [`ProjectileSpawnRequest.cs`](Scripts/Combat/ProjectileSpawnRequest.cs)
- [`KnightBasicCombatHandler.cs`](Scripts/Combat/KnightBasicCombatHandler.cs)
- [`KnightSkillCombatHandler.cs`](Scripts/Combat/KnightSkillCombatHandler.cs)
- [`IceMageBasicCombatHandler.cs`](Scripts/Combat/IceMageBasicCombatHandler.cs)
- [`IceMageSkillCombatHandler.cs`](Scripts/Combat/IceMageSkillCombatHandler.cs)
- [`MageSkillCombatHandler.cs`](Scripts/Combat/MageSkillCombatHandler.cs)

### Combat/Modifiers — 성장 카드 전투 보정치
- [`HeroCombatModifiers.cs`](Scripts/Combat/Modifiers/HeroCombatModifiers.cs)
- [`CommonCombatModifiers.cs`](Scripts/Combat/Modifiers/CommonCombatModifiers.cs)
- [`BasicAttackCombatModifiers.cs`](Scripts/Combat/Modifiers/BasicAttackCombatModifiers.cs)
- [`SkillCombatModifiers.cs`](Scripts/Combat/Modifiers/SkillCombatModifiers.cs)
- [`KnightCombatModifiers.cs`](Scripts/Combat/Modifiers/KnightCombatModifiers.cs)
- [`IceMageCombatModifiers.cs`](Scripts/Combat/Modifiers/IceMageCombatModifiers.cs)
- [`MageCombatModifiers.cs`](Scripts/Combat/Modifiers/MageCombatModifiers.cs)
- [`ArcherCombatModifiers.cs`](Scripts/Combat/Modifiers/ArcherCombatModifiers.cs)
- [`BardCombatModifiers.cs`](Scripts/Combat/Modifiers/BardCombatModifiers.cs)
- [`BattleClericCombatModifiers.cs`](Scripts/Combat/Modifiers/BattleClericCombatModifiers.cs)
- [`LaserCombatModifiers.cs`](Scripts/Combat/Modifiers/LaserCombatModifiers.cs)
- [`LightningMageCombatModifiers.cs`](Scripts/Combat/Modifiers/LightningMageCombatModifiers.cs)
- [`NinjaCombatModifiers.cs`](Scripts/Combat/Modifiers/NinjaCombatModifiers.cs)

### Monster — 보스 시그니처 패턴
- [`IMonsterSignatureCooldown.cs`](Scripts/Monster/IMonsterSignatureCooldown.cs)
- [`IMonsterPoolReset.cs`](Scripts/Monster/IMonsterPoolReset.cs)
- [`HarpyQueenDiveStrikeBehavior.cs`](Scripts/Monster/HarpyQueenDiveStrikeBehavior.cs)
- [`AlphaWolfPackCallBehavior.cs`](Scripts/Monster/AlphaWolfPackCallBehavior.cs)
- [`KingSlimeSplitBehavior.cs`](Scripts/Monster/KingSlimeSplitBehavior.cs)

### Spawn — 오브젝트 풀·웨이브 스폰·GC 절감
- [`BattleObjectPool.cs`](Scripts/Spawn/BattleObjectPool.cs)
- [`MonsterSpawner.cs`](Scripts/Spawn/MonsterSpawner.cs)
- [`YieldCache.cs`](Scripts/Spawn/YieldCache.cs)
- [`CombatVfxParticleCache.cs`](Scripts/Spawn/CombatVfxParticleCache.cs)

### Loading — 전투 씬 로딩 게이트
- [`BattleSceneLoadGate.cs`](Scripts/Loading/BattleSceneLoadGate.cs)
- [`SceneLoader.cs`](Scripts/Loading/SceneLoader.cs)
- [`StageManager.cs`](Scripts/Loading/StageManager.cs)

### Audio — 전투 SFX·프리로드
- [`CombatAudio.cs`](Scripts/Audio/CombatAudio.cs)
- [`AudioCatalog.cs`](Scripts/Audio/AudioCatalog.cs)

### Data — ScriptableObject·상수
- [`SkillData.cs`](Scripts/Data/SkillData.cs)
- [`BasicAttackData.cs`](Scripts/Data/BasicAttackData.cs)
- [`HeroData.cs`](Scripts/Data/HeroData.cs)
- [`HeroIds.cs`](Scripts/Data/HeroIds.cs)
- [`MonsterData.cs`](Scripts/Data/MonsterData.cs)

### Editor — 데이터 생성·자동 플레이·WebGL 최적화
- [`MonsterRosterGenerator.cs`](Scripts/Editor/MonsterRosterGenerator.cs)
- [`BattleAutoPlayEditorWindow.cs`](Scripts/Editor/BattleAutoPlayEditorWindow.cs)
- [`WebGLTextureOptimizer.cs`](Scripts/Editor/WebGLTextureOptimizer.cs)

## 전투 파이프라인

```
SkillData / BasicAttackData (SO)
        │
        ▼
HeroStat ── 쿨다운 도달 ──▶ SkillCombatResolver ── 쿨다운·데미지·범위 계산
                                  │   (HeroCombatModifiers + 지휘관 버프 반영)
                                  ▼
                    직업별 *CombatHandler ── 투사체·범위·상태이상 실행
                                  │
                                  ▼
                 MonsterStat 피해 처리 → VFX / SFX / HUD 갱신
```

- **계산과 실행 분리**: [`SkillCombatResolver`](Scripts/Combat/SkillCombatResolver.cs)가 수치 계산을 한곳에서 담당하고, [`KnightSkillCombatHandler`](Scripts/Combat/KnightSkillCombatHandler.cs), [`IceMageSkillCombatHandler`](Scripts/Combat/IceMageSkillCombatHandler.cs) 등은 실행 방식만 담당합니다.
- **성장 보정치 구조화**: [`HeroCombatModifiers`](Scripts/Combat/Modifiers/HeroCombatModifiers.cs)가 공통·평타·스킬·직업별 보정치를 묶어, 카드 효과는 보정치 값만 바꾸고 전투 로직은 그 값을 읽습니다.
- **데미지 문맥 전달**: [`DamageContext`](Scripts/Combat/DamageContext.cs) 구조체로 스킬 폭발·도트·연쇄 같은 피해 출처를 전달해, 중복 연쇄나 재귀 폭발을 막습니다.

## 보스 시그니처 패턴

보스마다 고유 패턴을 `MonoBehaviour` 컴포넌트로 분리하고, 두 인터페이스로 공통 계약을 맞췄습니다. 전체 프로젝트에서 보스 패턴 12종이 같은 방식을 따르며, 여기에는 3종을 발췌했습니다.

| 인터페이스 | 역할 |
|---|---|
| [`IMonsterSignatureCooldown`](Scripts/Monster/IMonsterSignatureCooldown.cs) | `MonsterStat`이 패턴 종류와 무관하게 쿨타임 진행도(0–1)를 읽음 |
| [`IMonsterPoolReset`](Scripts/Monster/IMonsterPoolReset.cs) | 풀에서 재사용될 때 코루틴·VFX·타이머를 초기화 (`MonsterStat`이 `GetComponents`로 일괄 호출) |

| 패턴 | 동작 |
|---|---|
| [`HarpyQueenDiveStrikeBehavior`](Scripts/Monster/HarpyQueenDiveStrikeBehavior.cs) | 스폰 지점으로 후퇴 → 예고 → 성벽 급강하 (트레일 VFX는 이동 중에만) |
| [`AlphaWolfPackCallBehavior`](Scripts/Monster/AlphaWolfPackCallBehavior.cs) | HP가 낮고 빠른 늑대 무리를 시차를 두고 소환 |
| [`KingSlimeSplitBehavior`](Scripts/Monster/KingSlimeSplitBehavior.cs) | HP 50% 미만에서 분열, 분열체마다 공격 주기를 어긋나게 해 동시 타격 방지 |

## 스폰과 메모리

- [`BattleObjectPool`](Scripts/Spawn/BattleObjectPool.cs): 프리팹별 버킷 풀. 비활성 부모 아래에서 미리 생성해 `Awake`와 전투 레지스트리 등록을 첫 활성화까지 미루고, 씬 단위로 수명을 관리합니다.
- [`MonsterSpawner`](Scripts/Spawn/MonsterSpawner.cs)`.PrewarmWave`: 다음 웨이브에 필요한 수량을 미리 채우고, 프레임당 스폰 수를 3마리로 제한해 생성 비용을 분산합니다.
- [`YieldCache`](Scripts/Spawn/YieldCache.cs): `WaitForSecondsRealtime` 대신 대기 객체를 빌려 쓰는 풀을 사용해 코루틴 대기 할당을 줄입니다.
- [`CombatVfxParticleCache`](Scripts/Spawn/CombatVfxParticleCache.cs): VFX의 `ParticleSystem`/`Animator` 목록을 처음 한 번만 스캔합니다.
- 핸들러의 `static readonly List<T>` 스크래치 버퍼로 대상 탐색 시 리스트 할당을 피합니다.

## 로딩과 트러블슈팅

Unity Profiler로 전투 진입·진행 중 프레임 히치를 분석했습니다.

| 원인 | 측정 | 대응 |
|---|---|---|
| 에셋 통합 (`Integrate Assets In Background`) | 약 200ms 이상 | [`BattleSceneLoadGate`](Scripts/Loading/BattleSceneLoadGate.cs)로 셋업 완료까지 로딩 화면을 유지한 뒤 페이드아웃·웨이브 시작 |
| 첫 SFX 재생 시 동기 파일 로드 (`File.Open`) | 해당 프레임 약 92ms | 로딩 중 스쿼드·전투 클립을 `LoadAudioData`로 프리로드 ([`CombatAudio`](Scripts/Audio/CombatAudio.cs)`.CoPreloadForBattle`) |
| 웨이브 몬스터 생성 | Peak로 드러나지 않음 | 풀·프리웜·스폰 분산으로 예방 |

에셋 통합 히치는 제거한 것이 아니라 플레이 구간과 분리한 것이며, 사운드 히치는 개선 후 같은 구간에서 해당 호출 경로가 검출되지 않았습니다.

## 에디터 툴

| 툴 | 역할 |
|---|---|
| [`MonsterRosterGenerator`](Scripts/Editor/MonsterRosterGenerator.cs) | 몬스터 SO 24종 생성·갱신. 챕터별 예상 영웅 전투력에 맞춰 HP/ATK 산출, 잠금 플래그가 켜진 SO는 보존 |
| [`BattleAutoPlayEditorWindow`](Scripts/Editor/BattleAutoPlayEditorWindow.cs) | 1–50 스테이지를 배속 자동 플레이로 연속 검증 (패배 시 재시도 옵션) |
| [`WebGLTextureOptimizer`](Scripts/Editor/WebGLTextureOptimizer.cs) | WebGL 텍스처 최대 크기·압축 일괄 적용 (기본 512, UI 배경 1024, VFX 256 + mipmap off) |

## 알려진 한계와 개선 계획

발췌하지 않은 부분까지 포함한 전체 프로젝트 기준입니다.

- **거대 클래스**: `HeroStat`(약 1,000줄), `MonsterStat`·`CombatPresentation`(각 약 1,400줄)이 상태·연출·직업별 분기를 함께 가지고 있습니다. 상태 관리와 연출을 분리할 계획입니다.
- **문자열 기반 직업 분기**: 발췌본의 기사·아이스메이지 판별은 `HeroIds` 상수로 모았습니다. 아직 프로젝트 전체에 `heroId == "..."` 비교가 남아 있어, 핸들러 등록 방식으로 넓힐 예정입니다.
- **직업 추가 시 수정 범위**: `HeroCombatModifiers`가 직업별 필드를 모두 직접 가지고 있어, 직업을 추가할 때 이 클래스도 수정해야 합니다.
- **싱글톤 의존**: 전투 매니저 다수가 `static Instance`로 연결되어 있어 단위 테스트가 어렵습니다. 계산 로직(`SkillCombatResolver`)부터 순수 함수로 분리해 테스트를 붙일 계획입니다.
