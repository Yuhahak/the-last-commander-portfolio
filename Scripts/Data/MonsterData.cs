using UnityEngine;

namespace TheLastCommander
{
    public enum MonsterApproach
    {
        Straight = 0,
        Zigzag = 1,
        Sway = 2,
        Charge = 3,
    }

    [CreateAssetMenu(fileName = "Monster_", menuName = "The Last Commander/Monster Data")]
    public class MonsterData : ScriptableObject
    {
        public string monsterId;
        public string monsterName;
        public GameObject monsterPrefab;

        [Tooltip("켜면 Roster Generator / apply_chapter_roster / regen 스크립트가 HP·ATK·이동·사거리·공속·EXP·골드·반경을 덮어쓰지 않는다. 현재 수동 튜닝값이 기준.")]
        public bool lockRosterStats;

        public int maxHP;
        public int attackPower;
        public float moveSpeed;
        [Tooltip("성벽으로 내려올 때의 이동. 공격 사거리에 닿으면 멈춘다.")]
        public MonsterApproach approach;
        public float attackRange;
        public float attackInterval;
        public MonsterType monsterType;
        public int expReward;

        [Tooltip("처치 시 획득 골드. 지휘관 탐욕 배율이 적용됩니다.")]
        public int goldReward;

        [Tooltip("스케일 1 기준 피격 반경. 실제 판정 = bodyRadius × 월드 스케일")]
        public float bodyRadius;

        [Header("평타 투사체 (선택)")]
        [Tooltip("지정 시 원거리 평타. 비우면 근접(즉시 타격).")]
        public GameObject attackProjectilePrefab;

        [Tooltip("평타 투사체 속도.")]
        public float attackProjectileSpeed = 6f;

        [Tooltip("평타 투사체 스케일. 1 = 프리팹 기본.")]
        public float attackProjectileScale = 1f;

        [Tooltip("평타 투사체 히트 반경.")]
        public float attackProjectileHitRadius = 0.2f;

        [Tooltip("1회 평타당 발사 수. 1이면 단발. 데미지는 총합이 평타 1회가 되도록 분배.")]
        public int attackProjectileCount = 1;

        [Tooltip("다연발 스폰 간격(초). expand=0일 때만 사용. expand>0이면 퍼짐·비행 모두 동시.")]
        public float attackProjectileBurstInterval = 0f;

        [Tooltip("다연발 시 본체에서 산란 위치까지 동시에 퍼지는 시간. 0이면 퍼짐 없이 바로 비행.")]
        public float attackProjectileBurstExpand = 0.15f;

        [Tooltip("다연발 스폰 X 산란 반폭 (몬스터 좌우).")]
        public float attackProjectileScatterX = 0.9f;

        [Header("시그니처 연출 (선택)")]
        [Tooltip("시그니처 발동 시 몬스터 본체에서 재생할 VFX. 비우면 스킵.")]
        public GameObject signatureVfxPrefab;

        [Tooltip("시그니처 본체 VFX 스케일. 1 = 프리팹 기본.")]
        public float signatureVfxScale = 1f;

        [Tooltip("시그니처 Extra VFX (예: 흡혈 틱, 낙석 돌, 무리 자폭). 비우면 스킵.")]
        public GameObject signatureShotVfxPrefab;

        [Tooltip("시그니처 발사 VFX 스케일. 1 = 프리팹 기본.")]
        public float signatureShotVfxScale = 1f;
    }
}
