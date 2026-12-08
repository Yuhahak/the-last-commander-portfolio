using System.Collections;
using TheLastCommander;
using UnityEngine;

/// <summary>
/// 하피퀸 시그니처: 급강하.
/// 스폰 지점으로 고속 후퇴 → 예고 → 사거리 정지선 강하 → 성벽 ATK 1.5배.
/// 후퇴/급강하 이동 중에만 트레일 VFX를 본체에 붙인다.
/// </summary>
[DisallowMultipleComponent]
public class HarpyQueenDiveStrikeBehavior : MonoBehaviour, IMonsterSignatureCooldown, IMonsterPoolReset
{
    const float DefaultCooldown = 10f;
    const float DefaultRetreatDuration = 0.28f;
    const float DefaultWindup = 0.8f;
    const float DefaultDiveDuration = 0.18f;
    const float DefaultDamageMult = 1.5f;
    const float TrailCleanupDelay = 0.35f;

    [SerializeField] float cooldown = DefaultCooldown;
    [SerializeField] float retreatDuration = DefaultRetreatDuration;
    [SerializeField] float windup = DefaultWindup;
    [SerializeField] float diveDuration = DefaultDiveDuration;
    [SerializeField] float damageMult = DefaultDamageMult;
    [SerializeField] GameObject trailVfxPrefab;
    [SerializeField] Vector3 trailLocalOffset;

    MonsterStat owner;
    Vector3 spawnPosition;
    bool hasSpawnPosition;
    float timer;
    bool casting;
    bool blocksCombatAi;

    GameObject trailInstance;
    TrailRenderer[] trailRenderers;
    ParticleSystem[] trailParticles;

    float CooldownSeconds => cooldown > 0.1f ? cooldown : 0.1f;
    public float CooldownFill01 => Mathf.Clamp01(timer / CooldownSeconds);
    public bool BlocksCombatAi => blocksCombatAi;

    void Awake()
    {
        owner = GetComponent<MonsterStat>();
    }

    void Start() => CaptureSpawnPoint();

    void OnDisable()
    {
        DestroyTrailImmediate();
    }

    public void ResetForPool()
    {
        StopAllCoroutines();
        DestroyTrailImmediate();
        timer = 0f;
        casting = false;
        blocksCombatAi = false;
        CaptureSpawnPoint();
    }

    void OnEnable()
    {
        // 풀 재사용 시 Start가 다시 안 돌 수 있어 스폰 기준점을 갱신한다.
        CaptureSpawnPoint();
    }

    void CaptureSpawnPoint()
    {
        spawnPosition = transform.position;
        hasSpawnPosition = true;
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
        if (CastleWall.Instance == null || !CastleWall.Instance.IsAlive)
            return;
        if (BattleField.Instance == null)
            return;

        timer += BattleTimeController.DeltaTime;
        if (timer < CooldownSeconds)
            return;

        timer = 0f;
        StartCoroutine(DiveRoutine());
    }

    IEnumerator DiveRoutine()
    {
        casting = true;
        blocksCombatAi = true;

        if (!hasSpawnPosition)
            CaptureSpawnPoint();

        EnsureTrailInstance();
        SetTrailEmitting(true);

        float retreat = retreatDuration > 0.05f ? retreatDuration : 0.05f;
        yield return MoveTo(spawnPosition, retreat, easeIn: false);
        if (owner == null || owner.monsterState == MonsterState.Die)
        {
            FinishCast();
            yield break;
        }

        // 예고(정지) 중에는 새 트레일 끊기
        SetTrailEmitting(false);

        owner.PlayAttackAnimation();

        float hold = windup > 0f ? windup : 0f;
        while (hold > 0f)
        {
            if (owner.monsterState == MonsterState.Die)
            {
                FinishCast();
                yield break;
            }

            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                hold -= BattleTimeController.DeltaTime;
            yield return null;
        }

        if (owner == null || owner.monsterState == MonsterState.Die)
        {
            FinishCast();
            yield break;
        }

        float attackLineY = BattleField.Instance != null
            ? BattleField.Instance.AttackLineY
            : spawnPosition.y;
        float attackRange = owner.Data != null && owner.Data.attackRange > 0.1f
            ? owner.Data.attackRange
            : 0.1f;
        // 평타와 동일: AttackLineY + attackRange 정지선까지
        float diveY = attackLineY + attackRange;
        Vector3 diveTo = new Vector3(owner.transform.position.x, diveY, owner.transform.position.z);

        SetTrailEmitting(true);
        float dive = diveDuration > 0.05f ? diveDuration : 0.05f;
        yield return MoveTo(diveTo, dive, easeIn: true);
        if (owner == null || owner.monsterState == MonsterState.Die)
        {
            FinishCast();
            yield break;
        }

        owner.transform.position = diveTo;
        ApplyDiveHit();
        FinishCast();
    }

