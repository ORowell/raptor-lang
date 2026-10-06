using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

internal class UnsafeExpr : IExpr
{
    private readonly BlockExpr _body;
    private readonly UnsafeFlag _flags;
    private readonly BuildState _buildState;

    public UnsafeExpr(BlockExpr body, UnsafeFlag flags, BuildState buildState)
    {
        _body = body;
        _flags = flags;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        return new UnsafeCodeGen(_body.Analyse(context.WithUnsafe(_flags), false), _flags, _buildState);
    }
}