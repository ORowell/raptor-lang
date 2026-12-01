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
    private CompTimeAnalysisState _defaultValue;

    public OptionalFunctionArgument(string name, TypeRef type, IExpr defaultValue)
    {
        Name = name;
        Type = type;
        _defaultValue = new NotAnalysed(defaultValue);
    }

    public OptionalFunctionArgument(string name, TypeRef type, CompTimeValue defaultValue)
    {
        Name = name;
        Type = type;
        _defaultValue = new Analysed(defaultValue, true);
    }

    public string Name { get; }

    public TypeRef Type { get; }

    public CompTimeValue GetDefaultValue(AnalysisContext context, BuildState buildState)
    {
        switch (_defaultValue)
        {
            case NotAnalysed notAnalysed:
                return Analyse(context, notAnalysed.Init, buildState);
            case Analysing:
                buildState.Add(LogRepo.InvalidGlobalVariable, $"Global variable '{Name}' has a circular dependency.");
                return new CompTimeValue(false, context.Primitives.Bool);
            case Analysed analysed:
                return analysed.Value;
            default:
                throw new CompilerException("Unknown analysed state.");
        }
    }

    private CompTimeValue Analyse(AnalysisContext context, IExpr expr, BuildState buildState)
    {
        _defaultValue = new Analysing();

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
            _defaultValue = new Analysed(compTimeValue, false);
            return compTimeValue;
        }

        buildState.Add(LogRepo.InvalidFunctionParameter, $"Default value for '{Name}' must be a compile-time constant.");

        var fakeResult = new CompTimeValue(false, context.Primitives.Bool);
        _defaultValue = new Analysed(fakeResult, false);
        return fakeResult;
    }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        writer.WriteString(Name);
        Type.Serialise(writer);

        switch (_defaultValue)
        {
            case NotAnalysed notAnalysed:
                throw new CompilerException("Cannot serialise a field that has not been analysed.");
            case Analysing:
                throw new CompilerException("Cannot serialise a field that is currently being analysed.");
            case Analysed analysed:
                analysed.Value.Serialise(writer, primitives);
                break;
        }
    }

    public static OptionalFunctionArgument Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Primitives primitives)
    {
        string name = reader.ReadString();
        TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);

        CompTimeValue defaultValue = CompTimeValue.Deserialise(reader, typeLookup, primitives);

        return new OptionalFunctionArgument(name, type, defaultValue);
    }
}
