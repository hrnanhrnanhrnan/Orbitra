using System.Collections.Generic;
using System;
using System.Linq;
using Orbitra.Generators.Shared.Models;
using Orbitra.Generators.Shared;
using Microsoft.CodeAnalysis;
using Orbitra.Generators.Shared.Comparers;

namespace Orbitra.Generators;

[Generator]
internal sealed partial class Generator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext ctx)
    {
        var model = ctx.CompilationProvider.Select((comp, _) => BuildModel(comp));
        ctx.RegisterSourceOutput(model, static (spc, m) =>
        {
            spc.RegisterOutput(m, "Dispatcher.g.cs", static m => RenderDispatcher(m));
        });
    }

    private static GenModel? BuildModel(Compilation c)
    {
        var iDispatcher = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Dispatching}.IDispatcher");
        var iRequest1 = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Requests}.IRequest`1");
        var iCommand1 = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Requests}.ICommand`1");
        var iQuery1 = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Requests}.IQuery`1");
        var iReqH2 = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Requests}.IRequestHandler`2");
        var iCmdH2 = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Requests}.ICommandHandler`2");
        var iQryH2 = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Requests}.IQueryHandler`2");
        var iBehaviour2 = c.GetTypeByMetadataName($"{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour`2");

        if (iDispatcher is null || iRequest1 is null || iReqH2 is null)
        {
            return null;
        }

        var localTypes = GeneratorHelpers.GetAllNamedTypes(c.Assembly.GlobalNamespace)
            .Where(t => !t.IsAbstract && t.DeclaringSyntaxReferences.Length > 0)
            .ToList();

        var (cmdEntries, qryEntries, reqEntries) =
            BuildDispatcherEntries(c, localTypes, iRequest1, iCommand1, iQuery1, iReqH2, iCmdH2, iQryH2);

        return new GenModel(cmdEntries, qryEntries, reqEntries, [], hasBehaviour: iBehaviour2 is not null);
    }

    private static (List<Entry> Cmds, List<Entry> Qrys, List<Entry> Reqs) BuildDispatcherEntries(
        Compilation c,
        List<INamedTypeSymbol> localTypes,
        INamedTypeSymbol iRequest1,
        INamedTypeSymbol? iCommand1,
        INamedTypeSymbol? iQuery1,
        INamedTypeSymbol iReqH2,
        INamedTypeSymbol? iCmdH2,
        INamedTypeSymbol? iQryH2)
    {
        var commands = new List<Entry>();
        var queries = new List<Entry>();
        var requests = new List<Entry>();

        var seenSet = new HashSet<(INamedTypeSymbol, ITypeSymbol)>(new ReqResComparer());

        foreach (var t in localTypes.Distinct(SymbolEqualityComparer.Default))
        {
            if (t is not INamedTypeSymbol type)
            {
                continue;
            }

            foreach (var iface in type.AllInterfaces)
            {
                // ICommand<TResult>
                if (iCommand1 is not null && iface.OriginalDefinition.Equals(iCommand1, SymbolEqualityComparer.Default))
                {
                    var res = iface.TypeArguments[0];
                    if (!seenSet.Add((type, res)))
                    {
                        continue;
                    }

                    var handler =
                        (iCmdH2 is not null ? GeneratorHelpers.FindMatchingHandler(c, iCmdH2, type, res) : null)
                            ?? GeneratorHelpers.FindMatchingHandler(c, iReqH2, type, res);

                    if (handler is not null)
                    {
                        commands.Add(new Entry(type, res, handler, EntryKind.Command));
                    }

                    continue;
                }

                // IQuery<TResult>
                if (iQuery1 is not null && iface.OriginalDefinition.Equals(iQuery1, SymbolEqualityComparer.Default))
                {
                    var res = iface.TypeArguments[0];
                    if (!seenSet.Add((type, res)))
                    {
                        continue;
                    }

                    var handler =
                        (iQryH2 is not null ? GeneratorHelpers.FindMatchingHandler(c, iQryH2, type, res) : null)
                        ?? GeneratorHelpers.FindMatchingHandler(c, iReqH2, type, res);

                    if (handler is not null)
                    {
                        queries.Add(new Entry(type, res, handler, EntryKind.Query));
                    }

                    continue;
                }

                // IRequest<TResult>
                if (iface.OriginalDefinition.Equals(iRequest1, SymbolEqualityComparer.Default))
                {
                    var res = iface.TypeArguments[0];
                    if (!seenSet.Add((type, res)))
                    {
                        continue;
                    }

                    var handler = GeneratorHelpers.FindMatchingHandler(c, iReqH2, type, res);
                    if (handler is not null)
                    {
                        requests.Add(new Entry(type, res, handler, EntryKind.Request));
                    }
                }
            }
        }

        return (commands, queries, requests);
    }

    private static string RenderDispatcher(GenModel m)
    {
        // Grupp per TResult för snabb dispatch-switch
        var byResult = new Dictionary<string, List<Entry>>(StringComparer.Ordinal);
        var noHandlersRegistered = m.Commands.Count == 0 &&
            m.Queries.Count == 0 &&
            m.Requests.Count == 0;

        void AddByResult(string resFqn, Entry e)
        {
            if (!byResult.TryGetValue(resFqn, out var list))
            {
                list = [];
                byResult[resFqn] = list;
            }
            list.Add(e);
        }

        foreach (var e in m.Commands)
        {
            AddByResult(GeneratorHelpers.Fqn(e.Result), e);
        }

        foreach (var e in m.Queries)
        {
            AddByResult(GeneratorHelpers.Fqn(e.Result), e);
        }
        foreach (var e in m.Requests)
        {
            AddByResult(GeneratorHelpers.Fqn(e.Result), e);
        }

        var gw = new GeneratorWriter();
        gw.Append("// <auto-generated>");
        gw.Append("// ReSharper disable All");
        gw.Append("#pragma warning disable CS0168, CS0219, IDE0060, CA1801");
        gw.Append("#nullable enable");
        gw.Append("using System;");
        gw.Append("using System.Collections.Generic;");
        gw.Append("using System.Threading;");
        gw.Append("using System.Threading.Tasks;");
        gw.Append($"using global::{NamespaceConstants.Abstractions_Requests};");
        gw.Append();
        gw.Append($"namespace {NamespaceConstants.Core_Generated};");
        gw.Append();

        gw.Append("/// <summary>");
        gw.Append("/// Generated request dispatcher that composes registered pipeline behaviours and invokes request handlers.");
        gw.Append("/// </summary>");
        gw.Append("/// <remarks>");
        gw.Append("/// Behaviours run in their registration order. Matching is performed using compiled rules from the behaviour registry.");
        gw.Append("/// Duplicate behaviour families are deduplicated at DI registration; multiple logical registrations may still exist for branching.");
        gw.Append("/// </remarks>");
        gw.Append("/// <param name=\"sp\">Service provider used to resolve request handlers and behaviour instances.</param>");
        gw.Append("/// <param name=\"registry\">Compiled behaviour registry used for fast per-request matching.</param>");

        gw.Append($"public sealed class Dispatcher(IServiceProvider sp, global::{NamespaceConstants.Core_Pipelines_Abstractions}.IPipelineBehaviourRegistry registry) : global::{NamespaceConstants.Abstractions_Dispatching}.IDispatcher");
        gw.Append("{");
        gw.Indent();

        // Constants
        gw.Append("private const int UNROLL_MAX = 8;");
        gw.Append();

        // Helpers
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private static T GetRequiredService<T>(IServiceProvider sp) => (T)sp.GetService(typeof(T))! ?? throw new InvalidOperationException($\"Service {typeof(T)} missing\");");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private static IEnumerable<T> GetAllServices<T>(IServiceProvider sp) => sp.GetService(typeof(IEnumerable<T>)) as IEnumerable<T> ?? Array.Empty<T>();");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private static T[] ToArray<T>(IEnumerable<T> src)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (src is T[] arr) return arr;");
        gw.Append("var list = new List<T>();");
        gw.Append("foreach (var x in src) list.Add(x);");
        gw.Append("return list.ToArray();");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private static bool Matches(Type reqType, bool isCmd, bool isQry, bool hasCmd, bool hasQry, Type[] exactTypes)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (hasCmd && isCmd) return true;");
        gw.Append("if (hasQry && isQry) return true;");
        gw.Append("for (int i = 0; i < exactTypes.Length; i++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var t = exactTypes[i];");
        gw.Append("if (t == reqType || t.IsAssignableFrom(reqType)) return true;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("return false;");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private static bool Safe(Func<Type, bool> f, Type t) { try { return f(t); } catch { return false; } }");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private static bool SafeAwaitNow(Func<Type, System.Threading.Tasks.ValueTask<bool>> f, Type t)");
        gw.Append("{");
        gw.Indent();
        gw.Append("try");
        gw.Append("{");
        gw.Indent();
        gw.Append("var vt = f(t);");
        gw.Append("if (!vt.IsCompletedSuccessfully) return vt.AsTask().GetAwaiter().GetResult();");
        gw.Append("return vt.Result;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("catch { return false; }");
        gw.Outdent();
        gw.Append("}");

        // RuleSet
        gw.Append();
        gw.Append("private readonly struct RuleSet");
        gw.Append("{");
        gw.Indent();
        gw.Append("public readonly byte Mode;");
        gw.Append("public readonly Func<Type, object, IServiceProvider, bool>?[] Gates;   // advanced-gates (EnabledWhenCompiled)");
        gw.Append("public readonly Func<Type, bool, bool, object, IServiceProvider, bool>?[] Rules; // advanced-rules (Compiled)");
        gw.Append("public readonly bool AppliesForType;");
        gw.Append($"public RuleSet(IReadOnlyList<global::{NamespaceConstants.Core_Pipelines}.PipelineBehaviourRegistration> regs, Type reqType, bool isCmd, bool isQry, IServiceProvider sp)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (regs.Count == 0) { Mode = 0; Gates = Array.Empty<Func<Type, object, IServiceProvider, bool>?>(); Rules = Array.Empty<Func<Type, bool, bool, object, IServiceProvider, bool>?>(); AppliesForType = true; return; }");
        gw.Append("byte m = 0;");
        gw.Append("for (int i = 0; i < regs.Count; i++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var mm = regs[i].MatchMode;");
        gw.Append($"if (mm == global::{NamespaceConstants.Core_Pipelines}.BehaviourMatchMode.Advanced) {{ m = 2; break; }}");
        gw.Append($"if (mm == global::{NamespaceConstants.Core_Pipelines}.BehaviourMatchMode.TypeOnly && m == 0) m = 1;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("Mode = m;");
        gw.Append("if (m == 0) { Gates = Array.Empty<Func<Type, object, IServiceProvider, bool>?>(); Rules = Array.Empty<Func<Type, bool, bool, object, IServiceProvider, bool>?>(); AppliesForType = true; return; }");
        gw.Append();
        gw.Append("int n = regs.Count;");
        gw.Append("var g = new Func<Type, object, IServiceProvider, bool>?[n];");
        gw.Append("var r = new Func<Type, bool, bool, object, IServiceProvider, bool>?[n];");
        gw.Append("for (int i = 0; i < n; i++) { var ri = regs[i]; g[i] = ri.EnabledWhenCompiled; r[i] = ri.Compiled; }");
        gw.Append("Gates = g; Rules = r;");
        gw.Append();
        gw.Append("if (m == 1)");
        gw.Append("{");
        gw.Indent();
        gw.Append("// TYPE-ONLY: also pre-evaluate type-only ASYNC (EnabledWhenTypeAsync / WhenTypeAsync / UnlessTypeAsync)");
        gw.Append("for (int k = 0; (uint)k < (uint)regs.Count; k++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var rreg = regs[k];");
        gw.Append("// Gate (fail-closed): if any exists then at least one has to be true; throws = false");
        gw.Append("bool gateOk;");
        gw.Append("if (!rreg.HasEnabledWhenType && !rreg.HasEnabledWhenTypeAsync) gateOk = true;");
        gw.Append("else");
        gw.Append("{");
        gw.Indent();
        gw.Append("bool any = false;");
        gw.Append("if (rreg.HasEnabledWhenType)");
        gw.Append("{ var arr = rreg.EnabledWhenTypeArr; for (int i = 0; (uint)i < (uint)arr.Length; i++) { if (Safe(arr[i], reqType)) { any = true; break; } } }");
        gw.Append("if (!any && rreg.HasEnabledWhenTypeAsync)");
        gw.Append("{ var arrA = rreg.EnabledWhenTypeAsyncArr; for (int i = 0; (uint)i < (uint)arrA.Length; i++) { if (SafeAwaitNow(arrA[i], reqType)) { any = true; break; } } }");
        gw.Append("gateOk = any;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("if (!gateOk) { AppliesForType = false; return; }");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append("bool okAnyRegistration = false;");
        gw.Append("for (int k = 0; (uint)k < (uint)regs.Count; k++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var rreg = regs[k];");
        gw.Append("// Include/Exclude (type-only)");
        gw.Append("if (rreg.HasIncludeAny && !Matches(reqType, isCmd, isQry, rreg.IncludesCommands, rreg.IncludesQueries, rreg.IncludeExact)) continue;");
        gw.Append("if (rreg.HasExcludeAny &&  Matches(reqType, isCmd, isQry, rreg.ExcludesCommands, rreg.ExcludesQueries, rreg.ExcludeExact)) continue;");
        gw.Append();
        gw.Append("// When (fail-closed): if any exists then at least one has to be true");
        gw.Append("bool whenPass = true; // default if no When eixts");
        gw.Append("if (rreg.HasWhenType || rreg.HasWhenTypeAsync)");
        gw.Append("{");
        gw.Indent();
        gw.Append("whenPass = false;");
        gw.Append("if (rreg.HasWhenType)");
        gw.Append("{ var wt = rreg.WhenTypeArr; for (int i = 0; (uint)i < (uint)wt.Length; i++) { if (Safe(wt[i], reqType)) { whenPass = true; break; } } }");
        gw.Append("if (!whenPass && rreg.HasWhenTypeAsync)");
        gw.Append("{ var wta = rreg.WhenTypeAsyncArr; for (int i = 0; (uint)i < (uint)wta.Length; i++) { if (SafeAwaitNow(wta[i], reqType)) { whenPass = true; break; } } }");
        gw.Append("if (!whenPass) continue;");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append("// Unless (fail-open): block if any is true");
        gw.Append("bool unlessBlock = false;");
        gw.Append("if (rreg.HasUnlessType)");
        gw.Append("{ var ut = rreg.UnlessTypeArr; for (int i = 0; (uint)i < (uint)ut.Length; i++) { if (Safe(ut[i], reqType)) { unlessBlock = true; break; } } }");
        gw.Append("if (!unlessBlock && rreg.HasUnlessTypeAsync)");
        gw.Append("{ var uta = rreg.UnlessTypeAsyncArr; for (int i = 0; (uint)i < (uint)uta.Length; i++) { if (SafeAwaitNow(uta[i], reqType)) { unlessBlock = true; break; } } }");
        gw.Append("if (unlessBlock) continue;");
        gw.Append();
        gw.Append("okAnyRegistration = true; break;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("AppliesForType = okAnyRegistration;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else { AppliesForType = false; }");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");

        // Passes
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private static bool Passes(in RuleSet rs, Type reqType, bool isCmd, bool isQry, object obj, IServiceProvider sp)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var mode = rs.Mode;");
        gw.Append("if (mode == 0) return true;");
        gw.Append("if (mode == 1) return rs.AppliesForType;");
        gw.Append("var gates = rs.Gates;");
        gw.Append("for (int i = 0; (uint)i < (uint)gates.Length; i++) { var gate = gates[i]; if (gate is not null && !gate(reqType, obj, sp)) return false; }");
        gw.Append("var rules = rs.Rules;");
        gw.Append("bool sawRule = false;");
        gw.Append("for (int i = 0; (uint)i < (uint)rules.Length; i++) { var comp = rules[i]; if (comp is not null) { sawRule = true; if (comp(reqType, isCmd, isQry, obj, sp)) return true; } }");
        gw.Append("return !sawRule;");
        gw.Outdent();
        gw.Append("}");

        // Frame (fallback)
        gw.Append();
        gw.Append($"private sealed class Frame<TReq, TRes> where TReq : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
        gw.Append("{");
        gw.Indent();
        gw.Append("public TReq R = default!;");
        gw.Append("public CancellationToken Ct;");
        gw.Append("public int Index = -1;");
        gw.Append($"public global::{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour<TReq, TRes>[] Behaviours = Array.Empty<global::{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour<TReq, TRes>>();");
        gw.Append("public RuleSet[] RuleSets = Array.Empty<RuleSet>();");
        gw.Append("public byte[] Modes = Array.Empty<byte>();");
        gw.Append("public Func<TReq, IServiceProvider, bool>[]? Predicates = null;");
        gw.Append("public Func<TReq, IServiceProvider, System.Threading.Tasks.ValueTask<bool>>[]? PredicatesAsync = null;");
        gw.Append("public IServiceProvider Sp = default!;");
        gw.Append("public Func<TReq, CancellationToken, Task<TRes>> Terminal = default!;");
        gw.Append("public bool IsCmd;");
        gw.Append("public bool IsQry;");
        gw.Append($"private readonly global::{NamespaceConstants.Abstractions_Pipelines}.DispatchHandlerDelegate<TRes> _cont;");
        gw.Append("public Frame() { _cont = Continue; }");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("public Task<TRes> Start() => RunFrom(0);");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private Task<TRes> Continue() => RunFrom(Index + 1);");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("private Task<TRes> RunFrom(int start)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var modes = Modes; var behaviours = Behaviours;");
        gw.Append("var preds = Predicates; var predsA = PredicatesAsync;");
        gw.Append("var ruleSets = RuleSets;");
        gw.Append("for (Index = start; (uint)Index < (uint)behaviours.Length; Index++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (modes[Index] == 0) return behaviours[Index].HandleAsync(R, _cont, Ct);");
        gw.Append("if (preds is not null) { if (preds[Index](R!, Sp)) return behaviours[Index].HandleAsync(R, _cont, Ct); else continue; }");
        gw.Append("if (predsA is not null)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var vt = predsA[Index](R!, Sp);");
        gw.Append("if (vt.IsCompletedSuccessfully) { if (vt.Result) return behaviours[Index].HandleAsync(R, _cont, Ct); else continue; }");
        gw.Append("return AwaitPredicateThenResume(vt, Index);");
        gw.Outdent();
        gw.Append("}");
        gw.Append("if (Dispatcher.Passes(in ruleSets[Index], typeof(TReq), IsCmd, IsQry, R!, Sp))");
        gw.Append("    return behaviours[Index].HandleAsync(R, _cont, Ct);");
        gw.Outdent();
        gw.Append("}");
        gw.Append("return Terminal(R, Ct);");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append("private async Task<TRes> AwaitPredicateThenResume(ValueTask<bool> vt, int currentIndex)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (await vt.ConfigureAwait(false))");
        gw.Append("    return await Behaviours[currentIndex].HandleAsync(R, _cont, Ct).ConfigureAwait(false);");
        gw.Append("return await RunFrom(currentIndex + 1).ConfigureAwait(false);");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");

        // FramePool
        gw.Append();
        gw.Append($"private static class FramePool<TReq, TRes> where TReq : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
        gw.Append("{");
        gw.Indent();
        gw.Append("[ThreadStatic] private static Frame<TReq, TRes>? _ts;");
        gw.Append("private static readonly System.Collections.Concurrent.ConcurrentBag<Frame<TReq, TRes>> _bag = new();");
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("public static Frame<TReq, TRes> Rent() { var f = _ts; if (f is not null) { _ts = null; return f; } return _bag.TryTake(out f) ? f! : new Frame<TReq, TRes>(); }");
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("public static void Return(Frame<TReq, TRes> f) { f.R = default!; f.Ct = default; f.Index = -1; f.Sp = default!; f.Terminal = default!; f.IsCmd = false; f.IsQry = false; f.Predicates = null; f.PredicatesAsync = null; if (_ts is null) { _ts = f; return; } _bag.Add(f); }");
        gw.Outdent();
        gw.Append("}");

        // NextState + Pool (unrolled always)
        gw.Append();
        gw.Append($"private sealed class NextState<TReq, TRes> where TReq : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
        gw.Append("{");
        gw.Indent();
        gw.Append("public TReq R = default!;");
        gw.Append("public CancellationToken Ct;");
        gw.Append("public Func<TReq, CancellationToken, NextState<TReq, TRes>, Task<TRes>> Next = default!;");
        gw.Append($"private readonly global::{NamespaceConstants.Abstractions_Pipelines}.DispatchHandlerDelegate<TRes> _nextDelegate;");
        gw.Append($"public global::{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour<TReq, TRes>? B1, B2, B3, B4, B5, B6, B7, B8;");
        gw.Append($"public global::{NamespaceConstants.Abstractions_Requests}.IRequestHandler<TReq, TRes>? H;");
        gw.Append("public int Steps;");
        gw.Append("public NextState() { _nextDelegate = Invoke; }");
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
        gw.Append("public Task<TRes> Invoke() => Next(R, Ct, this);");
        gw.Append($"public global::{NamespaceConstants.Abstractions_Pipelines}.DispatchHandlerDelegate<TRes> NextDelegate => _nextDelegate;");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append($"private static class NextStatePool<TReq, TRes> where TReq : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
        gw.Append("{");
        gw.Indent();
        gw.Append("[ThreadStatic] private static NextState<TReq, TRes>? _ts;");
        gw.Append("private static readonly System.Collections.Concurrent.ConcurrentBag<NextState<TReq, TRes>> _bag = new();");
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("public static NextState<TReq, TRes> Rent() { var s = _ts; if (s is not null) { _ts = null; return s; } return _bag.TryTake(out s) ? s! : new NextState<TReq, TRes>(); }");
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append("public static void Return(NextState<TReq, TRes> s) { s.R = default!; s.Ct = default; s.Next = default!; s.B1 = s.B2 = s.B3 = s.B4 = s.B5 = s.B6 = s.B7 = s.B8 = null; s.H = null; s.Steps = 0; if (_ts is null) { _ts = s; return; } _bag.Add(s); }");
        gw.Outdent();
        gw.Append("}");

        // Unrolled steps B1..B8 + Term
        gw.Append();
        gw.Append($"private static System.Threading.Tasks.Task<TRes> StepTerm<TReq, TRes>(TReq rr, System.Threading.CancellationToken cc, NextState<TReq, TRes> s) where TReq : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes> => s.H!.HandleAsync(rr, cc);");

        for (int i = 1; i <= 8; i++)
        {
            var next = (i == 8) ? "StepTerm" : $"StepB{i + 1}";
            gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
            gw.Append($"private static System.Threading.Tasks.Task<TRes> StepB{i}<TReq, TRes>(TReq rr, System.Threading.CancellationToken cc, NextState<TReq, TRes> s) where TReq : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
            gw.Append("{");
            gw.Indent();
            gw.Append($"var n = (s.Steps <= {i}) ? (System.Func<TReq, System.Threading.CancellationToken, NextState<TReq, TRes>, System.Threading.Tasks.Task<TRes>>)StepTerm<TReq,TRes> : {next}<TReq,TRes>;");
            gw.Append("s.Next = n;");
            gw.Append($"return s.B{i}!.HandleAsync(rr, s.NextDelegate, cc);");
            gw.Outdent();
            gw.Append("}");
        }

        // Unroll helper (ALWAYS)
        gw.Append();
        gw.Append("private static Func<TReq, System.Threading.CancellationToken, System.Threading.Tasks.Task<TRes>> BuildExecUnrolled<TReq, TRes>(");
        gw.Indent();
        gw.Append($"global::{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour<TReq, TRes>[] bh,");
        gw.Append("Func<TReq, System.Threading.CancellationToken, System.Threading.Tasks.Task<TRes>> terminal,");
        gw.Append($"global::{NamespaceConstants.Abstractions_Requests}.IRequestHandler<TReq, TRes> h)");
        gw.Outdent();
        gw.Append($"where TReq : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
        gw.Append("{");
        gw.Indent();
        gw.Append("switch (bh.Length)");
        gw.Append("{");
        gw.Indent();

        // case switch
        gw.Append("case 1:");
        gw.Append("{");
        gw.Indent();
        gw.Append("var b0 = bh[0];");
        gw.Append("return (r, ct) => b0.HandleAsync(r, () => terminal(r, ct), ct);");
        gw.Outdent();
        gw.Append("}");

        for (int n = 2; n <= 8; n++)
        {
            gw.Append($"case {n}:");
            gw.Append("{");
            gw.Indent();
            for (int i = 0; i < n; i++)
            {
                gw.Append($"var b{i} = bh[{i}];");
            }

            gw.Append("return (r, ct) =>");
            gw.Append("{");
            gw.Indent();
            gw.Append("var st = NextStatePool<TReq, TRes>.Rent();");
            gw.Append("st.R = r; st.Ct = ct;");
            gw.Append($"st.Steps = {n - 1};");
            for (int i = 1; i < n; i++)
            {
                gw.Append($"st.B{i} = b{i};");
            }

            gw.Append("st.H = h;");
            gw.Append("st.Next = StepB1<TReq,TRes>;");
            gw.Append("var t = b0.HandleAsync(r, st.NextDelegate, ct);");
            gw.Append("if (t.IsCompletedSuccessfully) { NextStatePool<TReq, TRes>.Return(st); return t; }");
            gw.Append("return AwaitAndReturnState(t, st);");
            gw.Outdent();
            gw.Append("};");
            gw.Outdent();
            gw.Append("}");
        }

        gw.Append("default: throw new InvalidOperationException(\"UNROLL_MAX exceeded in helper (should have been handled by caller). \");");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");

        // Await helpers
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append($"private static Task<TRes> AwaitAndReturn<TReq2, TRes>(Task<TRes> task, Frame<TReq2, TRes> f) where TReq2 : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
        gw.Append("{");
        gw.Indent();
        gw.Append("return AwaitAndReturnCore(task, f);");
        gw.Append("static async Task<TRes> AwaitAndReturnCore(Task<TRes> t, Frame<TReq2, TRes> frame)");
        gw.Append("{");
        gw.Indent();
        gw.Append("try { return await t.ConfigureAwait(false); }");
        gw.Append("finally { FramePool<TReq2, TRes>.Return(frame); }");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining | System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append($"private static Task<TRes> AwaitAndReturnState<TReq2, TRes>(Task<TRes> t, NextState<TReq2, TRes> s) where TReq2 : global::{NamespaceConstants.Abstractions_Requests}.IRequest<TRes>");
        gw.Append("{");
        gw.Indent();
        gw.Append("return AwaitAndReturnStateCore(t, s);");
        gw.Append("static async Task<TRes> AwaitAndReturnStateCore(Task<TRes> tt, NextState<TReq2, TRes> ss)");
        gw.Append("{");
        gw.Indent();
        gw.Append("try { return await tt.ConfigureAwait(false); }");
        gw.Append("finally { NextStatePool<TReq2, TRes>.Return(ss); }");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");

        // Exec fields
        EmitExecFields(m.Commands, gw);
        EmitExecFields(m.Queries, gw);
        EmitExecFields(m.Requests, gw);

        // DispatchAsync
        gw.Append();
        gw.Append("/// <inheritdoc />");
        gw.Append($"public Task<TResult> DispatchAsync<TResult>(global::{NamespaceConstants.Abstractions_Requests}.IRequest<TResult> request, CancellationToken token = default)");
        gw.Append("{");
        gw.Indent();
        if (noHandlersRegistered)
        {
            gw.Append("var _ = sp;");
            gw.Append("var __ = registry;");
        }
        gw.Append("if (request is null) throw new ArgumentNullException(nameof(request));");
        foreach (var kv in byResult)
        {
            var resType = kv.Key;
            gw.Append($"if (typeof(TResult) == typeof({resType}))");
            gw.Append("{");
            gw.Indent();
            foreach (var e in kv.Value)
            {
                var reqFqn = GeneratorHelpers.Fqn(e.Request);
                var fr = GeneratorHelpers.FlatName(e.Request);
                var fs = GeneratorHelpers.FlatName(e.Result);
                gw.Append($"if (request is {reqFqn} r_{fr})");
                gw.Append("{");
                gw.Indent();
                gw.Append($"var del = Volatile.Read(ref _exec__{fr}__{fs})");
                gw.Append($"    ?? Interlocked.CompareExchange(ref _exec__{fr}__{fs}, BuildExec__{fr}__{fs}(), null) ?? _exec__{fr}__{fs};");
                gw.Append($"var t = del(r_{fr}, token);");
                gw.Append("return (Task<TResult>)(object)t;");
                gw.Outdent();
                gw.Append("}");
            }
            gw.Outdent();
            gw.Append("}");
        }
        gw.Append("throw new InvalidOperationException($\"No handler generated for {request.GetType().FullName} -> {typeof(TResult).FullName}\");");
        gw.Outdent();
        gw.Append("}");

        // Builders
        foreach (var e in m.Commands)
        {
            EmitBuilder(e, isCmd: true, isQry: false, gw);
        }

        foreach (var e in m.Queries)
        {
            EmitBuilder(e, isCmd: false, isQry: true, gw);
        }

        foreach (var e in m.Requests)
        {
            EmitBuilder(e, isCmd: false, isQry: false, gw);
        }

        gw.Outdent();
        gw.Append("}");

        return gw.ToString();
    }

    private static void EmitBuilder(Entry e, bool isCmd, bool isQry, GeneratorWriter gw)
    {
        var req = GeneratorHelpers.Fqn(e.Request);
        var res = GeneratorHelpers.Fqn(e.Result);
        var fr = GeneratorHelpers.FlatName(e.Request);
        var fs = GeneratorHelpers.FlatName(e.Result);

        gw.Append($"private Func<{req}, System.Threading.CancellationToken, System.Threading.Tasks.Task<{res}>> BuildExec__{fr}__{fs}()");
        gw.Append("{");
        gw.Indent();

        gw.Append($"var behavioursRaw = ToArray(GetAllServices<global::{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour<{req}, {res}>>(sp));");
        gw.Append($"var reqType = typeof({req});");
        gw.Append();

        // Precompute RuleSets
        gw.Append("var tmpRuleSets = new RuleSet[behavioursRaw.Length];");
        gw.Append("for (int i = 0; i < behavioursRaw.Length; i++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var regs = registry.GetByType(behavioursRaw[i].GetType());");
        gw.Append($"tmpRuleSets[i] = new RuleSet(regs, reqType, {(isCmd ? "true" : "false")}, {(isQry ? "true" : "false")}, sp);");
        gw.Outdent();
        gw.Append("}");
        gw.Append();

        // Compact view
        gw.Append($"var compactBehaviours = new System.Collections.Generic.List<global::{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour<{req}, {res}>>(behavioursRaw.Length);");
        gw.Append("var compactModes = new System.Collections.Generic.List<byte>(behavioursRaw.Length);");
        gw.Append("var compactAdvRuleSets = new System.Collections.Generic.List<RuleSet>(behavioursRaw.Length);");
        gw.Append("for (int i = 0; i < behavioursRaw.Length; i++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var rs = tmpRuleSets[i];");
        gw.Append("if (rs.Mode == 1 && !rs.AppliesForType) continue; // type-only which dont apply");
        gw.Append("compactBehaviours.Add(behavioursRaw[i]);");
        gw.Append("byte mMode = rs.Mode; if (mMode == 1 && rs.AppliesForType) mMode = 0; // type-only which applies => always");
        gw.Append("compactModes.Add(mMode);");
        gw.Append("if (mMode == 2) compactAdvRuleSets.Add(rs);");
        gw.Outdent();
        gw.Append("}");
        gw.Append($"var bh = compactBehaviours.Count == 0 ? System.Array.Empty<global::{NamespaceConstants.Abstractions_Pipelines}.IPipelineBehaviour<{req}, {res}>>() : compactBehaviours.ToArray();");
        gw.Append("var modes = compactModes.Count == 0 ? System.Array.Empty<byte>() : compactModes.ToArray();");
        gw.Append("var advRuleSets = new RuleSet[bh.Length];");
        gw.Append("{ int advIdx = 0; for (int i = 0; i < bh.Length; i++) advRuleSets[i] = modes[i] == 2 ? compactAdvRuleSets[advIdx++] : default; }");
        gw.Append();

        // Resolve handler once
        gw.Append($"var h = GetRequiredService<global::{NamespaceConstants.Abstractions_Requests}.IRequestHandler<{req}, {res}>>(sp);");
        gw.Append();
        gw.Append("[System.Runtime.CompilerServices.MethodImpl(");
        gw.Append("    System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining |");
        gw.Append("    System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]");
        gw.Append($"System.Threading.Tasks.Task<{res}> Terminal({req} r, System.Threading.CancellationToken ct) => h.HandleAsync(r, ct);");
        gw.Append();

        // Zero pipelines
        gw.Append("if (bh.Length == 0) return Terminal;");
        gw.Append();

        // All always?
        gw.Append("{");
        gw.Indent();
        gw.Append("bool allAlways = true;");
        gw.Append("for (int i = 0; i < modes.Length; i++) { if (modes[i] != 0) { allAlways = false; break; } }");
        gw.Append("if (allAlways)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (bh.Length <= UNROLL_MAX)");
        gw.Append("{");
        gw.Indent();
        gw.Append("return BuildExecUnrolled(bh, Terminal, h);");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else");
        gw.Append("{");
        gw.Indent();
        gw.Append("var modesAllZero = new byte[bh.Length];");
        gw.Append("var emptyRuleSets = new RuleSet[bh.Length];");
        gw.Append($"return ({req} r, System.Threading.CancellationToken ct) =>");
        gw.Append("{");
        gw.Indent();
        gw.Append($"var f = FramePool<{req}, {res}>.Rent();");
        gw.Append("f.R = r; f.Ct = ct; f.Behaviours = bh; f.Modes = modesAllZero; f.RuleSets = emptyRuleSets; f.Sp = sp; f.Terminal = Terminal;");
        gw.Append($"f.IsCmd = {(isCmd ? "true" : "false")}; f.IsQry = {(isQry ? "true" : "false")};");
        gw.Append("f.Predicates = null; f.PredicatesAsync = null;");
        gw.Append("var task = f.Start();");
        gw.Append($"if (task.IsCompletedSuccessfully) {{ FramePool<{req}, {res}>.Return(f); return task; }}");
        gw.Append($"return AwaitAndReturn<{req}, {res}>(task, f);");
        gw.Outdent();
        gw.Append("};");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");
        gw.Append();

        // Advanced/mixed – precompiled predicates
        gw.Append($"System.Func<{req}, System.IServiceProvider, bool>[]? predicates = null;");
        gw.Append($"System.Func<{req}, System.IServiceProvider, System.Threading.Tasks.ValueTask<bool>>[]? predicatesAsync = null;");
        gw.Append("{");
        gw.Indent();
        gw.Append("bool anyAdvanced = false;");
        gw.Append("for (int i = 0; i < modes.Length; i++) if (modes[i] == 2) { anyAdvanced = true; break; }");
        gw.Append("if (anyAdvanced)");
        gw.Append("{");
        gw.Indent();
        gw.Append($"var tmp  = new System.Func<{req}, System.IServiceProvider, bool>[bh.Length];");
        gw.Append($"var tmpA = new System.Func<{req}, System.IServiceProvider, System.Threading.Tasks.ValueTask<bool>>[bh.Length];");
        gw.Append("bool anyAsyncNeed = false;");
        gw.Append();

        // Async helper
        gw.Append("static async System.Threading.Tasks.ValueTask<bool> __AsyncEval(");
        gw.Indent();
        gw.Append("System.Type reqType, bool isCmd, bool isQry,");
        gw.Append($"{req} rq, System.IServiceProvider sp2,");
        gw.Append($"System.Collections.Generic.IReadOnlyList<global::{NamespaceConstants.Core_Pipelines}.PipelineBehaviourRegistration> regsLocal,");
        gw.Append("bool[] includeOk, bool[] excludeHit, byte[] gateStatic, int startK)");
        gw.Outdent();
        gw.Append("{");
        gw.Indent();
        gw.Append("int rc = regsLocal.Count;");
        gw.Append("bool sawEnabled = false, sawAnyRule = false;");
        gw.Append("for (int k = startK; (uint)k < (uint)rc; k++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var r = regsLocal[k]; if (!includeOk[k] || excludeHit[k]) continue;");
        gw.Append("byte gs = gateStatic[k]; if (gs == 2) continue;");
        gw.Append("if (gs == 0)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (r.EnabledWhenCompiledAsync is not null)");
        gw.Append("{ if (!await r.EnabledWhenCompiledAsync(reqType, rq!, sp2).ConfigureAwait(false)) continue; }");
        gw.Append("else if (r.EnabledWhenCompiled is not null)");
        gw.Append("{ if (!r.EnabledWhenCompiled(reqType, rq!, sp2)) continue; }");
        gw.Outdent();
        gw.Append("}");
        gw.Append("sawEnabled = true;");
        gw.Append("if (r.CompiledAsync is not null)");
        gw.Append("{");
        gw.Indent();
        gw.Append("sawAnyRule = true;");
        gw.Append("if (await r.CompiledAsync(reqType, isCmd, isQry, rq!, sp2).ConfigureAwait(false)) return true;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else if (r.Compiled is not null)");
        gw.Append("{");
        gw.Indent();
        gw.Append("sawAnyRule = true;");
        gw.Append("if (r.Compiled(reqType, isCmd, isQry, rq!, sp2)) return true;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else { return true; }");
        gw.Outdent();
        gw.Append("}");
        gw.Append("if (!sawEnabled) return false;");
        gw.Append("if (!sawAnyRule) return true;");
        gw.Append("return false;");
        gw.Outdent();
        gw.Append("}");
        gw.Append();

        // Loop behaviours -> predicates
        gw.Append("for (int i = 0; i < bh.Length; i++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (modes[i] != 2) {");
        gw.Append($"    tmp[i]  = static ({req} _, System.IServiceProvider __) => true;");
        gw.Append($"    tmpA[i] = static ({req} _, System.IServiceProvider __) => new System.Threading.Tasks.ValueTask<bool>(true);");
        gw.Append("    continue;");
        gw.Append("}");
        gw.Append();
        gw.Append("var regsLocal = registry.GetByType(bh[i].GetType());");
        gw.Append("int rc = regsLocal.Count;");
        gw.Append("var gateStatic = new byte[rc];  // 0 = needs runtime, 1 = always enabled, 2 = always disabled");
        gw.Append("var includeOk = new bool[rc];");
        gw.Append("var excludeHit = new bool[rc];");
        gw.Append();
        gw.Append("for (int k = 0; k < rc; k++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var r = regsLocal[k];");
        gw.Append("byte gs;");
        gw.Append("if (!r.HasEnabledWhenType && !r.HasEnabledWhenAdv && !r.HasEnabledWhenAsync && !r.HasEnabledWhenTypeAsync) { gs = 1; }");
        gw.Append("else if ((r.HasEnabledWhenType || r.HasEnabledWhenTypeAsync) && !r.HasEnabledWhenAdv && !r.HasEnabledWhenAsync)");
        gw.Append("{");
        gw.Indent();
        gw.Append("bool any = false;");
        gw.Append("if (r.HasEnabledWhenType) { var tArr = r.EnabledWhenTypeArr; for (int j = 0; (uint)j < (uint)tArr.Length; j++) { try { if (tArr[j](reqType)) { any = true; break; } } catch { } } }");
        gw.Append("if (!any && r.HasEnabledWhenTypeAsync) { var aArr = r.EnabledWhenTypeAsyncArr; for (int j = 0; (uint)j < (uint)aArr.Length; j++) { try { var vt = aArr[j](reqType); if (!vt.IsCompletedSuccessfully ? vt.AsTask().GetAwaiter().GetResult() : vt.Result) { any = true; break; } } catch { } } }");
        gw.Append("gs = any ? (byte)1 : (byte)2;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else { gs = 0; }");
        gw.Append("gateStatic[k] = gs;");
        gw.Append();
        gw.Append("bool incOk = true;");
        gw.Append("if (r.HasIncludeAny)");
        gw.Append("{");
        gw.Indent();
        gw.Append("incOk = false;");
        gw.Append($"if (r.IncludesCommands && {(isCmd ? "true" : "false")}) incOk = true;");
        gw.Append($"else if (r.IncludesQueries && {(isQry ? "true" : "false")}) incOk = true;");
        gw.Append("else");
        gw.Append("{");
        gw.Indent();
        gw.Append("var ex = r.IncludeExact;");
        gw.Append("for (int j = 0; (uint)j < (uint)ex.Length; j++) { var t = ex[j]; if (t == reqType || t.IsAssignableFrom(reqType)) { incOk = true; break; } }");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");
        gw.Append("includeOk[k] = incOk;");
        gw.Append();
        gw.Append("bool exHit = false;");
        gw.Append("if (r.HasExcludeAny)");
        gw.Append("{");
        gw.Indent();
        gw.Append($"if (r.ExcludesCommands && {(isCmd ? "true" : "false")}) exHit = true;");
        gw.Append($"else if (r.ExcludesQueries && {(isQry ? "true" : "false")}) exHit = true;");
        gw.Append("else { var exa = r.ExcludeExact; for (int j = 0; (uint)j < (uint)exa.Length; j++) { var t = exa[j]; if (t == reqType || t.IsAssignableFrom(reqType)) { exHit = true; break; } } }");
        gw.Outdent();
        gw.Append("}");
        gw.Append("excludeHit[k] = exHit;");
        gw.Outdent();
        gw.Append("}");
        gw.Append();
        gw.Append("bool thisNeedsAsync = false;");
        gw.Append("for (int k = 0; k < rc; k++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var r = regsLocal[k];");
        gw.Append("if (r.EnabledWhenCompiledAsync is not null || r.CompiledAsync is not null || r.HasEnabledWhenAsync || r.HasWhenAsync || r.HasUnlessAsync)");
        gw.Append("{ thisNeedsAsync = true; break; }");
        gw.Outdent();
        gw.Append("}");
        gw.Append("if (thisNeedsAsync) anyAsyncNeed = true;");
        gw.Append();

        // sync pred
        gw.Append($"tmp[i] = ({req} rq, System.IServiceProvider sp2) =>");
        gw.Append("{");
        gw.Indent();
        gw.Append("bool sawEnabled = false, sawEvaluableRule = false;");
        gw.Append("for (int k = 0; (uint)k < (uint)rc; k++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var r = regsLocal[k]; if (!includeOk[k] || excludeHit[k]) continue;");
        gw.Append("byte gs = gateStatic[k]; if (gs == 2) continue;");
        gw.Append("if (gs == 0)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (r.EnabledWhenCompiledAsync is not null) continue; // sync-path ignores async-gate");
        gw.Append("if (r.EnabledWhenCompiled is not null && !r.EnabledWhenCompiled(reqType, rq!, sp2)) continue;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("sawEnabled = true;");
        gw.Append($"if (r.Compiled is not null) {{ sawEvaluableRule = true; if (r.Compiled(reqType, {(isCmd ? "true" : "false")}, {(isQry ? "true" : "false")}, rq!, sp2)) return true; }}");
        gw.Outdent();
        gw.Append("}");
        gw.Append("if (!sawEnabled) return false;");
        gw.Append("if (!sawEvaluableRule) return true;");
        gw.Append("return false;");
        gw.Outdent();
        gw.Append("};");
        gw.Append();

        // async pred
        gw.Append($"tmpA[i] = ({req} rq, System.IServiceProvider sp2) =>");
        gw.Append("{");
        gw.Indent();
        gw.Append("bool sawEnabled = false, sawAnyRule = false;");
        gw.Append("for (int k = 0; (uint)k < (uint)rc; k++)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var r = regsLocal[k]; if (!includeOk[k] || excludeHit[k]) continue;");
        gw.Append("byte gs = gateStatic[k]; if (gs == 2) continue;");
        gw.Append("if (gs == 0)");
        gw.Append("{");
        gw.Indent();
        gw.Append("if (r.EnabledWhenCompiledAsync is not null)");
        gw.Append("{");
        gw.Indent();
        gw.Append("var gateVt = r.EnabledWhenCompiledAsync(reqType, rq!, sp2);");
        gw.Append($"if (!gateVt.IsCompletedSuccessfully) return __AsyncEval(reqType, {(isCmd ? "true" : "false")}, {(isQry ? "true" : "false")}, rq!, sp2, regsLocal, includeOk, excludeHit, gateStatic, k);");
        gw.Append("if (!gateVt.Result) continue;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else if (r.EnabledWhenCompiled is not null && !r.EnabledWhenCompiled(reqType, rq!, sp2)) continue;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("sawEnabled = true;");
        gw.Append("if (r.CompiledAsync is not null)");
        gw.Append("{");
        gw.Indent();
        gw.Append($"var ruleVt = r.CompiledAsync(reqType, {(isCmd ? "true" : "false")}, {(isQry ? "true" : "false")}, rq!, sp2);");
        gw.Append($"if (!ruleVt.IsCompletedSuccessfully) return __AsyncEval(reqType, {(isCmd ? "true" : "false")}, {(isQry ? "true" : "false")}, rq!, sp2, regsLocal, includeOk, excludeHit, gateStatic, k);");
        gw.Append("if (ruleVt.Result) return new System.Threading.Tasks.ValueTask<bool>(true);");
        gw.Append("sawAnyRule = true;");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else if (r.Compiled is not null)");
        gw.Append("{");
        gw.Indent();
        gw.Append("sawAnyRule = true;");
        gw.Append($"if (r.Compiled(reqType, {(isCmd ? "true" : "false")}, {(isQry ? "true" : "false")}, rq!, sp2)) return new System.Threading.Tasks.ValueTask<bool>(true);");
        gw.Outdent();
        gw.Append("}");
        gw.Append("else { return new System.Threading.Tasks.ValueTask<bool>(true); }");
        gw.Outdent();
        gw.Append("}");
        gw.Append("if (!sawEnabled) return new System.Threading.Tasks.ValueTask<bool>(false);");
        gw.Append("if (!sawAnyRule) return new System.Threading.Tasks.ValueTask<bool>(true);");
        gw.Append("return new System.Threading.Tasks.ValueTask<bool>(false);");
        gw.Outdent();
        gw.Append("};");
        gw.Append();
        gw.Append("if (anyAsyncNeed) { predicates = null; predicatesAsync = tmpA; } else { predicates = tmp; predicatesAsync = null; }");
        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");
        gw.Append();

        // Fallback through Frame
        gw.Append($"return ({req} r, System.Threading.CancellationToken ct) =>");
        gw.Append("{");
        gw.Indent();
        gw.Append($"var f = FramePool<{req}, {res}>.Rent();");
        gw.Append("f.R = r; f.Ct = ct; f.Behaviours = bh; f.RuleSets = advRuleSets; f.Modes = modes; f.Sp = sp; f.Terminal = Terminal;");
        gw.Append($"f.IsCmd = {(isCmd ? "true" : "false")}; f.IsQry = {(isQry ? "true" : "false")};");
        gw.Append("f.Predicates = predicates;");
        gw.Append("f.PredicatesAsync = predicatesAsync;");
        gw.Append("var task = f.Start();");
        gw.Append($"if (task.IsCompletedSuccessfully) {{ FramePool<{req}, {res}>.Return(f); return task; }}");
        gw.Append($"return AwaitAndReturn<{req}, {res}>(task, f);");
        gw.Outdent();
        gw.Append("};");

        gw.Outdent();
        gw.Append("}");
        gw.Outdent();
        gw.Append("}");
    }

    private static void EmitExecFields(IEnumerable<Entry> list, GeneratorWriter gw)
    {
        foreach (var e in list)
        {
            var req = GeneratorHelpers.Fqn(e.Request);
            var res = GeneratorHelpers.Fqn(e.Result);
            var fr = GeneratorHelpers.FlatName(e.Request);
            var fs = GeneratorHelpers.FlatName(e.Result);
            gw.Append($"private Func<{req}, CancellationToken, Task<{res}>>? _exec__{fr}__{fs};");
        }
    }
}
