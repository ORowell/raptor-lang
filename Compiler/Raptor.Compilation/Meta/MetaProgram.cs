using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Utility;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Raptor.Compilation.Meta;

public static class MetaProgram
{
    public static unsafe void CompileFromMetaProgram(
        IrBuilder builder,
        LlvmInfo llvmInfo,
        BuildState buildState,
        ILogger logger,
        CompileOptions compileOptions,
        string[] libraryFullPaths,
        StringRepo stringRepo,
        ModuleRegistry moduleRegistry)
    {
        Module metaModule = moduleRegistry.Get("Meta", false);
        AddGetProjectEntryPoint(metaModule, buildState, llvmInfo, builder, compileOptions, stringRepo, moduleRegistry);
        AddBuildLogsEntryPoint("OnSuccess", metaModule, buildState, llvmInfo, builder, compileOptions, stringRepo, moduleRegistry);
        AddBuildLogsEntryPoint("OnFailure", metaModule, buildState, llvmInfo, builder, compileOptions, stringRepo, moduleRegistry);

        if (buildState.BuildLogs.Errored())
        {
            return;
        }

        var libraryFullPathsPtrs = new sbyte*[libraryFullPaths.Length];
        for(int i = 0; i < libraryFullPathsPtrs.Length; i++)
        {
            libraryFullPathsPtrs[i] = libraryFullPaths[i].ToSbytes();
        }

        LlvmExecutionEngineRef executionEngine;
        fixed (sbyte** libraryPaths = libraryFullPathsPtrs)
        {
            executionEngine = Llvm.CreateJitForModule(llvmInfo.Module, libraryPaths, libraryFullPaths.Length);
        }

        Llvm.PrintModuleToFile(llvmInfo.Module, "meta.ii".ToSbytes());

        DateTime start = DateTime.Now;
        logger.Log("Getting project from meta program...");
        RaptorProject* metaProgramProject = Llvm.CallJitGetProject(executionEngine);
        logger.Log($"Project retrieved from meta program in {(long)(DateTime.Now - start).TotalMilliseconds}ms");

        logger.PushProjectLayer(metaProgramProject->Name.ToString());

        IncludedLibrary[] libraries = metaProgramProject->Libraries.ToIncludedLibraryArray();
        libraries = libraries
            .Prepend(
                new IncludedLibrary(
                    "internals",
                    ApplicationVersion.Min,
                    ApplicationVersion.Max)).
            ToArray();

        Compiler.Compile(
            new CompileOptions(
                metaProgramProject->Files.ToStringArray(),
                metaProgramProject->OptimisationLevel,
                metaProgramProject->OutputType,
                libraries,
                metaProgramProject->Name.ToString(),
                metaProgramProject->Version.ToApplicationVersion(),
                metaProgramProject->DebugSymbols,
                metaProgramProject->ExternUnsafe,
                metaProgramProject->IsMetaProgram),
            logger,
            executionEngine);

        logger.PopProjectLayer();
    }

    public static unsafe void RunToHandleResult(
        LlvmExecutionEngineRef? executionEngine,
        BuildLogs logs,
        ILogger logger,
        CompilationResult result)
    {
        if(!executionEngine.HasValue)
        {
            return;
        }

        BuildLog[] buildLogs = [..logs.GetInfo(), ..logs.GetWarnings(), ..logs.GetErrors()];

        var raptorLogs = new RaptorBuildLog[buildLogs.Length];
        for(int i = 0; i < raptorLogs.Length; i++)
        {
            BuildLog currentLog = buildLogs[i];

            var raptorLog = new RaptorBuildLog
            {
                ErrorCode = new RaptorString { Data = currentLog.Code.ToSbytes(), Length = currentLog.Code.Length },
                Description = new RaptorString { Data = currentLog.Description.ToSbytes(), Length = currentLog.Description.Length },
                Location = new RaptorCodeLocation
                {
                    File = new RaptorString { Data = currentLog.Location.File.ToSbytes(), Length = currentLog.Location.File.Length },
                    Line = currentLog.Location.LineNumber,
                },
                LogType = (RaptorBuildLogLevel)currentLog.LogType
            };
            
            raptorLogs[i] = raptorLog;
        }

        if (buildLogs.Length > 0)
        {
            fixed (RaptorBuildLog* ptr = &raptorLogs[0])
            {
                var raptorSlice = new RaptorSlice<RaptorBuildLog>
                {
                    Ptr = (RaptorBuildLog*)Unsafe.AsPointer(ref raptorLogs[0]),
                    Length = raptorLogs.Length,
                };

                CallJitForResult(executionEngine.Value, &raptorSlice, logger, result);
            }
        }
        else
        {
            var raptorSlice = new RaptorSlice<RaptorBuildLog>
            {
                Ptr = null,
                Length = 0,
            };

            CallJitForResult(executionEngine.Value, &raptorSlice, logger, result);
        }
    }

