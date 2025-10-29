using System.Runtime.CompilerServices;
using Orbitra.Abstractions.Requests;

namespace Orbitra.Core.Pipelines;

internal static class PipelineBehaviourCompiler
{
    internal static void Compile(PipelineBehaviourRegistration reg)
    {
        // Copy lists => arrays
        reg.EnabledWhenTypeArr = reg.EnabledWhenType.Count > 0 ? [.. reg.EnabledWhenType] : [];
        reg.EnabledWhenAdvArr = reg.EnabledWhenAdvanced.Count > 0 ? [.. reg.EnabledWhenAdvanced] : [];
        reg.EnabledWhenAdvAsyncArr = reg.EnabledWhenAdvancedAsync.Count > 0 ? [.. reg.EnabledWhenAdvancedAsync] : [];

        reg.WhenTypeArr = reg.WhenType.Count > 0 ? [.. reg.WhenType] : [];
        reg.WhenAdvArr = reg.WhenAdvanced.Count > 0 ? [.. reg.WhenAdvanced] : [];
        reg.WhenAdvAsyncArr = reg.WhenAdvancedAsync.Count > 0 ? [.. reg.WhenAdvancedAsync] : [];

        reg.UnlessTypeArr = reg.UnlessType.Count > 0 ? [.. reg.UnlessType] : [];
        reg.UnlessAdvArr = reg.UnlessAdvanced.Count > 0 ? [.. reg.UnlessAdvanced] : [];
        reg.UnlessAdvAsyncArr = reg.UnlessAdvancedAsync.Count > 0 ? [.. reg.UnlessAdvancedAsync] : [];

        reg.EnabledWhenTypeAsyncArr = reg.EnabledWhenTypeAsync.Count > 0 ? [.. reg.EnabledWhenTypeAsync] : [];
        reg.WhenTypeAsyncArr = reg.WhenTypeAsync.Count > 0 ? [.. reg.WhenTypeAsync] : [];
        reg.UnlessTypeAsyncArr = reg.UnlessTypeAsync.Count > 0 ? [.. reg.UnlessTypeAsync] : [];

        // Include/Exclude snapshot
        reg.IncludesCommands = reg.Include.Contains(typeof(ICommand<>));
        reg.IncludesQueries = reg.Include.Contains(typeof(IQuery<>));
        reg.IncludeExact = [.. reg.Include.Where(t => !t.IsGenericTypeDefinition)];

        reg.ExcludesCommands = reg.Exclude.Contains(typeof(ICommand<>));
        reg.ExcludesQueries = reg.Exclude.Contains(typeof(IQuery<>));
        reg.ExcludeExact = [.. reg.Exclude.Where(t => !t.IsGenericTypeDefinition)];

        // Presence flags
        reg.HasEnabledWhenType = reg.EnabledWhenTypeArr.Length != 0;
        reg.HasEnabledWhenAdv = reg.EnabledWhenAdvArr.Length != 0;
        reg.HasEnabledWhenAsync = reg.EnabledWhenAdvAsyncArr.Length != 0;

        reg.HasWhenType = reg.WhenTypeArr.Length != 0;
        reg.HasWhenAdv = reg.WhenAdvArr.Length != 0;
        reg.HasWhenAsync = reg.WhenAdvAsyncArr.Length != 0;

        reg.HasUnlessType = reg.UnlessTypeArr.Length != 0;
        reg.HasUnlessAdv = reg.UnlessAdvArr.Length != 0;
        reg.HasUnlessAsync = reg.UnlessAdvAsyncArr.Length != 0;

        reg.HasEnabledWhenTypeAsync = reg.EnabledWhenTypeAsyncArr.Length != 0;
        reg.HasWhenTypeAsync = reg.WhenTypeAsyncArr.Length != 0;
        reg.HasUnlessTypeAsync = reg.UnlessTypeAsyncArr.Length != 0;

        reg.HasIncludeExactType = reg.IncludeExact.Length != 0;
        reg.HasExcludeExactType = reg.ExcludeExact.Length != 0;
        reg.HasIncludeAny = reg.IncludesCommands || reg.IncludesQueries || reg.HasIncludeExactType;
        reg.HasExcludeAny = reg.ExcludesCommands || reg.ExcludesQueries || reg.HasExcludeExactType;

        // MatchMode:
        // - "Advanced" if ANY async or instance-aware gates exist (includes type-only async!)
        // - "TypeOnly" only if there are ONLY sync type gates / include/exclude markers.
        bool anyInstanceAware =
            reg.HasEnabledWhenAdv || reg.HasWhenAdv || reg.HasUnlessAdv ||
            reg.HasEnabledWhenAsync || reg.HasWhenAsync || reg.HasUnlessAsync;

        bool anyTypeOnlyMarkers =
            reg.HasEnabledWhenType || reg.HasEnabledWhenTypeAsync ||
            reg.HasWhenType || reg.HasWhenTypeAsync ||
            reg.HasUnlessType || reg.HasUnlessTypeAsync ||
            reg.HasIncludeExactType || reg.IncludesCommands || reg.IncludesQueries ||
            reg.HasExcludeExactType || reg.ExcludesCommands || reg.ExcludesQueries;

        reg.MatchMode = anyInstanceAware
            ? BehaviourMatchMode.Advanced
            : anyTypeOnlyMarkers
                ? BehaviourMatchMode.TypeOnly
                : BehaviourMatchMode.Always;

        // EnabledWhen (sync) – instance-only (type-async handled in async path)
        reg.EnabledWhenCompiled = (reqType, obj, sp) =>
        {
            if (!reg.HasEnabledWhenType && !reg.HasEnabledWhenAdv && !reg.HasEnabledWhenAsync && !reg.HasEnabledWhenTypeAsync)
            {
                return true;
            }

            if (reg.HasEnabledWhenType)
            {
                var tArr = reg.EnabledWhenTypeArr;
                for (int i = 0; i < tArr.Length; i++)
                {
                    if (Safe(tArr[i], reqType))
                    {
                        return true;
                    }
                }
            }

            if (reg.HasEnabledWhenAdv)
            {
                var aArr = reg.EnabledWhenAdvArr;
                for (int i = 0; i < aArr.Length; i++)
                {
                    if (Safe(aArr[i], reqType, obj, sp))
                    {
                        return true;
                    }
                }
            }

            return false;
        };

        // EnabledWhen (async) – checks type-only async first, then adv-async
        reg.EnabledWhenCompiledAsync = (reqType, obj, sp) =>
        {
            if (!reg.HasEnabledWhenType && !reg.HasEnabledWhenAdv && !reg.HasEnabledWhenAsync && !reg.HasEnabledWhenTypeAsync)
            {
                return new ValueTask<bool>(true);
            }

            if (reg.EnabledWhenCompiled!(reqType, obj, sp))
            {
                return new ValueTask<bool>(true);
            }

            if (reg.HasEnabledWhenTypeAsync)
            {
                var ta = reg.EnabledWhenTypeAsyncArr;
                for (int i = 0; i < ta.Length; i++)
                {
                    var vt = Safe(ta[i], reqType);
                    if (!vt.IsCompletedSuccessfully)
                    {
                        return AwaitAnyType(vt, ta, i + 1, reqType);
                    }
                    if (vt.Result)
                    {
                        return new ValueTask<bool>(true);
                    }
                }
            }

            if (!reg.HasEnabledWhenAsync)
            {
                return new ValueTask<bool>(false);
            }

            var asyncArr = reg.EnabledWhenAdvAsyncArr;
            for (int i = 0; i < asyncArr.Length; i++)
            {
                var evaluated = Safe(asyncArr[i], reqType, obj, sp);
                if (!evaluated.IsCompletedSuccessfully)
                {
                    return AwaitAny(evaluated, asyncArr, i + 1, reqType, obj, sp);
                }
                if (evaluated.Result)
                {
                    return new ValueTask<bool>(true);
                }
            }

            return new ValueTask<bool>(false);
        };

        // Main rule (sync)
        reg.Compiled = (reqType, isCmd, isQry, obj, sp) =>
        {
            if (reg.EnabledWhenCompiled is not null && !reg.EnabledWhenCompiled(reqType, obj, sp))
            {
                return false;
            }

            if (reg.HasIncludeAny &&
                !Matches(reqType, isCmd, isQry, reg.IncludesCommands, reg.IncludesQueries, reg.IncludeExact))
            {
                return false;
            }

            if (reg.HasExcludeAny &&
                Matches(reqType, isCmd, isQry, reg.ExcludesCommands, reg.ExcludesQueries, reg.ExcludeExact))
            {
                return false;
            }

            // When: if async exists (type or adv), leave to async path
            if (reg.HasWhenType || reg.HasWhenAdv || reg.HasWhenTypeAsync || reg.HasWhenAsync)
            {
                bool pass = false;

                if (reg.HasWhenType)
                {
                    var wt = reg.WhenTypeArr;
                    for (int i = 0; i < wt.Length; i++)
                    {
                        if (Safe(wt[i], reqType))
                        {
                            pass = true;
                            break;
                        }
                    }
                }

                if (!pass && reg.HasWhenAdv)
                {
                    var wa = reg.WhenAdvArr;
                    for (int i = 0; i < wa.Length; i++)
                    {
                        if (Safe(wa[i], reqType, obj, sp))
                        {
                            pass = true;
                            break;
                        }
                    }
                }

                if (!pass && (reg.HasWhenTypeAsync || reg.HasWhenAsync))
                {
                    return false; // async side decides
                }

                if (!pass)
                {
                    return false;
                }
            }

            // Unless: if async exists (type or adv) leave to async path (fail-open)
            if (reg.HasUnlessType || reg.HasUnlessAdv || reg.HasUnlessTypeAsync || reg.HasUnlessAsync)
            {
                bool block = false;

                if (reg.HasUnlessType)
                {
                    var ut = reg.UnlessTypeArr;
                    for (int i = 0; i < ut.Length; i++)
                    {
                        if (Safe(ut[i], reqType))
                        {
                            block = true;
                            break;
                        }
                    }
                }

                if (!block && reg.HasUnlessAdv)
                {
                    var ua = reg.UnlessAdvArr;
                    for (int i = 0; i < ua.Length; i++)
                    {
                        if (Safe(ua[i], reqType, obj, sp))
                        {
                            block = true;
                            break;
                        }
                    }
                }

                if (!block && (reg.HasUnlessTypeAsync || reg.HasUnlessAsync))
                {
                    return true; // async side decides (fail-open)
                }

                if (block)
                {
                    return false;
                }
            }

            return true;
        };

        // Main rule (async)
        reg.CompiledAsync = async ValueTask<bool> (Type reqType, bool isCmd, bool isQry, object obj, IServiceProvider sp) =>
        {
            bool gatePassed = reg.EnabledWhenCompiled is null
                ? (!reg.HasEnabledWhenType && !reg.HasEnabledWhenAdv && !reg.HasEnabledWhenTypeAsync && !reg.HasEnabledWhenAsync)
                : reg.EnabledWhenCompiled(reqType, obj, sp);

            if (!gatePassed)
            {
                if (reg.HasEnabledWhenTypeAsync)
                {
                    var ta = reg.EnabledWhenTypeAsyncArr;
                    for (int i = 0; i < ta.Length; i++)
                    {
                        if (await SafeAwait(ta[i], reqType).ConfigureAwait(false))
                        {
                            gatePassed = true;
                            break;
                        }
                    }
                }

                if (!gatePassed && reg.HasEnabledWhenAsync)
                {
                    var gateVt = AnyEnabledWhenAsyncTrue(reg, reqType, obj, sp);
                    gatePassed = gateVt.IsCompletedSuccessfully
                        ? gateVt.Result
                        : await gateVt.ConfigureAwait(false);
                }

                if (!gatePassed)
                {
                    return false;
                }
            }

            if (reg.HasIncludeAny &&
                !Matches(reqType, isCmd, isQry, reg.IncludesCommands, reg.IncludesQueries, reg.IncludeExact))
            {
                return false;
            }

            if (reg.HasExcludeAny &&
                Matches(reqType, isCmd, isQry, reg.ExcludesCommands, reg.ExcludesQueries, reg.ExcludeExact))
            {
                return false;
            }

            // When: sync -> type-only async -> adv async
            if (reg.HasWhenType || reg.HasWhenAdv || reg.HasWhenTypeAsync || reg.HasWhenAsync)
            {
                bool pass = false;

                if (reg.HasWhenType)
                {
                    var wt = reg.WhenTypeArr;
                    for (int i = 0; i < wt.Length; i++)
                    {
                        if (Safe(wt[i], reqType))
                        {
                            pass = true;
                            break;
                        }
                    }
                }

                if (!pass && reg.HasWhenAdv)
                {
                    var wa = reg.WhenAdvArr;
                    for (int i = 0; i < wa.Length; i++)
                    {
                        if (Safe(wa[i], reqType, obj, sp))
                        {
                            pass = true;
                            break;
                        }
                    }
                }

                if (!pass && reg.HasWhenTypeAsync)
                {
                    var wta = reg.WhenTypeAsyncArr;
                    for (int i = 0; i < wta.Length; i++)
                    {
                        if (await SafeAwait(wta[i], reqType).ConfigureAwait(false))
                        {
                            pass = true;
                            break;
                        }
                    }
                }

                if (!pass && reg.HasWhenAsync)
                {
                    var waa = reg.WhenAdvAsyncArr;
                    for (int i = 0; i < waa.Length; i++)
                    {
                        if (await SafeAwait(waa[i], reqType, obj, sp).ConfigureAwait(false))
                        {
                            pass = true;
                            break;
                        }
                    }
                }

                if (!pass)
                {
                    return false;
                }
            }

            // Unless: sync -> type-only async -> adv async
            if (reg.HasUnlessType || reg.HasUnlessAdv || reg.HasUnlessTypeAsync || reg.HasUnlessAsync)
            {
                bool block = false;

                if (reg.HasUnlessType)
                {
                    var ut = reg.UnlessTypeArr;
                    for (int i = 0; i < ut.Length; i++)
                    {
                        if (Safe(ut[i], reqType))
                        {
                            block = true;
                            break;
                        }
                    }
                }

                if (!block && reg.HasUnlessAdv)
                {
                    var ua = reg.UnlessAdvArr;
                    for (int i = 0; i < ua.Length; i++)
                    {
                        if (Safe(ua[i], reqType, obj, sp))
                        {
                            block = true;
                            break;
                        }
                    }
                }

                if (!block && reg.HasUnlessTypeAsync)
                {
                    var uaa = reg.UnlessTypeAsyncArr;
                    for (int i = 0; i < uaa.Length; i++)
                    {
                        if (await SafeAwait(uaa[i], reqType).ConfigureAwait(false))
                        {
                            block = true;
                            break;
                        }
                    }
                }

                if (!block && reg.HasUnlessAsync)
                {
                    var uaa = reg.UnlessAdvAsyncArr;
                    for (int i = 0; i < uaa.Length; i++)
                    {
                        if (await SafeAwait(uaa[i], reqType, obj, sp).ConfigureAwait(false))
                        {
                            block = true;
                            break;
                        }
                    }
                }

                if (block)
                {
                    return false;
                }
            }

            return true;
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static bool Matches(Type reqType, bool isCmd, bool isQry, bool hasCmd, bool hasQry, Type[] exactTypes)
    {
        if ((hasCmd && isCmd) ||
            (hasQry && isQry))
        {
            return true;
        }

        for (int i = 0; i < exactTypes.Length; i++)
        {
            var type = exactTypes[i];
            if (type == reqType || type.IsAssignableFrom(reqType))
            {
                return true;
            }
        }

        return false;
    }

    // Safe wrappers (sync)
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static bool Safe(Func<Type, bool> predicate, Type type)
    {
        try
        {
            return predicate(type);
        }
        catch
        {
            return false;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static bool Safe(Func<Type, object, IServiceProvider, bool> predicate, Type type, object obj, IServiceProvider sp)
    {
        try
        {
            return predicate(type, obj, sp);
        }
        catch
        {
            return false;
        }
    }

    // Safe wrappers (type-only async)
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static ValueTask<bool> Safe(Func<Type, ValueTask<bool>> predicate, Type type)
    {
        try
        {
            return predicate(type);
        }
        catch
        {
            return new ValueTask<bool>(false);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static async ValueTask<bool> SafeAwait(Func<Type, ValueTask<bool>> predicate, Type type)
    {
        try
        {
            return await predicate(type).ConfigureAwait(false);
        }
        catch
        {
            return false;
        }
    }

    // Safe wrappers (instance-aware async)
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static ValueTask<bool> Safe(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate, Type type, object obj, IServiceProvider sp)
    {
        try
        {
            return predicate(type, obj, sp);
        }
        catch
        {
            return new ValueTask<bool>(false);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static async ValueTask<bool> SafeAwait(Func<Type, object, IServiceProvider, ValueTask<bool>> predicate, Type type, object obj, IServiceProvider sp)
    {
        try
        {
            return await predicate(type, obj, sp).ConfigureAwait(false);
        }
        catch
        {
            return false;
        }
    }

    // Await helpers
    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static ValueTask<bool> AnyEnabledWhenAsyncTrue(PipelineBehaviourRegistration reg, Type type, object obj, IServiceProvider sp)
    {
        var arr = reg.EnabledWhenAdvAsyncArr;
        for (int i = 0; i < arr.Length; i++)
        {
            var evaluated = Safe(arr[i], type, obj, sp);
            if (!evaluated.IsCompletedSuccessfully)
            {
                return AwaitAny(evaluated, arr, i + 1, type, obj, sp);
            }
            if (evaluated.Result)
            {
                return new ValueTask<bool>(true);
            }
        }

        return new ValueTask<bool>(false);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static async ValueTask<bool> AwaitAny(ValueTask<bool> first, Func<Type, object, IServiceProvider, ValueTask<bool>>[] rest, int start, Type type, object obj, IServiceProvider sp)
    {
        try
        {
            if (await first.ConfigureAwait(false))
            {
                return true;
            }
        }
        catch { } // false

        for (int i = start; i < rest.Length; i++)
        {
            if (await SafeAwait(rest[i], type, obj, sp).ConfigureAwait(false))
            {
                return true;
            }
        }

        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    private static async ValueTask<bool> AwaitAnyType(ValueTask<bool> first, Func<Type, ValueTask<bool>>[] rest, int start, Type type)
    {
        try
        {
            if (await first.ConfigureAwait(false))
            {
                return true;
            }
        }
        catch { } // false

        for (int i = start; i < rest.Length; i++)
        {
            if (await SafeAwait(rest[i], type).ConfigureAwait(false))
            {
                return true;
            }
        }

        return false;
    }
}
