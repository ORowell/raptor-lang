using Raptor.Compilation.Ast;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation;

public static class Internals
{
    public static TypeRef GetOrCreateArrayType(
        TypeRef elementType,
        ModuleContext moduleContext,
        int count,
        BuildState buildState)
    {
        if (elementType.BaseType() == moduleContext.Void)
        {
            buildState.Add(LogRepo.VoidArray, "Array element type can not be void or void pointer.");
            return moduleContext.Unknown;
        }

        string arrayBaseName = $"internal-array-{count}";

        Module? elementSourceModule = moduleContext.GetModuleWithName(elementType.ModuleName);
        if (elementSourceModule == null)
        {
            throw new CompilerException("Could not get the source module for array element type.");
        }

        Struct? arrayStruct = elementSourceModule.GetStruct(arrayBaseName, [new GenericArgument(elementType)], moduleContext);
        if (arrayStruct != null)
        {
            return arrayStruct.Type;
        }

        bool genericAnalysis = false;

        Struct? elementTypeStruct = moduleContext.GetStruct(elementType);
        if(elementTypeStruct != null && elementTypeStruct.GeneratedGenericAnalysisType)
        {
            genericAnalysis = true;
        }

        string mangledName = NameMangler.MangleGeneric(arrayBaseName, [new GenericArgument(elementType)]);
        TypeRef arrayType = TypeRef.Struct(mangledName, elementSourceModule.Name);

        AccessModifier access = arrayStruct?.Access ?? AccessModifier.Export;
        bool export = arrayStruct?.Export ?? true;

        string sourcePackage = elementTypeStruct?.SourcePackage ?? "internals";
        arrayStruct = elementSourceModule.RegisterStruct(
            mangledName,
            arrayType,
            access,
            buildState,
            StructType.Struct,
            arrayStruct?.GeneratedGenericAnalysisType ?? false,
            false,
            false,
            sourcePackage,
            null);

        StructField[] fields =
        [
            new StructField("data", elementType.ArrayType(count), AccessModifier.Private, (IExpr?)null),
        ];

        arrayType.AddStructFields(fields);
        arrayStruct.AddFields(fields);

        moduleContext.ModuleRegistry.RegisterPartiallyGeneratedArray(
            new PartiallyGeneratedArray(
                elementType,
                count,
                RegisterIndex(arrayType, elementType, elementSourceModule, buildState, export, false, genericAnalysis, sourcePackage, moduleContext),
                RegisterIndex(arrayType, elementType, elementSourceModule, buildState, export, true, genericAnalysis, sourcePackage, moduleContext),
                RegisterLengthFunction(arrayType, elementSourceModule, buildState, export, genericAnalysis, sourcePackage, moduleContext),
                moduleContext));

        return arrayStruct.Type;
    }

    public static ValueRef IndexSlice(
        IrBuilder builder,
        LlvmInfo llvmInfo,
        ValueRef context,
        ValueRef thisPtr,
        ValueRef index,
        TypeRef elementType,
        StringRepo stringRepo,
        ModuleRegistry moduleRegistry)
    {
        LlvmValueRef function = builder.GetInsertBlock().Parent;

        LlvmBasicBlockRef greaterThanZeroBlock = function.AppendBasicBlock("greaterThanZero");
        LlvmBasicBlockRef errorBlock = function.AppendBasicBlock("error");
        LlvmBasicBlockRef successBlock = function.AppendBasicBlock("success");

        ValueRef length = thisPtr.StructGep(builder, 1, moduleRegistry.Primitives.I32).Load(builder);

        ValueRef lessThanZero = index.LessThan(builder, ValueRef.ConstI32(0, llvmInfo));
        lessThanZero.CondBranch(builder, errorBlock, greaterThanZeroBlock);

        builder.PositionBuilderAtEnd(greaterThanZeroBlock);
        ValueRef outOfRange = index.GreaterThanOrEquals(builder, length);
        outOfRange.CondBranch(builder, errorBlock, successBlock);

        // This carries on to the success block, but panic should make sure it never actually makes it there.
        builder.PositionBuilderAtEnd(errorBlock);
        CallPanic(builder, context, stringRepo.Get(builder, "Index out of range"), moduleRegistry);
        builder.CreateBranch(successBlock);

        builder.PositionBuilderAtEnd(successBlock);
        ValueRef dataPtrPtr = thisPtr.StructGep(builder, 0, moduleRegistry.Primitives.I8.PointerType())
            .PointerCast(builder, elementType.PointerType().PointerType(), "sliceIndexCast", llvmInfo);
        ValueRef dataPtr = dataPtrPtr.Load(builder);
        ValueRef element = dataPtr.Gep(builder, index, elementType);
        return element;
    }

