using System.Collections;
using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

/// <summary>
/// 킹슬라임 시그니처: HP가 최대의 50% 미만이 되면 본체를 제거하고
/// 같은 프리팹 3마리를 스폰한다. 각 개체의 HP는 원본 최대 HP의 30%, 공격력은 50%.
/// 동시에 일반 슬라임도 여러 마리 튀어나와 전장을 채운다.
/// 분열체마다 공격 주기를 다르게 해 동시에 때리지 않게 한다.
/// 분열체는 젤리처럼 튀어 오르며 좌우로 퍼진 뒤, 다시 분열하지 않는다.
/// </summary>
[DisallowMultipleComponent]
public class KingSlimeSplitBehavior : MonoBehaviour, IMonsterPoolReset
{
    const int DefaultSplitCount = 3;
    const float DefaultHpThreshold = 0.5f;
    const float DefaultChildHpRatio = 0.3f;
    const float DefaultChildAtkRatio = 0.5f;
    const float DefaultSpawnSpreadX = 2.6f;
    const float DefaultChildScale = 0.75f;
    const int DefaultMinionCount = 20;
    const float DefaultMinionSpreadX = 6.2f;
    const float DefaultMinionSpreadY = 3.8f;
    const float DefaultMinionScale = 0.95f;
    const float DefaultMinionHopHeight = 1.45f;
    const float DefaultHopHeight = 0.75f;
    const float DefaultHopDuration = 0.45f;
    const float DefaultHopStagger = 0.04f;

    /// <summary>분열체별 공격 주기 배율. 인덱스가 넘치면 순환.</summary>
    static readonly float[] ChildAttackIntervalMults = { 0.85f, 1.1f, 1.35f };

    [SerializeField] int splitCount = DefaultSplitCount;
    [SerializeField] [Range(0.05f, 0.95f)] float hpThreshold = DefaultHpThreshold;
    [SerializeField] [Range(0.05f, 1f)] float childHpRatio = DefaultChildHpRatio;
    [SerializeField] [Range(0.05f, 1f)] float childAtkRatio = DefaultChildAtkRatio;
    [SerializeField] float spawnSpreadX = DefaultSpawnSpreadX;
    [SerializeField] float childScaleMultiplier = DefaultChildScale;
    [Header("Minion Slimes")]
    [SerializeField] MonsterData minionSlimeData;
    [SerializeField] int minionCount = DefaultMinionCount;
    [SerializeField] float minionSpreadX = DefaultMinionSpreadX;
    [SerializeField] float minionSpreadY = DefaultMinionSpreadY;
    [SerializeField] float minionScaleMultiplier = DefaultMinionScale;
    [SerializeField] float minionHopHeight = DefaultMinionHopHeight;
    [Header("Split Hop")]
    [SerializeField] float hopHeight = DefaultHopHeight;
    [SerializeField] float hopDuration = DefaultHopDuration;
    [SerializeField] float hopStagger = DefaultHopStagger;

    MonsterStat owner;
    bool hasSplit;
    bool isSplitOffspring;
    bool isPlayingSplitHop;
    Vector3 restingScale;

    /// <summary>분열 직후 자식들 MaxHP 합. 보스 HP바 분모로 고정.</summary>
    static int activeSplitPackMaxHp;
    static string activeSplitPackBossName;
    static readonly List<MonsterStat> activeOffspring = new List<MonsterStat>(4);

    public bool IsSplitOffspring => isSplitOffspring;
    public bool BlocksCombatAi => isPlayingSplitHop;

    /// <summary>
    /// 분열체가 하나라도 살아 있으면 합산 HP로 보스 바를 채운다.
    /// fill = 살아 있는 분열체 currentHP 합 / 분열 직후 MaxHP 합.
    /// </summary>
    public static bool TryGetAggregatedBossHpFill(out float fill01, out string bossName)
    {
        fill01 = 0f;
        bossName = activeSplitPackBossName;

        if (activeSplitPackMaxHp <= 0 || activeOffspring.Count == 0)
            return false;

        int currentSum = 0;
        int livingOffspring = 0;
        for (int i = activeOffspring.Count - 1; i >= 0; i--)
        {
            MonsterStat monster = activeOffspring[i];
            if (monster == null || monster.monsterState == MonsterState.Die)
            {
                activeOffspring.RemoveAt(i);
                continue;
            }

            livingOffspring++;
            currentSum += Mathf.Max(0, monster.currentHP);
            if (string.IsNullOrEmpty(bossName) && monster.Data != null)
                bossName = monster.Data.monsterName;
        }

        if (livingOffspring <= 0)
            return false;

        fill01 = Mathf.Clamp01(currentSum / (float)activeSplitPackMaxHp);
        if (string.IsNullOrEmpty(bossName))
            bossName = "킹슬라임";
        return true;
    }

