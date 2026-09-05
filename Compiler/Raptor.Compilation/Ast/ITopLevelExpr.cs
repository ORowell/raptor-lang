using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Ast;

// TOOD: there should probably also be an ITopLevelCodeGen
public interface ITopLevelExpr
{
    void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup);

    void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup);

    ICodeGen Analyse(AnalysisContext context, bool forStore);
}