    private static Function RegisterIndex(
        TypeRef arrayType,
        TypeRef elementType,
        Module elementSourceModule,
        BuildState buildState,
        bool export,
        bool mut,
        bool genericAnalysis,
        string sourcePackage,
        ModuleContext moduleContext)
    {
        TypeRef thisType = mut ? arrayType.Mutable().PointerType() : arrayType.PointerType();
        FunctionArgument[] indexNotMutFuncArgs =
        [
            new FunctionArgument("context", moduleContext.MutContextPtr()),
            new FunctionArgument("this", thisType),
            new FunctionArgument("index", moduleContext.I32.PointerType()),
            new FunctionArgument("forStore", moduleContext.Bool),
        ];

        return elementSourceModule.RegisterFunction(
            $"operator{Tokens.EmptyIndex}",
            mut ? elementType.Mutable().PointerType() : elementType.PointerType(),
            indexNotMutFuncArgs,
            [],
            ExternSource.None,
            buildState,
            export ? AccessModifier.Export : AccessModifier.Public,
            false,
            true,
            false,
            genericAnalysis,
            sourcePackage,
            moduleContext.ModuleRegistry);
    }

    private static Function RegisterLengthFunction(
        TypeRef arrayType,
        Module elementSourceModule,
        BuildState buildState,
        bool export,
        bool genericAnalysis,
        string sourcePackage,
        ModuleContext moduleContext)
    {
        TypeRef[] lengthArgs = [moduleContext.MutContextPtr(), arrayType.PointerType()];

        return elementSourceModule.RegisterFunction(
            "len",
            moduleContext.I32,
            [new FunctionArgument("context", lengthArgs[0]), new FunctionArgument("this", lengthArgs[1])],
            [],
            ExternSource.None,
            buildState,
            export ? AccessModifier.Export : AccessModifier.Public,
            false,
            true,
            false,
            genericAnalysis,
            sourcePackage,
            moduleContext.ModuleRegistry);
    }

    public static void CallPanicReturnPoison(
        IrBuilder builder,
        LlvmInfo llvmInfo,
        ValueRef context,
        ValueRef message,
        TypeRef returnType,
        ModuleRegistry moduleRegistry)
    {
        CallPanic(builder, context, message, moduleRegistry);

        if (returnType != moduleRegistry.Primitives.Void)
        {
            ValueRef poison = returnType.Poison(llvmInfo);
            poison.Return(builder);
        }
        else
        {
            builder.CreateRetVoid();
        }
    }

    private static void CallPanic(
        IrBuilder builder,
        ValueRef context,
        ValueRef message,
        ModuleRegistry moduleRegistry)
    {
        FunctionLookupResult panicFuncLookup = moduleRegistry.BaseModule.GetInternalFunction(
            "__internal_panic",
            [moduleRegistry.BaseModule.GetString().Type],
            [],
            moduleRegistry);

        Function panicFunc = panicFuncLookup.ExtractFunction();
        panicFunc.Call(builder, [context, message]);
    }

    public static FunctionArgumentDescription ContextFunctionArgumentDescription(BuildState buildState)
    {
        return new FunctionArgumentDescription("context", TypeDescription.MutContextPtr(buildState), false);
    }

