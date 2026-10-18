using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using System.Linq;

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

        // The constraint's function signatures are described in terms of its own generic argument
        // placeholders (e.g. "T"), which aren't real registered types - they only get substituted in
        // when a concrete type is checked against the constraint. Build a throwaway analysis-only
        // lookup (same approach as GenericStructExpr/GenericFunctionExpr/GenericEnumExpr) so these
        // placeholder types resolve to *something* for the purposes of describing the constraint here.
        GenericLookup genericAnalysisLookup = GenericHelper.CreateGenericAnalysisLookup(
            _name,
            _genericArgDescriptions,
            context.ModuleContext,
            _buildState,
            [],
            _sourcePackage);

        ConstraintCodeGen.ResolvedConstraintFunction[] functions = _functions
            .Select(func => new ConstraintCodeGen.ResolvedConstraintFunction(
                func.Name,
                func.ReturnType.ToType(context.ModuleContext, genericAnalysisLookup),
                func.Args.Select(arg => arg.ToFunctionArgument(context.ModuleContext, genericAnalysisLookup)).ToArray()))
            .ToArray();

        return new ConstraintCodeGen(
            _name,
            _genericArgDescriptions,
            _access,
            functions,
            _buildState);
    }
}
