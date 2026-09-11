using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;

namespace Raptor.Compilation.Ast
{
    public class MetaCompileFlagExpr : IExpr
    {
        private readonly IExpr _name;
        private readonly IExpr _default;
        private readonly BuildState _buildState;

        public MetaCompileFlagExpr(IExpr name, IExpr @default, BuildState buildState)
        {
            _name = name;
            _default = @default;
            _buildState = buildState;
        }

        public ICodeGen Analyse(AnalysisContext context, bool forStore)
        {
            throw new NotImplementedException();
        }
    }
}
