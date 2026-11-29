using Raptor.Compilation.Ast;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Manifests;
using System.Diagnostics;

namespace Raptor.Compilation.Modules;

[DebuggerDisplay("Name = {Name}")]
public class Struct
{
    private ulong? _size;
    private bool _calculatingSize;

    private readonly Module _module;

    public Struct(
        string name,
        TypeRef type,
        AccessModifier access,
        Module module,
        StructType structType,
        bool generatedGenericAnalysisType,
        bool canBeInitialised,
        bool fromLibrary,
        string sourcePackage,
        PartiallyGeneratedGenericType? finishGeneration)
    {
        Name = name;
        Fields = new StructField[0];
        Type = type;
        Access = access;
        _module = module;
        EnumItems = new Dictionary<string, EnumVariant>();
        StructType = structType;
        GeneratedGenericAnalysisType = generatedGenericAnalysisType;
        CanBeInitialised = canBeInitialised;
        FromLibrary = fromLibrary;
        SourcePackage = sourcePackage;
        FinishGeneration = finishGeneration;
    }

    public string Name { get; }

    public TypeRef Type { get; }

    public StructField[] Fields { get; private set; }

    public AccessModifier Access { get; }

    public bool Export => Access == AccessModifier.Export;

    public Dictionary<string, EnumVariant> EnumItems { get; private set; }

    public StructType StructType { get; }

    public bool GeneratedGenericAnalysisType { get; }

    public bool CanBeInitialised { get; }

    public bool FromLibrary { get; }

    public string SourcePackage { get; }

    public ulong Size => _size ?? throw new CompilerException("Tried to access type size before it was set");

    public PartiallyGeneratedGenericType? FinishGeneration { get; set; }

    public void AnalyseFieldDefaultValues(AnalysisContext context, BuildState buildState)
    {
        foreach (StructField field in Fields)
        {
            field?.GetDefaultValue(context, buildState);
        }
    }

    public bool IsArray()
    {
        return Name.StartsWith("internal-array-");
    }

    public ModuleName ModuleName()
    {
        return _module.Name;
    }

    public void AddFields(StructField[] fields)
    {
        Fields = fields;
    }

    public void AddEnumItems(Dictionary<string, EnumVariant> enumItems)
    {
        EnumItems = enumItems;
    }

    public (StructField, uint)? GetField(string name)
    {
        for (uint i = 0; i < Fields.Length; i++)
        {
            if (Fields[i].Name == name)
            {
                return (Fields[i], i);
            }
        }

        return null;
    }

