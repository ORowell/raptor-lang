using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

internal class ArrayBulkInitCodeGen : ICodeGen
{
    private readonly int _length;
    private readonly ICodeGen _element;
    private readonly string _variableName;
    private readonly TypeRef _elementsType;
    private readonly TypeRef _arrType;

    private readonly BuildState _buildState;

    public ArrayBulkInitCodeGen(int length, ICodeGen element, string variableName, TypeRef elementsType, TypeRef arrType, BuildState buildState)
    {
        _length = length;
        _element = element;
        _variableName = variableName;
        _elementsType = elementsType;
        _arrType = arrType;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        int length = _length;
        if (_elementsType == null)
        {
            throw new CompilerException("Elements type was null at CodeGen");
        }

        TypeRef arrType = _arrType;
        if (!context.Scope.ContainsVariable(_variableName))
        {
            context.Scope.AddVariable(_variableName, _buildState);
        }

        Variable var = context.Scope[_variableName];
        if (var.Ptr != null)
        {
            return var.Ptr.Load(context.Builder);
        }

        ValueRef alloca = arrType.Alloca(context.Builder, _variableName);

        ValueRef elementValue = _element.CodeGen(context);

        ValueRef elementsGep = alloca.StructGep(context.Builder, 0, arrType);
        for (int i = 0; i < length; i++)
        {
            ValueRef elementPtr = elementsGep.Gep(context.Builder, ValueRef.ConstI32(i, context.LlvmInfo), _elementsType);
            elementPtr.Store(context.Builder, elementValue);
        }

        context.Scope[_variableName].Ptr = alloca;

        return alloca.Load(context.Builder);
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        if (!context.Scope.ContainsVariable(_variableName) || context.Scope[_variableName].Ptr == null)
        {
            CodeGen(context);
        }

        return context.Scope[_variableName].Ptr;
    }

    public TypeRef Type(AnalysisContext context) => _arrType;

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        // This is just to handle error scenarios, where we exit before creating the value
        if (!context.VarInfos.Contains(_variableName))
        {
            return null;
        }

        return context.VarInfos.Get(_variableName);
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedArrayBulkInitExpr
        {
            Length = _length,
            Element = _element.AsTypedExpression(context, allocator, llvmInfo),
            ArrType = context.Reflection.GetAnalysisType(_arrType, context.ModuleContext, allocator, llvmInfo),
            ElementsType = context.Reflection.GetAnalysisType(_elementsType, context.ModuleContext, allocator, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.ArrayBulkInit);
    }
}
