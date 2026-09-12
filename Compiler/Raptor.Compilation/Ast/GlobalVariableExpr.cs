using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast
{
    public class GlobalVariableExpr : ITopLevelExpr
    {
        private readonly string _name;
        private readonly TypeDescription _type;
        private readonly AccessModifier _access;
        private readonly IExpr _initializer;

        private readonly BuildState _buildState;

        public GlobalVariableExpr(
            string name,
            TypeDescription type,
            AccessModifier access,
            IExpr initializer,
            BuildState buildState)
        {
            _name = name;
            _type = type;
            _access = access;
            _initializer = initializer;
            _buildState = buildState;
        }

        public ICodeGen Analyse(AnalysisContext context, bool forStore)
        {
            TypeRef type = _type.ToType(context.ModuleContext, context.GenericLookup);
            GlobalVariable glob = context.ModuleContext.AddGlobalVariable(_name, type, _access, _buildState);
            return new GlobalVariableCodeGen(glob);
        }

        public void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup)
        { }

        public void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup)
        { }
    }
}
