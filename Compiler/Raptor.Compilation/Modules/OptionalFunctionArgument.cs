using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Modules;

public record OptionalFunctionArgumentDescription(string Name, TypeDescription Type, IExpr DefaultValue)
{
    public OptionalFunctionArgument ToOptionalFunctionArgument(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        return new OptionalFunctionArgument(Name, Type.ToType(moduleContext, genericLookup), DefaultValue);
    }
}

public class OptionalFunctionArgument
{
    private const int CompTimeValueSerialisation = 0;
    private const int ContextAccessFieldSerialisation = 1;

    private OptionalParameterAnalysisState _defaultValue;

    public OptionalFunctionArgument(string name, TypeRef type, IExpr defaultValue)
    {
        Name = name;
        Type = type;
        _defaultValue = new NotAnalysed(defaultValue);
    }

    private OptionalFunctionArgument(string name, TypeRef type, AnalysedOptionalParameterType defaultValue)
    {
        Name = name;
        Type = type;
        _defaultValue = defaultValue;
    }

    public string Name { get; }

    public TypeRef Type { get; }

    public AnalysedOptionalParameterType GetDefaultValue(AnalysisContext context, BuildState buildState)
    {
        switch (_defaultValue)
        {
            case NotAnalysed notAnalysed:
                return Analyse(context, notAnalysed.Init, buildState);
            case Analysing:
                buildState.Add(LogRepo.InvalidFunctionParameter, $"Function parameter '{Name}' has a circular dependency.");
                return new CompTimeValue(false, context.Primitives.Bool);
            case AnalysedOptionalParameterType analysed:
                return analysed;
            default:
                throw new CompilerException("Unknown analysed state.");
        }
    }

    private AnalysedOptionalParameterType Analyse(AnalysisContext context, IExpr expr, BuildState buildState)
    {
        _defaultValue = new Analysing();

        string? contextAccessField = GetContextAccessField(expr);
        if(contextAccessField != null)
        {
            TypeRef contextPtrType = context.ModuleContext.BaseModule().MutContextPtr();
            TypeRef contextType = contextPtrType.DereferenceType() ?? throw new CompilerException("Context pointer isn't a pointer");

            Struct contextStruct = context.ModuleContext.BaseModule().GetStruct(contextType)
                ?? throw new CompilerException("Context struct does not exist.");

            (StructField, uint)? field = contextStruct.GetField(contextAccessField);
            if(field == null)
            {
                buildState.Add(LogRepo.InvalidFunctionParameter, $"Context does not have a field named '{contextAccessField}'.");
                return new CompTimeValue(false, context.Primitives.Bool);
            }

            _defaultValue = new AnalysedOptionalParameterType(contextAccessField);
            return contextAccessField;
        }

        ICodeGen value = expr.Analyse(context, false);
        if (value.Type(context) != Type)
        {
            buildState.Add(
                LogRepo.InvalidFunctionParameter,
                $"Parameter '{Name}' expects '{Type.DisplayString()}' but is declared as type '{value.Type(context).DisplayString()}'.");
        }

        CompTimeValue? compTimeValue = value.AsCompTimeValue(context);
        if (compTimeValue != null)
        {
            _defaultValue = new AnalysedOptionalParameterType(compTimeValue);
            return compTimeValue;
        }

        buildState.Add(LogRepo.InvalidFunctionParameter, $"Default value for '{Name}' must be a compile-time constant.");

        var fakeResult = new CompTimeValue(false, context.Primitives.Bool);
        _defaultValue = new AnalysedOptionalParameterType(fakeResult);
        return fakeResult;
    }

    private string? GetContextAccessField(IExpr expr)
    {
        if(expr is not StructAccessExpr structAccess)
        {
            return null;
        }

        return structAccess.GetContextAccessField();
    }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        writer.WriteString(Name);
        Type.Serialise(writer);

        if(_defaultValue is not AnalysedOptionalParameterType analysed)
        {
            throw new CompilerException("Cannot serialise a field that has not been analysed.");
        }

        switch (analysed)
        {
            case CompTimeValue compTimeValue:
                writer.WriteInt(CompTimeValueSerialisation);
                compTimeValue.Serialise(writer, primitives);
                break;

            case string contextField:
                writer.WriteInt(ContextAccessFieldSerialisation);
                writer.WriteString(contextField);
                break;

            default:
                throw new CompilerException("Unsupported analysed value.");
        }
    }

    public static OptionalFunctionArgument Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Primitives primitives)
    {
        string name = reader.ReadString();
        TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);

        int serialisationType = reader.ReadInt();

        AnalysedOptionalParameterType defaultValue = serialisationType switch
        {
            CompTimeValueSerialisation => CompTimeValue.Deserialise(reader, typeLookup, primitives),
            ContextAccessFieldSerialisation => reader.ReadString(),
            _ => throw new CompilerException($"Unknown serialisation type: {serialisationType}")
        };

        return new OptionalFunctionArgument(name, type, defaultValue);
    }
}
