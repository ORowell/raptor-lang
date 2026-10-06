using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation;

public class ReflectionRepo
{
    private readonly Dictionary<TypeRef, ValueRef> _reflectionPointers = new();

    // RaptorType*
    private readonly Dictionary<TypeRef, IntPtr> _analysisTypes = new();

    // TypedFunction*
    private readonly Dictionary<Function, IntPtr> _analysisFunctions = new();

    public unsafe TypedFunction* GetAnalysisFunction(
        Function func,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo,
        BuildState buildState)
    {
        if (_analysisFunctions.TryGetValue(func, out IntPtr ptr))
        {
            return (TypedFunction*)ptr;
        }

        TypedFunction* result = allocator.Alloc<TypedFunction>();
        _analysisFunctions.Add(func, (IntPtr)result);

        TypedFunctionArgument* argsPtr = allocator.Alloc<TypedFunctionArgument>(func.Args.Length);
        for (int i = 0; i < func.Args.Length; i++)
        {
            argsPtr[i] = new TypedFunctionArgument
            {
                Name = new RaptorString(func.Args[i].Name),
                Type = GetAnalysisType(func.Args[i].Type, moduleContext, allocator, llvmInfo),
            };
        }

        result->Name = new RaptorString(func.Name);
        result->ModuleName = new RaptorString(func.ModuleName.Name);
        result->ReturnType = GetAnalysisType(func.ReturnType, moduleContext, allocator, llvmInfo);
        result->Args = new RaptorSlice<TypedFunctionArgument> { Ptr = argsPtr, Length = func.Args.Length };
        result->AccessModifier = func.Access;
        result->ExternSource = func.ExternSource;
        result->IsUnsafe = func.Unsafe;
        result->SourcePackage = new RaptorString(func.SourcePackage);
        result->Location = new RaptorCodeLocation(buildState);

        return result;
    }


    public unsafe RaptorType* GetAnalysisType(
        TypeRef type,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        if(_analysisTypes.TryGetValue(type, out IntPtr ptr))
        {
            return (RaptorType*)ptr;
        }

        Struct? typeStruct = moduleContext.GetStruct(type);

        RaptorType* newType = allocator.Alloc<RaptorType>();
        _analysisTypes.Add(type, (IntPtr)newType);

        newType->Id = type.GetHashCode();
        newType->Name = new RaptorString(type.Name);
        newType->ModuleName = new RaptorString(type.ModuleName.Name);
        newType->FullName = new RaptorString(type.FullName);
        newType->AccessModifier = typeStruct?.Access ?? AccessModifier.Public;
        newType->IsExported = typeStruct?.Export ?? true;
        newType->Size = (int)type.AbiSize(llvmInfo);
        newType->Kind = GetAnalsisTypeKind(type, typeStruct, moduleContext, allocator, llvmInfo);

        return newType;
    }

    private unsafe RaptorTypeKind GetAnalsisTypeKind(
        TypeRef type,
        Struct? typeStruct,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        if (type.IsSlice())
        {
            return RaptorTypeKind.Create(
                TypeKind.Slice,
                GetAnalysisSliceData(type, moduleContext, allocator, llvmInfo));
        }
        else if (typeStruct != null)
        {
            if (typeStruct.IsArray())
            {
                return RaptorTypeKind.Create(
                    TypeKind.Array,
                    GetAnalysisArrayData(typeStruct, moduleContext, allocator, llvmInfo));
            }
            else if (typeStruct.StructType == StructType.Struct)
            {
                return RaptorTypeKind.Create(
                    TypeKind.Struct,
                    GetAnalysisStructData(typeStruct, moduleContext, allocator, llvmInfo));
            }
            else
            {
                return RaptorTypeKind.Create(
                    TypeKind.Enum,
                    GetAnalysisEnumData(typeStruct, moduleContext, allocator, llvmInfo));
            }
        }
        else if (type.IsPointer())
        {
            return RaptorTypeKind.Create(
                TypeKind.Pointer,
                GetAnalysisPointerData(type, moduleContext, allocator, llvmInfo));
        }
        else if (type == moduleContext.I8)
        {
            return RaptorTypeKind.Create(TypeKind.I8);
        }
        else if (type == moduleContext.I16)
        {
            return RaptorTypeKind.Create(TypeKind.I16);
        }
        else if (type == moduleContext.I32)
        {
            return RaptorTypeKind.Create(TypeKind.I32);
        }
        else if (type == moduleContext.I64)
        {
            return RaptorTypeKind.Create(TypeKind.I64);
        }
        else if (type == moduleContext.F32)
        {
            return RaptorTypeKind.Create(TypeKind.F32);
        }
        else if (type == moduleContext.F64)
        {
            return RaptorTypeKind.Create(TypeKind.F64);
        }
        else if (type.IsFunction())
        {
            return RaptorTypeKind.Create(
                TypeKind.Function,
                GetAnalysisFunctionData(type, moduleContext, allocator, llvmInfo));
        }
        else
        {
            return RaptorTypeKind.Create(TypeKind.Void);
        }
    }

