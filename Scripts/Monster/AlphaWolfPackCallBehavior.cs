using System.Collections;
using TheLastCommander;
using UnityEngine;

/// <summary>
/// 알파울프 시그니처: 무리 호출.
/// HP 낮고 이속 빠른 울프 다수를 소환한다.
/// </summary>
[DisallowMultipleComponent]
public class AlphaWolfPackCallBehavior : MonoBehaviour, IMonsterSignatureCooldown, IMonsterPoolReset
{
    const float DefaultCooldown = 12f;
    const int DefaultPackSize = 20;
    const float DefaultHpRatio = 0.25f;
    const float DefaultMoveSpeedMult = 5.5f;
    const int DefaultPackAttack = 10;
    const float DefaultScale = 0.75f;
    const float DefaultCastHold = 0.45f;
    const float DefaultSpawnStagger = 0.2f;
    const float DefaultSpawnWidthScale = 1.6f;

    [SerializeField] MonsterData packWolfData;
    [SerializeField] float cooldown = DefaultCooldown;
    [SerializeField] int packSize = DefaultPackSize;
    [SerializeField] float hpRatio = DefaultHpRatio;
    [SerializeField] float moveSpeedMult = DefaultMoveSpeedMult;
    [SerializeField] int packAttack = DefaultPackAttack;
    [SerializeField] float packScale = DefaultScale;
    [SerializeField] float castHold = DefaultCastHold;
    [SerializeField] float spawnStagger = DefaultSpawnStagger;
    [SerializeField] float spawnWidthScale = DefaultSpawnWidthScale;

    MonsterStat owner;
    float timer;
    bool casting;
    bool blocksCombatAi;

    public void ResetForPool()
    {
        StopAllCoroutines();
        timer = 0f;
        casting = false;
        blocksCombatAi = false;
    }

    public float CooldownFill01
    {
        get
        {
            float cd = Mathf.Max(0.1f, cooldown);
            return Mathf.Clamp01(timer / cd);
        }
    }

    public bool BlocksCombatAi => blocksCombatAi;

    void Awake()
    {
        owner = GetComponent<MonsterStat>();
    }

    void Update()
    {
        if (owner == null || owner.IsSkillPreviewMode)
            return;
        if (owner.monsterState == MonsterState.Die)
            return;
        if (BattleManager.Instance != null && BattleManager.Instance.IsCombatPaused)
            return;
        if (casting)
            return;

        timer += BattleTimeController.DeltaTime;
        if (timer < Mathf.Max(0.1f, cooldown))
            return;

        timer = 0f;
        StartCoroutine(PackCallRoutine());
    }

    IEnumerator PackCallRoutine()
    {
        casting = true;
        blocksCombatAi = true;

        owner.PlayAttackAnimation();
        PlayBossSignatureVfx();
        CombatPresentation.Instance?.Shake(0.2f, 0.16f);

        float hold = Mathf.Max(0f, castHold);
        while (hold > 0f)
        {
            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                hold -= BattleTimeController.DeltaTime;
            yield return null;
        }

        if (owner == null || owner.monsterState == MonsterState.Die)
        {
            FinishCast();
            yield break;
        }

        if (packWolfData == null || packWolfData.monsterPrefab == null || MonsterSpawner.Instance == null)
        {
            Debug.LogWarning("[AlphaWolfPackCall] packWolfData/Spawner 없음");
            FinishCast();
            yield break;
        }

        int count = Mathf.Max(1, packSize);
        int hp = Mathf.Max(1, Mathf.RoundToInt(packWolfData.maxHP * hpRatio));
        int atk = Mathf.Max(1, packAttack);
        float move = packWolfData.moveSpeed * moveSpeedMult;
        int gold = Mathf.Max(1, Mathf.CeilToInt(packWolfData.goldReward / 4f));
        Transform parent = MonsterSpawner.Instance.transform;

        MonsterData bossData = owner.Data;
        GameObject suicideVfx = bossData != null ? bossData.signatureShotVfxPrefab : null;
        float suicideVfxScale = bossData != null ? bossData.signatureShotVfxScale : 1f;

        for (int i = 0; i < count; i++)
        {
            if (owner.monsterState == MonsterState.Die)
                break;

            // 스폰라인보다 넓게 랜덤 배치
            Vector3 pos = MonsterSpawner.Instance.SampleNormalMonsterSpawnPosition(spawnWidthScale);

            MonsterStat pup = MonsterSpawner.Instance.SpawnExtraMonster(
                packWolfData,
                pos,
                parent,
                hp,
                0,
                gold,
                packScale);

            if (pup != null)
            {
                pup.OverrideCombatStats(move, atk);
                pup.EnableSuicideAfterFirstWallHit(suicideVfx, suicideVfxScale);
            }

            if (i < count - 1 && spawnStagger > 0f)
            {
                float gap = spawnStagger;
                while (gap > 0f)
                {
                    if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                        gap -= BattleTimeController.DeltaTime;
                    yield return null;
                }
            }
        }

        FinishCast();
    }

    void FinishCast()
    {
        blocksCombatAi = false;
        casting = false;
    }

    void PlayBossSignatureVfx()
    {
        MonsterData data = owner.Data;
        if (data == null || data.signatureVfxPrefab == null)
            return;

        float scale = Mathf.Max(0.01f, data.signatureVfxScale);
        Vector3 pos = owner.transform.position;
        if (Mathf.Approximately(scale, 1f))
            ProjectileVfxSpawner.Spawn(data.signatureVfxPrefab, pos, Quaternion.identity);
        else
            ProjectileVfxSpawner.SpawnScaled(data.signatureVfxPrefab, pos, Quaternion.identity, scale);
    }
}
