using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.CodeGen.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class EnumInitExpr : IExpr
{
    private readonly TypeDescription _type;
    private readonly string _variantName;
    private readonly FieldInitDescription[] _fieldInits;

    private readonly BuildState _buildState;

    private readonly string _variableName;

    public EnumInitExpr(
        TypeDescription type,
        string variantName,
        FieldInitDescription[] fieldInits,
        BuildState buildState)
    {
        _type = type;
        _variantName = variantName;
        _fieldInits = fieldInits;

        _buildState = buildState;

        _variableName = Guid.NewGuid().ToString();
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        Struct? @struct = _type.ToStruct(context.ModuleContext, context.GenericLookup);
        if (@struct == null)
        {
            _buildState.Add(LogRepo.InvalidEnumInit, "Invalid type for enum initialisation.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if (@struct.StructType != StructType.Enum)
        {
            _buildState.Add(LogRepo.InvalidStructInit, $"Can not use an enum initialiser on '{@struct.Name}' as it is not an enum.");
            return new NoCodeGen(@struct.Type);
        }

        context.VarInfos.Add(
            _variableName,
            new VariableInfo(_variableName, @struct.Type, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag)
                .MarkInitialised(),
            _buildState);

        if(!@struct.EnumItems.TryGetValue(_variantName, out EnumVariant? enumVariant))
        {
            _buildState.Add(
                LogRepo.InvalidEnumInit,
                $"No element called '{_variantName}' exists on enum '{@struct.Type.DisplayString()}'.");
            return new NoCodeGen(@struct.Type);
        }

        StructField[] expectedFields = enumVariant.Fields;
        var providedFields = new HashSet<string>();

        var fieldInits = new List<FieldInit>();
        foreach(FieldInitDescription fieldInit in _fieldInits)
        {
            ICodeGen fieldInitCodeGen = fieldInit.Value.Analyse(context, false);
            fieldInits.Add(new FieldInit(fieldInit.Name, fieldInitCodeGen));

            if (providedFields.Contains(fieldInit.Name))
            {
                _buildState.Add(
                    LogRepo.InvalidEnumInit,
                    $"Duplicate '{fieldInit.Name}' provided to enum initialiser for variant '{_variantName}'.");
                continue;
            }

            StructField? expectedField = expectedFields.FirstOrDefault(x => x.Name == fieldInit.Name);
            if (expectedField == null)
            {
                _buildState.Add(
                    LogRepo.InvalidEnumInit,
                    $"Unknown field '{fieldInit.Name}' provided to enum initialiser for type '{_variantName}'.");
                continue;
            }

            TypeRef providedType = fieldInitCodeGen.Type(context);
            if (!providedType.ValidateMatches(expectedField.Type, false))
            {
                _buildState.Add(
                    LogRepo.InvalidEnumInit,
                    $"Expected '{fieldInit.Name}' to have type '{expectedField.Type.DisplayString()}' but found '{providedType.DisplayString()}'.");
            }

            providedFields.Add(fieldInit.Name);
        }

        if (expectedFields.Length != providedFields.Count())
        {
            _buildState.Add(
                LogRepo.InvalidStructInit,
                $"Expected {expectedFields.Length} fields to initialise {@struct.Name} but found {providedFields.Count()}.");
        }

        return new EnumInitCodeGen(@struct.Type, _variantName, fieldInits.ToArray(), _variableName, _buildState);
    }
}
