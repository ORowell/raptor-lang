namespace Raptor.Compilation.Modules;

public interface IFunction
{
    public ModuleName ModuleName { get; }

    public AccessModifier Access { get; }

    public bool IsVarargs { get; }

    public ExternSource ExternSource { get; }

    public FunctionArgument[]? Args(ModuleContext moduleContext, GenericArgument[]? genericArgs);

    public OptionalFunctionArgument[]? OptionalArgs(ModuleContext moduleContext, GenericArgument[]? genericArgs);

    public string SourcePackage { get; }
}
