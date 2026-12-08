using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WaitForSecondsRealtime 대체. 인스턴스를 풀링해 코루틴 대기 GC를 줄인다.
/// 공유 static Wait 객체와 달리 대여 인스턴스라 동시 코루틴에도 안전하다.
/// </summary>
public static class YieldCache
{
    static readonly CustomYieldInstruction Immediate = new ImmediateYield();

    public static CustomYieldInstruction Realtime(float seconds) =>
        seconds <= 0f ? Immediate : PooledWaitRealtime.Rent(seconds);

    sealed class ImmediateYield : CustomYieldInstruction
    {
        public override bool keepWaiting => false;
    }

    sealed class PooledWaitRealtime : CustomYieldInstruction
    {
        static readonly Stack<PooledWaitRealtime> Pool = new Stack<PooledWaitRealtime>(32);

        float waitUntil;
        bool armed;

        public static PooledWaitRealtime Rent(float seconds)
        {
            PooledWaitRealtime wait = Pool.Count > 0 ? Pool.Pop() : new PooledWaitRealtime();
            wait.waitUntil = Time.realtimeSinceStartup + Mathf.Max(0f, seconds);
            wait.armed = true;
            return wait;
        }

        public override bool keepWaiting
        {
            get
            {
                if (!armed)
                    return false;

                if (Time.realtimeSinceStartup < waitUntil)
                    return true;

                Release();
                return false;
            }
        }

        void Release()
        {
            if (!armed)
                return;

            armed = false;
            Pool.Push(this);
        }
    }
}
