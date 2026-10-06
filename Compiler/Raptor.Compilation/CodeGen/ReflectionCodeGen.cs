using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class ReflectionCodeGen : ICodeGen
{
    private readonly TypeRef _type;
    private readonly string _variableName;

    private readonly BuildState _buildState;

    public ReflectionCodeGen(TypeRef type, string variableName, BuildState buildState)
    {
        _type = type;
        _variableName = variableName;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        TypeRef returnType = context.ModuleContext.BaseModule().GetReflectionStruct().Type.PointerType();

        context.Scope.AddVariable(_variableName, _buildState);

        ValueRef alloca = returnType.Alloca(context.Builder, _variableName);

        alloca.Store(
            context.Builder,
            context.Reflection.GetReflectionPointer(
                context.Builder,
                context.ModuleContext,
                _buildState,
                _type,
                context.StringRepo));

        return alloca.Load(context.Builder);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        return context.ModuleContext.BaseModule().GetReflectionStruct().Type.PointerType();
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        return context.VarInfos.Get(_variableName);
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        return analysisContext.Reflection.GetCompTimeReflection(_type, analysisContext.ModuleContext);
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedReflectionExpr
        {
            Type = context.Reflection.GetAnalysisType(_type, context.ModuleContext, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Reflection);
    }
}
