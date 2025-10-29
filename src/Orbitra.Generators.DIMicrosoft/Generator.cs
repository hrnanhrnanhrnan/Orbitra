using System.Collections.Generic;
using System.Linq;
using Orbitra.Generators.Shared;
using Orbitra.Generators.Shared.Comparers;
using Orbitra.Generators.Shared.Models;
using Microsoft.CodeAnalysis;

namespace Orbitra.Generators.DIMicrosoft;

[Generator]
internal sealed partial class Generator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext ctx)
    {
        var model = ctx.CompilationProvider.Select((comp, _) => BuildModel(comp));
        ctx.RegisterSourceOutput(model, static (spc, m) =>
        {
            spc.RegisterOutput(m, "ServiceCollectionExtensions.g.cs", static m => RenderServiceRegistration(m));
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
        var lifetimeAttr = c.GetTypeByMetadataName($"{NamespaceConstants.Core_Attributes}.HandlerLifetimeAttribute");

        if (iDispatcher is null || iRequest1 is null || iReqH2 is null)
        {
            return null;
        }

        var localTypes = GeneratorHelpers.GetAllNamedTypes(c.Assembly.GlobalNamespace)
            .Where(t => !t.IsAbstract && t.DeclaringSyntaxReferences.Length > 0)
            .ToList();

        var handlerRegs = BuildHandlerRegistrations(localTypes, iCommand1, iQuery1, iReqH2, iCmdH2, iQryH2, lifetimeAttr);

        return new GenModel([], [], [], handlerRegs, hasBehaviour: iBehaviour2 is not null);
    }

    private static List<HandlerEntry> BuildHandlerRegistrations(
        List<INamedTypeSymbol> localTypes,
        INamedTypeSymbol? iCommand1,
        INamedTypeSymbol? iQuery1,
        INamedTypeSymbol? iReqH2,
        INamedTypeSymbol? iCmdH2,
        INamedTypeSymbol? iQryH2,
        INamedTypeSymbol? lifetimeAttrSym)
    {
        var handlers = new List<HandlerEntry>();

        // Avoid duplicates if the same class implements multiple handler interfaces
        var seen = new HashSet<(INamedTypeSymbol req, ITypeSymbol res, INamedTypeSymbol handler)>(new TripComparer());

        foreach (var t in localTypes.Distinct(SymbolEqualityComparer.Default))
        {
            if (t is not INamedTypeSymbol type)
            {
                continue;
            }

            var lifetime = GeneratorHelpers.GetHandlerLifetime(type, lifetimeAttrSym);

            foreach (var iface in type.AllInterfaces)
            {
                // IRequestHandler<TReq,TRes>
                if (iReqH2 is not null && iface.OriginalDefinition.Equals(iReqH2, SymbolEqualityComparer.Default))
                {
                    if (iface.TypeArguments[0] is INamedTypeSymbol req && iface.TypeArguments[1] is ITypeSymbol res)
                    {
                        if (seen.Add((req, res, type)))
                        {
                            var isCmd = GeneratorHelpers.ImplementsInterface(req, iCommand1);
                            handlers.Add(new HandlerEntry(req, res, type, isCommand: isCmd, lifetime));
                        }
                    }

                    continue;
                }

                // ICommandHandler<TCommand,TRes>
                if (iCmdH2 is not null && iface.OriginalDefinition.Equals(iCmdH2, SymbolEqualityComparer.Default))
                {
                    if (iface.TypeArguments[0] is INamedTypeSymbol req &&
                        iface.TypeArguments[1] is ITypeSymbol res &&
                        seen.Add((req, res, type)))
                    {
                        handlers.Add(new HandlerEntry(req, res, type, isCommand: true, lifetime));
                    }

                    continue;
                }

                // IQueryHandler<TQuery,TRes>
                if (iQryH2 is not null && iface.OriginalDefinition.Equals(iQryH2, SymbolEqualityComparer.Default))
                {
                    if (iface.TypeArguments[0] is INamedTypeSymbol req &&
                        iface.TypeArguments[1] is ITypeSymbol res &&
                        seen.Add((req, res, type)))
                    {
                        handlers.Add(new HandlerEntry(req, res, type, isCommand: false, lifetime));
                    }

                    continue;
                }
            }
        }

        return handlers;
    }

    private static string RenderServiceRegistration(GenModel model)
    {
        var gw = new GeneratorWriter();
        gw.Append("// <auto-generated/>");
        gw.Append("#nullable enable");
        gw.Append("using Microsoft.Extensions.DependencyInjection;");
        gw.Append($"namespace {NamespaceConstants.DependencyInjection_Microsoft_Generated};");
        gw.Append();

        // Static class
        gw.Append("/// <summary>");
        gw.Append("/// Extension methods for wiring Orbitra into the Microsoft DI container.");
        gw.Append("/// </summary>");
        gw.Append("internal static class ServiceCollectionExtensions");
        gw.Append("{");
        gw.Indent();

        // AddDispatcher
        gw.Append("/// <summary>");
        gw.Append("/// Registers the Orbitra dispatcher and returns a builder for configuring pipeline behaviours.");
        gw.Append("/// </summary>");
        gw.Append($"public static global::{NamespaceConstants.Core_Pipelines_Abstractions}.IDispatcherConfigurator AddDispatcher(this IServiceCollection services)");
        gw.Append("{");
        gw.Indent();
        gw.Append($"services.AddScoped<global::{NamespaceConstants.Abstractions_Dispatching}.IDispatcher, global::{NamespaceConstants.Core_Generated}.Dispatcher>();");
        gw.Append($"var registry = new global::{NamespaceConstants.Core_Pipelines}.PipelineBehaviourRegistry();");
        gw.Append($"services.AddSingleton<global::{NamespaceConstants.Core_Pipelines_Abstractions}.IPipelineBehaviourRegistry>(registry);");
        gw.Append($"return new global::{NamespaceConstants.Core_Pipelines_Builders}.DispatcherConfigurator(new global::{NamespaceConstants.DependencyInjection_Microsoft}.MsDiServiceRegistrator(services), registry);");
        gw.Outdent();
        gw.Append("}");
        gw.Append();

        // AddHandlers (uses IServiceRegistratorFacade generic Add<TService,TImpl>)
        gw.Append("/// <summary>");
        gw.Append("/// Registers all IRequestHandler, ICommandHandler, and IQueryHandler implementations in the DI container.");
        gw.Append("/// </summary>");
        gw.Append($"public static global::{NamespaceConstants.Core_Pipelines_Abstractions}.IDispatcherConfigurator AddHandlers(");
        gw.Indent();
        gw.Append($"this global::{NamespaceConstants.Core_Pipelines_Abstractions}.IDispatcherConfigurator builder,");
        gw.Append($"global::{NamespaceConstants.Core}.TypeLifetime typeLifetime = global::{NamespaceConstants.Core}.TypeLifetime.Transient)");
        gw.Outdent();
        gw.Append("{");
        gw.Indent();

        foreach (var h in model.HandlerRegistrations)
        {
            var request = GeneratorHelpers.Fqn(h.Request);
            var result = GeneratorHelpers.Fqn(h.Result);
            var handler = GeneratorHelpers.Fqn(h.Handler);
            var lifetime = h.Lifetime ?? "typeLifetime"; // e.g. "global::Orbitra.Core.TypeLifetime.Scoped" or the default

            // builder.Services.Add<IRequestHandler<req,res>, Handler>(lifetime);
            gw.Append($"builder.Services.Add<global::{NamespaceConstants.Abstractions_Requests}.IRequestHandler<{request}, {result}>, {handler}>({lifetime});");
        }

        gw.Append("return builder;");
        gw.Outdent();
        gw.Append("}");

        gw.Outdent();
        gw.Append("}");

        return gw.ToString();
    }

}