    private unsafe RaptorTypeKindPointer GetAnalysisPointerData(
        TypeRef type,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        TypeRef? derefType = type.DereferenceType() ?? throw new CompilerException("Missing dereference type for reflection");

        RaptorType* derefAnalysisType = GetAnalysisType(
            derefType,
            moduleContext,
            allocator,
            llvmInfo);

        return new RaptorTypeKindPointer
        {
            DerefeType = derefAnalysisType,
            DerefMut = derefType.Mut,
        };
    }

    private unsafe RaptorTypeKindSlice GetAnalysisSliceData(
        TypeRef type,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        TypeRef dereferenceType = type.DereferenceType()
            ?? throw new CompilerException("Missing dereference type for reflection");

        return new RaptorTypeKindSlice
        {
            ElementType = GetAnalysisType(
                dereferenceType,
                moduleContext,
                allocator,
                llvmInfo),
            ElementTypeMut = dereferenceType.Mut,
        };
    }

    private unsafe RaptorTypeKindArray GetAnalysisArrayData(
        Struct typeStruct,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        TypeArrayDetails arrDetails = typeStruct.Fields[0].Type.ArrayDetails()
            ?? throw new CompilerException("Array details missing for array");

        return new RaptorTypeKindArray
        {
            ElementType = GetAnalysisType(
                arrDetails.ElementType,
                moduleContext,
                allocator,
                llvmInfo),
            Length = arrDetails.Count,
            ElementTypeMut = arrDetails.ElementType.Mut,
        };
    }

    private unsafe RaptorTypeKindStruct GetAnalysisStructData(
        Struct typeStruct,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        RaptorStructField* fieldPtr = allocator.Alloc<RaptorStructField>(typeStruct.Fields.Length);
        for (int i = 0; i < typeStruct.Fields.Length; i++)
        {
            var structField = new RaptorStructField
            {
                Name = new RaptorString(typeStruct.Fields[i].Name),
                Type = GetAnalysisType(
                    typeStruct.Fields[i].Type,
                    moduleContext,
                    allocator,
                    llvmInfo),
                Access = typeStruct.Fields[i].Access,
            };
            fieldPtr[i] = structField;
        }

        return new RaptorTypeKindStruct
        {
            Fields = new RaptorSlice<RaptorStructField> { Ptr = fieldPtr, Length = typeStruct.Fields.Length }
        };
    }

    private unsafe RaptorTypeKindEnum GetAnalysisEnumData(
        Struct typeStruct,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        RaptorEnumVariant* fieldPtr = allocator.Alloc<RaptorEnumVariant>(typeStruct.EnumItems.Count);
        int counter = 0;
        foreach(var pair in typeStruct.EnumItems)
        {
            var enumVariant = new RaptorEnumVariant
            {
                Name = new RaptorString(pair.Key),
                Value = pair.Value.Value,
                Fields = new RaptorSlice<RaptorStructField>
                {
                    Ptr = allocator.Alloc<RaptorStructField>(pair.Value.Fields.Length),
                    Length = pair.Value.Fields.Length
                }
            };

            for (int i = 0; i < pair.Value.Fields.Length; i++)
            {
                var structField = new RaptorStructField
                {
                    Name = new RaptorString(pair.Value.Fields[i].Name),
                    Type = GetAnalysisType(
                        pair.Value.Fields[i].Type,
                        moduleContext,
                        allocator,
                        llvmInfo),
                    Access = pair.Value.Fields[i].Access,
                };
                enumVariant.Fields.Ptr[i] = structField;
            }

            fieldPtr[counter] = enumVariant;
            counter++;
        }

        return new RaptorTypeKindEnum
        {
            Variants = new RaptorSlice<RaptorEnumVariant> { Ptr = fieldPtr, Length = typeStruct.Fields.Length }
        };
    }

