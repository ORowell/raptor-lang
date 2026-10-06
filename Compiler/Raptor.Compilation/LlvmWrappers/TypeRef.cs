using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Manifests;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Utility;
using System.Text;

namespace Raptor.Compilation.LlvmWrappers;

public class TypeRef
{
    private readonly int _hash;
    private readonly TypeVariety _typeVariety;
    private readonly TypeRef? _dereferenceType;

    private readonly TypeFunctionDetails? _funcDetails;
    private readonly TypeArrayDetails? _arrayDetails;

    // These are shared between different instances of TypeRef when you do Mut/DeepImmutable, so can't clone them ever
    private readonly List<StructField> _structFields;
    private readonly LlvmTypeRefWrapper _llvm;

    private List<(string Name, TypeRef Type)>? _enumVariantTypes;
    private List<(string Name, int Value)>? _enumTagValues;

    private string? _displayString;
    private string? _diDisplayString;

    private TypeRef(
        string name,
        ModuleName module,
        TypeVariety typeVariety,
        TypeFunctionDetails? funcDetails,
        TypeArrayDetails? arrayDetails,
        TypeRef? dereferenceType,
        bool mut,
        List<StructField> structFields,
        LlvmTypeRefWrapper? llvm)
    {
        Name = name;
        FullName = GetFullName(name, module);

        ModuleName = module;
        _typeVariety = typeVariety;
        _funcDetails = funcDetails;
        _arrayDetails = arrayDetails;
        _dereferenceType = dereferenceType;
        Mut = mut;
        _structFields = structFields;
        _llvm = llvm ?? new LlvmTypeRefWrapper();

        _hash = FullName.GetStableHashCode();
    }

    public string Name { get; }

    public string FullName { get; }

    public ModuleName ModuleName { get; }

    public bool Mut { get; }

    public static TypeRef Primitive(string name, TypeVariety typeVariety)
    {
        return new TypeRef(name, ModuleName.Empty, typeVariety, null, null, null, false, new List<StructField>(), null);
    }

    private static string GetFullName(string name, ModuleName module)
    {
        return module.Name != string.Empty ? $"{module.Name}.{name}" : name;
    }

    public TypeArrayDetails? ArrayDetails()
    {
        return _arrayDetails;
    }

    public string DisplayString()
    {
        var sb = new StringBuilder();

        BuildDisplayString(sb, true);

        return (_displayString = sb.ToString());
    }

    private string DiDisplayString()
    {
        var sb = new StringBuilder();

        BuildDisplayString(sb, false);

        return (_diDisplayString = sb.ToString());
    }

    private void BuildDisplayString(StringBuilder sb, bool includeMut)
    {
        if (_dereferenceType != null)
        {
            _dereferenceType.BuildDisplayString(sb, includeMut);
        }
        else
        {
            sb.Append(Name);
        }

        if (Mut)
        {
            sb.Append(" mut");
        }

        if (IsPointer())
        {
            sb.Append("*");
        }

        if (IsSlice())
        {
            sb.Append("[]");
        }
    }

    public static bool operator ==(TypeRef? x, TypeRef? y)
    {
        if (x is null && y is null)
        {
            return true;
        }

        if (x is null || y is null)
        {
            return false;
        }

        if (x._hash != y._hash)
        {
            return false;
        }

        if (x._dereferenceType is null && y._dereferenceType is null)
        {
            return true;
        }

        if (x._dereferenceType is not null && y._dereferenceType is not null)
        {
            return x._dereferenceType == y._dereferenceType;
        }

        return false;
    }

    public static bool operator !=(TypeRef? left, TypeRef? right)
    {
        return !(left == right);
    }

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (ReferenceEquals(obj, null))
        {
            return false;
        }

        if (!(obj is TypeRef other))
        {
            return false;
        }

