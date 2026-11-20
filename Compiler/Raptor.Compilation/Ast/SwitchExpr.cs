using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.CodeGen.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class SwitchExpr : IExpr
{
    private readonly IExpr _switchOn;
    private readonly Dictionary<SwitchCase, SwitchBlock> _sections;
    private readonly Dictionary<SwitchCase, SwitchCase> _fallThroughs;
    private readonly SwitchBlock? _defaultBlock;

    private readonly BuildState _buildState;

    public SwitchExpr(
        IExpr switchOn,
        Dictionary<SwitchCase, SwitchBlock> sections,
        Dictionary<SwitchCase, SwitchCase> fallThroughs,
        SwitchBlock? defaultBlock,
        BuildState buildState)
    {
        _switchOn = switchOn;
        _sections = sections;
        _fallThroughs = fallThroughs;
        _defaultBlock = defaultBlock;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        Dictionary<string, Possible> initStates = context.VarInfos.ToDictionary(x => x.Key, x => x.Value.Initialised);

        VariableInfos switchOnVarInfos = context.VarInfos.CloneForNewScope(false);
        ICodeGen switchOn = _switchOn.Analyse(context.WithVarInfos(switchOnVarInfos), false);

        TypeRef switchOnType = switchOn.Type(context);
        TypeRef switchOnBaseType = switchOnType.DereferenceType() ?? switchOnType;

        SwitchCaseType switchType;
        Struct? switchOnStruct = null;
        if (!switchOnBaseType.IsInt())
        {
            switchOnStruct = context.ModuleContext.GetStruct(switchOnBaseType);
            if (switchOnStruct == null || switchOnStruct.StructType != StructType.Enum)
            {
                _buildState.Add(LogRepo.InvalidSwitch, "Can not switch on this type.");
                return new NoCodeGen(context.Primitives.Void);
            }

            switchType = SwitchCaseType.Enum;
        }
        else
        {
            switchType = SwitchCaseType.Int;
        }

        foreach (KeyValuePair<SwitchCase, SwitchBlock> pair in _sections)
        {
            if ((pair.Key is not EnumCase && switchType == SwitchCaseType.Enum) || (pair.Key is not IntCase && switchType == SwitchCaseType.Int))
            {
                _buildState.Add(LogRepo.InvalidCaseLabel, "Case label for switch is of the wrong type.");
                continue;
            }

            if (pair.Key is EnumCase enumCase)
            {
                if (switchOnStruct == null)
                {
                    throw new CompilerException("Struct was null but it was an enum.");
                }

                if (!switchOnStruct.EnumItems.ContainsKey(enumCase.Value))
                {
                    _buildState.Add(LogRepo.InvalidCaseLabel, $"{enumCase.Value} does not exist on {switchOnStruct.Name}.");
                }
            }
        }

        var initialised = new HashSet<string>();
        var maybeInitialised = new HashSet<string>();
        bool isFirst = true;

        var sections = new Dictionary<SwitchCase, SwitchBlockCodeGen>();
        foreach (KeyValuePair<SwitchCase, SwitchBlock> pair in _sections)
        {
            SwitchBlockCodeGen? blockCodeGen = AnalyseSection(
                switchOnStruct,
                pair.Key,
                pair.Value,
                switchOnVarInfos,
                initialised,
                maybeInitialised,
                isFirst,
                context,
                switchOn,
                switchOnType);

            sections.Add(
                pair.Key,
                blockCodeGen ?? throw new CompilerException("Switch block analysis returned null"));

            isFirst = false;
        }

        SwitchBlockCodeGen? defaultCodeGen = AnalyseSection(
            switchOnStruct,
            null,
            _defaultBlock,
            switchOnVarInfos,
            initialised,
            maybeInitialised,
            isFirst,
            context,
            switchOn,
            switchOnType);

        foreach (string current in initialised)
        {
            context.VarInfos.Get(current).Initialised = Possible.Yes;
        }

        foreach (string current in maybeInitialised)
        {
            context.VarInfos.Get(current).Initialised = Possible.Maybe;
        }

        // This logic holds for integers (unless they go through and implement a case for all possible integers in which case they won't mind adding a default)
        if (switchType == SwitchCaseType.Int && _defaultBlock == null)
        {
            _buildState.Add(LogRepo.IncompleteSwitch, "Switch statement didn't handle all possible inputs.");
        }
        else if (switchType == SwitchCaseType.Enum && _defaultBlock == null)
        {
            if (switchOnStruct == null)
            {
                throw new CompilerException("Unknown struct for enum.");
            }

            if (switchOnStruct.EnumItems.Count != _sections.Count + _fallThroughs.Count)
            {
                _buildState.Add(LogRepo.IncompleteSwitch, "Switch statement didn't handle all possible inputs.");
            }
        }

        return new SwitchCodeGen(
            switchOn,
            sections,
            _fallThroughs,
            defaultCodeGen,
            switchOnType,
            _buildState);
    }

    private SwitchBlockCodeGen? AnalyseSection(
        Struct? switchOnStruct,
        SwitchCase? switchCase,
        SwitchBlock? section,
        VariableInfos varInfos,
        HashSet<string> initialised,
        HashSet<string> maybeInitialised,
        bool isFirst,
        AnalysisContext context,
        ICodeGen switchOn,
        TypeRef switchOnType)
    {
        if (section == null)
        {
            return null;
        }

        Dictionary<string, OldVarInfo> initStates = varInfos.ToDictionary(x => x.Key, x => new OldVarInfo(x.Value.Initialised));

        VariableInfos sectionVarInfos = varInfos.CloneForNewScope(false);
        AnalysisContext varInfosContext = context.WithVarInfos(varInfos);

        AnalyseExtracts(switchOnStruct, switchCase, sectionVarInfos, context, switchOnType);
        SwitchBlockCodeGen blockCodeGen = section.Analyse(context.WithVarInfos(sectionVarInfos));

        KeyValuePair<string, VariableInfo>[] changedStates = sectionVarInfos
            .Where(x => initStates.ContainsKey(x.Key) && initStates[x.Key].Initialised != x.Value.Initialised)
            .ToArray();

        var initialisedThisSection = new HashSet<string>();

        foreach (KeyValuePair<string, VariableInfo> pair in changedStates)
        {
            initialisedThisSection.Add(pair.Key);
            pair.Value.Initialised = initStates[pair.Key].Initialised;
        }

        if (isFirst)
        {
            foreach (string current in initialisedThisSection)
            {
                initialised.Add(current);
            }
        }
        else
        {
            foreach (string current in initialised)
            {
                if (!initialisedThisSection.Contains(current))
                {
                    initialised.Remove(current);
                    maybeInitialised.Add(current);
                }
            }

            foreach (string current in initialisedThisSection)
            {
                if (!initialised.Contains(current))
                {
                    maybeInitialised.Add(current);
                }
            }
        }

        return blockCodeGen;
    }

    private void AnalyseExtracts(
        Struct? switchOnStruct,
        SwitchCase? switchCase,
        VariableInfos varInfos,
        AnalysisContext context,
        TypeRef switchOnType)
    {
        if (switchCase == null)
        {
            return;
        }

        if (switchCase is not EnumCase enumCase)
        {
            return;
        }

        if (switchOnStruct == null)
        {
            return;
        }

        if (!switchOnStruct.EnumItems.ContainsKey(enumCase.Value))
        {
            return;
        }

        EnumVariant enumType = switchOnStruct.EnumItems[enumCase.Value];
        StructField[] enumTypeFields = enumType.Fields;
        string[] extracts = enumCase.Extracts;

        if (extracts.Length != enumTypeFields.Length)
        {
            _buildState.Add(LogRepo.InvalidCaseLabel, $"Expected {enumTypeFields.Length} extracts but found {extracts.Length}.");
            return;
        }

        for (int i = 0; i < extracts.Length; i++)
        {
            if(i >= enumTypeFields.Length)
            {
                continue;
            }

            string extractName = extracts[i];
            StructField? field = enumTypeFields[i];

            TypeRef extractType = switchOnType.Mut
                ? field.Type
                : field.Type.Immutable();

            var derefType = switchOnType.DereferenceType();
            if(derefType != null)
            {
                extractType = derefType.Mut ? extractType.Mutable().PointerType() : extractType.PointerType();
            }

            varInfos.Add(
                extractName,
                new VariableInfo(extractName, extractType, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag)
                    .MarkInitialised(),
                _buildState);
        }
    }
}
