using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;
using System.Diagnostics;

namespace Raptor.Compilation.Modules;

[DebuggerDisplay("Name = {Name}; MangledName = {MangledName}")]
public class Function : IFunction
{
    private ValueRef? _llvmFunc;

    public Function(
        string name,
        ModuleName moduleName,
        string mangledName,
        TypeRef returnType,
        FunctionArgument[] args,
        OptionalFunctionArgument[] optionalArgs,
        AccessModifier access,
        ExternSource externSource,
        bool @unsafe,
        bool isVarargs,
        bool forGenericAnalysis,
        string sourcePackage,
        Primitives primitives,
        CodeLocation location)
    {
        ModuleName = moduleName;
        MangledName = mangledName;

        Name = name;
        ReturnType = returnType;
        Args = args;
        OptionalArgs = optionalArgs;
        Access = access;
        ExternSource = externSource;
        Type = TypeRef.FuncType(args.Select(x => x.Type).ToArray(), returnType, isVarargs && externSource == ExternSource.C, primitives);
        Unsafe = @unsafe;
        IsVarargs = isVarargs;
        ForGenericAnalysis = forGenericAnalysis;
        SourcePackage = sourcePackage;
        Location = location;
    }

    public string Name { get; }

    public string MangledName { get; }

    public ModuleName ModuleName { get; }

    public TypeRef ReturnType { get; }

    public FunctionArgument[] Args { get; }

    public OptionalFunctionArgument[] OptionalArgs { get; }

    public AccessModifier Access { get; }

    public bool Export => Access == AccessModifier.Export;

    public ExternSource ExternSource { get; }

    public TypeRef Type { get; }

    public bool Unsafe { get; }

    public bool IsVarargs { get; }

    public bool ForGenericAnalysis { get; }

    public bool FromLibrary => ExternSource != ExternSource.None || Name == BaseModule.SliceFromPtrFuncName || Name == BaseModule.SliceLengthFuncName;

    public string SourcePackage { get; }

    public CodeLocation Location { get; }

    FunctionArgument[]? IFunction.Args(ModuleContext moduleContext, GenericArgument[]? genericArgs)
    {
        return Args;
    }

    OptionalFunctionArgument[]? IFunction.OptionalArgs(ModuleContext moduleContext, GenericArgument[]? genericArgs)
    {
        return OptionalArgs;
    }

    public ValueRef ToLlvm(LlvmInfo llvmInfo)
    {
        if(_llvmFunc != null)
        {
            return _llvmFunc;
        }

        var args = Args.Select(x => x.Type);
        var optionalArgs = OptionalArgs.Select(x => x.Type);

        return _llvmFunc = ValueRef.AddFunction(
            llvmInfo,
            MangledName,
            ReturnType,
            args.Concat(optionalArgs).ToArray(),
            ModuleName,
            ExternSource,
            Export,
            IsVarargs && ExternSource == ExternSource.C,
            llvmInfo.Primitives);
    }

    public ValueRef Call(IrBuilder builder, ValueRef[] args)
    {
        ValueRef llvm = ToLlvm(builder.LlvmInfo);
        return llvm.Call(builder, args, ReturnType);
    }

    public void Serialise(ByteWriter writer)
    {
        writer.WriteString(Name);
        writer.WriteString(SourcePackage);

        ReturnType.Serialise(writer);

        writer.WriteInt(Args.Length);
        foreach(FunctionArgument arg in Args)
        {
            arg.Serialise(writer);
        }

        writer.WriteInt(OptionalArgs.Length);
        foreach(OptionalFunctionArgument arg in OptionalArgs)
        {
            arg.Type.Serialise(writer);
            writer.WriteString(arg.Name);
        }

        writer.WriteBool(Unsafe);
        writer.WriteBool(IsVarargs);

        writer.WriteInt((int)Access);
    }

    public static Function Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        ModuleName moduleName,
        Primitives primitives)
    {
        string name = reader.ReadString();
        string sourcePackage = reader.ReadString();
        TypeRef returnType = TypeRef.Deserialise(reader, typeLookup, primitives);

        int argsLength = reader.ReadInt();
        var args = new List<FunctionArgument>();
        for (int i = 0; i < argsLength; i++)
        {
            args.Add(FunctionArgument.Deserialise(reader, typeLookup, primitives));
        }

        int optionalArgsLength = reader.ReadInt();
        var optionalArgs = new List<OptionalFunctionArgument>();
        for (int i = 0; i < optionalArgsLength; i++)
        {
            optionalArgs.Add(OptionalFunctionArgument.Deserialise(reader, typeLookup, primitives));
        }

        bool @unsafe = reader.ReadBool();
        bool isVarargs = reader.ReadBool();

        var access = (AccessModifier)reader.ReadInt();

        return new Function(
            name,
            moduleName,
            string.Empty,
            returnType,
            args.ToArray(),
            optionalArgs.ToArray(),
            access,
            ExternSource.Raptor,
            @unsafe,
            isVarargs,
            false,
            sourcePackage,
            primitives,
            CodeLocation.None);
    }
}
