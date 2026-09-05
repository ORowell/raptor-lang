using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class ConstraintExpr : ITopLevelExpr
{
    private readonly string _name;
    private readonly string[] _genericArgDescriptions;

    private readonly AccessModifier _access;

    private readonly ConstraintFunction[] _functions;

    private readonly LexerState[] _lexerStates;
    private readonly BuildState _buildState;
    private readonly bool _fromLibrary;
    private readonly string _sourcePackage;

    public ConstraintExpr(
        string name,
        string[] genericArgDescriptions,
        AccessModifier access,
        ConstraintFunction[] functions,
        LexerState[] lexerStates,
        BuildState buildState,
        bool fromLibrary,
        string sourcePackage)
    {
        _name = name;
        _genericArgDescriptions = genericArgDescriptions;
        _access = access;
        _functions = functions;
        _lexerStates = lexerStates;
        _buildState = buildState;
        _fromLibrary = fromLibrary;
        _sourcePackage = sourcePackage;
    }

    public void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        moduleContext.RegisterConstraint(
            _name,
            _genericArgDescriptions,
            _access,
            _functions,
            _lexerStates,
            _buildState,
            _fromLibrary,
            _sourcePackage);
    }

    public void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup)
    { }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.TopLevel, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        return new NoCodeGen(context.Primitives.Void);
    }
}
