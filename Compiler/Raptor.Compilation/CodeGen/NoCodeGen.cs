using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;
using System.Xml.Linq;

namespace Raptor.Compilation.CodeGen;

public class NoCodeGen : ICodeGen
{
    private readonly TypeRef _type;

    public NoCodeGen(TypeRef type)
    {
        _type = type;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => _type;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedNoCodeGenExpr();

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            CodeLocation.None,
            expr,
            TypedExpr.TypedExprKind.VariableDeclaration);
    }
}
