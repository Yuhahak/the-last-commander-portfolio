using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCommander
{
    public class SceneLoader : MonoBehaviour
    {
        public const string DefaultFadeSpriteResource = "Loading/BG_Loading";
        public const string ExplorationFadeSpriteResource = "Loading/BG_Loading_Devil";

        public static SceneLoader Instance { get; private set; }

        public bool IsLoading { get; private set; }

        [Header("Fade")]
        [SerializeField] float fadeOutDuration = 0.35f;
        [SerializeField] float fadeInDuration = 0.35f;
        [Tooltip("디펜스/기본 로딩 키아트. 비우면 씬 오버레이 → Resources/Loading/BG_Loading.")]
        [SerializeField] Sprite fadeSprite;
        [Tooltip("마왕성 진입 로딩 키아트. SceneLoader에 직접 할당.")]
        [SerializeField] Sprite explorationFadeSprite;
        [SerializeField] Color fadeColor = Color.black;
        [Tooltip("이미지가 화면을 덮도록 비율 유지로 확대합니다. 끄면 Fit(여백 가능).")]
        [SerializeField] bool fadeCover = true;

        [Header("Atmosphere Loading")]
        [Tooltip("씬에 미리 배치한 SceneFadeOverlay. 비우면 자식에서 찾거나 런타임 생성.")]
        [SerializeField] SceneFadeOverlay fadeOverlay;
        [Tooltip("셋업(전투면 StartWave) 이후, 페이드아웃 전 최소 유지 시간(초). 디펜스/마왕성 공통.")]
        [SerializeField] float minHoldSeconds = 0.7f;
        [SerializeField] float explorationFadeOutDuration = 0.55f;
        [SerializeField] float explorationFadeInDuration = 0.45f;
        [Tooltip("전투 씬: StartWave 등 셋업 완료 신호 대기 제한(초).")]
        [SerializeField] float battleReadyTimeoutSeconds = 8f;

        SceneFadeOverlay _fade;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureDefaultFadeSprite();
            EnsureExplorationFadeSprite();
            EnsureFadeOverlay(useAtmosphere: true, LoadingAtmosphereKind.Default);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void LoadIntroScene() => LoadScene(GameConstants.SceneIntro);
        public void LoadBootScene() => LoadScene(GameConstants.SceneBoot);

        /// <summary>
        /// 전투/테스트에서 돌아올 때는 짧은 검은 페이드,
        /// 그 외(인트로→로비 등)는 분위기 로딩을 사용한다.
        /// </summary>
        public void LoadLobbyScene()
        {
            bool fromBattle = IsBattleLikeScene(SceneManager.GetActiveScene().name);
            LoadScene(
                GameConstants.SceneLobby,
                onLoaded: null,
                useFade: true,
                useAtmosphere: !fromBattle,
                atmosphereKind: LoadingAtmosphereKind.Default);
        }

        public void LoadBattleScene() =>
            LoadScene(
                GameConstants.SceneBattle,
                useAtmosphere: true,
                atmosphereKind: ResolveBattleAtmosphereKind());

        public void LoadTestScene() =>
            LoadScene(
                GameConstants.SceneTest,
                useAtmosphere: true,
                atmosphereKind: ResolveBattleAtmosphereKind());

        public void LoadScene(
            string sceneName,
            Action onLoaded = null,
            bool useFade = true,
            bool useAtmosphere = true,
            LoadingAtmosphereKind atmosphereKind = LoadingAtmosphereKind.Default)
        {
            if (IsLoading)
                return;

            EnsureRuntimeReady();
            StartCoroutine(LoadSceneRoutine(
                sceneName,
                onLoaded,
                useFade,
                useAtmosphere,
                atmosphereKind));
        }

        public void LoadSceneImmediate(string sceneName, Action onLoaded = null)
        {
            if (IsLoading)
                return;

            EnsureRuntimeReady();
            StartCoroutine(LoadSceneRoutine(
                sceneName,
                onLoaded,
                useFade: false,
                useAtmosphere: false,
                LoadingAtmosphereKind.Default));
        }

        static bool IsBattleLikeScene(string sceneName)
        {
            return sceneName == GameConstants.SceneBattle
                || sceneName == GameConstants.SceneTest;
        }

        static LoadingAtmosphereKind ResolveBattleAtmosphereKind()
        {
            BattleRunContext ctx = BattleRunContext.Instance;
            if (ctx != null && ctx.IsExploration)
                return LoadingAtmosphereKind.Exploration;
            return LoadingAtmosphereKind.Default;
        }

        void EnsureRuntimeReady()
        {
            if (Instance == null)
                Instance = this;
            else if (Instance != this)
                return;

            DontDestroyOnLoad(gameObject);
            EnsureDefaultFadeSprite();
            EnsureExplorationFadeSprite();
        }

        public void SetFadeSprite(Sprite sprite, Color? color = null)
        {
            fadeSprite = sprite;
            if (color.HasValue)
                fadeColor = color.Value;

            EnsureDefaultFadeSprite();
            EnsureFadeOverlay(useAtmosphere: true, LoadingAtmosphereKind.Default);
        }

        void EnsureDefaultFadeSprite()
        {
            if (fadeSprite != null)
                return;

            if (_fade == null && fadeOverlay != null)
                _fade = fadeOverlay;
            if (_fade == null)
                _fade = GetComponentInChildren<SceneFadeOverlay>(true);

            if (_fade != null)
            {
                _fade.EnsureBuilt();
                Sprite authored = _fade.AuthoredSprite;
                if (authored != null)
                {
                    fadeSprite = authored;
                    return;
                }
            }

            fadeSprite = Resources.Load<Sprite>(DefaultFadeSpriteResource);
            if (fadeSprite == null)
            {
                var sprites = Resources.LoadAll<Sprite>("Loading/BG_Loading");
                if (sprites != null && sprites.Length > 0)
                    fadeSprite = sprites[0];
            }
        }

        void EnsureExplorationFadeSprite()
        {
            if (explorationFadeSprite != null)
                return;

            explorationFadeSprite = Resources.Load<Sprite>(ExplorationFadeSpriteResource);
            if (explorationFadeSprite == null)
            {
                var sprites = Resources.LoadAll<Sprite>("Loading/BG_Loading_Devil");
                if (sprites != null && sprites.Length > 0)
                    explorationFadeSprite = sprites[0];
            }
        }

        Sprite ResolveFadeSprite(LoadingAtmosphereKind kind)
        {
            if (kind == LoadingAtmosphereKind.Exploration)
            {
                EnsureExplorationFadeSprite();
                if (explorationFadeSprite != null)
                    return explorationFadeSprite;
            }

            EnsureDefaultFadeSprite();
            return fadeSprite;
        }

        void EnsureFadeOverlay(bool useAtmosphere, LoadingAtmosphereKind kind)
        {
            if (_fade == null)
            {
                _fade = fadeOverlay;
                if (_fade == null)
                    _fade = GetComponentInChildren<SceneFadeOverlay>(true);
                if (_fade == null)
                    _fade = SceneFadeOverlay.Create(transform);
                else
                    fadeOverlay = _fade;
            }

            _fade.EnsureBuilt();

            Sprite sprite = useAtmosphere ? ResolveFadeSprite(kind) : null;
            _fade.ApplyVisual(sprite, ResolveFadeColor(sprite), fadeCover);
        }

        Color ResolveFadeColor(Sprite sprite)
        {
            if (sprite == null)
                return Color.black;

            if (fadeColor.r < 0.05f && fadeColor.g < 0.05f && fadeColor.b < 0.05f)
                return Color.white;

            return fadeColor;
        }

        IEnumerator LoadSceneRoutine(
            string sceneName,
            Action onLoaded,
            bool useFade,
            bool useAtmosphere,
            LoadingAtmosphereKind atmosphereKind)
        {
            IsLoading = true;
            EnsureDefaultFadeSprite();
            EnsureExplorationFadeSprite();

            Sprite keyArt = useFade && useAtmosphere ? ResolveFadeSprite(atmosphereKind) : null;
            bool showAtmosphere = keyArt != null;
            EnsureFadeOverlay(showAtmosphere, atmosphereKind);

            float holdSeconds = minHoldSeconds;
            float outDuration = atmosphereKind == LoadingAtmosphereKind.Exploration
                ? explorationFadeOutDuration
                : fadeOutDuration;
            float inDuration = atmosphereKind == LoadingAtmosphereKind.Exploration
                ? explorationFadeInDuration
                : fadeInDuration;

            bool waitBattleReady = IsBattleLikeScene(sceneName);
            if (waitBattleReady)
                BattleSceneLoadGate.Arm();

            if (useFade && _fade != null)
            {
                if (showAtmosphere)
                    _fade.BeginAtmosphere(atmosphereKind);

                yield return _fade.FadeTo(1f, outDuration);
            }

            // 로딩이 깔린 뒤에 Prefs만 저장. JSON 백업은 쓰지 않는다(히치 완화).
            GameSave.Flush(writeBackup: false);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation != null)
            {
                operation.allowSceneActivation = false;

                while (operation.progress < 0.9f)
                    yield return null;

                operation.allowSceneActivation = true;
                while (!operation.isDone)
                    yield return null;
            }

            // 전투 씬: 로드 → 셋업 → 최소 홀드 → 페이드아웃 → 그다음 웨이브 시작.
            if (waitBattleReady)
                yield return WaitBattleSceneSetupReady();

            if (showAtmosphere && holdSeconds > 0f)
                yield return YieldCache.Realtime(holdSeconds);

            yield return null;

            if (useFade && _fade != null)
                yield return _fade.FadeTo(0f, inDuration);

            _fade?.EndAtmosphere();
            if (waitBattleReady)
            {
                BattleSceneLoadGate.NotifyRevealed();
                BattleSceneLoadGate.Disarm();
            }

            IsLoading = false;
            onLoaded?.Invoke();
        }

        IEnumerator WaitBattleSceneSetupReady()
        {
            float timeout = Mathf.Max(0.5f, battleReadyTimeoutSeconds);
            float elapsed = 0f;
            while (!BattleSceneLoadGate.IsSetupReady && elapsed < timeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!BattleSceneLoadGate.IsSetupReady)
            {
                Debug.LogWarning(
                    $"[SceneLoader] 전투 셋업 완료 신호 대기 시간 초과({timeout:0.##}s). 로딩을 강제 종료합니다.");
                BattleSceneLoadGate.NotifySetupReady();
            }
        }
    }
}
