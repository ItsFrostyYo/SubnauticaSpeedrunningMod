using ItsFrosti.SpeedrunningMod.Seeds;
using System;
using System.Collections;
using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    // Resume each asynchronous generation step with its own RNG state, then restore
    // the caller's state before yielding. Never leave a global seed set across a yield.
    internal sealed class SeededCoroutine : IEnumerator, IDisposable
    {
        private readonly IEnumerator inner;
        private readonly ulong key;
        private int childIndex;
        private UnityEngine.Random.State state;
        private object current;
        private bool disposed;

        private SeededCoroutine(IEnumerator inner, ulong key)
        {
            this.inner = inner;
            this.key = key;
            UnityEngine.Random.State previous = UnityEngine.Random.state;
            try { UnityEngine.Random.InitState(DeterministicHash.ToUnitySeed(key)); state = UnityEngine.Random.state; }
            finally { UnityEngine.Random.state = previous; }
        }

        internal static IEnumerator Wrap(IEnumerator inner, ulong key)
        {
            return SeedRuntime.Active && inner != null ? new SeededCoroutine(inner, key) : inner;
        }

        public object Current { get { return current; } }
        public bool MoveNext()
        {
            if (disposed) return false;
            UnityEngine.Random.State previous = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.state = state;
                bool more = inner.MoveNext();
                current = more ? inner.Current : null;
                state = UnityEngine.Random.state;
                // CoroutineTask and AsyncOperation must retain their native yield behavior.
                // Plain nested iterator blocks receive an independent derived stream.
                if (current is IEnumerator && !(current is CustomYieldInstruction) &&
                    current.GetType().Namespace != "UWE" &&
                    current.GetType().GetCustomAttributes(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false).Length != 0)
                    current = new SeededCoroutine((IEnumerator)current, DeterministicHash.Add(key, childIndex++));
                return more;
            }
            finally { UnityEngine.Random.state = previous; }
        }
        public void Reset() { throw new NotSupportedException(); }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            UnityEngine.Random.State previous = UnityEngine.Random.state;
            try { UnityEngine.Random.state = state; (inner as IDisposable)?.Dispose(); state = UnityEngine.Random.state; }
            finally { UnityEngine.Random.state = previous; }
        }
    }
}
