using System.Collections;
using UnityEngine;
using TheLastCommander;

public class StageManager : MonoBehaviour
{
    public static StageManager Instance;
    [SerializeField] HeroSquadSpawner heroSquadSpawner;

    private void Awake()
    {
        Instance = this;
    }

    public StageData stageData;
    [SerializeField] MonsterSpawner monsterSpawner;

    int currentWaveIndex;
    bool waitingForStartingLevelUps;
    bool explorationSquadSpawned;
    bool grantStartingLevelUpsForSetup;
    bool hasStartedWave;

    public int CurrentWaveNumber => currentWaveIndex + 1;
    public int TotalWaveCount => stageData != null && stageData.waveDatas != null
        ? stageData.waveDatas.Length
        : 0;

    private void Start()
    {
        var ctx = BattleRunContext.Instance;
        if (ctx == null || ctx.selectHeros == null)
        {
            Debug.LogError("RunContext 없음");
            BattleSceneLoadGate.NotifySetupReady();
            return;
        }

        if (ctx.battleMode == BattleMode.Exploration && ctx.selectExplorationMap != null)
        {
            // 탐사 맵 UI만 뜨는 진입. 웨이브 없이 로딩을 닫는다.
            BattleSceneLoadGate.NotifySetupReady();
            return;
        }

        if (ctx.selectStage == null)
        {
            Debug.LogError("RunContext Stage 없음");
            BattleSceneLoadGate.NotifySetupReady();
            return;
        }

        BeginBattleSetup(ctx, ctx.selectStage, spawnSquad: true, grantStartingLevelUps: true);
    }

    /// <summary>탐사 맵에서 전투 노드를 선택했을 때 호출.</summary>
    public void BeginExplorationCombat(StageData combatStage)
    {
        var ctx = BattleRunContext.Instance;
        if (ctx == null || combatStage == null)
        {
            Debug.LogWarning("[Stage] 탐사 전투 시작 실패: context/stage 없음");
            return;
        }

        bool spawnSquad = !explorationSquadSpawned;
        BeginBattleSetup(ctx, combatStage, spawnSquad, grantStartingLevelUps: spawnSquad);
        explorationSquadSpawned = true;
    }

    void BeginBattleSetup(
        BattleRunContext ctx,
        StageData stage,
        bool spawnSquad,
        bool grantStartingLevelUps)
    {
        stageData = stage;
        grantStartingLevelUpsForSetup = grantStartingLevelUps;
        waitingForStartingLevelUps = false;
        hasStartedWave = false;
        currentWaveIndex = 0;

        BattleManager.Instance?.SetPauseForExploration(false);
        BattleManager.Instance?.PrepareForNextFight();
        BattleUnitRegistry.Instance?.DestroyAllMonsters();

        BattleModeRules.ResetForBattle();
        EliteRewardChestSpawner.ResetForBattle();

        WallDefensePresenter presenter = WallDefensePresenter.EnsureInstance();
        ChapterBattlefieldIntro.PrepareForBattle();
        presenter.ApplyPresentation();

        if (spawnSquad)
        {
            heroSquadSpawner.SpawnSquad(ctx.selectHeros);
            ExplorationRunModifiers.ClearPendingHeal();
        }

        BattleDamageTracker.BeginBattle(ctx.selectHeros);
        CommanderSave.ClearLastExpGrantResult();
        StartCoroutine(SetupCommanderAndStartWave(ctx));
    }