    private static unsafe void CallJitForResult(
        LlvmExecutionEngineRef executionEngine,
        RaptorSlice<RaptorBuildLog>* logs,
        ILogger logger,
        CompilationResult result)
    {
        var sw = Stopwatch.StartNew();
        logger.Log($"Call meta program for {result.ToString().ToLower()}...");

        switch (result)
        {
            case CompilationResult.Success:
                Llvm.CallJitOnSuccess(executionEngine, logs);
                break;
            case CompilationResult.Failure:
                Llvm.CallJitOnFailure(executionEngine, logs);
                break;
            default:
                throw new CompilerException($"Unknown result type '{result}' for meta program.");
        }

        logger.Log($"Meta program {result.ToString().ToLower()} handling finished in {sw.ElapsedMilliseconds}ms");
    }

    private static void AddGetProjectEntryPoint(
        Module metaModule,
        BuildState buildState,
        LlvmInfo llvmInfo,
        IrBuilder builder,
        CompileOptions compileOptions,
        StringRepo stringRepo,
        ModuleRegistry moduleRegistry)
    {
        Struct? projectType = metaModule.GetStruct(
            "Project",
            null,
            new ModuleContext(metaModule, moduleRegistry, new ConstraintProvider()));

        if (projectType == null)
        {
            throw new CompilerException("Could not find struct 'Project'.");
        }

        var moduleContext = new ModuleContext(
            moduleRegistry.BaseModule,
            moduleRegistry,
            [projectType],
            new ConstraintProvider());

        TypeRef expectedReturnType = projectType.Type.PointerType();

        EntryPoint.GenerateEntryPoint(
            llvmInfo,
            buildState,
            builder,
            compileOptions,
            "Main",
            "!@meta.GetProject",
            "GetProject",
            expectedReturnType,
            [],
            EntryPoint.GetArgsJustContext,
            [moduleRegistry.BaseModule.MutContextPtr()],
            null,
            stringRepo,
            moduleRegistry);
    }

    private static void AddBuildLogsEntryPoint(
        string functionName,
        Module metaModule,
        BuildState buildState,
        LlvmInfo llvmInfo,
        IrBuilder builder,
        CompileOptions compileOptions,
        StringRepo stringRepo,
        ModuleRegistry moduleRegistry)
    {
        Struct? buildLogType = metaModule.GetStruct(
            "BuildLog",
            null,
            new ModuleContext(metaModule, moduleRegistry, new ConstraintProvider()));

        if (buildLogType == null)
        {
            throw new CompilerException("Could not find struct 'BuildLog'.");
        }

        var buildLogSliceType = buildLogType.Type.SliceType();

        EntryPoint.GenerateEntryPoint(
            llvmInfo,
            buildState,
            builder,
            compileOptions,
            "Main",
            $"!@meta.{functionName}",
            functionName,
            moduleRegistry.Primitives.Void,
            [buildLogSliceType.PointerType()],
            EntryPoint.GetArgsForOnSuccess,
            [moduleRegistry.BaseModule.MutContextPtr(), buildLogSliceType],
            null,
            stringRepo,
            moduleRegistry);
    }
}
