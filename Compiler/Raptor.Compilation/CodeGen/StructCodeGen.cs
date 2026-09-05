using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class StructCodeGen : ICodeGen
{
    private readonly TypeRef _typeRef;
    private readonly ICodeGen[] _operatorOverloads;

    public StructCodeGen(TypeRef typeRef, ICodeGen[] operatorOverloads)
    {
        _typeRef = typeRef;
        _operatorOverloads = operatorOverloads;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        // Just to make sure this gets called at least once, in case this is defined in a library but not used in it.
        _typeRef.ToLlvm(context.LlvmInfo);

        foreach (ICodeGen operatorOverload in _operatorOverloads)
        {
            operatorOverload.CodeGen(context);
        }

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;
}
