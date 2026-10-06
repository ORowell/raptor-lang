using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class StringCodeGen : ICodeGen
{
    private readonly string _str;
    private readonly BuildState _buildState;

    public StringCodeGen(string str, BuildState buildState)
    {
        _str = str;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return context.StringRepo.Get(context.Builder, _str);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        return context.ModuleContext.StringType();
    }

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        return new CompTimeValue(_str, analysisContext.ModuleContext.StringType(), analysisContext.ModuleContext);
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedStringExpr
        {
            Value = new RaptorString(_str),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.String);
    }
}