    private unsafe RaptorTypeKindFunction GetAnalysisFunctionData(
        TypeRef type,
        ModuleContext moduleContext,
        MetaAllocator allocator,
        LlvmInfo llvmInfo)
    {
        TypeFunctionDetails funcDetails = type.GetFunctionDetails();

        RaptorType** argsPtr = (RaptorType**)allocator.Alloc<IntPtr>(funcDetails.Args.Length);
        for(int i = 0; i < funcDetails.Args.Length; i++)
        {
            argsPtr[i] = GetAnalysisType(
                funcDetails.Args[i],
                moduleContext,
                allocator,
                llvmInfo);
        }

        return new RaptorTypeKindFunction
        {
            ReturnType = GetAnalysisType(
                funcDetails.ReturnType,
                moduleContext,
                allocator,
                llvmInfo),
            Args = new RaptorSlice<IntPtr>
            {
                Ptr = allocator.Alloc<IntPtr>(funcDetails.Args.Length),
                Length = funcDetails.Args.Length
            },
            IsVarArgs = funcDetails.IsVarArg
        };
    }

    public CompTimeValue GetCompTimeReflection(TypeRef type, ModuleContext moduleContext)
    {
        Struct? typeStruct = moduleContext.GetStruct(type);

        // This is missing kind and size
        var dict = new Dictionary<string, CompTimeValue>
        {
            ["id"] = new CompTimeValue(type.GetHashCode(), moduleContext.I32, moduleContext),
            ["name"] = new CompTimeValue(type.Name, moduleContext.StringType(), moduleContext),
            ["moduleName"] = new CompTimeValue(type.ModuleName.Name, moduleContext.StringType(), moduleContext),
            ["fullName"] = new CompTimeValue(type.FullName, moduleContext.StringType(), moduleContext),
            ["accessModifier"] = new CompTimeValue(typeStruct?.Access ?? AccessModifier.Public, moduleContext.BaseModule().GetAccessModifierEnum().Type, moduleContext),
            ["isExported"] = new CompTimeValue(typeStruct?.Export ?? true, moduleContext.Bool, moduleContext),
        };

        return new CompTimeValue(dict, moduleContext.BaseModule().GetReflectionStruct().Type.PointerType(), moduleContext);
    }

    public ValueRef GetReflectionPointer(
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        TypeRef type,
        StringRepo stringRepo)
    {
        if(_reflectionPointers.TryGetValue(type, out ValueRef? pointer))
        {
            return pointer;
        }

        Struct reflectionStruct = moduleContext.BaseModule().GetReflectionStruct();
        Struct accessModifierEnum = moduleContext.BaseModule().GetAccessModifierEnum();
        Struct typeKindEnum = moduleContext.BaseModule().GetTypeKindEnum();

        string name = $"{type.FullName}-reflection";
        pointer = InitialiseReflectionStruct(
            builder,
            moduleContext,
            buildState,
            accessModifierEnum,
            typeKindEnum,
            type,
            name,
            stringRepo);

        _reflectionPointers.Add(type, pointer);
        return pointer.PointerCast(builder, reflectionStruct.Type.PointerType(), $"{name}-cast", builder.LlvmInfo);
    }

    private ValueRef InitialiseReflectionStruct(
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        Struct accessModifierEnum,
        Struct typeKindEnum,
        TypeRef type,
        string name,
        StringRepo stringRepo)
    {
        Struct? typeStruct = moduleContext.GetStruct(type);

        var fields = new ValueRef[]
        {
            ValueRef.ConstI32(type.GetHashCode(), builder.LlvmInfo),
            stringRepo.Get(builder, type.Name),
            stringRepo.Get(builder, type.ModuleName.Name),
            stringRepo.Get(builder, type.FullName),
            ConstStructForAccessModifier(accessModifierEnum, typeStruct?.Access ?? AccessModifier.Public, builder),
            ConstStructForTypeKind(typeKindEnum, type, typeStruct, builder, moduleContext, buildState, stringRepo),
            ValueRef.ConstI32((int)type.AbiSize(builder.LlvmInfo), builder.LlvmInfo),
            ValueRef.ConstBool(typeStruct?.Export ?? true, builder.LlvmInfo),
        };

        ValueRef constStruct = ValueRef.ConstAnonymousStruct(fields, builder.LlvmInfo);

        ValueRef pointer = constStruct.Type.Global(builder.LlvmInfo, name);
        pointer.SetInitializer(constStruct);
        return pointer;
    }

