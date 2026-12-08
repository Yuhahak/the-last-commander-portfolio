#if UNITY_EDITOR
using TheLastCommander;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 에디터 전용 디펜스 오토플레이 테스터.
/// 메뉴: The Last Commander / Battle / AutoPlay Tester
/// </summary>
public class BattleAutoPlayEditorWindow : EditorWindow
{
    /// <summary>10챕터×5스테이지 기준 마지막(10장 보스) 글로벌 인덱스.</summary>
    const int DefenseFinalBossStageIndex = 49;

    int startStageIndex;
    int stopAfterStageIndex = DefenseFinalBossStageIndex;
    float timeScale = 12f;
    bool continueLatestStages = true;
    bool retryOnDefeat = true;
    bool startFromLatestUnlocked;
    Vector2 logScroll;
    Vector2 statsScroll;
    string status = "대기";

    [MenuItem("The Last Commander/Battle/AutoPlay Tester")]
    public static void Open()
    {
        var window = GetWindow<BattleAutoPlayEditorWindow>("AutoPlay Tester");
        window.minSize = new Vector2(420f, 480f);
        window.Show();
    }

    void OnEnable()
    {
        BattleAutoPlay.Changed += Repaint;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    void OnDisable()
    {
        BattleAutoPlay.Changed -= Repaint;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode && BattleAutoPlay.IsActive)
            BattleAutoPlay.StopSession("플레이모드 종료");
        Repaint();
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("디펜스 오토플레이", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "현재 세이브 스쿼드/레벨/성벽으로 캠페인 디펜스를 자동 진행합니다.\n" +
            "· 카드: 영웅 라운드로빈 + 최고 등급 자동 선택\n" +
            "· 클리어/패배 재시도 후: 영웅 골고루 메타업 + 챕터 기대 성벽업/수리\n" +
            "· 정지하지 않으면 stopAfter(기본 49=10장 보스)까지 진행 후 요약 저장\n" +
            "· 측정: 판수/승패, 전투·로비시간, 챕터별, 골드 수입/지출,\n" +
            "  영웅 평균 딜 기여, 막힘 시 성벽·스쿼드 레벨 스냅샷",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying && BattleAutoPlay.IsActive))
        {
            if (GUILayout.Button("프리셋: 1장 → 10장 보스 측정"))
                ApplyChapter1To10Preset();

            continueLatestStages = EditorGUILayout.ToggleLeft(
                "최신 스테이지 연속 플레이 (끄면 한 판만)",
                continueLatestStages);

            retryOnDefeat = EditorGUILayout.ToggleLeft(
                "패배해도 같은 스테이지 계속 재시도",
                retryOnDefeat);

            startFromLatestUnlocked = EditorGUILayout.ToggleLeft(
                "시작을 현재 해금된 최신 스테이지로",
                startFromLatestUnlocked);

            using (new EditorGUI.DisabledScope(startFromLatestUnlocked))
            {
                startStageIndex = EditorGUILayout.IntField("시작 스테이지 인덱스", startStageIndex);
            }

            using (new EditorGUI.DisabledScope(!continueLatestStages))
            {
                stopAfterStageIndex = EditorGUILayout.IntField(
                    "여기서 멈추기 (-1=카탈로그 끝까지)",
                    stopAfterStageIndex);
            }

            timeScale = EditorGUILayout.Slider("배속", timeScale, 1f, 30f);
        }

        EditorGUILayout.Space(6f);

        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(BattleAutoPlay.IsActive))
            {
                if (GUILayout.Button("시작", GUILayout.Height(28f)))
                    StartAutoPlay();
            }

            using (new EditorGUI.DisabledScope(!BattleAutoPlay.IsActive))
            {
                if (GUILayout.Button("정지", GUILayout.Height(28f)))
                    BattleAutoPlay.StopSession("수동 정지");
            }
        }

        EditorGUILayout.Space(4f);
        status = BattleAutoPlay.IsActive
            ? $"실행 중 → stage {BattleAutoPlay.CurrentTargetStageIndex}  x{BattleAutoPlay.TimeScale:0.#}" +
              (BattleAutoPlay.ContinueLatestStages ? " · 연속" : " · 한 판") +
              (BattleAutoPlay.RetryOnDefeat ? " · 패배재시도" : "") +
              $" · {BattleAutoPlay.TotalVictories}승/{BattleAutoPlay.TotalDefeats}패" +
              $" · {FormatShort(BattleAutoPlay.SessionElapsed)}"
            : string.IsNullOrEmpty(BattleAutoPlay.StopReason)
                ? "대기 (플레이 모드 + 로비에서 시작 권장)"
                : $"정지: {BattleAutoPlay.StopReason}";
        EditorGUILayout.LabelField("상태", status);

        if (!string.IsNullOrEmpty(BattleAutoPlay.LogPath))
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.SelectableLabel(BattleAutoPlay.LogPath, GUILayout.Height(16f));
            if (GUILayout.Button("로그 열기", GUILayout.Width(80f)))
                EditorUtility.RevealInFinder(BattleAutoPlay.LogPath);
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.LabelField("세션 요약", EditorStyles.boldLabel);
        statsScroll = EditorGUILayout.BeginScrollView(statsScroll, GUILayout.Height(140f));
        EditorGUILayout.TextArea(BattleAutoPlay.GetStatsSummaryText(), GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();

        EditorGUILayout.LabelField("로그", EditorStyles.boldLabel);
        logScroll = EditorGUILayout.BeginScrollView(logScroll, GUILayout.ExpandHeight(true));
        EditorGUILayout.TextArea(BattleAutoPlay.GetLogText(), GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    void ApplyChapter1To10Preset()
    {
        startStageIndex = 0;
        startFromLatestUnlocked = false;
        continueLatestStages = true;
        retryOnDefeat = true;
        stopAfterStageIndex = DefenseFinalBossStageIndex;
        timeScale = 12f;
    }

    static string FormatShort(System.TimeSpan span)
    {
        if (span.TotalHours >= 1d)
            return $"{(int)span.TotalHours}h{span.Minutes:00}m";
        if (span.TotalMinutes >= 1d)
            return $"{(int)span.TotalMinutes}m{span.Seconds:00}s";
        return $"{span.TotalSeconds:0}s";
    }

    void StartAutoPlay()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "AutoPlay",
                "먼저 플레이 모드로 로비에 들어간 뒤 다시 시작해 주세요.\n(세이브 스쿼드가 로드된 상태여야 합니다)",
                "확인");
            return;
        }

        int stage = startStageIndex;
        if (startFromLatestUnlocked)
        {
            CampaignSave.EnsureLoaded();
            stage = CampaignSave.UnlockedStageIndex;
        }

        BattleAutoPlay.StartSession(stage, timeScale, continueLatestStages, stopAfterStageIndex, retryOnDefeat);
        status = "시작됨";
    }
}
#endif
