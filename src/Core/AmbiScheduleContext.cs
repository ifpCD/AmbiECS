using System;
using System.Collections.Generic;
using Unity.Jobs;

namespace AmbiECS;

// Shared work is identified by its type. It can require other work through the same context.
public interface IAmbiDependency
{
    static abstract JobHandle Schedule(AmbiScheduleContext context);
}

// A main-thread view of this scheduling pass. Copies share the scheduler's cache.
public readonly ref struct AmbiScheduleContext
{
    readonly Dictionary<Type, JobHandle?> _dependencies;

    internal AmbiScheduleContext(Dictionary<Type, JobHandle?> dependencies) => _dependencies = dependencies;

    // The caller still passes the returned handle to jobs that consume the result.
    public JobHandle Require<T>() where T : IAmbiDependency
    {
        Type type = typeof(T);
        if (_dependencies.TryGetValue(type, out JobHandle? handle))
            return handle ?? throw new InvalidOperationException($"{type.Name} is already scheduling or failed earlier this frame.");

        // Reserve before descending. A default JobHandle is a valid completed dependency.
        _dependencies.Add(type, null);
        JobHandle scheduled = T.Schedule(this);
        _dependencies[type] = scheduled;
        AmbiScheduler.Track(scheduled);
        return scheduled;
    }
}
