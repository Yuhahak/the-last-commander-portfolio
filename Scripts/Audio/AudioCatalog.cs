using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BGM/SFX 클립 모음. Resources/AudioCatalog 로 로드.
/// UI: Click / PanelOpen / Error / Reward / ResultWin / ResultLose / Stinger / Relic / BookNext.
/// Combat: CommanderSkill (축 공통 1클립).
/// Panel·Confirm Panel은 로비 열기만. Confirm/Cancel → Click.
/// </summary>
[CreateAssetMenu(fileName = "AudioCatalog", menuName = "The Last Commander/Audio/Catalog")]
public class AudioCatalog : ScriptableObject
{
    const string ResourcesPath = "AudioCatalog";

    static AudioCatalog cached;

    [Header("BGM")]
    [SerializeField] AudioClip lobbyBgm;
    [SerializeField] [Range(0f, 1f)] float lobbyBgmVolume = 1f;
    [SerializeField] AudioClip battleBgm;
    [SerializeField] [Range(0f, 1f)] float battleBgmVolume = 1f;

    [Header("UI SFX")]
    [SerializeField] AudioClip uiClick;
    [SerializeField] [Range(0f, 1f)] float uiClickVolume = 1f;
    [SerializeField] AudioClip uiPanelOpen;
    [SerializeField] [Range(0f, 1f)] float uiPanelOpenVolume = 1f;
    [SerializeField] AudioClip uiError;
    [SerializeField] [Range(0f, 1f)] float uiErrorVolume = 1f;
    [SerializeField] AudioClip uiReward;
    [SerializeField] [Range(0f, 1f)] float uiRewardVolume = 1f;
    [SerializeField] AudioClip uiResultWin;
    [SerializeField] [Range(0f, 1f)] float uiResultWinVolume = 1f;
    [SerializeField] AudioClip uiResultLose;
    [SerializeField] [Range(0f, 1f)] float uiResultLoseVolume = 1f;
    [SerializeField] AudioClip uiStinger;
    [SerializeField] [Range(0f, 1f)] float uiStingerVolume = 1f;
    [SerializeField] AudioClip uiRelic;
    [SerializeField] [Range(0f, 1f)] float uiRelicVolume = 1f;
    [SerializeField] AudioClip uiBookNext;
    [SerializeField] [Range(0f, 1f)] float uiBookNextVolume = 1f;

    [Header("Combat SFX")]
    [SerializeField] AudioClip commanderSkill;
    [SerializeField] [Range(0f, 1f)] float commanderSkillVolume = 1f;
    [SerializeField] AudioClip continueRevive;
    [SerializeField] [Range(0f, 1f)] float continueReviveVolume = 1f;

    public AudioClip LobbyBgm => lobbyBgm;
    public float LobbyBgmVolume => lobbyBgmVolume;
    public AudioClip BattleBgm => battleBgm;
    public float BattleBgmVolume => battleBgmVolume;

    /// <summary>전투 입장 프리로드용. BGM·지휘관/결과/이어하기 클립.</summary>
    public static void CollectBattlePreloadClips(HashSet<AudioClip> dest)
    {
        if (dest == null)
            return;

        AudioCatalog catalog = Get();
        if (catalog == null)
            return;

        if (catalog.battleBgm != null)
            dest.Add(catalog.battleBgm);
        if (catalog.commanderSkill != null)
            dest.Add(catalog.commanderSkill);
        if (catalog.continueRevive != null)
            dest.Add(catalog.continueRevive);
        if (catalog.uiResultWin != null)
            dest.Add(catalog.uiResultWin);
        if (catalog.uiResultLose != null)
            dest.Add(catalog.uiResultLose);
        if (catalog.uiStinger != null)
            dest.Add(catalog.uiStinger);
    }

    public static AudioCatalog Get()
    {
        if (cached != null)
            return cached;

        cached = Resources.Load<AudioCatalog>(ResourcesPath);
        return cached;
    }

    public static void PlayLobbyBgm()
    {
        var catalog = Get();
        if (catalog == null || catalog.lobbyBgm == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlayBgm(catalog.lobbyBgm, catalog.lobbyBgmVolume);
    }

    public static void PlayBattleBgm()
    {
        var catalog = Get();
        if (catalog == null || catalog.battleBgm == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlayBgm(catalog.battleBgm, catalog.battleBgmVolume);
    }

    public static void StopBgm()
    {
        AudioManager.Instance?.StopBgm();
    }

    public static void PlayUiClick() => PlayUi(c => c.uiClick, c => c.uiClickVolume);

    /// <summary>패널 열기 전용 (로비).</summary>
    public static void PlayUiPanel() => PlayUi(c => c.uiPanelOpen, c => c.uiPanelOpenVolume);

    public static void PlayUiError() => PlayUi(c => c.uiError, c => c.uiErrorVolume);

    /// <summary>성공 피드백 공통 (구매·레벨업·투자·장착·초기화 등).</summary>
    public static void PlayUiReward() => PlayUi(c => c.uiReward, c => c.uiRewardVolume);

    public static void PlayUiResultWin() => PlayUi(c => c.uiResultWin, c => c.uiResultWinVolume);

    public static void PlayUiResultLose() => PlayUi(c => c.uiResultLose, c => c.uiResultLoseVolume);

    public static void PlayUiStinger() => PlayUi(c => c.uiStinger, c => c.uiStingerVolume);

    public static void PlayUiRelic() => PlayUi(c => c.uiRelic, c => c.uiRelicVolume);

    /// <summary>스토리 장 넘김/표시.</summary>
    public static void PlayUiBookNext() => PlayUi(c => c.uiBookNext, c => c.uiBookNextVolume);

    /// <summary>지휘관 액티브 사용 — Wrath/Swift/Endurance/Greed 공통.</summary>
    public static void PlayCommanderSkill() => PlayUi(c => c.commanderSkill, c => c.commanderSkillVolume);

    /// <summary>패배 후 이어하기 부활 성공.</summary>
    public static void PlayContinueRevive() => PlayUi(c => c.continueRevive, c => c.continueReviveVolume);

    static void PlayUi(System.Func<AudioCatalog, AudioClip> clip, System.Func<AudioCatalog, float> volume)
    {
        var catalog = Get();
        if (catalog == null || AudioManager.Instance == null)
            return;

        AudioClip audioClip = clip(catalog);
        if (audioClip == null)
            return;

        AudioManager.Instance.PlaySfx(audioClip, volume(catalog));
    }
}
