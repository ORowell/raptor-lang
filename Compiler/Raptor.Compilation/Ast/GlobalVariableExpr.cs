using Raptor.Compilation.CodeGen;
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

        public GlobalVariableExpr(string name, TypeDescription type, AccessModifier access, IExpr initializer)
        {
            _name = name;
            _type = type;
            _access = access;
            _initializer = initializer;
        }

        public ICodeGen Analyse(AnalysisContext context, bool forStore)
        {
            throw new NotImplementedException();
        }

        public void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup)
        { }

        public void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup)
        { }
    }
}
