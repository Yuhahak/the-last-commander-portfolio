using UnityEngine;

/// <summary>
/// VFX 루트의 ParticleSystem/Animator 목록 캐시.
/// GetComponentsInChildren 반복 호출을 피하기 위해 최초 1회만 스캔한다.
/// </summary>
[DisallowMultipleComponent]
public sealed class CombatVfxParticleCache : MonoBehaviour
{
    static readonly ParticleSystem[] EmptyParticles = new ParticleSystem[0];
    static readonly Animator[] EmptyAnimators = new Animator[0];

    ParticleSystem[] particles = EmptyParticles;
    Animator[] animators = EmptyAnimators;
    bool built;

    public ParticleSystem[] Particles
    {
        get
        {
            EnsureBuilt();
            return particles;
        }
    }

    public Animator[] Animators
    {
        get
        {
            EnsureBuilt();
            return animators;
        }
    }

    public static CombatVfxParticleCache Ensure(GameObject root)
    {
        if (root == null)
            return null;

        CombatVfxParticleCache cache = root.GetComponent<CombatVfxParticleCache>();
        if (cache == null)
            cache = root.AddComponent<CombatVfxParticleCache>();

        cache.EnsureBuilt();
        return cache;
    }

    public static ParticleSystem[] GetParticles(GameObject root)
    {
        CombatVfxParticleCache cache = Ensure(root);
        return cache != null ? cache.Particles : EmptyParticles;
    }

    public static Animator[] GetAnimators(GameObject root)
    {
        CombatVfxParticleCache cache = Ensure(root);
        return cache != null ? cache.Animators : EmptyAnimators;
    }

    /// <summary>런타임에 자식 VFX 구조가 바뀌면 호출.</summary>
    public void Invalidate()
    {
        built = false;
        particles = EmptyParticles;
        animators = EmptyAnimators;
    }

    void EnsureBuilt()
    {
        if (built)
            return;

        particles = GetComponentsInChildren<ParticleSystem>(true);
        if (particles == null)
            particles = EmptyParticles;

        animators = GetComponentsInChildren<Animator>(true);
        if (animators == null)
            animators = EmptyAnimators;

        built = true;
    }
}