    public void FinaliseTypeSize(
        LlvmInfo llvmInfo,
        BuildState buildState,
        Dictionary<TypeRef, Struct> allTypes,
        ModuleRegistry moduleRegistry)
    {
        if (_size != null)
        {
            return;
        }

        if (_calculatingSize)
        {
            buildState.Add(LogRepo.TypeContainsItself, $"A type can not contain itself: '{Name}'");
            _size = 0;
            return;
        }

        _calculatingSize = true;

        List<(string Name, Struct Struct)>? enumVariantStructs = null;
        if (StructType == StructType.Enum)
        {
            enumVariantStructs = new List<(string Name, Struct Struct)>();
            var enumTagValues = new List<(string Name, int Value)>();
            foreach (KeyValuePair<string, EnumVariant> pair in EnumItems)
            {
                string className = GetVariantTypeName(Name, pair.Key);
                Struct? variantStruct = _module.GetStruct(className, null, new ModuleContext(
                    _module,
                    moduleRegistry,
                    new ConstraintProvider()));
                if (variantStruct == null)
                {
                    continue;
                }

                enumVariantStructs.Add((pair.Key, variantStruct));
                enumTagValues.Add((pair.Key, pair.Value.Value));
            }

            // Set this regardless of FromLibrary, as the debug info for a type only needs its variants' TypeRefs
            // (which are always available), and doesn't depend on the size/padding calculations below.
            if (enumVariantStructs.Count > 0)
            {
                Type.SetEnumVariantTypes(enumVariantStructs.Select(x => (x.Name, x.Struct.Type)).ToList());
                Type.SetEnumTagValues(enumTagValues);
            }
        }

        if (!FromLibrary)
        {
            if (StructType == StructType.Enum)
            {
                Struct? largestVariant = null;
                foreach ((string _, Struct variantStruct) in enumVariantStructs!)
                {
                    variantStruct.FinaliseTypeSize(llvmInfo, buildState, allTypes, moduleRegistry);

                    if (largestVariant == null || variantStruct._size > largestVariant._size)
                    {
                        largestVariant = variantStruct;
                    }
                }

                if (largestVariant != null)
                {
                    ulong largestVariantSize = largestVariant.Size;
                    var newStructField = new StructField(
                        "@@data",
                        llvmInfo.Primitives.I64.ArrayType((int)(largestVariantSize / 8) + (int)(largestVariantSize % 8 == 0 ? 0 : 1)),
                        AccessModifier.Public,
                        (IExpr?)null);
                    AddFields([.. Fields, newStructField]);
                    Type.AddStructFields([newStructField]);

                    foreach ((string _, Struct variantStruct) in enumVariantStructs!)
                    {
                        var paddingField = new StructField(
                            "@@padding",
                            llvmInfo.Primitives.I64.ArrayType((int)((largestVariantSize - variantStruct.Size) / 8)),
                            AccessModifier.Public,
                            (IExpr?)null);

                        // Only add to LLVM struct, as adding to the Struct would cause issues with extracts and libraries
                        variantStruct.Type.AddStructFieldsWithLlvmSet([paddingField], llvmInfo);
                    }
                }
            }
            else if (StructType == StructType.Struct)
            {
                foreach (StructField field in Fields)
                {
                    if (!allTypes.TryGetValue(field.Type, out Struct? s))
                    {
                        continue;
                    }

                    s.FinaliseTypeSize(llvmInfo, buildState, allTypes, moduleRegistry);
                    if (s._size == null)
                    {
                        throw new CompilerException("Class size was null after the type was finalised.");
                    }
                }
            }
        }

        _size = Type.AbiSize(llvmInfo);
        _calculatingSize = false;
    }

    public void Serialise(ByteWriter writer, Primitives primitives)
    {
        writer.WriteString(Name);
        writer.WriteInt((int)StructType);
        writer.WriteString(SourcePackage);
        writer.WriteInt((int)Access);

        writer.WriteInt(Fields.Length);
        foreach (StructField field in Fields)
        {
            field.Serialise(writer, primitives);
        }

        writer.WriteInt(EnumItems.Count);
        foreach(KeyValuePair<string, EnumVariant> pair in EnumItems)
        {
            writer.WriteString(pair.Key);
            pair.Value.Serialise(writer, primitives);
        }
    }

    public static Struct Deserialise(
        ByteReader reader,
        Dictionary<string, TypeRef> typeLookup,
        Module module,
        Primitives primitives)
    {
        string name = reader.ReadString();
        var structType = (StructType)reader.ReadInt();
        string sourcePackage = reader.ReadString();
        var access = (AccessModifier)reader.ReadInt();

        int fieldCount = reader.ReadInt();
        var fields = new List<StructField>();
        for (int i = 0; i < fieldCount; i++)
        {
            fields.Add(StructField.Deserialise(reader, typeLookup, primitives));
        }

        int enumItemCount = reader.ReadInt();
        var enumVariants = new Dictionary<string, EnumVariant>();
        for(int i = 0; i < enumItemCount; i++)
        {
            string variantName = reader.ReadString();
            EnumVariant variant = EnumVariant.Deserialise(reader, typeLookup, primitives);

            enumVariants.Add(variantName, variant);
        }

        string fullName = module.Name.Name != string.Empty ? $"{module.Name.Name}.{name}" : name;
        TypeRef typeRef = typeLookup[fullName];

        var result = new Struct(
            name,
            typeRef,
            access,
            module,
            structType,
            false,
            true,
            true,
            sourcePackage,
            null);

        result.AddFields(fields.ToArray());
        result.AddEnumItems(enumVariants);

        return result;
    }

    // TODO: this probably needs reformatting to be more inline with the current name mangling scheme
    public static string GetVariantTypeName(string enumName, string variantName)
    {
        return $"{enumName}@@{variantName}";
    }
}
