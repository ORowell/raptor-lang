using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.CodeGen.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;
using System.Reflection;

namespace Raptor.Compilation.Ast;

public class StructInitExpr : IExpr
{
    private readonly TypeDescription _type;
    private readonly FieldInitDescription[] _fields;
    private readonly IExpr? _spread;

    private readonly BuildState _buildState;

    private readonly string _variableName;

    public StructInitExpr(
        TypeDescription type,
        FieldInitDescription[] fields,
        IExpr? spread,
        BuildState buildState)
    {
        _type = type;
        _fields = fields;
        _spread = spread;

        _buildState = buildState;

        _variableName = Guid.NewGuid().ToString();
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        Struct? @struct = _type.ToStruct(context.ModuleContext, context.GenericLookup);
        if (@struct == null)
        {
            _buildState.Add(LogRepo.InvalidStructInit, "Invalid type for struct initialisation.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        if(!@struct.CanBeInitialised)
        {
            _buildState.Add(LogRepo.InvalidStructInit, $"Can not directly initialise generic argument types.");
            return new NoCodeGen(@struct.Type);
        }

        if(@struct.StructType != StructType.Struct)
        {
            _buildState.Add(LogRepo.InvalidStructInit, $"Can not use a struct initialiser on '{@struct.Name}' as it is not a struct.");
            return new NoCodeGen(@struct.Type);
        }

        bool modulesMatch = context.ModuleContext.ModuleName().IsWithin(@struct.ModuleName());
        bool hasPrivateFields = @struct.Fields.Any(x => x.Access == AccessModifier.Private);
        if (!modulesMatch && hasPrivateFields && !context.UnsafeFlag.HasFlag(Abstractions.UnsafeFlag.StructInternals))
        {
            _buildState.Add(
                LogRepo.InvalidStructInit,
                $"Can not initialise type '{@struct.Name}' from outside its module as it has private fields.");
            return new NoCodeGen(@struct.Type);
        }

        context.VarInfos.Add(
            _variableName,
            new VariableInfo(_variableName, @struct.Type, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag)
                .MarkInitialised(),
            _buildState);

        ICodeGen? spread = _spread?.Analyse(context, forStore);
        if(spread != null)
        {
            if (spread.Type(context) != @struct.Type)
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Spread initialiser must be of type '{@struct.Name}' but found '{spread.Type(context).DisplayString()}'.");
                return new NoCodeGen(@struct.Type);
            }

            if(!spread.IsAddressable())
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Spread initialiser must be addressable.");
                return new NoCodeGen(@struct.Type);
            }
        }

        List<StructField> expectedFields = @struct.Fields.ToList();
        var fieldInits = new List<FieldInit>();
        var defaultValues = new Dictionary<string, CompTimeValue>();

        foreach(var presentField in _fields)
        {
            if(!expectedFields.Any(x => x.Name == presentField.Name))
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Field '{presentField.Name}' does not exist on struct '{@struct.Name}'.");
            }
        }

        foreach (StructField expectedField in expectedFields)
        {
            FieldInitDescription[] providedFields = _fields.Where(x => x.Name == expectedField.Name).ToArray();
            if(providedFields.Length > 1)
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Duplicate '{expectedField.Name}' provided to struct initialiser for type '{@struct.Name}'.");
                continue;
            }

            FieldInitDescription? providedField = providedFields.FirstOrDefault();

            if(providedField != null)
            {
                var fieldInitCodeGen = providedField.Value.Analyse(context, false);
                TypeRef providedType = fieldInitCodeGen.Type(context);
                if (!providedType.ValidateMatches(expectedField.Type, false))
                {
                    _buildState.Add(
                        LogRepo.InvalidStructInit,
                        $"Expected '{providedField.Name}' to have type '{expectedField.Type.DisplayString()}' but found '{providedType.DisplayString()}'.");
                }

                fieldInits.Add(new FieldInit(providedField.Name, fieldInitCodeGen));
            }
            else if(spread != null)
            {
                // Spread fields will be handled by the spread initialiser
                continue;
            }
            else if(expectedField.HasDefaultValue())
            {
                defaultValues.Add(
                    expectedField.Name,
                    expectedField.GetDefaultValue(context, _buildState)
                        ?? throw new CompilerException("Default value exists but does not exist."));
                continue;
            }
            else
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Expected field '{expectedField.Name}' to be initialised for struct '{@struct.Name}' but it was not provided.");
                continue;
            }
        }

        return new StructInitCodeGen(@struct, fieldInits.ToArray(), spread, defaultValues, _variableName, _buildState);
    }
}
