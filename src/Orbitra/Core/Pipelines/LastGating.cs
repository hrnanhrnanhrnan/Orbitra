namespace Orbitra.Core.Pipelines;

internal struct LastGating
{
    internal Func<Type, bool>? TypeGate;
    internal Func<Type, object, IServiceProvider, bool>? AdvancedGate;
    internal Func<Type, object, IServiceProvider, ValueTask<bool>>? AdvancedGateAsync;
    internal GatingKind? Kind;

    public readonly void Deconstruct(
        out Func<Type, bool>? typeGate,
        out Func<Type, object, IServiceProvider, bool>? advancedGate,
        out Func<Type, object, IServiceProvider, ValueTask<bool>>? advancedGateAsync,
        out GatingKind? kind
    )
    {
        typeGate = TypeGate;
        advancedGate = AdvancedGate;
        advancedGateAsync = AdvancedGateAsync;
        kind = Kind;
    }
}
