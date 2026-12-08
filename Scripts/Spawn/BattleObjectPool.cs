using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 배틀 씬용 프리팹 풀. DontDestroyOnLoad 하지 않으며, 씬 전환 시 비운다.
/// </summary>
public sealed class BattleObjectPool : MonoBehaviour
{
    public static BattleObjectPool Instance { get; private set; }

    const int DefaultMaxPerPrefab = 48;

    sealed class Bucket
    {
        public GameObject prefab;
        public Vector3 prefabLocalScale = Vector3.one;
        public readonly Stack<GameObject> inactive = new();
    }

    readonly Dictionary<int, Bucket> buckets = new();
    readonly Dictionary<int, int> instanceToPrefabId = new();
    readonly Stack<GameObject> emptyHosts = new();
    Transform poolRoot;
    Transform prewarmHost;
    int maxPerPrefab = DefaultMaxPerPrefab;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureInstance();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureInstance();

    public static void EnsureInstance()
    {
        if (Instance != null)
            return;

        var go = new GameObject("[BattleObjectPool]");
        go.AddComponent<BattleObjectPool>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        poolRoot = transform;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        buckets.Clear();
        instanceToPrefabId.Clear();
        emptyHosts.Clear();
    }

    public Vector3 GetPrefabLocalScale(GameObject prefab)
    {
        if (prefab == null)
            return Vector3.one;

        Bucket bucket = GetOrCreateBucket(prefab);
        return bucket.prefabLocalScale;
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null)
            return null;

        Bucket bucket = GetOrCreateBucket(prefab);
        GameObject instance = null;

        while (bucket.inactive.Count > 0 && instance == null)
            instance = bucket.inactive.Pop();

        if (instance == null)
        {
            instance = Instantiate(prefab, poolRoot);
            instanceToPrefabId[instance.GetInstanceID()] = prefab.GetInstanceID();
        }

        Transform t = instance.transform;
        t.SetParent(parent, false);
        t.SetPositionAndRotation(position, rotation);
        t.localScale = bucket.prefabLocalScale;

        if (!instance.activeSelf)
            instance.SetActive(true);

        return instance;
    }

    /// <summary>
    /// 비활성 인스턴스를 미리 만들어 둔다. 비활성 부모 아래에서 Instantiate해
    /// Awake/레지스트리 등록을 첫 활성화까지 미룬다.
    /// </summary>
    public int Prewarm(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0)
            return 0;

        Bucket bucket = GetOrCreateBucket(prefab);
        int target = Mathf.Min(count, maxPerPrefab);
        int need = target - bucket.inactive.Count;
        if (need <= 0)
            return 0;

        Transform host = EnsurePrewarmHost();
        for (int i = 0; i < need; i++)
        {
            GameObject instance = Instantiate(prefab, host);
            instance.SetActive(false);
            Transform t = instance.transform;
            t.SetParent(poolRoot, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = bucket.prefabLocalScale;
            instanceToPrefabId[instance.GetInstanceID()] = prefab.GetInstanceID();
            bucket.inactive.Push(instance);
        }

        return need;
    }

    Transform EnsurePrewarmHost()
    {
        if (prewarmHost != null)
            return prewarmHost;

        var go = new GameObject("[PoolPrewarmHost]");
        go.transform.SetParent(poolRoot, false);
        go.SetActive(false);
        prewarmHost = go.transform;
        return prewarmHost;
    }

    public bool TryRelease(GameObject instance)
    {
        if (instance == null)
            return false;

        int instanceId = instance.GetInstanceID();
        if (!instanceToPrefabId.TryGetValue(instanceId, out int prefabId))
            return false;

        if (!buckets.TryGetValue(prefabId, out Bucket bucket))
        {
            instanceToPrefabId.Remove(instanceId);
            return false;
        }

        CombatVfxPauseService.OnVfxReleased(instance);

        ParticleSystem[] particles = CombatVfxParticleCache.GetParticles(instance);
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i] != null)
                particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        Transform t = instance.transform;
        t.SetParent(poolRoot, false);
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        t.localScale = bucket.prefabLocalScale;

        if (instance.activeSelf)
            instance.SetActive(false);

        if (bucket.inactive.Count >= maxPerPrefab)
        {
            instanceToPrefabId.Remove(instanceId);
            Destroy(instance);
            return true;
        }

        bucket.inactive.Push(instance);
        return true;
    }

    public void Release(GameObject instance)
    {
        if (instance == null)
            return;

        if (!TryRelease(instance))
            Destroy(instance);
    }

    public void ReleaseAfterSeconds(GameObject instance, float duration)
    {
        if (instance == null)
            return;

        if (duration <= 0f)
        {
            Release(instance);
            return;
        }

        StartCoroutine(ReleaseAfterRoutine(instance, duration));
    }

    /// <summary>런타임 전용 빈 호스트(몬스터 투사체 루트 등).</summary>
    public GameObject GetEmptyHost(string name, Vector3 position)
    {
        GameObject host = null;
        while (emptyHosts.Count > 0 && host == null)
            host = emptyHosts.Pop();

        if (host == null)
            host = new GameObject(name);

        host.name = name;
        host.transform.SetParent(null, false);
        host.transform.SetPositionAndRotation(position, Quaternion.identity);
        host.transform.localScale = Vector3.one;
        if (!host.activeSelf)
            host.SetActive(true);

        return host;
    }

    public void ReleaseEmptyHost(GameObject host)
    {
        if (host == null)
            return;

        CombatVfxPauseService.OnVfxReleased(host);

        for (int i = host.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = host.transform.GetChild(i);
            if (child != null)
                Release(child.gameObject);
        }

        host.transform.SetParent(poolRoot, false);
        host.transform.localPosition = Vector3.zero;
        host.transform.localRotation = Quaternion.identity;
        host.transform.localScale = Vector3.one;

        if (host.activeSelf)
            host.SetActive(false);

        if (emptyHosts.Count >= maxPerPrefab)
        {
            Destroy(host);
            return;
        }

        emptyHosts.Push(host);
    }

    IEnumerator ReleaseAfterRoutine(GameObject instance, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (instance == null)
                yield break;

            if (BattleManager.Instance == null || !BattleManager.Instance.IsCombatPaused)
                elapsed += BattleTimeController.DeltaTime;

            yield return null;
        }

        if (instance != null)
            Release(instance);
    }

    Bucket GetOrCreateBucket(GameObject prefab)
    {
        int prefabId = prefab.GetInstanceID();
        if (buckets.TryGetValue(prefabId, out Bucket bucket))
            return bucket;

        bucket = new Bucket
        {
            prefab = prefab,
            prefabLocalScale = prefab.transform.localScale
        };
        buckets[prefabId] = bucket;
        return bucket;
    }
}