    private ValueRef ConstStructForTypeKind(
        Struct typeKindEnum,
        TypeRef type,
        Struct? typeStruct,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        StringRepo stringRepo)
    {
        TypeRef fullPaddingType = typeKindEnum.Fields[1].Type;

        // The padding is done in i64s, so the total size is the length of the array * 8 bytes.
        // This is to ensure that the variant data is aligned to 8 bytes, which is a common alignment requirement for many architectures.
        TypeArrayDetails arrayDetails = fullPaddingType.ArrayDetails()
            ?? throw new CompilerException("Missing array details for reflection");
        int paddedVariantSize = arrayDetails.Count * 8;

        TypeKind typeKind;
        ValueRef variantData;

        if(type.IsSlice())
        {
            typeKind = TypeKind.Slice;
            variantData = ConstStructForSliceOrPointerVariant(type, builder, moduleContext, buildState, paddedVariantSize, false, stringRepo);
        }
        else if(typeStruct != null)
        {
            if (typeStruct.IsArray())
            {
                typeKind = TypeKind.Array;
                variantData = ConstStructForArrayVariant(typeStruct, builder, moduleContext, buildState, paddedVariantSize, stringRepo);
            }
            else if (typeStruct.StructType == StructType.Struct)
            {
                typeKind = TypeKind.Struct;
                variantData = ConstStructForStructVariant(typeStruct, builder, moduleContext, buildState, paddedVariantSize, stringRepo);
            }
            else
            {
                typeKind = TypeKind.Enum;
                variantData = ConstStructForEnumVariant(typeStruct, builder, moduleContext, buildState, paddedVariantSize, stringRepo);
            }
        }
        else if(type.IsPointer())
        {
            typeKind = TypeKind.Pointer;
            variantData = ConstStructForSliceOrPointerVariant(type, builder, moduleContext, buildState, paddedVariantSize, true, stringRepo);
        }
        else if (type == moduleContext.I8)
        {
            typeKind = TypeKind.I8;
            variantData = fullPaddingType.ConstArrayZero(builder.LlvmInfo);
        }
        else if (type == moduleContext.I16)
        {
            typeKind = TypeKind.I16;
            variantData = fullPaddingType.ConstArrayZero(builder.LlvmInfo);
        }
        else if (type == moduleContext.I32)
        {
            typeKind = TypeKind.I32;
            variantData = fullPaddingType.ConstArrayZero(builder.LlvmInfo);
        }
        else if (type == moduleContext.I64)
        {
            typeKind = TypeKind.I64;
            variantData = fullPaddingType.ConstArrayZero(builder.LlvmInfo);
        }
        else if (type == moduleContext.F32)
        {
            typeKind = TypeKind.F32;
            variantData = fullPaddingType.ConstArrayZero(builder.LlvmInfo);
        }
        else if (type == moduleContext.F64)
        {
            typeKind = TypeKind.F64;
            variantData = fullPaddingType.ConstArrayZero(builder.LlvmInfo);
        }
        else if(type.IsFunction())
        {
            typeKind = TypeKind.Function;
            variantData = ConstStructForFunctionVariant(type, builder, moduleContext, buildState, paddedVariantSize, stringRepo);
        }
        else
        {
            typeKind = TypeKind.Void;
            variantData = fullPaddingType.ConstArrayZero(builder.LlvmInfo);
        }

        return ValueRef.ConstAnonymousStruct(
            [ValueRef.ConstI32((int)typeKind, builder.LlvmInfo), variantData],
            builder.LlvmInfo);
    }

