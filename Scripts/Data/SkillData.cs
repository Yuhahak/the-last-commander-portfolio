using UnityEngine;

namespace TheLastCommander
{
    [CreateAssetMenu(fileName = "Skill_", menuName = "The Last Commander/Skill Data")]
    public class SkillData : ScriptableObject
    {
        public string skillId;
        public string skillName;
        [TextArea] public string description;
        public Sprite icon;
        public SkillEffectType effectType;
        public float cooldown;
        public float damageMultiplier;
        public float range;
        public float duration;
        [Tooltip("범위 피해 반경. 0이면 단일 대상")]
        public float aoeRadius;
        [Tooltip("직격 100% 대비 범위(스플래시) 피해 배율. 0.6 = 60%")]
        [Range(0.1f, 1f)]
        public float aoeDamageMultiplier = 0.6f;

        [Header("Visual")]
        public BasicAttackVisualType visualType = BasicAttackVisualType.Projectile;
        [Tooltip("MeleeSlash: 좌우 반폭. 0이면 projectileScale.x / 2 사용")]
        public float meleeHalfWidth;
        [Tooltip("HeroEffect: 영웅 위치에서 이펙트 스폰. projectilePrefab에 VFX 프리팹 지정")]
        public GameObject projectilePrefab;
        public float projectileSpeed = 12f;
        public Vector2 projectileScale = new Vector2(0.6f, 0.2f);
        public Color projectileColor = Color.white;
        [Tooltip("추가 발사체 간 각도 간격 (도)")]
        public float multiShotSpreadAngle = 0f;
        [Tooltip("추가 발사체 간 딜레이 (초)")]
        public float multiShotDelay = 0.08f;

        [Header("Projectile Combat")]
        [Tooltip("true면 직선상 모든 적을 관통 (투사체 전용)")]
        public bool infinitePierce;

        [Header("Line Thrust")]
        [Tooltip("LineThrust 스킬 연속 찌르기 횟수")]
        public int lineThrustCount = 5;
        [Tooltip("직선 찌르기 좌우 반폭. 0이면 projectileScale.x / 2 사용")]
        public float hitRadius;

        [Header("Audio")]
        [Tooltip("액티브 스킬 시전 시 재생. 비우면 무음.")]
        public AudioClip fireSfx;
        [Range(0f, 1f)]
        public float fireSfxVolume = 1f;
    }
}
