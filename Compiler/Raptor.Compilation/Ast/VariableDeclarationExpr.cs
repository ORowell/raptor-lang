using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class VariableDeclarationExpr : IExpr
{
    private readonly string _name;
    private readonly TypeDescription _type;

    private readonly BuildState _buildState;

    public VariableDeclarationExpr(string name, TypeDescription type, BuildState buildState)
    {
        _name = name;
        _type = type;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if (!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        TypeRef type = _type.ToType(context.ModuleContext, context.GenericLookup);
        if (type == context.Primitives.Void)
        {
            _buildState.Add(LogRepo.VoidVariable, "Can not declare a variable as having type 'void'.");
            return new NoCodeGen(context.Primitives.Void);
        }

        context.VarInfos.Add(
            _name,
            new VariableInfo(_name, type, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag),
            _buildState);

        return new VariableDeclarationCodeGen(_name, type, _buildState);
    }
}