    IEnumerator SetupCommanderAndStartWave(BattleRunContext ctx)
    {
        yield return null;

        EnsureCommanderBattleState();
        // 탐사는 런 시작 시 한 번만 추적 시작. 전투마다 리셋하면 보물 골드가 HUD에서 사라진다.
        if (ctx.battleMode != BattleMode.Exploration)
            CurrencySave.BeginBattleGoldTracking();
        CommanderBattleState.Instance.InitializeFromContext();
        CommanderSkillManager.Instance?.SetEquippedSkill(ctx.selectCommanderSkill);

        WallDefensePresenter.EnsureInstance().SetupBattle();

        // 첫 웨이브 풀 프리웜을 로딩 오버레이 아래에 둔다.
        if (stageData != null && stageData.waveDatas != null && stageData.waveDatas.Length > 0)
            monsterSpawner?.PrewarmWave(stageData.waveDatas[0]);

        // 스쿼드·전투 SFX를 로딩 중에 LoadAudioData 해 첫 재생 File.Open 히치를 줄인다.
        yield return CombatAudio.CoPreloadForBattle(ctx.selectHeros);

        // 셋업만 끝낸 뒤 로딩 페이드아웃을 기다린다. 웨이브는 화면이 열린 다음에.
        bool deferWaveForLoading = BattleSceneLoadGate.IsArmed;
        BattleSceneLoadGate.NotifySetupReady();
        if (deferWaveForLoading)
        {
            BattleManager.Instance?.SetPauseForLoading(true);
            yield return WaitUntilLoadingRevealed();
            BattleManager.Instance?.SetPauseForLoading(false);
        }

        // 웨이브 시작. 영웅 스킬 안내는 약 3초 뒤(BattleHeroSkillTutorial).
        StartWave();

        bool needHeroSkillHint = ctx.battleMode != BattleMode.Exploration
            && !TutorialSave.IsHeroSkillHintDone;

        if (needHeroSkillHint)
        {
            EnsureHeroSkillTutorialScheduled();
            // 시작 레벨업은 영웅 스킬 안내 이후에.
            yield return WaitUntilHeroSkillTutorialDone();
        }

        int startingLevelUps = (CommanderBattleState.Instance.Config != null
            ? CommanderBattleState.Instance.Config.greedStartingLevelUps
            : 0) + RelicBonus.StartingLevelUpChoices;

        if (grantStartingLevelUpsForSetup
            && startingLevelUps > 0
            && BattleExpManager.Instance != null
            && GUI_LevelUpHeroSelect.Instance != null)
        {
            waitingForStartingLevelUps = true;
            BattleExpManager.Instance.GrantStartingLevelUps(startingLevelUps);
            yield break;
        }

        // 시작 레벨업이 없으면 튜토/셋업 이후 챕터 연출
        ChapterBattlefieldIntro.PlayWhenIdle();
    }

    static void EnsureHeroSkillTutorialScheduled()
    {
        if (BattleHeroSkillTutorial.Instance != null)
        {
            BattleHeroSkillTutorial.Instance.TryScheduleStart();
            return;
        }

        if (BattleManager.Instance == null)
            return;

        var tutorial = BattleManager.Instance.GetComponent<BattleHeroSkillTutorial>();
        if (tutorial == null)
            tutorial = BattleManager.Instance.gameObject.AddComponent<BattleHeroSkillTutorial>();
        tutorial.TryScheduleStart();
    }

    IEnumerator WaitUntilHeroSkillTutorialDone()
    {
        while (!TutorialSave.IsHeroSkillHintDone)
        {
            yield return null;
            if (BattleManager.Instance == null || BattleManager.Instance.IsBattleEnded)
                yield break;
        }
    }

    static IEnumerator WaitUntilLoadingRevealed()
    {
        while (!BattleSceneLoadGate.IsRevealed)
            yield return null;
    }

    public void OnStartingLevelUpsFinished()
    {
        if (!waitingForStartingLevelUps)
            return;

        waitingForStartingLevelUps = false;
        // 웨이브는 이미 시작된 경우가 많다. 그때는 재스폰하지 않는다.
        if (!hasStartedWave)
            StartWave();

        ChapterBattlefieldIntro.PlayWhenIdle();
    }

    static void EnsureCommanderBattleState()
    {
        if (CommanderBattleState.Instance != null) return;

        var go = new GameObject("CommanderBattleState");
        go.AddComponent<CommanderBattleState>();
    }

    private void StartWave()
    {
        currentWaveIndex = 0;
        hasStartedWave = true;
        SpawnCurrentWave();
    }

    public void NextWave()
    {
        if (BattleManager.Instance.IsBattleEnded) return;
        if (stageData == null || stageData.waveDatas == null) return;
        if (monsterSpawner != null && monsterSpawner.IsSpawning) return;

        // 마지막 웨이브 클리어 후 index를 올리면 CurrentWaveNumber가 total+1(예: 9/8)이 된다.
        if (currentWaveIndex >= stageData.waveDatas.Length - 1)
        {
            BattleManager.Instance.OnVictory();
            return;
        }

        currentWaveIndex++;
        SpawnCurrentWave();
    }

    public bool RemainNextStage()
    {
        if (stageData == null || stageData.waveDatas == null) return false;

        return currentWaveIndex + 1 < stageData.waveDatas.Length;
    }

    void SpawnCurrentWave()
    {
        if (stageData == null || stageData.waveDatas == null) return;
        if (currentWaveIndex < 0 || currentWaveIndex >= stageData.waveDatas.Length) return;

        WaveData wave = stageData.waveDatas[currentWaveIndex];
        // 웨이브 전환 시에도 종류별 수량을 미리 채워 둔다(이미 충분하면 no-op).
        monsterSpawner.PrewarmWave(wave);
        monsterSpawner.SpawnWave(wave);
    }
}
