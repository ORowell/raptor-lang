using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;
using System.Xml.Linq;

namespace Raptor.Compilation.CodeGen;

public class BlockCodeGen : ICodeGen
{
    private readonly ICodeGen[] _body;
    private readonly BuildState _buildState;
    private readonly bool _newScope;

    public BlockCodeGen(ICodeGen[] body, BuildState buildState, bool newScope)
    {
        _body = body;
        _buildState = buildState;
        _newScope = newScope;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return CodeGen(context, null);
    }

    public ValueRef CodeGen(CodeGenContext context, ValueRef? newContextPtr)
    {
        context = _newScope ? context.CloneForNewScope(_buildState) : context;

        if (newContextPtr != null)
        {
            context.Scope.ReplaceVariable("context");
            context.Scope["context"].Ptr = context.ModuleContext.MutContextPtr().Alloca(context.Builder, "newContext");
            context.Scope["context"].Ptr?.Store(context.Builder, newContextPtr);
        }

        BlockUtility.CodeGen(context, _body, true, Branches(context.Primitives));

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => _body.Any(x => x.Returns(primitives));

    public bool Branches(Primitives primitives) => _body.Any(x => x.Branches(primitives));

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedBlockExpr
        {
            Body = _body.ToAnalysisSlice(allocator, context, llvmInfo),
            IsNewScope = _newScope
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Block);
    }
}
