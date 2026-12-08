using System.Collections;
using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    public static MonsterSpawner Instance;

    /// <summary>설정 간격 대비 실제 대기 배율 하한/상한. 1초면 0.8~1.2초.</summary>
    const float SpawnIntervalJitterMin = 0.8f;
    const float SpawnIntervalJitterMax = 1.2f;
    const float MinSpawnIntervalSeconds = 0.05f;
    /// <summary>남은 스폰이 이 수 이하면 후반 드립 방지용으로 간격을 당긴다.</summary>
    const int LateSpawnAccelerateRemainingThreshold = 20;
    /// <summary>후반 가속 시 스폰 간격 상한(초).</summary>
    const float LateSpawnMaxIntervalSeconds = 0.5f;
    /// <summary>한 프레임에 허용하는 몬스터 스폰 수. 콜드 Instantiate 스파이크를 분산한다.</summary>
    const int MaxMonsterSpawnsPerFrame = 3;

    [SerializeField] Transform spawnPoint;
    [Header("Elite Presentation")]
    [SerializeField] float eliteScaleMultiplier = 1.35f;
    [SerializeField] GameObject eliteEnrageVfxPrefab;
    [SerializeField] Vector3 eliteEnrageVfxLocalOffset = new Vector3(0f, 0.15f, 0f);
    [SerializeField] float eliteEnrageVfxScale = 0.55f;

    public bool IsSpawning { get; private set; }
    public int RemainingToSpawn { get; private set; }

    /// <summary>아직 스폰 중인 웨이브 항목(몬스터 종류 스트림) 수.</summary>
    int activeSpawnEntryCount;

    public Vector3 SpawnWorldPosition =>
        spawnPoint != null ? spawnPoint.position : new Vector3(0f, BattleField.MapCenterY, 0f);

    float lastSpawnXMin = -2.5f;
    float lastSpawnXMax = 2.5f;

    /// <summary>일반 몬스터와 동일: 스폰포인트 Y + 웨이브 X 범위 랜덤.</summary>
    public Vector3 SampleNormalMonsterSpawnPosition(float widthScale = 1f)
    {
        GetSpawnXRange(out float min, out float max);
        float scale = Mathf.Max(0.1f, widthScale);
        if (!Mathf.Approximately(scale, 1f))
        {
            float center = (min + max) * 0.5f;
            float half = (max - min) * 0.5f * scale;
            min = center - half;
            max = center + half;
        }

        Vector3 pos = SpawnWorldPosition;
        pos.x += Random.Range(min, max);
        return pos;
    }

    /// <summary>스폰라인 Y + 웨이브 X 범위를 t(0~1)로 보간. 무리 소환 등 균등 배치용.</summary>
    public Vector3 GetSpawnPositionAcrossWidth(float t)
    {
        GetSpawnXRange(out float min, out float max);
        Vector3 pos = SpawnWorldPosition;
        pos.x += Mathf.Lerp(min, max, Mathf.Clamp01(t));
        return pos;
    }

    public void GetSpawnXRange(out float min, out float max)
    {
        min = lastSpawnXMin;
        max = lastSpawnXMax;
        if (max < min)
        {
            float swap = min;
            min = max;
            max = swap;
        }
    }

    public void SetSpawnPointY(float worldY)
    {
        if (spawnPoint == null)
            return;

        Vector3 pos = spawnPoint.position;
        pos.y = worldY;
        spawnPoint.position = pos;
    }

    Coroutine spawnRoutine;
    readonly List<Coroutine> entryRoutines = new List<Coroutine>();
    readonly Dictionary<GameObject, int> prewarmCounts = new Dictionary<GameObject, int>(8);
    int spawnBudgetFrame = -1;
    int spawnsThisFrame;

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>웨이브 엔트리 합산 수량만큼 풀을 미리 채운다. 로딩/웨이브 전환 hitch 완화용.</summary>
    public void PrewarmWave(WaveData wave)
    {
        if (wave == null || wave.spawns == null)
            return;

        BattleObjectPool.EnsureInstance();
        if (BattleObjectPool.Instance == null)
            return;

        prewarmCounts.Clear();
        for (int i = 0; i < wave.spawns.Length; i++)
        {
            WaveSpawnEntry entry = wave.spawns[i];
            if (entry == null || entry.monsterData == null || entry.count <= 0)
                continue;

            GameObject prefab = entry.monsterData.monsterPrefab;
            if (prefab == null)
                continue;

            if (prewarmCounts.TryGetValue(prefab, out int existing))
                prewarmCounts[prefab] = existing + entry.count;
            else
                prewarmCounts[prefab] = entry.count;
        }

        foreach (KeyValuePair<GameObject, int> pair in prewarmCounts)
            BattleObjectPool.Instance.Prewarm(pair.Key, pair.Value);
    }

    public int GetRemainingMonsterCount()
    {
        int alive = BattleUnitRegistry.Instance != null
            ? BattleUnitRegistry.Instance.GetAliveMonsterCount()
            : 0;
        return RemainingToSpawn + alive;
    }

    public void SpawnWave(WaveData wave)
    {
        StopAllSpawnRoutines();
        BattleMonsterDepthSort.ResetArrivalSequence();
        if (wave != null)
        {
            lastSpawnXMin = wave.spawnXMin;
            lastSpawnXMax = wave.spawnXMax;
        }
        RemainingToSpawn = CountWaveMonsters(wave);
        spawnRoutine = StartCoroutine(SpawnWaveRoutine(wave));
    }

    static int CountWaveMonsters(WaveData wave)
    {
        if (wave == null || wave.spawns == null)
            return 0;

        int total = 0;
        for (int i = 0; i < wave.spawns.Length; i++)
        {
            WaveSpawnEntry entry = wave.spawns[i];
            if (entry == null || entry.monsterData == null || entry.count <= 0)
                continue;
            total += entry.count;
        }

        return total;
    }

    void StopAllSpawnRoutines()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        for (int i = 0; i < entryRoutines.Count; i++)
        {
            if (entryRoutines[i] != null)
                StopCoroutine(entryRoutines[i]);
        }

        entryRoutines.Clear();
        activeSpawnEntryCount = 0;
        IsSpawning = false;
    }

    private IEnumerator SpawnWaveRoutine(WaveData wave)
    {
        IsSpawning = true;
        activeSpawnEntryCount = 0;

        if (wave == null || wave.spawns == null)
        {
            RemainingToSpawn = 0;
            IsSpawning = false;
            spawnRoutine = null;
            yield break;
        }

        // Wave SO의 spawns 항목은 순차가 아니라 동시에 진행된다.
        int activeEntries = 0;
        for (int i = 0; i < wave.spawns.Length; i++)
        {
            WaveSpawnEntry entry = wave.spawns[i];
            if (entry == null || entry.monsterData == null || entry.count <= 0)
                continue;

            activeEntries++;
            activeSpawnEntryCount++;
            Coroutine routine = StartCoroutine(SpawnEntryRoutine(entry, wave, () =>
            {
                activeEntries--;
                activeSpawnEntryCount = Mathf.Max(0, activeSpawnEntryCount - 1);
            }));
            entryRoutines.Add(routine);
        }

        while (activeEntries > 0)
            yield return null;

        entryRoutines.Clear();
        activeSpawnEntryCount = 0;
        IsSpawning = false;
        spawnRoutine = null;

        BattleManager.Instance?.Check_BattleEnd();
    }

    private IEnumerator SpawnEntryRoutine(WaveSpawnEntry entry, WaveData wave, System.Action onComplete)
    {
        for (int i = 0; i < entry.count; i++)
        {
            yield return WaitWhileCombatPaused();
            yield return WaitForSpawnBudget();

            SpawnMonster(entry.monsterData, wave.spawnXMin, wave.spawnXMax);

            if (i < entry.count - 1)
                yield return WaitSpawnInterval(ResolveSpawnInterval(entry.spawnInterval));
        }

        onComplete?.Invoke();
    }

    IEnumerator WaitForSpawnBudget()
    {
        while (true)
        {
            int frame = Time.frameCount;
            if (spawnBudgetFrame != frame)
            {
                spawnBudgetFrame = frame;
                spawnsThisFrame = 0;
            }

            if (spawnsThisFrame < MaxMonsterSpawnsPerFrame)
            {
                spawnsThisFrame++;
                yield break;
            }

            yield return null;
        }
    }

    private IEnumerator WaitWhileCombatPaused()
    {
        while (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
            yield return null;
    }

    float ResolveSpawnInterval(float configuredInterval)
    {
        float baseInterval = Mathf.Max(0f, configuredInterval);
        if (baseInterval <= 0f)
            return 0f;

        // 후반 드립 가속: 남은 스폰 20마리 이하 + 아직 스폰 중인 종류가 1종류일 때만.
        if (RemainingToSpawn <= LateSpawnAccelerateRemainingThreshold
            && activeSpawnEntryCount <= 1)
        {
            baseInterval = Mathf.Min(baseInterval, LateSpawnMaxIntervalSeconds);
        }

        float jittered = baseInterval * Random.Range(SpawnIntervalJitterMin, SpawnIntervalJitterMax);
        return Mathf.Max(MinSpawnIntervalSeconds, jittered);
    }

    private IEnumerator WaitSpawnInterval(float interval)
    {
        float elapsed = 0f;
        while (elapsed < interval)
        {
            if (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
            {
                yield return null;
                continue;
            }

            elapsed += BattleTimeController.DeltaTime;
            yield return null;
        }
    }

    private void SpawnMonster(MonsterData data, float xMin, float xMax)
    {
        if (data == null || data.monsterPrefab == null) return;

        // 보스는 스폰포인트 정중앙, 일반/엘리트는 X 랜덤
        float offsetX = data.monsterType == MonsterType.Boss
            ? 0f
            : Random.Range(xMin, xMax);

        Vector3 pos = spawnPoint.position;
        pos.x += offsetX;

        MonsterStat monster = AcquireMonster(data, pos, transform);
        if (monster == null)
            return;

        if (RemainingToSpawn > 0)
            RemainingToSpawn--;
    }

    /// <summary>
    /// 웨이브 외 추가 스폰 (보스 분열 등). RemainingToSpawn은 건드리지 않는다.
    /// </summary>
    public MonsterStat SpawnExtraMonster(
        MonsterData data,
        Vector3 worldPosition,
        Transform parent,
        int maxHpOverride,
        int expRewardOverride,
        int goldRewardOverride,
        float scaleMultiplier = 1f)
    {
        if (data == null || data.monsterPrefab == null)
            return null;

        Transform spawnParent = parent != null ? parent : transform;
        MonsterStat monster = AcquireMonster(data, worldPosition, spawnParent);
        if (monster == null)
            return null;

        if (maxHpOverride > 0)
            monster.OverrideMaxHp(maxHpOverride);
        monster.OverrideKillRewards(expRewardOverride, goldRewardOverride);

        if (scaleMultiplier > 0.01f && !Mathf.Approximately(scaleMultiplier, 1f))
            monster.transform.localScale = Vector3.Scale(
                monster.transform.localScale,
                new Vector3(scaleMultiplier, scaleMultiplier, 1f));

        return monster;
    }

    MonsterStat AcquireMonster(MonsterData data, Vector3 worldPosition, Transform parent)
    {
        if (data == null || data.monsterPrefab == null)
            return null;

        BattleObjectPool.EnsureInstance();
        GameObject instance = BattleObjectPool.Instance != null
            ? BattleObjectPool.Instance.Get(data.monsterPrefab, worldPosition, Quaternion.identity, parent)
            : Instantiate(data.monsterPrefab, worldPosition, Quaternion.identity, parent);

        if (instance == null)
            return null;

        MonsterStat monster = instance.GetComponent<MonsterStat>();
        if (monster == null)
            monster = instance.GetComponentInChildren<MonsterStat>(true);
        if (monster == null)
            return null;

        monster.PrepareFromPool();
        monster.BindSpawnData(
            data,
            eliteScaleMultiplier,
            eliteEnrageVfxPrefab,
            eliteEnrageVfxLocalOffset,
            eliteEnrageVfxScale);
        BattleUnitRegistry.Instance?.RegisterMonster(monster);
        return monster;
    }

    /// <summary>사망/디스폰 후 풀 반환. 레지스트리 제거는 호출 측에서 끝낸 뒤 호출.</summary>
    public static void ReleaseToPool(MonsterStat monster)
    {
        if (monster == null)
            return;

        monster.ResetForPool();

        BattleObjectPool.EnsureInstance();
        if (BattleObjectPool.Instance != null && BattleObjectPool.Instance.TryRelease(monster.gameObject))
            return;

        Destroy(monster.gameObject);
    }
}
