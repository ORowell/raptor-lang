using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

internal class AnalysisSerialisationOnlyCodeGen : ICodeGen
{
    private readonly NoCodeGen _noCodeGen;
    private readonly ICodeGen _analysisCodeGen;

    public AnalysisSerialisationOnlyCodeGen(NoCodeGen noCodeGen, ICodeGen analysisCodeGen)
    {
        _noCodeGen = noCodeGen;
        _analysisCodeGen = analysisCodeGen;
    }

    public ValueRef CodeGen(CodeGenContext context) => _noCodeGen.CodeGen(context);

    public ValueRef? GetAddress(CodeGenContext context) => _noCodeGen.CodeGen(context);

    public TypeRef Type(AnalysisContext context) => _noCodeGen.Type(context);

    public VariableInfo? GetVarInfo(AnalysisContext context) => _noCodeGen.GetVarInfo(context);

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => _noCodeGen.AsCompTimeValue(analysisContext);

    public bool Returns(Primitives primitives) => _noCodeGen.Returns(primitives);

    public bool Branches(Primitives primitives) => _noCodeGen.Branches(primitives);

    public bool IsAddressable() => _noCodeGen.IsAddressable();

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        return _analysisCodeGen.AsTypedExpression(context, allocator, llvmInfo);
    }
}