    public static void ClearActiveSplitPack()
    {
        activeSplitPackMaxHp = 0;
        activeSplitPackBossName = null;
        activeOffspring.Clear();
    }

    void Awake()
    {
        owner = GetComponent<MonsterStat>();
        restingScale = transform.localScale;
    }

    public void ResetForPool()
    {
        StopAllCoroutines();
        if (owner != null)
            activeOffspring.Remove(owner);
        hasSplit = false;
        isSplitOffspring = false;
        isPlayingSplitHop = false;
        restingScale = transform.localScale;
    }

    public void MarkAsSplitOffspring()
    {
        isSplitOffspring = true;
        hasSplit = true;
        if (owner != null && !activeOffspring.Contains(owner))
            activeOffspring.Add(owner);
    }

    /// <summary>데미지 적용 직후 MonsterStat에서 호출.</summary>
    public void OnAfterDamaged()
    {
        if (hasSplit || isSplitOffspring)
            return;
        if (owner == null || owner.IsSkillPreviewMode)
            return;
        if (owner.MaxHP <= 0)
            return;
        if (owner.currentHP >= owner.MaxHP * hpThreshold)
            return;

        PerformSplit();
    }

    void PerformSplit()
    {
        hasSplit = true;

        MonsterData data = owner.Data;
        if (data == null || data.monsterPrefab == null)
        {
            Debug.LogWarning("[KingSlimeSplit] monsterData/prefab 없음 — 분열 취소");
            hasSplit = false;
            return;
        }

        if (MonsterSpawner.Instance == null)
        {
            Debug.LogWarning("[KingSlimeSplit] MonsterSpawner 없음 — 분열 취소");
            hasSplit = false;
            return;
        }

        int parentMaxHp = owner.MaxHP;
        int childHp = Mathf.Max(1, Mathf.RoundToInt(parentMaxHp * childHpRatio));
        int parentAtk = Mathf.Max(1, owner.GetCombatAttackPower());
        int childAtk = Mathf.Max(1, Mathf.RoundToInt(parentAtk * childAtkRatio));
        float childMoveSpeed = data.moveSpeed > 0.01f ? data.moveSpeed : 0.3f;
        int childExp = SplitReward(data.expReward, splitCount);
        int childGold = SplitReward(data.goldReward, splitCount);

        Vector3 origin = owner.transform.position;
        Transform parent = MonsterSpawner.Instance.transform;
        int count = Mathf.Max(1, splitCount);

        PlaySignatureVfx(data, origin);
        CombatPresentation.Instance?.Shake(0.22f, 0.18f);

        int spawned = 0;
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0f : (i / (float)(count - 1)) * 2f - 1f;
            Vector3 landPos = origin;
            landPos.x += t * spawnSpreadX;

            // 시작은 본체 위치, 착지는 좌우로 퍼진 지점
            MonsterStat child = MonsterSpawner.Instance.SpawnExtraMonster(
                data,
                origin,
                parent,
                childHp,
                childExp,
                childGold,
                childScaleMultiplier);

            if (child == null)
                continue;

            child.OverrideCombatStats(childMoveSpeed, childAtk);

            float intervalMult = ChildAttackIntervalMults[i % ChildAttackIntervalMults.Length];
            child.SetAttackIntervalMultiplier(intervalMult);
            // 첫 공격 타이밍도 어긋나게 (동시 평타 방지)
            float timerProgress = count <= 1 ? 0.5f : i / (float)count;
            child.SeedAttackTimerProgress(timerProgress);

            spawned++;
            KingSlimeSplitBehavior childSplit = child.GetComponent<KingSlimeSplitBehavior>();
            if (childSplit != null)
            {
                childSplit.MarkAsSplitOffspring();
                childSplit.PlaySplitHop(origin, landPos, i * hopStagger);
            }
            else
            {
                PlayHopOn(child, origin, landPos, i * hopStagger);
            }
        }

        SpawnMinionSlimes(origin, parent);

