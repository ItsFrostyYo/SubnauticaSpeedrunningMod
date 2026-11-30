using System;
using System.Threading;

namespace ItsFrosti.SpeedrunningMod
{
    internal static class RaceServiceWarmupRetry
    {
        internal static T Run<T>(Func<T> request, Func<bool> cancelled)
        {
            return RunCore(request, cancelled, delegate { Thread.Sleep(2000); });
        }

        internal static T RunCore<T>(Func<T> request, Func<bool> cancelled, Action wait)
        {
            // Each gateway attempt waits at most 55s for health. Retry only its
            // explicit pre-forwarding result; generic 503s/timeouts could have
            // occurred after a mutation and must never create a second lobby.
            for (int attempt = 0; ; attempt++)
            {
                if (cancelled()) throw new OperationCanceledException("Race connection cancelled.");
                try { return request(); }
                catch (NativeHttpFailure error)
                {
                    if (error.StatusCode != 503 || !error.IsServiceStarting || attempt >= 2) throw;
                    wait();
                }
            }
        }
    }
}
