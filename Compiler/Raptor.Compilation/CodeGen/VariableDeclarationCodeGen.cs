using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class VariableDeclarationCodeGen : ICodeGen
{
    private readonly string _name;
    private readonly TypeRef _type;

    private readonly BuildState _buildState;

    public VariableDeclarationCodeGen(string name, TypeRef type, BuildState buildState)
    {
        _name = name;
        _type = type;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        var variable = GetVariable(context.Scope);

        return Allocate(context, variable).Load(context.Builder);
    }

    private Variable GetVariable(Scope scope)
    {
        if (!scope.ContainsVariable(_name))
        {
            scope.AddVariable(_name, _buildState);
        }

        return scope[_name];
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        Variable var = GetVariable(context.Scope);
        if (var.Ptr == null)
        {
            return Allocate(context, var);
        }

        return var.Ptr;
    }

    private ValueRef Allocate(CodeGenContext context, Variable variable)
    {
        variable.Ptr = _type.Alloca(context.Builder, _name);

        LlvmMetadataRef? diVariable = context.Builder
            .CreateDiVariable(
                context.DebugScope,
                _name,
                _buildState.Location,
                _type.GetDiType(context.Builder, context.DebugScope));

        if (diVariable != null)
        {
            variable.Ptr.InsertDeclare(context.Builder, context.DebugScope, _buildState.Location, diVariable.Value);
        }

        return variable.Ptr;
    }

    public TypeRef Type(AnalysisContext context) => _type;

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        if (context.VarInfos.Contains(_name))
        {
            return context.VarInfos.Get(_name);
        }

        throw new CompilerException("VariableDeclarationExpr did not have variable info.");
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedVariableDeclarationExpr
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
            TypedExpr.TypedExprKind.VariableDeclaration);
    }
}
