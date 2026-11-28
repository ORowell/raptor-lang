using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class StructExpr : ITopLevelExpr
{
    private readonly string _name;
    private readonly StructFieldDescription[] _fields;
    private readonly AccessModifier _access;

    private readonly FunctionExpr[] _operatorOverloads;

    private readonly BuildState _buildState;
    private readonly bool _forGenericAnalysis;
    private readonly string _sourcePackage;
    private readonly bool _mayNeedFinishing;

    private TypeRef? _typeRef;

    public StructExpr(
        string name,
        StructFieldDescription[] fields,
        AccessModifier access,
        BuildState buildState,
        FunctionExpr[] operatorOverloads,
        bool forGenericAnalysis,
        string sourcePackage,
        bool mayNeedFinishing)
    {
        _name = name;
        _fields = fields;
        _access = access;
        _buildState = buildState;
        _operatorOverloads = operatorOverloads;
        _forGenericAnalysis = forGenericAnalysis;
        _sourcePackage = sourcePackage;
        _mayNeedFinishing = mayNeedFinishing;
    }

    public void RegisterTypes(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        _typeRef = TypeRef.Struct(_name, moduleContext.ModuleName());
        moduleContext.RegisterStruct(
            _name,
            _typeRef,
            _access,
            _buildState,
            StructType.Struct,
            _forGenericAnalysis,
            true,
            false,
            _sourcePackage,
            _mayNeedFinishing ? new PartiallyGeneratedGenericType(this, moduleContext, genericLookup, _buildState) : null);
    }

    public void ProcessDefinitions(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        if(_typeRef == null)
        {
            throw new CompilerException("Struct never generated its type reference.");
        }

        StructField[] fields = _fields.Select(x => x.ToStructField(moduleContext, genericLookup)).ToArray();

        var fieldNames = new HashSet<string>();
        foreach (StructField field in fields)
        {
            if(fieldNames.Contains(field.Name))
            {
                _buildState.Add(LogRepo.InvalidField, $"'{_name}' contains duplicate field names: '{field.Name}'.");
                continue;
            }

            fieldNames.Add(field.Name);
        }

        moduleContext.AddStructFields(_name, fields);
        _typeRef.AddStructFields(fields);

        foreach(FunctionExpr operatorOverload in _operatorOverloads)
        {
            operatorOverload.ProcessDefinitions(moduleContext, genericLookup);
        }
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.TopLevel, _buildState))
        {
            return new NoCodeGen(context.Primitives.Void);
        }

        if (_typeRef == null)
        {
            throw new CompilerException("Type ref unknown for struct during analysis stage.");
        }

        Struct s = context.ModuleContext.GetStruct(_typeRef)
            ?? throw new CompilerException("Struct not registered correctly");

        foreach(StructField field in s.Fields)
        {
            DataTypeHelper.ValidateStoredData(
                _name,
                _typeRef,
                _access == AccessModifier.Export,
                field.Name,
                field.Type,
                field.Access,
                _buildState,
                context.ModuleContext,
                StructType.Struct);
        }

        var operatorOverloads = new List<ICodeGen>();
        foreach (FunctionExpr operatorOverload in _operatorOverloads)
        {
            operatorOverloads.Add(operatorOverload.Analyse(context, false));
        }

        s.AnalyseFieldDefaultValues(context, _buildState);

        return new StructCodeGen(s.Type, operatorOverloads.ToArray(), _buildState);
    }
}
