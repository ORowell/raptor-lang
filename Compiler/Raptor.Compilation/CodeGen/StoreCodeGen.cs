using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class StoreCodeGen : ICodeGen
{
    private readonly ICodeGen _lhs;
    private readonly ICodeGen _rhs;
    private readonly BuildState _buildState;

    private ValueRef? _codeGen;

    public StoreCodeGen(ICodeGen lhs, ICodeGen rhs, BuildState buildState)
    {
        _lhs = lhs;
        _rhs = rhs;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        if(_codeGen != null)
        {
            return _codeGen;
        }

        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        ValueRef address = _lhs.GetAddress(context)
            ?? throw new CompilerException("Invalid store destination was passed to the code generation phase.");

        ValueRef value = _rhs.CodeGen(context);
        address.Store(context.Builder, value);

        return _codeGen = value;
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        if(_codeGen == null)
        {
            CodeGen(context);
        }

        return _lhs.GetAddress(context);
    }

    public TypeRef Type(AnalysisContext context)
    {
        return _lhs.Type(context);
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        return _lhs.GetVarInfo(context);
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedStoreExpr
        {
            Lhs = _lhs.AsTypedExpression(context, allocator, llvmInfo),
            Rhs = _rhs.AsTypedExpression(context, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Store);
    }
}
