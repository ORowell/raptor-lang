using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class DereferenceExpr : IExpr
{
    private readonly IExpr _expr;
    private readonly BuildState _buildState;

    public DereferenceExpr(IExpr expr, BuildState buildState)
    {
        _expr = expr;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        ICodeGen codeGen = _expr.Analyse(context, forStore && _expr is BinaryExpr bin && bin.IsIndexExpr());

        TypeRef exprType = codeGen.Type(context);
        if (!exprType.IsPointer())
        {
            _buildState.Add(LogRepo.CanNotBeDereferenced, "Can not dereference this expression as it is not a pointer.");
            return new NoCodeGen(context.Primitives.Void);
        }

        return new DereferenceCodeGen(codeGen, _buildState);
    }

    public bool IsIndexExpr()
    {
        return _expr is BinaryExpr binExpr && binExpr.IsIndexExpr();
    }

    public BinaryExpr GetIndexExpr()
    {
        return (_expr as BinaryExpr) ?? throw new CompilerException("Can not convert expression to raw index call.");
    }
}
