using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.CodeGen.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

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

        var expectedFields = @struct.Fields.ToList();
        var presentFields = new HashSet<string>();

        var fieldInits = new List<FieldInit>();
        foreach (FieldInitDescription fieldInit in _fields)
        {
            ICodeGen fieldInitCodeGen = fieldInit.Value.Analyse(context, false);

            StructField? expectedField = expectedFields.FirstOrDefault(x => x.Name == fieldInit.Name);
            if (expectedField == null)
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Unknown field '{fieldInit.Name}' provided to struct initialiser for type '{@struct.Name}'.");
                continue;
            }

            if(presentFields.Contains(fieldInit.Name))
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Duplicate '{fieldInit.Name}' provided to struct initialiser for type '{@struct.Name}'.");
                continue;
            }

            TypeRef providedType = fieldInitCodeGen.Type(context);
            if (!providedType.ValidateMatches(expectedField.Type, false))
            {
                _buildState.Add(
                    LogRepo.InvalidStructInit,
                    $"Expected '{fieldInit.Name}' to have type '{expectedField.Type.DisplayString()}' but found '{providedType.DisplayString()}'.");
            }

            presentFields.Add(fieldInit.Name);
            fieldInits.Add(new FieldInit(fieldInit.Name, fieldInitCodeGen));
        }

        if (expectedFields.Count != _fields.Length && spread == null)
        {
            _buildState.Add(
                LogRepo.InvalidStructInit,
                $"Expected {expectedFields.Count} fields to initialise {@struct.Name} but found {_fields.Length}.");
        }

        return new StructInitCodeGen(@struct, fieldInits.ToArray(), spread, _variableName, _buildState);
    }
}
