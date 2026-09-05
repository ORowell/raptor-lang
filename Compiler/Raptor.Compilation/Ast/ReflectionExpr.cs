using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

internal class ReflectionExpr : IExpr
{
    private readonly TypeDescription _type;
    private readonly BuildState _buildState;

    public ReflectionExpr(TypeDescription type, BuildState buildState)
    {
        _type = type;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        TypeRef type = _type.ToType(context.ModuleContext, context.GenericLookup);

        string variableName = Guid.NewGuid().ToString();
        TypeRef reflectionType = context.ModuleContext.BaseModule().GetReflectionStruct().Type;

        context.VarInfos.Add(
            variableName,
            new VariableInfo(variableName, reflectionType.PointerType(), context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag)
                .MarkInitialised(),
            _buildState);

        return new ReflectionCodeGen(type, variableName, _buildState);
    }

}
