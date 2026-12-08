using System.Collections.Generic;
using UnityEngine;

public struct ProjectileSpawnRequest
{
    public GameObject prefab;
    public Vector3 spawnPosition;
    public Vector3 direction;
    public int damage;
    public float speed;
    public float maxTravelDistance;
    public float hitRadius;
    public float aoeRadius;
    public Vector2 scale;
    public Color color;
    public ProjectileCombatProfile combatProfile;
    public HashSet<MonsterStat> ignoredMonsters;
    public bool isSkillProjectile;
    public bool isBonusBasicProjectile;
    public bool isNinjaEchoProjectile;
    public bool isNinjaReaperProjectile;
    public SkillPresentationProfile presentation;
    public HeroStat owner;
    public MonsterStat homingTarget;
    public int chainExplosionRemaining;
    public int lightningChainRemaining;
    public bool stunOnlyOnHit;
    public bool isChainExplosionProjectile;
    /// <summary>분열/온히트 자식 탄. 잔불·메테오 등 스킬 에픽 온히트를 생략한다.</summary>
    public bool suppressSkillEpicOnHit;
}