    private ValueRef ConstStructForSliceOrPointerVariant(
        TypeRef type,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        int paddedVariantSize,
        bool isPointer,
        StringRepo stringRepo)
    {
        Struct sliceVariant = moduleContext.BaseModule().GetTypeKindVariantType(isPointer ? TypeKind.Pointer : TypeKind.Slice);

        TypeRef dereferenceType = type.DereferenceType()
            ?? throw new CompilerException("Missing dereference type for reflection");

        ValueRef[] variantFields =
        [
            GetReflectionPointer(builder, moduleContext, buildState, dereferenceType, stringRepo),
            ValueRef.ConstBool(dereferenceType.Mut, builder.LlvmInfo),
            Padding(paddedVariantSize, (int)sliceVariant.Size, builder),
        ];

        return ValueRef.ConstAnonymousStruct(variantFields, builder.LlvmInfo);
    }

    private ValueRef ConstStructForEnumVariant(
        Struct typeStruct,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        int paddedVariantSize,
        StringRepo stringRepo)
    {
        Struct enumVariant = moduleContext.BaseModule().GetTypeKindVariantType(TypeKind.Enum);
        Struct structFieldStruct = moduleContext.BaseModule().GetStructField();

        Dictionary<string, EnumVariant> variants = typeStruct.EnumItems;
        ValueRef arr = ConstStructForEnumVariantArray(typeStruct.Name, variants, builder, moduleContext, buildState, stringRepo);
        ValueRef slice = ConstStructForSlice(arr, structFieldStruct.Type, variants.Count, builder);

        ValueRef[] variantFields =
        [
            slice,
            Padding(paddedVariantSize, (int)enumVariant.Size, builder)
        ];

        return ValueRef.ConstAnonymousStruct(variantFields, builder.LlvmInfo);
    }

    private ValueRef ConstStructForStructVariant(
        Struct typeStruct,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        int paddedVariantSize,
        StringRepo stringRepo)
    {
        Struct structVariant = moduleContext.BaseModule().GetTypeKindVariantType(TypeKind.Struct);
        Struct structFieldStruct = moduleContext.BaseModule().GetStructField();

        StructField[] fields = typeStruct.Fields;
        ValueRef arr = ConstStructForStructFieldArray(typeStruct.Name, fields, builder, moduleContext, buildState, stringRepo);
        ValueRef slice = ConstStructForSlice(arr, structFieldStruct.Type, fields.Length, builder);

        ValueRef[] variantFields =
        [
            slice,
            Padding(paddedVariantSize, (int)structVariant.Size, builder)
        ];

        return ValueRef.ConstAnonymousStruct(variantFields, builder.LlvmInfo);
    }

    private ValueRef ConstStructForFunctionVariant(
        TypeRef type,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        int paddedVariantSize,
        StringRepo stringRepo)
    {
        Struct functionVariant = moduleContext.BaseModule().GetTypeKindVariantType(TypeKind.Function);
        Struct reflectionStruct = moduleContext.BaseModule().GetReflectionStruct();

        TypeFunctionDetails funcDetails = type.GetFunctionDetails();

        TypeRef arrType = reflectionStruct.Type.PointerType().ArrayType(funcDetails.Args.Length);
        ValueRef argsArrPtr = arrType.Global(builder.LlvmInfo, $"{Guid.NewGuid()}-args");

        TypeRef[] args = funcDetails.Args;
        
        // Skip first context for functions, otherwise it ends up in an endless loop since Context contains a function
        if(funcDetails.Args.Length > 0 && funcDetails.Args[0] == moduleContext.MutContextPtr())
        {
            args = args.Skip(1).ToArray();
        }

        argsArrPtr.SetInitializer(
            ValueRef.ConstArray(
                args
                    .Select(x => GetReflectionPointer(builder, moduleContext, buildState, x, stringRepo))
                    .ToList(),
            arrType,
            builder.LlvmInfo));

        ValueRef[] variantFields =
        [
            GetReflectionPointer(builder, moduleContext, buildState, funcDetails.ReturnType, stringRepo),
            ConstStructForSlice(argsArrPtr, reflectionStruct.Type.PointerType(), args.Length, builder),
            ValueRef.ConstBool(funcDetails.IsVarArg, builder.LlvmInfo),
            Padding(paddedVariantSize, (int)functionVariant.Size, builder)
        ];

        return ValueRef.ConstAnonymousStruct(variantFields, builder.LlvmInfo);
    }