    public static ValueRef ContextValueRef(CodeGenContext context, BuildState buildState)
    {
        var expr = new VariableCodeGen("context", context.ModuleContext.MutContextPtr(), buildState);
        return expr.CodeGen(context);
    }

    public static ValueRef CreateContext(
        IrBuilder builder,
        string applicationName,
        ApplicationVersion applicationVersion,
        StringRepo stringRepo,
        ModuleRegistry moduleRegistry)
    {
        ValueRef contextAlloca = moduleRegistry.BaseModule.MutContextType().Alloca(builder, "context");

        CreateApplicationName(builder, contextAlloca, applicationName, stringRepo, moduleRegistry.BaseModule);
        CreateApplicationVersion(builder, contextAlloca, applicationVersion, stringRepo, moduleRegistry.BaseModule);
        CreatePanicHandler(builder, contextAlloca, moduleRegistry);
        CreateGlobalAllocator(builder, contextAlloca, moduleRegistry);
        CreateTempAllocator(builder, contextAlloca, moduleRegistry);
        CreateConsoleHandler(builder, contextAlloca, moduleRegistry);
        CreateLogHandler(builder, contextAlloca, moduleRegistry);
        CreateFileHandler(builder, contextAlloca, moduleRegistry);

        return contextAlloca;
    }

    private static void CreateApplicationName(
        IrBuilder builder,
        ValueRef contextAlloca,
        string applicationName,
        StringRepo stringRepo,
        BaseModule baseModule)
    {
        ValueRef applicationNamePtr = contextAlloca.StructGep(builder, 0, baseModule.GetString().Type);
        applicationNamePtr.Store(builder, stringRepo.Get(builder, applicationName));
    }

    private static void CreateApplicationVersion(
        IrBuilder builder,
        ValueRef contextAlloca,
        ApplicationVersion applicationVersion,
        StringRepo stringRepo,
        BaseModule baseModule)
    {
        TypeRef i32Type = builder.LlvmInfo.Primitives.I32;
        TypeRef applicationVersionType = baseModule.GetApplicationVersion().Type;

        ValueRef applicationVersionAlloca = applicationVersionType.Alloca(builder, "applicationVersion");

        ValueRef majorPtr = applicationVersionAlloca.StructGep(builder, 0, i32Type);
        majorPtr.Store(builder, ValueRef.ConstI32(applicationVersion.Major, builder.LlvmInfo));

        ValueRef minorPtr = applicationVersionAlloca.StructGep(builder, 1, i32Type);
        minorPtr.Store(builder, ValueRef.ConstI32(applicationVersion.Minor, builder.LlvmInfo));

        ValueRef patchPtr = applicationVersionAlloca.StructGep(builder, 2, i32Type);
        patchPtr.Store(builder, ValueRef.ConstI32(applicationVersion.Patch, builder.LlvmInfo));

        ValueRef descriptionPtr = applicationVersionAlloca.StructGep(builder, 3, baseModule.GetString().Type);
        descriptionPtr.Store(builder, stringRepo.Get(builder, applicationVersion.Description));

        ValueRef applicationVersionPtr = contextAlloca.StructGep(builder, 1, applicationVersionType);
        applicationVersionPtr.Store(builder, applicationVersionAlloca.Load(builder));
    }

    private static void CreatePanicHandler(IrBuilder builder, ValueRef contextPtr, ModuleRegistry moduleRegistry)
    {
        FunctionLookupResult getDefaultPanicHandler = moduleRegistry.BaseModule.GetInternalFunction(
            "GetDefaultPanicHandler",
            [contextPtr.Type],
            [],
            moduleRegistry);

        ValueRef panicHandler = getDefaultPanicHandler.ExtractFunction().Call(builder, [contextPtr]);

        ValueRef contextPanicHandlerPtr = contextPtr.StructGep(builder, 2, panicHandler.Type);
        contextPanicHandlerPtr.Store(builder, panicHandler);
    }

