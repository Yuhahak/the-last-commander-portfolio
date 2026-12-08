using UnityEngine;

namespace TheLastCommander
{
    [CreateAssetMenu(fileName = "BasicAttack_", menuName = "The Last Commander/Basic Attack Data")]
    public class BasicAttackData : ScriptableObject
    {
        public string attackId;
        public string attackName;
        [TextArea] public string description;
        public Sprite icon;
        public float cooldown;
        public float damageMultiplier;
        public float range;

        [Header("Melee Hit")]
        [Tooltip("근접 타격 좌우 반폭. 0이면 projectileScale.x / 2 사용")]
        public float meleeHalfWidth;
        [Tooltip("직선 찌르기 좌우 반폭. meleeHalfWidth가 0이면 이 값 사용. GroundField: 장판 반경")]
        public float hitRadius;

        [Header("Projectile Combat")]
        [Tooltip("true면 직선상 모든 적을 관통 (투사체 전용)")]
        public bool infinitePierce;
        [Tooltip("Straight=직진(기본), Homing=목표 유도. 카드 투사체+1 여부와 무관하게 이 설정만 따름")]
        public BasicAttackGuidance guidance = BasicAttackGuidance.Straight;

        [Header("Visual")]
        public BasicAttackVisualType visualType = BasicAttackVisualType.Projectile;
        public GameObject projectilePrefab;
        public float projectileSpeed = 12f;
        public Vector2 projectileScale = new Vector2(0.6f, 0.2f);
        public Color projectileColor = Color.white;
        [Tooltip("추가 발사체 간 각도 간격 (도)")]
        public float multiShotSpreadAngle = 12f;
        [Tooltip("추가 발사체 간 딜레이 (초)")]
        public float multiShotDelay = 0.08f;

        [Header("Audio")]
        [Tooltip("평타 발사/스윙 시 재생. 비우면 무음.")]
        public AudioClip fireSfx;
        [Range(0f, 1f)]
        public float fireSfxVolume = 1f;
    }
}
