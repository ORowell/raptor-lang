using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class VariableCodeGen : ICodeGen
{
    private readonly string _name;
    private readonly BuildState _buildState;

    public VariableCodeGen(string name, BuildState buildState)
    {
        _name = name;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        Variable variable = GetVariable(context.Scope);

        if (variable.Ptr == null)
        {
            throw new CompilerException("Variable pointer was null after allocation.");
        }

        return variable.Ptr.Load(context.Builder);
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        Variable var = GetVariable(context.Scope);

        return var.Ptr ?? throw new CompilerException("Var was null after allocation");
    }

    public TypeRef Type(AnalysisContext context)
    {
        if (context.VarInfos.Contains(_name))
        {
            return context.VarInfos.Get(_name).Type;
        }

        return context.Primitives.Unknown;
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        if (context.VarInfos.Contains(_name))
        {
            return context.VarInfos.Get(_name);
        }

        throw new CompilerException("VariableExpr did not have variable info.");
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    private Variable GetVariable(Scope scope)
    {
        if (!scope.ContainsVariable(_name))
        {
            throw new CompilerException($"Variable '{_name}' could not be found.");
        }

        return scope[_name];
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedVariableExpr
        {
            Name = new RaptorString(_name),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Variable);
    }
}