    private static void CreateGlobalAllocator(IrBuilder builder, ValueRef contextPtr, ModuleRegistry moduleRegistry)
    {
        FunctionLookupResult getDefaultAllocator = moduleRegistry.BaseModule.GetInternalFunction(
            "GetDefaultAllocator",
            [contextPtr.Type],
            [],
            moduleRegistry);

        ValueRef globalAllocator = getDefaultAllocator.ExtractFunction().Call(builder, [contextPtr]);

        ValueRef contextGlobalAllocatorPtr = contextPtr.StructGep(builder, 3, globalAllocator.Type);
        contextGlobalAllocatorPtr.Store(builder, globalAllocator);
    }

    private static void CreateTempAllocator(IrBuilder builder, ValueRef contextPtr, ModuleRegistry moduleRegistry)
    {
        FunctionLookupResult getDefaultTempAllocator = moduleRegistry.BaseModule.GetInternalFunction(
            "GetDefaultTempAllocator",
            [contextPtr.Type],
            [],
            moduleRegistry);

        ValueRef tempAllocator = getDefaultTempAllocator.ExtractFunction().Call(builder, [contextPtr]);

        ValueRef contextTempAllocatorPtr = contextPtr.StructGep(builder, 4, tempAllocator.Type);
        contextTempAllocatorPtr.Store(builder, tempAllocator);
    }

    private static void CreateConsoleHandler(IrBuilder builder, ValueRef contextPtr, ModuleRegistry moduleRegistry)
    {
        Module standardLibraryModule = moduleRegistry.Get("Raptor.IO", false);

        string functionName;
        Module module;
        if(standardLibraryModule.Declared)
        {
            functionName = "GetStandardConsoleHandler";
            module = standardLibraryModule;
        }
        else
        {
            functionName = "GetDefaultConsoleHandler";
            module = moduleRegistry.BaseModule;
        }

        FunctionLookupResult getDefaultConsoleHandler = module.GetInternalFunction(
            functionName,
            [contextPtr.Type],
            [],
            moduleRegistry);

        ValueRef consoleHandler = getDefaultConsoleHandler.ExtractFunction().Call(builder, [contextPtr]);

        ValueRef contextConsoleHandlerPtr = contextPtr.StructGep(builder, 5, consoleHandler.Type);
        contextConsoleHandlerPtr.Store(builder, consoleHandler);
    }

    private static void CreateLogHandler(IrBuilder builder, ValueRef contextPtr, ModuleRegistry moduleRegistry)
    {
        FunctionLookupResult getDefaultLogHandler = moduleRegistry.BaseModule.GetInternalFunction(
            "GetDefaultLogHandler",
            [contextPtr.Type],
            [],
            moduleRegistry);

        ValueRef logHandler = getDefaultLogHandler.ExtractFunction().Call(builder, [contextPtr]);

        ValueRef contextLogHandlerPtr = contextPtr.StructGep(builder, 6, logHandler.Type);
        contextLogHandlerPtr.Store(builder, logHandler);
    }

    private static void CreateFileHandler(IrBuilder builder, ValueRef contextPtr, ModuleRegistry moduleRegistry)
    {
        Module standardLibraryModule = moduleRegistry.Get("Raptor.IO", false);

        string functionName;
        Module module;
        if (standardLibraryModule.Declared)
        {
            functionName = "GetStandardFileHandler";
            module = standardLibraryModule;
        }
        else
        {
            functionName = "GetDefaultFileHandler";
            module = moduleRegistry.BaseModule;
        }

        FunctionLookupResult getDefaultFileHandler = module.GetInternalFunction(
            functionName,
            [contextPtr.Type],
            [],
            moduleRegistry);

        ValueRef fileHandler = getDefaultFileHandler.ExtractFunction().Call(builder, [contextPtr]);

        ValueRef contextFileHandlerPtr = contextPtr.StructGep(builder, 7, fileHandler.Type);
        contextFileHandlerPtr.Store(builder, fileHandler);
    }
}
