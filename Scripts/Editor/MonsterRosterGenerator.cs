#if UNITY_EDITOR
using System.IO;
using TheLastCommander;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 잡몹 12 + 디펜스 보스 10 + 마왕성 보스 2 MonsterData SO 생성/갱신.
/// HP/ATK = Ch1 역할 템플릿 × MonsterCampaignBalance(챕터별 예상 영웅 전투력).
/// Move/Interval은 역할 정체성(스케일 거의 고정).
/// MonsterData.lockRosterStats 가 켜진 SO는 스탯을 덮어쓰지 않는다.
/// </summary>
public static class MonsterRosterGenerator
{
    const string MonstersRoot = "Assets/00_Project/ScriptableObjects/Monsters";
    const string NormalRoot = MonstersRoot + "/Normal";
    const string DefenseBossRoot = MonstersRoot + "/Boss/Defense";
    const string CastleBossRoot = MonstersRoot + "/Boss/Castle";
    const string EliteRoot = MonstersRoot + "/Elite";

    const string Ch1NormalRoot = MonstersRoot + "/Chapter1/Normal";
    const string Ch1EliteRoot = MonstersRoot + "/Chapter1/Elite";
    const string Ch1BossRoot = MonstersRoot + "/Chapter1/Boss";

    [MenuItem("The Last Commander/Monsters/Generate Full Roster SOs")]
    public static void GenerateFullRoster()
    {
        EnsureFolder(NormalRoot);
        EnsureFolder(DefenseBossRoot);
        EnsureFolder(CastleBossRoot);
        EnsureFolder(EliteRoot);
        EnsureFolder(Ch1NormalRoot);
        EnsureFolder(Ch1EliteRoot);
        EnsureFolder(Ch1BossRoot);

        LogExpectTable();

        // --- Ch1 잡몹 (Lv1 분대 기준, 1-1 클리어 여유) ---
        // 평타 간격: 빠른~1.0 / 일반~1.4 / 탱커~2.4 (TD 관례)
        UpsertNormal(Ch1NormalRoot, "Monster_Slime", "Slime", "슬라임",
            hp: 12, atk: 2, move: 0.32f, range: 0.5f, interval: 1.55f, exp: 1, gold: 1, radius: 0.20f);

        UpsertNormal(Ch1NormalRoot, "Monster_Goblin", "Goblin", "고블린",
            hp: 15, atk: 4, move: 0.40f, range: 0.5f, interval: 1.40f, exp: 3, gold: 2, radius: 0.22f);

        UpsertNormal(Ch1NormalRoot, "Monster_Skul", "Skul", "해골",
            hp: 24, atk: 5, move: 0.30f, range: 0.5f, interval: 1.45f, exp: 3, gold: 3, radius: 0.25f);

        UpsertNormal(Ch1NormalRoot, "Monster_Orc", "Orc", "오크",
            hp: 42, atk: 11, move: 0.24f, range: 0.5f, interval: 1.70f, exp: 3, gold: 4, radius: 0.30f);

        // Ch1-equivalent 템플릿 → 등장 챕터 스케일
        // 직진 + 근접 잡몹보다 살짝 빠른 돌진감 (Zigzag 없음)
        UpsertScaledNormal(Ch1NormalRoot, "Monster_Wolf", "Wolf", "울프", debutCh: 2,
            ch1Hp: 40, ch1Atk: 6, move: 0.50f, range: 0.5f, interval: 1.40f, exp: 4, gold: 3, radius: 0.25f);

        UpsertScaledNormal(NormalRoot, "Monster_Bat", "Bat", "배트", debutCh: 2,
            ch1Hp: 18, ch1Atk: 2, move: 0.50f, range: 0.5f, interval: 1.00f, exp: 2, gold: 2, radius: 0.12f);

        UpsertScaledNormal(NormalRoot, "Monster_Imp", "Imp", "임프", debutCh: 3,
            ch1Hp: 28, ch1Atk: 2, move: 0.40f, range: 2.2f, interval: 1.30f, exp: 4, gold: 3, radius: 0.15f);

        UpsertScaledNormal(NormalRoot, "Monster_Golem", "Golem", "골렘", debutCh: 4,
            ch1Hp: 130, ch1Atk: 15, move: 0.24f, range: 0.5f, interval: 2.40f, exp: 6, gold: 6, radius: 0.40f);

        UpsertScaledNormal(NormalRoot, "Monster_Harpy", "Harpy", "하피", debutCh: 5,
            ch1Hp: 40, ch1Atk: 7, move: 0.54f, range: 0.5f, interval: 1.20f, exp: 6, gold: 5, radius: 0.22f);

        UpsertScaledNormal(NormalRoot, "Monster_BoneMage", "BoneMage", "본메이지", debutCh: 6,
            ch1Hp: 50, ch1Atk: 10, move: 0.22f, range: 3.0f, interval: 1.90f, exp: 7, gold: 6, radius: 0.25f);

        UpsertScaledNormal(NormalRoot, "Monster_Troll", "Troll", "트롤", debutCh: 7,
            ch1Hp: 115, ch1Atk: 16, move: 0.20f, range: 0.5f, interval: 2.20f, exp: 8, gold: 8, radius: 0.35f);

        UpsertScaledNormal(NormalRoot, "Monster_Nightmare", "Nightmare", "나이트메어", debutCh: 8,
            ch1Hp: 36, ch1Atk: 14, move: 0.56f, range: 0.5f, interval: 1.10f, exp: 8, gold: 7, radius: 0.25f);

        // 챕터 시그니처 신규 (프리팹은 유사종 stand-in)
        UpsertScaledNormal(NormalRoot, "Monster_VineZombie", "VineZombie", "덩굴좀비", debutCh: 3,
            ch1Hp: 28, ch1Atk: 4, move: 0.28f, range: 0.5f, interval: 1.55f, exp: 2, gold: 2, radius: 0.24f);
        UpsertScaledNormal(NormalRoot, "Monster_AcidSlime", "AcidSlime", "애시드슬라임", debutCh: 2,
            ch1Hp: 28, ch1Atk: 3, move: 0.30f, range: 0.5f, interval: 1.60f, exp: 2, gold: 2, radius: 0.22f);
        UpsertScaledNormal(NormalRoot, "Monster_RockBat", "RockBat", "록뱃", debutCh: 3,
            ch1Hp: 22, ch1Atk: 3, move: 0.48f, range: 0.5f, interval: 1.05f, exp: 3, gold: 2, radius: 0.14f);
        UpsertScaledNormal(NormalRoot, "Monster_WildBoar", "WildBoar", "와일드보어", debutCh: 4,
            ch1Hp: 70, ch1Atk: 9, move: 0.38f, range: 0.5f, interval: 1.65f, exp: 5, gold: 4, radius: 0.30f);
        UpsertScaledNormal(NormalRoot, "Monster_FireImp", "FireImp", "불임프", debutCh: 5,
            ch1Hp: 30, ch1Atk: 3, move: 0.42f, range: 2.4f, interval: 1.25f, exp: 5, gold: 4, radius: 0.15f);
        UpsertScaledNormal(NormalRoot, "Monster_SkyRoc", "SkyRoc", "스카이릭", debutCh: 6,
            ch1Hp: 38, ch1Atk: 8, move: 0.58f, range: 0.5f, interval: 1.15f, exp: 6, gold: 5, radius: 0.22f);
        UpsertScaledNormal(NormalRoot, "Monster_RuneGolem", "RuneGolem", "룬골렘", debutCh: 7,
            ch1Hp: 140, ch1Atk: 14, move: 0.22f, range: 0.5f, interval: 2.50f, exp: 7, gold: 7, radius: 0.42f);
        UpsertScaledNormal(NormalRoot, "Monster_BloodOrc", "BloodOrc", "블러드오크", debutCh: 8,
            ch1Hp: 100, ch1Atk: 14, move: 0.26f, range: 0.5f, interval: 1.75f, exp: 7, gold: 7, radius: 0.32f);
        UpsertScaledNormal(NormalRoot, "Monster_DarkKnightMinion", "DarkKnightMinion", "흑기병 하급", debutCh: 9,
            ch1Hp: 85, ch1Atk: 11, move: 0.34f, range: 0.5f, interval: 1.50f, exp: 8, gold: 8, radius: 0.30f);
        // Ch10은 신규 잡몹 없음. 기존 풀 재등장 + 성벽파괴자.

        // Ch1 엘리트 (잡몹 HP ×5)
        UpsertElite(Ch1EliteRoot, "Monster_Elite_Slime", "elite_slime", "강화 슬라임", 12, 2, 4, 3);
        UpsertElite(Ch1EliteRoot, "Monster_Elite_Goblin", "elite_goblin", "고블린 두목", 15, 4, 4, 5);
        UpsertElite(Ch1EliteRoot, "Monster_Elite_Skul", "elite_skul", "해골 기사", 24, 5, 5, 8);
        UpsertElite(Ch1EliteRoot, "Monster_Elite_Orc", "elite_orc", "오크 투사", 42, 11, 6, 10);

        // Ch2+ 엘리트 (기본 ×5/×1.8, 탱커는 종별 HP 배수 하향 — apply_chapter_roster ELITE_HP_MULT와 동기)
        UpsertScaledElite(EliteRoot, "Monster_Elite_Wolf", "elite_wolf", "강화 울프", 2, 40, 6, 6, 6);
        UpsertScaledElite(EliteRoot, "Monster_Elite_Bat", "elite_bat", "강화 배트", 2, 18, 2, 4, 4);
        UpsertScaledElite(EliteRoot, "Monster_Elite_Imp", "elite_imp", "강화 임프", 3, 28, 2, 6, 6, 3f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_Golem", "elite_golem", "강화 골렘", 4, 130, 15, 10, 12, eliteHpMult: 3.20f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_Harpy", "elite_harpy", "강화 하피", 5, 40, 7, 8, 8);
        UpsertScaledElite(EliteRoot, "Monster_Elite_BoneMage", "elite_bonemage", "강화 본메이지", 6, 50, 10, 10, 10, 3f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_Troll", "elite_troll", "강화 트롤", 7, 115, 16, 12, 14, eliteHpMult: 3.20f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_Nightmare", "elite_nightmare", "강화 나이트메어", 8, 36, 14, 12, 12);
        UpsertScaledElite(EliteRoot, "Monster_Elite_VineZombie", "elite_VineZombie", "강화 덩굴좀비", 3, 28, 4, 4, 4);
        UpsertScaledElite(EliteRoot, "Monster_Elite_AcidSlime", "elite_AcidSlime", "강화 애시드슬라임", 2, 28, 3, 4, 4);
        UpsertScaledElite(EliteRoot, "Monster_Elite_RockBat", "elite_RockBat", "강화 록뱃", 3, 22, 3, 5, 4);
        UpsertScaledElite(EliteRoot, "Monster_Elite_WildBoar", "elite_WildBoar", "강화 와일드보어", 4, 70, 9, 7, 6, eliteHpMult: 3.50f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_FireImp", "elite_FireImp", "강화 불임프", 5, 30, 3, 7, 6, 2.4f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_SkyRoc", "elite_SkyRoc", "강화 스카이릭", 6, 38, 8, 8, 7);
        UpsertScaledElite(EliteRoot, "Monster_Elite_RuneGolem", "elite_RuneGolem", "강화 룬골렘", 7, 140, 14, 10, 10, eliteHpMult: 3.00f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_BloodOrc", "elite_BloodOrc", "강화 블러드오크", 8, 100, 14, 10, 10, eliteHpMult: 3.30f);
        UpsertScaledElite(EliteRoot, "Monster_Elite_DarkKnightMinion", "elite_DarkKnightMinion", "강화 흑기병 하급", 9, 85, 11, 12, 12, eliteHpMult: 3.30f);

        // 디펜스 보스: HP=ScaleHp, ATK=ScaleAtk(30)*특색배율 (성벽 성장·Ch1 메타3 반영)
        for (int ch = 1; ch <= 10; ch++)
        {
            // Ch1도 동일 템플릿. (예전 920은 트리가드만 유독 허약했음)
            int hpTemplate = 1400;
            int hp = MonsterCampaignBalance.ScaleHp(hpTemplate, ch);
            int exp = 50 + (ch - 1) * 15;
            int gold = exp;
            UpsertBossByChapter(ch, hp, exp, gold);
        }

        // 마왕성: 탐사 9/10층 — Ch7/Ch10 디펜스 스케일
        UpsertBoss(CastleBossRoot, "Boss_AbyssCaptain", "castle09_Boss_AbyssCaptain", "심연대장",
            hp: MonsterCampaignBalance.ScaleHp(1400, 7),
            atk: ScaleBossAtk(7, 0.55f),
            move: 0.22f, range: 1.5f, interval: 5.50f,
            exp: 130, gold: 130, radius: 0.45f);

        UpsertBoss(CastleBossRoot, "Boss_DemonKing", "castle10_Boss_DemonKing", "마왕",
            hp: Mathf.RoundToInt(MonsterCampaignBalance.ScaleHp(1400, 10) * 1.25f),
            atk: ScaleBossAtk(10, 0.85f),
            move: 0.14f, range: 5.0f, interval: 7.00f,
            exp: 300, gold: 300, radius: 0.70f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[MonsterRosterGenerator] Roster retuned by MonsterCampaignBalance (hero-expect HP/ATK).");
    }

    static void LogExpectTable()
    {
        for (int ch = 1; ch <= MonsterCampaignBalance.ChapterCount; ch++)
        {
            var e = MonsterCampaignBalance.GetExpect(ch);
            Debug.Log(
                $"[MonsterBalance] Ch{ch}: metaLv={e.expectedMetaLevel} " +
                $"effAtk={e.effectiveAttack:F1} squadHP={e.squadHp} tank={e.totalTankHp} " +
                $"hpScale={e.hpScale:F2} atkScale={e.atkScale:F2}");
        }
    }

    static void UpsertScaledNormal(
        string folder,
        string assetName,
        string monsterId,
        string displayName,
        int debutCh,
        int ch1Hp,
        int ch1Atk,
        float move,
        float range,
        float interval,
        int exp,
        int gold,
        float radius)
    {
        UpsertNormal(
            folder, assetName, monsterId, displayName,
            MonsterCampaignBalance.ScaleHp(ch1Hp, debutCh),
            MonsterCampaignBalance.ScaleAtk(ch1Atk, debutCh),
            move, range, interval, exp, gold, radius);
    }

    static void UpsertElite(
        string folder,
        string assetName,
        string monsterId,
        string displayName,
        int normalHp,
        int normalAtk,
        int exp,
        int gold)
    {
        UpsertNormalStats(
            folder, assetName, monsterId, displayName,
            MonsterCampaignBalance.EliteHp(normalHp),
            MonsterCampaignBalance.EliteAtk(normalAtk),
            move: 0.3f, range: 0.5f, interval: 1.2f, exp: exp, gold: gold, radius: 0.25f,
            MonsterType.Elite);
    }

    static void UpsertScaledElite(
        string folder,
        string assetName,
        string monsterId,
        string displayName,
        int debutCh,
        int ch1Hp,
        int ch1Atk,
        int exp,
        int gold,
        float range = 0.5f,
        float eliteHpMult = MonsterCampaignBalance.DefaultEliteHpMult)
    {
        int hp = MonsterCampaignBalance.EliteHp(
            MonsterCampaignBalance.ScaleHp(ch1Hp, debutCh), eliteHpMult);
        int atk = MonsterCampaignBalance.EliteAtk(MonsterCampaignBalance.ScaleAtk(ch1Atk, debutCh));
        UpsertNormalStats(
            folder, assetName, monsterId, displayName,
            hp, atk, 0.3f, range, 1.2f, exp, gold, 0.25f, MonsterType.Elite);
    }

    /// <summary>
    /// 보스 HP/ATK: ScaleHp + ScaleAtk(30)*특색배율.
    /// 공속≥5초, 근접 range 1.5. 탐사는 ExplorationBossAtkMult로 추가 조정.
    /// </summary>
    static void UpsertBossByChapter(int ch, int hp, int exp, int gold)
    {
        switch (ch)
        {
            case 1:
                // 성장형 — 성벽(기대 Lv) 평타만으로 약 90초 압박
                UpsertBoss(DefenseBossRoot, "Boss_TreeGuard", "ch01_Boss_TreeGuard", "트리가드",
                    hp, ScaleBossAtkForWallPressure(1, 6.00f, 90f), 0.18f, 1.5f, 6.00f, exp, gold, 0.40f);
                break;
            case 2:
                // 분열형
                UpsertBoss(DefenseBossRoot, "Boss_KingSlime", "ch02_Boss_KingSlime", "킹슬라임",
                    hp, ScaleBossAtk(2, 0.75f), 0.20f, 1.5f, 5.50f, exp, gold, 0.50f);
                break;
            case 3:
                // 둔중 강타
                UpsertBoss(DefenseBossRoot, "Boss_StoneCrusher", "ch03_Boss_StoneCrusher", "스톤크러셔",
                    hp, ScaleBossAtk(3, 0.95f), 0.14f, 1.5f, 6.50f, exp, gold, 0.55f);
                break;
            case 4:
                // 평타형 맹수
                UpsertBoss(DefenseBossRoot, "Boss_AlphaWolf", "ch04_Boss_AlphaWolf", "알파울프",
                    hp, ScaleBossAtk(4, 1.05f), 0.32f, 1.5f, 5.00f, exp, gold, 0.45f);
                break;
            case 5:
                // 원거리
                UpsertBoss(DefenseBossRoot, "Boss_ImpLord", "ch05_Boss_ImpLord", "임프로드",
                    hp, ScaleBossAtk(5, 1.00f), 0.24f, 6.0f, 5.50f, exp, gold, 0.40f);
                break;
            case 6:
                // 급강하 본딜
                UpsertBoss(DefenseBossRoot, "Boss_HarpyQueen", "ch06_Boss_HarpyQueen", "하피퀸",
                    hp, ScaleBossAtk(6, 0.70f), 0.30f, 1.5f, 5.50f, exp, gold, 0.42f);
                break;
            case 7:
                // 탄막+봉인
                UpsertBoss(DefenseBossRoot, "Boss_RuneGuardian", "ch07_Boss_RuneGuardian", "룬가디언",
                    hp, ScaleBossAtk(7, 0.85f), 0.12f, 5.0f, 6.00f, exp, gold, 0.55f);
                break;
            case 8:
                // 연타+흡혈
                UpsertBoss(DefenseBossRoot, "Boss_BloodTroll", "ch08_Boss_BloodTroll", "블러드트롤",
                    hp, ScaleBossAtk(8, 0.70f), 0.16f, 1.5f, 6.00f, exp, gold, 0.50f);
                break;
            case 9:
                // 심판 본체
                UpsertBoss(DefenseBossRoot, "Boss_BlackKnight", "ch09_Boss_BlackKnight", "흑기병",
                    hp, ScaleBossAtk(9, 0.75f), 0.20f, 1.5f, 5.50f, exp, gold, 0.48f);
                break;
            case 10:
                // 폭발(×4) 본체
                UpsertBoss(DefenseBossRoot, "Boss_WallBreaker", "ch10_Boss_WallBreaker", "성벽파괴자",
                    hp, ScaleBossAtk(10, 0.50f), 0.15f, 1.5f, 8.00f, exp, gold, 0.60f);
                break;
        }
    }

    static int ScaleBossAtk(int chapter, float roleMult)
    {
        int scaled = MonsterCampaignBalance.ScaleAtk(30, chapter);
        return Mathf.Max(1, Mathf.RoundToInt(scaled * Mathf.Max(0.1f, roleMult)));
    }

    /// <summary>기대 성벽 HP를 interval 평타만으로 targetSeconds 안에 깎는 ATK.</summary>
    static int ScaleBossAtkForWallPressure(int chapter, float attackInterval, float targetSeconds)
    {
        int wallHp = MonsterCampaignBalance.GetExpectedWallHp(chapter);
        float seconds = Mathf.Max(1f, targetSeconds);
        float interval = Mathf.Max(0.1f, attackInterval);
        return Mathf.Max(1, Mathf.RoundToInt(wallHp / seconds * interval));
    }

    static void UpsertNormal(
        string folder,
        string assetName,
        string monsterId,
        string displayName,
        int hp,
        int atk,
        float move,
        float range,
        float interval,
        int exp,
        int gold,
        float radius)
    {
        UpsertNormalStats(folder, assetName, monsterId, displayName,
            hp, atk, move, range, interval, exp, gold, radius, MonsterType.Normal);
    }

    static void UpsertNormalStats(
        string folder,
        string assetName,
        string monsterId,
        string displayName,
        int hp,
        int atk,
        float move,
        float range,
        float interval,
        int exp,
        int gold,
        float radius,
        MonsterType type)
    {
        EnsureFolder(folder);
        string path = $"{folder}/{assetName}.asset";
        MonsterData data = LoadOrCreate(path);
        data.monsterId = monsterId;
        data.monsterName = displayName;
        data.monsterType = type;
        if (data.lockRosterStats)
        {
            Debug.Log($"[MonsterRosterGenerator] skip stats (locked): {path}");
        }
        else
        {
            data.maxHP = hp;
            data.attackPower = atk;
            data.moveSpeed = move;
            data.attackRange = range;
            data.attackInterval = interval;
            data.expReward = exp;
            data.goldReward = gold;
            data.bodyRadius = radius;
        }

        EditorUtility.SetDirty(data);
    }

    static void UpsertBoss(
        string folder,
        string assetName,
        string monsterId,
        string displayName,
        int hp,
        int atk,
        float move,
        float range,
        float interval,
        int exp,
        int gold,
        float radius)
    {
        string path = $"{folder}/{assetName}.asset";
        MonsterData data = LoadOrCreate(path);
        data.monsterId = monsterId;
        data.monsterName = displayName;
        data.monsterType = MonsterType.Boss;
        if (data.lockRosterStats)
        {
            Debug.Log($"[MonsterRosterGenerator] skip stats (locked): {path}");
        }
        else
        {
            data.maxHP = hp;
            data.attackPower = atk;
            data.moveSpeed = move;
            data.attackRange = range;
            data.attackInterval = interval;
            data.expReward = exp;
            data.goldReward = gold;
            data.bodyRadius = radius;
        }

        EditorUtility.SetDirty(data);
    }

    static MonsterData LoadOrCreate(string path)
    {
        MonsterData asset = AssetDatabase.LoadAssetAtPath<MonsterData>(path);
        if (asset != null)
            return asset;

        asset = ScriptableObject.CreateInstance<MonsterData>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folderName = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