        return _hash == other._hash;
    }

    public override int GetHashCode()
    {
        return _hash;
    }

    public string GetRawName()
    {
        if (_dereferenceType == null)
        {
            return Name;
        }

        return _dereferenceType.GetRawName();
    }

    public ulong AbiSize(LlvmInfo llvmInfo)
    {
        if (_typeVariety == TypeVariety.Void || _typeVariety == TypeVariety.Function)
        {
            return 0;
        }

        return Llvm.AbiSizeOfType(Llvm.GetModuleDataLayout(llvmInfo.Module), ToLlvm(llvmInfo));
    }

    public bool ValidateMatches(TypeRef other, bool strictMatch)
    {
        TypeRef arg = this;
        TypeRef required = other;

        if (arg != required)
        {
            return false;
        }

        while (required.IsPointer() || required.IsSlice())
        {
            if (arg.DereferenceType() == null)
            {
                return false;
            }

            arg = arg.DereferenceType() ?? throw new CompilerException("Dereference type was null on arg pointer.");
            required = required.DereferenceType() ?? throw new CompilerException("Dereference type was null on required pointer.");

            if (arg != required)
            {
                return false;
            }

            if (required.Mut && !arg.Mut)
            {
                return false;
            }

            if (required.Mut != arg.Mut && strictMatch)
            {
                return false;
            }
        }

        return true;
    }

    public static TypeRef FuncType(TypeRef[] argTypes, TypeRef returnType, Primitives primitives)
    {
        return FuncType(argTypes, returnType, false, primitives);
    }

    public static TypeRef FuncType(TypeRef[] argTypes, TypeRef returnType, bool isVarArg, Primitives primitives)
    {
        var sb = new StringBuilder();
        sb.Append("fn<");
        sb.Append(returnType.DisplayString());

        if (argTypes.Length > 0)
        {
            sb.Append(", ");
        }

        for (int i = 0; i < argTypes.Length - 1; i++)
        {
            sb.Append($"{argTypes[i].DisplayString()}, ");
        }

        if (argTypes.Length > 0)
        {
            sb.Append(argTypes[argTypes.Length - 1].DisplayString());
        }

        if (isVarArg)
        {
            sb.Append(argTypes.Length > 0 ? ", ..." : "...");
        }

        sb.Append(">");

        string name = sb.ToString();
        string fullName = GetFullName(name, ModuleName.Empty);

        if (primitives.FuncTypes.TryGetValue(fullName.GetHashCode(), out TypeRef? existing))
        {
            return existing;
        }

        var result = new TypeRef(
            name,
            ModuleName.Empty,
            TypeVariety.Function,
            new TypeFunctionDetails(returnType, argTypes, isVarArg),
            null,
            null,
            false,
            new List<StructField>(),
            null);

        primitives.FuncTypes.Add(fullName.GetHashCode(), result);
        return result;
    }

    public static TypeRef Struct(string name, ModuleName moduleName)
    {
        return new TypeRef(
            name,
            moduleName,
            TypeVariety.Struct,
            null,
            null,
            null,
            false,
            new List<StructField>(),
            null);
    }

    public static unsafe TypeRef ImmediateAnonymousStruct(LlvmInfo llvmInfo, TypeRef[] elements, ModuleName moduleName)
    {
        LlvmTypeRef[] fieldTypes = elements.Select(x => x.ToLlvm(llvmInfo)).ToArray();

        fixed (LlvmTypeRef* fields = fieldTypes)
        {
            LlvmTypeRef result = Llvm.LlvmStructCreateAnonymous(llvmInfo.Context, fields, (uint)fieldTypes.Length);
            return new TypeRef(
                Guid.NewGuid().ToString(),
                new ModuleName(string.Empty),
                TypeVariety.Struct,
                null,
                null,
                null,
                false,
                new List<StructField>(),
                new LlvmTypeRefWrapper() { Llvm = result });
        }
    }

    public ValueRef CreatePhi(IrBuilder builder, string label)
    {
        return new ValueRef(builder.CreatePhi(ToLlvm(builder.LlvmInfo), label), this);
    }

    // Should only be called by ValueRef and TypeRef
    public unsafe LlvmTypeRef ToLlvm(LlvmInfo llvmInfo)
    {
        if (_llvm.Llvm != null)
        {
            return _llvm.Llvm.Value;
        }

        switch (_typeVariety)
        {
            case TypeVariety.Void:
                return (_llvm.Llvm = Llvm.VoidType(llvmInfo.Context)).Value;

            case TypeVariety.Bool:
                return (_llvm.Llvm = Llvm.Int1Type(llvmInfo.Context)).Value;

            case TypeVariety.I8:
                return (_llvm.Llvm = Llvm.Int8Type(llvmInfo.Context)).Value;

            case TypeVariety.I16:
                return (_llvm.Llvm = Llvm.Int16Type(llvmInfo.Context)).Value;

            case TypeVariety.I32:
                return (_llvm.Llvm = Llvm.Int32Type(llvmInfo.Context)).Value;

            case TypeVariety.I64:
                return (_llvm.Llvm = Llvm.Int64Type(llvmInfo.Context)).Value;

            case TypeVariety.F32:
                return (_llvm.Llvm = Llvm.Float32Type(llvmInfo.Context)).Value;

            case TypeVariety.F64:
                return (_llvm.Llvm = Llvm.Float64Type(llvmInfo.Context)).Value;

            case TypeVariety.Function:
                if (_funcDetails == null)
                {
                    throw new CompilerException("Function type did not have func details set.");
                }

                LlvmTypeRef returnType = _funcDetails.ReturnType.ToLlvm(llvmInfo);
                LlvmTypeRef[] args = _funcDetails.Args.Select(x => x.ToLlvm(llvmInfo)).ToArray();
                fixed (LlvmTypeRef* argsPtr = args)
                {
                    LlvmTypeRef result = Llvm.FunctionType(
                        _funcDetails.ReturnType.ToLlvm(llvmInfo),
                        argsPtr,
                        (uint)args.Length,
                        _funcDetails.IsVarArg);

                    return (_llvm.Llvm = result).Value;
                }

            case TypeVariety.Pointer:
                if (_dereferenceType == null)
                {
                    throw new CompilerException("Pointer type did not have its dereference type set.");
                }

                // LLVM treats all pointers as the same, so it doesn't matter what the underlying type used here is.
                // Doing this helps avoid issues where types containing pointers to themselves end up setting their fields too early
                return (_llvm.Llvm = Llvm.PointerType(llvmInfo.Primitives.Void.ToLlvm(llvmInfo), 0)).Value;

            case TypeVariety.Struct:
                LlvmTypeRef structType = Llvm.StructCreateNamed(llvmInfo.Context, Name.ToSbytes());
                _llvm.Llvm = structType;

                LlvmTypeRef[] fieldTypes = _structFields.Select(x => x.Type.ToLlvm(llvmInfo)).ToArray();

                fixed (LlvmTypeRef* fields = fieldTypes)
                {
                    Llvm.StructSetBody(structType, fields, (uint)fieldTypes.Length, false);
                }

                return structType;

            case TypeVariety.Slice:
                if (llvmInfo.Primitives.SliceType != null)
                {
                    return llvmInfo.Primitives.SliceType.Value;
                }

                llvmInfo.Primitives.SliceType = Llvm.StructCreateNamed(llvmInfo.Context, "__genericSlice[]".ToSbytes());
                LlvmTypeRef[] sliceFieldTypes = [llvmInfo.Primitives.I8.PointerType().ToLlvm(llvmInfo), llvmInfo.Primitives.I32.ToLlvm(llvmInfo)];

                fixed (LlvmTypeRef* fields = sliceFieldTypes)
                {
                    Llvm.StructSetBody(llvmInfo.Primitives.SliceType.Value, fields, (uint)sliceFieldTypes.Length, false);
                }

                return llvmInfo.Primitives.SliceType.Value;

            case TypeVariety.Array:
                if (_arrayDetails == null)
                {
                    throw new CompilerException("Array details not set");
                }

                return (_llvm.Llvm = Llvm.ArrayType(_arrayDetails.ElementType.ToLlvm(llvmInfo), (uint)_arrayDetails.Count)).Value;

            default:
                throw new CompilerException($"Unknown type variety: {_typeVariety}");
        }
    }

    public ValueRef DefaultValue(LlvmInfo llvmInfo)
    {
        return new ValueRef(Llvm.DefaultValue(ToLlvm(llvmInfo)), this);
    }

    public TypeRef ArrayType(int count)
    {
        return new TypeRef(
            Name + "[]",
            ModuleName,
            TypeVariety.Array,
            null,
            new TypeArrayDetails(this, count),
            null,
            false,
            new List<StructField>(),
            null);
    }

    public TypeRef PointerType()
    {
        return new TypeRef(
            Name + "*",
            ModuleName,
            TypeVariety.Pointer,
            _funcDetails,
            null,
            this,
            false,
            _structFields,
            null);
    }

    public TypeRef SliceType()
    {
        return new TypeRef(
            Name + "[]",
            ModuleName,
            TypeVariety.Slice,
            _funcDetails,
            null,
            this,
            false,
            _structFields,
            null);
    }

    public TypeRef Mutable()
    {
        return new TypeRef(
            Name,
            ModuleName,
            _typeVariety,
            _funcDetails,
            _arrayDetails,
            _dereferenceType,
            true,
            _structFields,
            _llvm);
    }

    public TypeRef Immutable()
    {
        return new TypeRef(
            Name,
            ModuleName,
            _typeVariety,
            _funcDetails,
            _arrayDetails,
            _dereferenceType,
            false,
            _structFields,
            _llvm);
    }

    public TypeRef? DereferenceType()
    {
        return _dereferenceType;
    }

    public TypeRef BaseType()
    {
        if (_dereferenceType == null)
        {
            return this;
        }

        return _dereferenceType.BaseType();
    }

    public ValueRef Alloca(IrBuilder builder, string name)
    {
        return new ValueRef(builder.CreateAlloca(ToLlvm(builder.LlvmInfo), name), PointerType());
    }

    public ValueRef ConstArrayZero(LlvmInfo llvmInfo)
    {
        return new ValueRef(Llvm.ConstArrayZero(ToLlvm(llvmInfo)), this);
    }

    public bool IsInt()
    {
        switch(_typeVariety)
        {
            case TypeVariety.I8:
            case TypeVariety.I16:
            case TypeVariety.I32:
            case TypeVariety.I64:
                return true;
            default:
                return false;
        }
    }

    public bool IsFloat()
    {
        return _typeVariety == TypeVariety.F32 || _typeVariety == TypeVariety.F64;
    }

    public bool IsVoid()
    {
        return _typeVariety == TypeVariety.Void;
    }

    public bool IsPrimitive()
    {
        return _typeVariety == TypeVariety.Bool || IsInt() || IsFloat();
    }

    public bool IsPointer()
    {
        return _typeVariety == TypeVariety.Pointer;
    }

    public bool IsSlice()
    {
        return _typeVariety == TypeVariety.Slice;
    }

    public bool IsFunction()
    {
        return _typeVariety == TypeVariety.Function;
    }

    public int PointerLevel()
    {
        int counter = 0;
        TypeRef? derefType = _dereferenceType;
        while (derefType != null)
        {
            counter++;
            derefType = derefType._dereferenceType;
        }

        return counter;
    }

    public void AddStructFields(StructField[] fields)
    {
        _structFields.AddRange(fields);
    }

    public void SetEnumVariantTypes(List<(string Name, TypeRef Type)> variantTypes)
    {
        _enumVariantTypes = variantTypes;
    }

    public void SetEnumTagValues(List<(string Name, int Value)> tagValues)
    {
        _enumTagValues = tagValues;
    }

    public unsafe void AddStructFieldsWithLlvmSet(StructField[] fields, LlvmInfo llvmInfo)
    {
        AddStructFields(fields);

        // If it's already been generated, then readd the fields. One example of this is enum variant padding
        if (_llvm.Llvm.HasValue)
        {
            LlvmTypeRef[] fieldTypes = _structFields.Select(x => x.Type.ToLlvm(llvmInfo)).ToArray();

            fixed (LlvmTypeRef* llvmFields = fieldTypes)
            {
                Llvm.StructSetBody(_llvm.Llvm.Value, llvmFields, (uint)fieldTypes.Length, false);
            }
        }
    }

    public void Serialise(ByteWriter writer)
    {
        writer.WriteString(ModuleName.Name);
        writer.WriteString(BaseName());
        writer.WriteInt(PtrLevel());

        bool isFunc = _typeVariety == TypeVariety.Function;
        bool isFuncPtr = BaseType()._typeVariety == TypeVariety.Function;

        writer.WriteBool(isFunc || isFuncPtr);
        if (isFunc || isFuncPtr)
        {
            if (_funcDetails == null)
            {
                throw new CompilerException("Type was a function but did not have function details.");
            }

            _funcDetails.ReturnType.Serialise(writer);

            writer.WriteInt(_funcDetails.Args.Length);
            foreach (TypeRef arg in _funcDetails.Args)
            {
                arg.Serialise(writer);
            }
        }

        bool isArray = BaseType()._typeVariety == TypeVariety.Array;
        writer.WriteBool(isArray);
        if (isArray)
        {
            if (_arrayDetails == null)
            {
                throw new CompilerException("Type was an array but did not have array details.");
            }

            _arrayDetails.ElementType.Serialise(writer);
            writer.WriteInt(_arrayDetails.Count);
        }

        WriteDerefTypeData(this, writer, IsSlice());
    }

    private static void WriteDerefTypeData(TypeRef type, ByteWriter writer, bool isSlice)
    {
        if (type._dereferenceType != null)
        {
            WriteDerefTypeData(type._dereferenceType, writer, type.IsSlice());
        }

        writer.WriteBool(type.Mut);
        writer.WriteBool(isSlice);
    }

    public static TypeRef Deserialise(ByteReader reader, Dictionary<string, TypeRef> typeLookup, Primitives primitives)
    {
        string moduleName = reader.ReadString();
        string baseName = reader.ReadString();
        int ptrLevel = reader.ReadInt();

        bool isFunction = reader.ReadBool();
        TypeFunctionDetails? funcDetails = null;
        if (isFunction)
        {
            TypeRef returnType = Deserialise(reader, typeLookup, primitives);
            var args = new List<TypeRef>();

            int argCount = reader.ReadInt();
            for (int i = 0; i < argCount; i++)
            {
                args.Add(Deserialise(reader, typeLookup, primitives));
            }

            // Non-extern varargs use slices, so only extern C vararg functions have isVarArg=true; these are never serialised to manifests
            funcDetails = new TypeFunctionDetails(returnType, args.ToArray(), false);
        }

        bool isArray = reader.ReadBool();
        TypeArrayDetails? arrayDetails = null;
        if (isArray)
        {
            TypeRef elementType = Deserialise(reader, typeLookup, primitives);
            int count = reader.ReadInt();

            arrayDetails = new TypeArrayDetails(elementType, count);
        }

        TypeRef result = DeserialiseBaseType(moduleName, baseName, typeLookup, funcDetails, arrayDetails, primitives);
        for (int i = 0; i < ptrLevel; i++)
        {
            bool subMut = reader.ReadBool();
            if (subMut)
            {
                result = result.Mutable();
            }

            bool isSlice = reader.ReadBool();
            result = isSlice ? result.SliceType() : result.PointerType();
        }

        bool mut = reader.ReadBool();
        reader.ReadBool();   // isSlice is discarded at the top level
        if (mut)
        {
            result = result.Mutable();
        }

        return result;
    }

    private static TypeRef DeserialiseBaseType(
        string moduleName,
        string baseName,
        Dictionary<string, TypeRef> typeLookup,
        TypeFunctionDetails? funcDetails,
        TypeArrayDetails? arrayDetails,
        Primitives primitives)
    {
        string fullName = moduleName != string.Empty ? $"{moduleName}.{baseName}" : baseName;

        switch (fullName)
        {
            case "void":
                return primitives.Void;
            case "i8":
                return primitives.I8;
            case "i16":
                return primitives.I16;
            case "i32":
                return primitives.I32;
            case "i64":
                return primitives.I64;
            case "bool":
                return primitives.Bool;
            case "f32":
                return primitives.F32;
            case "f64":
                return primitives.F64;
        }

        if (funcDetails != null)
        {
            return FuncType(funcDetails.Args, funcDetails.ReturnType, primitives);
        }

        if (arrayDetails != null)
        {
            return arrayDetails.ElementType.ArrayType(arrayDetails.Count);
        }

        return typeLookup[fullName];
    }

    private string BaseName()
    {
        if (_dereferenceType == null)
        {
            return Name;
        }

        return _dereferenceType.BaseName();
    }

    private int PtrLevel()
    {
        return PtrLevel(0);
    }

    private int PtrLevel(int level)
    {
        if (_dereferenceType == null)
        {
            return level;
        }

        return _dereferenceType.PtrLevel(level + 1);
    }

    public unsafe ValueRef Global(LlvmInfo llvmInfo, string name)
    {
        LlvmValueRef global = Llvm.AddGlobal(llvmInfo.Module, ToLlvm(llvmInfo), name.ToSbytes());
        return new ValueRef(global, PointerType().Mutable());
    }

    public TypeFunctionDetails GetFunctionDetails()
    {
        return _funcDetails ?? throw new CompilerException("Type is not a function type.");
    }

    public TypeFunctionDetails? TryGetFunctionDetails()
    {
        return _funcDetails;
    }

    public ValueRef Poison(LlvmInfo llvmInfo)
    {
        return new ValueRef(Llvm.GetPoison(ToLlvm(llvmInfo)), this);
    }

    public static TypeRef Anonymous(LlvmValueRef llvm)
    {
        return new TypeRef(
            Guid.NewGuid().ToString(),
            new ModuleName(string.Empty),
            TypeVariety.Struct,
            null,
            null,
            null,
            false,
            new List<StructField>(),
            new LlvmTypeRefWrapper() { Llvm = Llvm.GetConstantType(llvm) });
    }

    public LlvmMetadataRef? GetDiType(IrBuilder builder, LlvmMetadataRef? scope)
    {
        if(!builder.DebugSymbols)
        {
            return null;
        }

        LlvmTypeRef llvm = ToLlvm(builder.LlvmInfo);
        if (builder.LlvmInfo.Primitives.DiTypes.TryGetValue(llvm, out LlvmMetadataRef? existing))
        {
            return existing;
        }

        if (_dereferenceType != null)
        {
            return builder.DIPointerType(_dereferenceType.GetDiType(builder, scope), DiDisplayString());
        }

        switch(_typeVariety)
        {
            case TypeVariety.Bool:
                return builder.BoolType;
            case TypeVariety.I8:
                return builder.I8Type;
            case TypeVariety.I16:
                return builder.I16Type;
            case TypeVariety.I32:
                return builder.I32Type;
            case TypeVariety.I64:
                return builder.I64Type;
            case TypeVariety.F32:
                return builder.F32Type;
            case TypeVariety.F64:
                return builder.F64Type;
        }

        // Register a forward declaration for this type *before* computing its fields, and put it in the
        // cache immediately. A struct can contain itself indirectly as a pointer (e.g. a linked-list node
        // pointing at another node of the same type) - without this, resolving such a field's DI type
        // would recurse right back into this method before it's finished (and before it's in the
        // DiTypes cache), causing unbounded recursion and a stack overflow. Any such recursive reference
        // instead picks up the forward declaration below, which is swapped out for the real type - via
        // ResolveDiForwardDeclaration - once it has finished being built.
        LlvmMetadataRef? forwardDeclaration = builder.CreateDiForwardDeclaration(DiDisplayString(), CodeLocation.None);
        if (forwardDeclaration != null)
        {
            builder.LlvmInfo.Primitives.DiTypes[llvm] = forwardDeclaration;
        }

        var debugFields = new List<LlvmMetadataRef>();
        LlvmDataLayoutRef dataLayout = Llvm.GetModuleDataLayout(builder.LlvmInfo.Module);
        uint index = 0;
        foreach (StructField field in _structFields)
        {
            // This is a synthetic implementation-detail field only ever added to the LLVM type (to pad
            // enum variants out to the size of the largest variant) and has no meaningful debug representation.
            if (field.Name == "@@padding")
            {
                index++;
                continue;
            }

            LlvmMetadataRef? baseDiType = field.Name switch
            {
                "!!inbuilt_enum_value" when _enumTagValues is { Count: > 0 } tagValues => GetEnumTagDiType(builder, tagValues),
                "@@data" when _enumVariantTypes is { Count: > 0 } variants => GetEnumDataDiType(builder, scope, variants),
                _ => field.Type.GetDiType(builder, scope),
            };
            if (baseDiType == null)
            {
                index++;
                continue;
            }

            uint size = (uint)Llvm.DiTypeGetSizeInBits(baseDiType.Value);
            uint offset = (uint)Llvm.OffsetOfElementInBits(dataLayout, llvm, index);
            LlvmMetadataRef? memberType = builder.CreateDiMemberType(scope, field.Name, CodeLocation.None, size, offset, baseDiType.Value);

            if (memberType != null)
            {
                debugFields.Add(memberType.Value);
            }

            index++;
        }

        var result = builder.CreateDiStruct(DiDisplayString(), CodeLocation.None, 0, debugFields.ToArray());

        if (forwardDeclaration != null && result != null)
        {
            builder.ResolveDiForwardDeclaration(forwardDeclaration.Value, result.Value);
        }

        builder.LlvmInfo.Primitives.DiTypes[llvm] = result;
        return result;
    }

    private LlvmMetadataRef? GetEnumDataDiType(IrBuilder builder, LlvmMetadataRef? scope, List<(string Name, TypeRef Type)> variants)
    {
        var unionFields = new List<LlvmMetadataRef>();
        uint largestSize = 0;
        foreach ((string variantName, TypeRef variantType) in variants)
        {
            LlvmMetadataRef? variantDiType = variantType.GetDiType(builder, scope);
            if (variantDiType == null)
            {
                continue;
            }

            uint size = (uint)Llvm.DiTypeGetSizeInBits(variantDiType.Value);
            largestSize = Math.Max(largestSize, size);

            LlvmMetadataRef? memberType = builder.CreateDiMemberType(scope, variantName, CodeLocation.None, size, 0, variantDiType.Value);
            if (memberType != null)
            {
                unionFields.Add(memberType.Value);
            }
        }

        if (unionFields.Count == 0)
        {
            return null;
        }

        return builder.CreateDiUnion($"{DiDisplayString()}$$Data", CodeLocation.None, largestSize, unionFields.ToArray());
    }

    private LlvmMetadataRef? GetEnumTagDiType(IrBuilder builder, List<(string Name, int Value)> tagValues)
    {
        var enumerators = new List<LlvmMetadataRef>();
        foreach ((string name, int value) in tagValues)
        {
            LlvmMetadataRef? enumerator = builder.CreateDiEnumerator(name, value);
            if (enumerator != null)
            {
                enumerators.Add(enumerator.Value);
            }
        }

        if (enumerators.Count == 0)
        {
            return builder.I32Type;
        }

        return builder.CreateDiEnumerationType($"{DiDisplayString()}$$Tag", CodeLocation.None, 32, builder.I32Type, enumerators.ToArray());
    }
}