    private ValueRef ConstStructForArrayVariant(
        Struct typeStruct,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        int paddedVariantSize,
        StringRepo stringRepo)
    {
        Struct arrayVariant = moduleContext.BaseModule().GetTypeKindVariantType(TypeKind.Array);

        TypeArrayDetails arrDetails = typeStruct.Fields[0].Type.ArrayDetails()
            ?? throw new CompilerException("Array details missing for array");

        ValueRef[] variantFields =
        [
            GetReflectionPointer(builder, moduleContext, buildState, arrDetails.ElementType, stringRepo),
            ValueRef.ConstI32(arrDetails.Count, builder.LlvmInfo),
            Padding(paddedVariantSize, (int)arrayVariant.Size, builder),
        ];

        return ValueRef.ConstAnonymousStruct(variantFields, builder.LlvmInfo);
    }

    private ValueRef Padding(int paddedVariantSize, int actualVariantSize, IrBuilder builder)
    {
        return builder.LlvmInfo.Primitives.I64.ArrayType((paddedVariantSize - actualVariantSize) / 8)
            .ConstArrayZero(builder.LlvmInfo);
    }

    private ValueRef ConstStructForAccessModifier(Struct accessModifierEnum, AccessModifier access, IrBuilder builder)
    {
        return ValueRef.ConstStruct(
            [ValueRef.ConstI32((int)access, builder.LlvmInfo)],
            accessModifierEnum.Type,
            builder.LlvmInfo);
    }

    private ValueRef ConstStructForStructFieldArray(
        string structName,
        StructField[] structFields,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        StringRepo stringRepo)
    {
        Struct structFieldStruct = moduleContext.BaseModule().GetStructField();

        var values = new List<ValueRef>();
        foreach (StructField field in structFields)
        {
            ValueRef[] elementFields =
            [
                stringRepo.Get(builder, field.Name),
                GetReflectionPointer(builder, moduleContext, buildState, field.Type, stringRepo),
                ConstStructForAccessModifier(moduleContext.BaseModule().GetAccessModifierEnum(), field.Access, builder),
            ];

            ValueRef fieldStruct = ValueRef.ConstStruct(elementFields, structFieldStruct.Type, builder.LlvmInfo);
            values.Add(fieldStruct);
        }

        TypeRef arrType = structFieldStruct.Type.ArrayType(structFields.Length);
        ValueRef glob = arrType.Global(builder.LlvmInfo, $"{structName}-fields");
        glob.SetInitializer(ValueRef.ConstArray(values, arrType, builder.LlvmInfo));

        return glob;
    }

    private ValueRef ConstStructForEnumVariantArray(
        string enumName,
        Dictionary<string, EnumVariant> variants,
        IrBuilder builder,
        ModuleContext moduleContext,
        BuildState buildState,
        StringRepo stringRepo)
    {
        Struct enumVariantStruct = moduleContext.BaseModule().GetEnumVariant();
        Struct structFieldStruct = moduleContext.BaseModule().GetStructField();

        var values = new List<ValueRef>();
        foreach (KeyValuePair<string, EnumVariant> pair in variants)
        {
            string variantName = Struct.GetVariantTypeName(enumName, pair.Key);

            ValueRef structFieldsArr = ConstStructForStructFieldArray(
                $"{enumName}-{pair.Key}",
                pair.Value.Fields,
                builder,
                moduleContext,
                buildState,
                stringRepo);

            ValueRef structFieldsSlice = ConstStructForSlice(
                structFieldsArr,
                structFieldStruct.Type,
                pair.Value.Fields.Length,
                builder);

            ValueRef[] elementFields =
            [
                stringRepo.Get(builder, pair.Key),
                ValueRef.ConstI32(pair.Value.Value, builder.LlvmInfo),
                structFieldsSlice,
            ];

            ValueRef fieldStruct = ValueRef.ConstStruct(elementFields, enumVariantStruct.Type, builder.LlvmInfo);
            values.Add(fieldStruct);
        }

        TypeRef arrType = enumVariantStruct.Type.ArrayType(variants.Count);
        ValueRef glob = arrType.Global(builder.LlvmInfo, $"{enumName}-variants");
        glob.SetInitializer(ValueRef.ConstArray(values, arrType, builder.LlvmInfo));

        return glob;
    }

    private ValueRef ConstStructForSlice(ValueRef arrayPtr, TypeRef elementType, int length, IrBuilder builder)
    {
        return ValueRef.ConstStruct(
            [arrayPtr, ValueRef.ConstI32(length, builder.LlvmInfo)],
            elementType.SliceType(),
            builder.LlvmInfo);
    }
}
