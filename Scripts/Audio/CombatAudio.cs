using System.Collections;
using System.Collections.Generic;
using TheLastCommander;
using UnityEngine;

/// <summary>
/// 전투 SFX. 클립은 BasicAttackData / SkillData 의 fireSfx에 할당.
/// </summary>
public static class CombatAudio
{
    /// <summary>
    /// 전투 입장 로딩 중 스쿼드·카탈로그 SFX를 LoadAudioData 한다.
    /// 첫 평타/스킬 프레임의 동기 로드 히치를 줄이기 위함.
    /// </summary>
    public static IEnumerator CoPreloadForBattle(HeroData[] heroes)
    {
        var clips = new HashSet<AudioClip>();
        CollectHeroClips(heroes, clips);
        AudioCatalog.CollectBattlePreloadClips(clips);

        foreach (AudioClip clip in clips)
        {
            if (clip == null)
                continue;

            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();

            while (clip.loadState == AudioDataLoadState.Loading)
                yield return null;
        }
    }

    static void CollectHeroClips(HeroData[] heroes, HashSet<AudioClip> dest)
    {
        if (heroes == null || dest == null)
            return;

        for (int i = 0; i < heroes.Length; i++)
        {
            HeroData hero = heroes[i];
            if (hero == null)
                continue;

            AddClip(dest, hero.basicAttack != null ? hero.basicAttack.fireSfx : null);
            AddClip(dest, hero.basicAttackWhileTaunt != null ? hero.basicAttackWhileTaunt.fireSfx : null);
            AddClip(dest, hero.activeSkill != null ? hero.activeSkill.fireSfx : null);
        }
    }

    static void AddClip(HashSet<AudioClip> dest, AudioClip clip)
    {
        if (clip != null)
            dest.Add(clip);
    }

    public static void PlayBasicAttack(BasicAttackData attack)
    {
        if (attack == null)
            return;

        Play(attack.fireSfx, attack.fireSfxVolume);
    }

    public static void PlaySkill(SkillData skill)
    {
        if (skill == null)
            return;

        Play(skill.fireSfx, skill.fireSfxVolume);
    }

    /// <summary>연사 스킬 등 발사마다 재생. volumeScale·피치 변주로 겹침을 완화한다.</summary>
    public static void PlaySkillShot(
        SkillData skill,
        float volumeScale = 1f,
        float pitchMin = 1f,
        float pitchMax = 1f)
    {
        if (skill?.fireSfx == null)
            return;

        float volume = skill.fireSfxVolume * Mathf.Clamp01(volumeScale);
        float pitch = pitchMax <= pitchMin
            ? pitchMin
            : Random.Range(pitchMin, pitchMax);
        Play(skill.fireSfx, volume, pitch);
    }

    /// <summary>지휘관 액티브 — 축 공통 1클립 (AudioCatalog).</summary>
    public static void PlayCommanderSkill() => AudioCatalog.PlayCommanderSkill();

    public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySfx(clip, volume, pitch);
    }
}
