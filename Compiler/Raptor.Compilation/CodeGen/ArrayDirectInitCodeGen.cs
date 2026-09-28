using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class ArrayDirectInitCodeGen : ICodeGen
{
    private readonly ICodeGen[] _elements;
    private readonly TypeRef _elementsType;
    private readonly TypeRef _arrType;

    private readonly BuildState _buildState;
    private readonly string _variableName;

    public ArrayDirectInitCodeGen(ICodeGen[] elements, TypeRef elementsType, TypeRef arrType, BuildState buildState, string variableName)
    {
        _elements = elements;
        _elementsType = elementsType;
        _arrType = arrType;
        _buildState = buildState;
        _variableName = variableName;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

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

        ValueRef elementsGep = alloca.StructGep(context.Builder, 0, arrType);
        for (int i = 0; i < _elements.Length; i++)
        {
            ValueRef elementVal = _elements[i].CodeGen(context);

            ValueRef elementPtr = elementsGep.Gep(context.Builder, ValueRef.ConstI32(i, context.LlvmInfo), _elementsType);
            elementPtr.Store(context.Builder, elementVal);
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
        var expr = new TypedArrayDirectInitExpr
        {
            Element = _elements.ToAnalysisSlice(allocator, context, llvmInfo),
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
            TypedExpr.TypedExprKind.ArrayDirectInit);
    }
}