    IEnumerator MoveTo(Vector3 target, float duration, bool easeIn)
    {
        Vector3 from = owner.transform.position;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (owner == null || owner.monsterState == MonsterState.Die)
                yield break;

            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
            {
                elapsed += BattleTimeController.DeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float t = easeIn ? u * u : 1f - (1f - u) * (1f - u);
                owner.transform.position = Vector3.Lerp(from, target, t);
            }

            yield return null;
        }

        if (owner != null)
            owner.transform.position = target;
    }

    void ApplyDiveHit()
    {
        if (CastleWall.Instance == null || !CastleWall.Instance.IsAlive)
            return;
        if (owner == null || owner.monsterState == MonsterState.Die)
            return;

        int atk = owner.Data != null ? Mathf.Max(1, owner.Data.attackPower) : 1;
        int damage = Mathf.Max(1, Mathf.RoundToInt(atk * damageMult));
        CastleWall.Instance.TakeDamage(damage, owner);
        PlaySignatureVfx(owner.transform.position);
        CombatPresentation.Instance?.Shake(0.22f, 0.18f);
    }

    void PlaySignatureVfx(Vector3 position)
    {
        MonsterData data = owner != null ? owner.Data : null;
        if (data == null || data.signatureVfxPrefab == null)
            return;

        if (Mathf.Approximately(data.signatureVfxScale, 1f) || data.signatureVfxScale <= 0f)
            ProjectileVfxSpawner.Spawn(data.signatureVfxPrefab, position, Quaternion.identity);
        else
            ProjectileVfxSpawner.SpawnScaled(
                data.signatureVfxPrefab, position, Quaternion.identity, data.signatureVfxScale);
    }

    void FinishCast()
    {
        SetTrailEmitting(false);
        if (trailInstance != null)
            StartCoroutine(DestroyTrailAfterDelay());

        blocksCombatAi = false;
        casting = false;
    }

    void EnsureTrailInstance()
    {
        if (trailVfxPrefab == null)
            return;

        if (trailInstance == null)
        {
            trailInstance = ProjectileVfxSpawner.SpawnPersistentScaled(
                trailVfxPrefab,
                transform.position,
                Quaternion.identity,
                1f);
            if (trailInstance == null)
                return;

            trailInstance.transform.SetParent(transform, false);
            trailInstance.transform.localPosition = trailLocalOffset;
            trailInstance.transform.localRotation = Quaternion.identity;

            trailRenderers = trailInstance.GetComponentsInChildren<TrailRenderer>(true);
            trailParticles = trailInstance.GetComponentsInChildren<ParticleSystem>(true);
        }

        trailInstance.SetActive(true);
        ClearTrails();
    }

    void SetTrailEmitting(bool emitting)
    {
        if (trailInstance == null)
            return;

        if (emitting)
            ClearTrails();

        if (trailRenderers != null)
        {
            for (int i = 0; i < trailRenderers.Length; i++)
            {
                if (trailRenderers[i] == null)
                    continue;
                trailRenderers[i].emitting = emitting;
            }
        }

        if (trailParticles != null)
        {
            for (int i = 0; i < trailParticles.Length; i++)
            {
                ParticleSystem ps = trailParticles[i];
                if (ps == null)
                    continue;

                var emission = ps.emission;
                emission.enabled = emitting;
                if (emitting)
                {
                    if (!ps.isPlaying)
                        ps.Play(true);
                }
                else
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }

    void ClearTrails()
    {
        if (trailRenderers == null)
            return;

        for (int i = 0; i < trailRenderers.Length; i++)
        {
            if (trailRenderers[i] != null)
                trailRenderers[i].Clear();
        }
    }

    IEnumerator DestroyTrailAfterDelay()
    {
        GameObject toDestroy = trailInstance;
        trailInstance = null;
        trailRenderers = null;
        trailParticles = null;

        float remain = TrailCleanupDelay;
        while (remain > 0f)
        {
            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                remain -= BattleTimeController.DeltaTime;
            yield return null;
        }

        if (toDestroy != null)
            ProjectileVfxSpawner.Release(toDestroy);
    }

    void DestroyTrailImmediate()
    {
        if (trailInstance != null)
        {
            ProjectileVfxSpawner.Release(trailInstance);
            trailInstance = null;
        }

        trailRenderers = null;
        trailParticles = null;
    }
}
