using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Modules;

public class FunctionArgument
{
    private CompTimeAnalysisState? _defaultValue;

    public FunctionArgument(string name, TypeRef type, IExpr? defaultValue)
    {
        Name = name;
        Type = type;

        if (defaultValue != null)
        {
            _defaultValue = new NotAnalysed(defaultValue);
        }
        else
        {
            _defaultValue = null;
        }
    }

    public FunctionArgument(string name, TypeRef type, CompTimeValue? defaultValue)
    {
        Name = name;
        Type = type;

        if (defaultValue != null)
        {
            _defaultValue = new Analysed(defaultValue, true);
        }
        else
        {
            _defaultValue = null;
        }
    }

    public string Name { get; }

    public TypeRef Type { get; }

    public bool HasDefaultValue() => _defaultValue != null;

    // TODO: This is just an exact copy of the one in StructField, which is a near exact copy of the one in GlobalVariable.
    public CompTimeValue? GetDefaultValue(AnalysisContext context, BuildState buildState)
    {
        if (_defaultValue == null)
        {
            return null;
        }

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
                LogRepo.InvalidStructMember,
                $"Struct field '{Name}' expects '{Type.DisplayString()}' but is declared as type '{value.Type(context).DisplayString()}'.");
        }

        CompTimeValue? compTimeValue = value.AsCompTimeValue(context);
        if (compTimeValue != null)
        {
            _defaultValue = new Analysed(compTimeValue, false);
            return compTimeValue;
        }

        buildState.Add(LogRepo.InvalidStructMember, $"Default value for '{Name}' must be a compile-time constant.");

        var fakeResult = new CompTimeValue(false, context.Primitives.Bool);
        _defaultValue = new Analysed(fakeResult, false);
        return fakeResult;
    }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        writer.WriteString(Name);
        Type.Serialise(writer);


        writer.WriteBool(_defaultValue != null);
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

    public static FunctionArgument Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Primitives primitives)
    {
        string name = reader.ReadString();
        TypeRef type = TypeRef.Deserialise(reader, typeLookup, primitives);

        bool hasDefaultValue = reader.ReadBool();
        CompTimeValue? defaultValue = hasDefaultValue
            ? CompTimeValue.Deserialise(reader, typeLookup, primitives)
            : null;

        return new FunctionArgument(name, type, defaultValue);
    }
}