        activeSplitPackBossName = data.monsterName;
        activeSplitPackMaxHp = Mathf.Max(1, childHp * Mathf.Max(1, spawned));

        owner.DespawnWithoutKillRewards();
    }

    void SpawnMinionSlimes(Vector3 origin, Transform parent)
    {
        if (minionSlimeData == null || minionSlimeData.monsterPrefab == null)
            return;
        if (MonsterSpawner.Instance == null)
            return;

        int count = Mathf.Max(0, minionCount);
        if (count <= 0)
            return;

        float spreadX = Mathf.Max(0.5f, minionSpreadX);
        float spreadY = Mathf.Max(0.35f, minionSpreadY);
        // 매 분열마다 각도 오프셋을 바꿔 패턴이 고정되지 않게
        float angleOffset = Random.Range(0f, Mathf.PI * 2f);

        for (int i = 0; i < count; i++)
        {
            // 원형으로 고르게 퍼지되, 거리·각도를 흔들어 터지는 느낌
            float angle = angleOffset + (i / (float)count) * Mathf.PI * 2f;
            angle += Random.Range(-0.12f, 0.12f);
            float radius = Random.Range(0.55f, 1f);
            // 안쪽/바깥 링을 섞어 한 원에 몰리지 않게
            if (i % 4 == 0)
                radius *= 0.65f;

            Vector3 landPos = origin;
            landPos.x += Mathf.Cos(angle) * spreadX * radius;
            landPos.y += Mathf.Sin(angle) * spreadY * radius;

            MonsterStat minion = MonsterSpawner.Instance.SpawnExtraMonster(
                minionSlimeData,
                origin,
                parent,
                maxHpOverride: 0,
                expRewardOverride: Mathf.Max(0, minionSlimeData.expReward),
                goldRewardOverride: Mathf.Max(0, minionSlimeData.goldReward),
                scaleMultiplier: minionScaleMultiplier);

            if (minion == null)
                continue;

            // 거의 동시에 퐉 터지되, 아주 짧은 랜덤 딜레이로 겹침만 피함
            float delay = Random.Range(0f, 0.1f);
            PlayHopOn(minion, origin, landPos, delay, minionHopHeight);
        }
    }

    void PlayHopOn(MonsterStat target, Vector3 from, Vector3 to, float delay, float heightOverride = -1f)
    {
        if (target == null)
            return;

        KingSlimeSplitBehavior split = target.GetComponent<KingSlimeSplitBehavior>();
        if (split != null)
        {
            split.PlaySplitHop(from, to, delay);
            return;
        }

        float height = heightOverride > 0f ? heightOverride : hopHeight;
        // 본체 디스폰 후에도 유지되도록 대상에서 코루틴 실행
        target.StartCoroutine(ExternalHopRoutine(
            target,
            from,
            to,
            delay,
            height,
            hopDuration));
    }

    static IEnumerator ExternalHopRoutine(
        MonsterStat target,
        Vector3 from,
        Vector3 to,
        float delay,
        float height,
        float duration)
    {
        if (target == null)
            yield break;

        Transform tf = target.transform;
        Vector3 restingScale = tf.localScale;
        target.SetPresentationMotionBlock(true);
        tf.position = from;

        float wait = Mathf.Max(0f, delay);
        while (wait > 0f)
        {
            if (!IsHopTargetAlive(target))
            {
                ClearHopBlock(target);
                yield break;
            }
            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                wait -= BattleTimeController.DeltaTime;
            yield return null;
        }

        float hopDur = Mathf.Max(0.05f, duration);
        float elapsed = 0f;
        float peak = Mathf.Max(0.05f, height);

        if (BattleField.Instance != null)
            to.y = Mathf.Max(to.y, BattleField.Instance.AttackLineY);

        while (elapsed < hopDur)
        {
            if (!IsHopTargetAlive(target))
            {
                ClearHopBlock(target);
                yield break;
            }

            if (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
            {
                yield return null;
                continue;
            }

            elapsed += BattleTimeController.DeltaTime;
            float u = Mathf.Clamp01(elapsed / hopDur);
            float ease = 1f - (1f - u) * (1f - u);

            float x = Mathf.Lerp(from.x, to.x, ease);
            float yBase = Mathf.Lerp(from.y, to.y, ease);
            float arc = 4f * peak * u * (1f - u);
            tf.position = new Vector3(x, yBase + arc, from.z);

            float stretch = 1f + 0.22f * Mathf.Sin(u * Mathf.PI);
            float squash = 1f - 0.14f * Mathf.Sin(u * Mathf.PI);
            tf.localScale = new Vector3(
                restingScale.x * squash,
                restingScale.y * stretch,
                restingScale.z);

            yield return null;
        }

        if (!IsHopTargetAlive(target))
        {
            ClearHopBlock(target);
            yield break;
        }

        tf.position = to;
        tf.localScale = new Vector3(restingScale.x * 1.18f, restingScale.y * 0.82f, restingScale.z);

        float settle = 0.08f;
        float settleElapsed = 0f;
        while (settleElapsed < settle)
        {
            if (!IsHopTargetAlive(target))
            {
                ClearHopBlock(target);
                yield break;
            }
            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                settleElapsed += BattleTimeController.DeltaTime;
            yield return null;
        }

        if (!IsHopTargetAlive(target))
        {
            ClearHopBlock(target);
            yield break;
        }

        tf.localScale = restingScale;
        target.SetPresentationMotionBlock(false);
    }

    static bool IsHopTargetAlive(MonsterStat target)
    {
        return target != null && target.monsterState != MonsterState.Die;
    }

    static void ClearHopBlock(MonsterStat target)
    {
        if (target != null)
            target.SetPresentationMotionBlock(false);
    }

    static void PlaySignatureVfx(MonsterData data, Vector3 position)
    {
        if (data == null || data.signatureVfxPrefab == null)
            return;

        float scale = Mathf.Max(0.01f, data.signatureVfxScale);
        if (Mathf.Approximately(scale, 1f))
            ProjectileVfxSpawner.Spawn(data.signatureVfxPrefab, position, Quaternion.identity);
        else
            ProjectileVfxSpawner.SpawnScaled(data.signatureVfxPrefab, position, Quaternion.identity, scale);
    }

    public void PlaySplitHop(Vector3 from, Vector3 to, float delay)
    {
        StopAllCoroutines();
        restingScale = transform.localScale;
        StartCoroutine(SplitHopRoutine(from, to, delay));
    }

    IEnumerator SplitHopRoutine(Vector3 from, Vector3 to, float delay)
    {
        isPlayingSplitHop = true;
        transform.position = from;

        float wait = Mathf.Max(0f, delay);
        while (wait > 0f)
        {
            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                wait -= BattleTimeController.DeltaTime;
            yield return null;
        }

        float duration = Mathf.Max(0.05f, hopDuration);
        float elapsed = 0f;
        float peak = Mathf.Max(0.05f, hopHeight);

        // 착지 Y는 성벽 공격선 아래로 내려가지 않게
        if (BattleField.Instance != null)
            to.y = Mathf.Max(to.y, BattleField.Instance.AttackLineY);

        while (elapsed < duration)
        {
            if (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
            {
                yield return null;
                continue;
            }

            elapsed += BattleTimeController.DeltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            // 살짝 빠르게 튀고 착지에서 감속
            float ease = 1f - (1f - u) * (1f - u);

            float x = Mathf.Lerp(from.x, to.x, ease);
            float yBase = Mathf.Lerp(from.y, to.y, ease);
            float arc = 4f * peak * u * (1f - u);

            transform.position = new Vector3(x, yBase + arc, from.z);

            // 젤리 스쿼시/스트레치
            float stretch = 1f + 0.22f * Mathf.Sin(u * Mathf.PI);
            float squash = 1f - 0.14f * Mathf.Sin(u * Mathf.PI);
            transform.localScale = new Vector3(
                restingScale.x * squash,
                restingScale.y * stretch,
                restingScale.z);

            yield return null;
        }

        transform.position = to;
        // 착지 한 번 찌그러짐
        transform.localScale = new Vector3(restingScale.x * 1.18f, restingScale.y * 0.82f, restingScale.z);
        float settle = 0.08f;
        float settleElapsed = 0f;
        while (settleElapsed < settle)
        {
            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                settleElapsed += BattleTimeController.DeltaTime;
            yield return null;
        }

        transform.localScale = restingScale;
        isPlayingSplitHop = false;
    }

    static int SplitReward(int total, int parts)
    {
        if (total <= 0 || parts <= 0)
            return 0;
        return Mathf.Max(1, Mathf.CeilToInt(total / (float)parts));
    }
}
