using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Utility;
using System.Diagnostics;
using System.Globalization;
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
        AddSuccessFailureEntryPoint("OnSuccess", metaModule, buildState, llvmInfo, builder, compileOptions, stringRepo, moduleRegistry);
        AddSuccessFailureEntryPoint("OnFailure", metaModule, buildState, llvmInfo, builder, compileOptions, stringRepo, moduleRegistry);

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

        RaptorProject* metaProgramProject = CallGetProject(executionEngine, compileOptions);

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

        var allFlags = new Dictionary<string, string>
        {
            { "outputName", metaProgramProject->Name.ToString() },
            { "outputType", metaProgramProject->OutputType.ToString() },
            { "debugSymbols", metaProgramProject->DebugSymbols.ToString().ToLower() },
            { "noUnsafeExtern", (!metaProgramProject->ExternUnsafe).ToString().ToLower() }
        };

        (string name, string value)[] additionalFlags = metaProgramProject->AdditionalCompileFlags.ToNameValueArray();
        foreach ((string name, string value) additionalFlag in additionalFlags)
        {
            if(allFlags.ContainsKey(additionalFlag.name))
            {
                logger.LogWarning($"Meta program returned duplicate flag '{additionalFlag.name}' with value '{additionalFlag.value}'.");
            }

            allFlags.Add(additionalFlag.name, additionalFlag.value);
        }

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
                metaProgramProject->IsMetaProgram,
                allFlags),
            logger,
            executionEngine,
            compileOptions.AllFlags);

        logger.PopProjectLayer();
    }

    private static unsafe RaptorProject* CallGetProject(LlvmExecutionEngineRef executionEngine, CompileOptions compileOptions)
    {
        (RaptorString[] flags, RaptorString[] values) = GetRaptorFlags(compileOptions.AllFlags);

        if(flags.Length > 0)
        {
            fixed (RaptorString* flagsPtr = &flags[0])
            {
                fixed(RaptorString* valuesPtr = &values[0])
                {
                    var raptorFlags = new RaptorCompileFlags
                    {
                        Flags = new RaptorSlice<RaptorString> { Ptr = flagsPtr, Length = flags.Length, },
                        Values = new RaptorSlice<RaptorString> { Ptr = valuesPtr, Length = values.Length, }
                    };

                    return Llvm.CallJitGetProject(executionEngine, &raptorFlags);
                }
            }
        }
        else
        {
            var raptorFlags = new RaptorCompileFlags
            {
                Flags = new RaptorSlice<RaptorString> { Ptr = null, Length = 0, },
                Values = new RaptorSlice<RaptorString> { Ptr = null, Length = 0, },
            };

            return Llvm.CallJitGetProject(executionEngine, &raptorFlags);
        }
    }

    public static unsafe void RunToHandleResult(
        LlvmExecutionEngineRef? executionEngine,
        BuildLogs logs,
        ILogger logger,
        CompilationResult result,
        Dictionary<string, string> metaFlags)
    {
        if (!executionEngine.HasValue)
        {
            return;
        }

        BuildLog[] buildLogs = [.. logs.GetInfo(), .. logs.GetWarnings(), .. logs.GetErrors()];
        RaptorBuildLog[] raptorLogs = GetRaptorLogs(buildLogs);

        (RaptorString[] flags, RaptorString[] values) = GetRaptorFlags(metaFlags);

        // TODO: I think instead of all this horrible nested crap, could update this so when the arrays are empty it
        // just makes a array with one placeholder items but still set the length to zero
        if (buildLogs.Length > 0)
        {
            fixed (RaptorBuildLog* ptr = &raptorLogs[0])
            {
                var raptorBuildLogs = new RaptorSlice<RaptorBuildLog>
                {
                    Ptr = (RaptorBuildLog*)Unsafe.AsPointer(ref raptorLogs[0]),
                    Length = raptorLogs.Length,
                };

                if (flags.Length > 0)
                {
                    fixed (RaptorString* flagsPtr = &flags[0])
                    {
                        fixed (RaptorString* valuesPtr = &values[0])
                        {
                            var raptorFlags = new RaptorCompileFlags
                            {
                                Flags = new RaptorSlice<RaptorString>
                                {
                                    Ptr = (RaptorString*)Unsafe.AsPointer(ref flags[0]),
                                    Length = flags.Length,
                                },
                                Values = new RaptorSlice<RaptorString>
                                {
                                    Ptr = (RaptorString*)Unsafe.AsPointer(ref values[0]),
                                    Length = values.Length,
                                }
                            };

                            CallJitForResult(executionEngine.Value, &raptorBuildLogs, &raptorFlags, logger, result);
                        }
                    }
                }
                else
                {
                    var raptorFlags = new RaptorCompileFlags
                    {
                        Flags = new RaptorSlice<RaptorString> { Ptr = null, Length = 0, },
                        Values = new RaptorSlice<RaptorString> { Ptr = null, Length = 0, },
                    };

                    CallJitForResult(executionEngine.Value, &raptorBuildLogs, &raptorFlags, logger, result);
                }
            }
        }
        else
        {
            var raptorBuildLogs = new RaptorSlice<RaptorBuildLog>
            {
                Ptr = null,
                Length = 0,
            };

            if (flags.Length > 0)
            {
                fixed (RaptorString* flagsPtr = &flags[0])
                {
                    fixed (RaptorString* valuesPtr = &values[0])
                    {
                        var raptorFlags = new RaptorCompileFlags
                        {
                            Flags = new RaptorSlice<RaptorString>
                            {
                                Ptr = (RaptorString*)Unsafe.AsPointer(ref flags[0]),
                                Length = flags.Length,
                            },
                            Values = new RaptorSlice<RaptorString>
                            {
                                Ptr = (RaptorString*)Unsafe.AsPointer(ref values[0]),
                                Length = values.Length,
                            }
                        };

                        CallJitForResult(executionEngine.Value, &raptorBuildLogs, &raptorFlags, logger, result);
                    }
                }
            }
            else
            {
                var raptorFlags = new RaptorCompileFlags
                {
                    Flags = new RaptorSlice<RaptorString> { Ptr = null, Length = 0, },
                    Values = new RaptorSlice<RaptorString> { Ptr = null, Length = 0, },
                };

                CallJitForResult(executionEngine.Value, &raptorBuildLogs, &raptorFlags, logger, result);
            }
        }
    }

    private static unsafe void CallJitForResult(
        LlvmExecutionEngineRef executionEngine,
        RaptorSlice<RaptorBuildLog>* logs,
        RaptorCompileFlags* flags,
        ILogger logger,
        CompilationResult result)
    {
        var sw = Stopwatch.StartNew();
        logger.Log($"Call meta program for {result.ToString().ToLower()}...");

        switch (result)
        {
            case CompilationResult.Success:
                Llvm.CallJitOnSuccess(executionEngine, logs, flags);
                break;
            case CompilationResult.Failure:
                Llvm.CallJitOnFailure(executionEngine, logs, flags);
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

        Struct? compileFlagsType = metaModule.GetStruct(
            "CompileFlags",
            null,
            new ModuleContext(metaModule, moduleRegistry, new ConstraintProvider()));

        if (compileFlagsType == null)
        {
            throw new CompilerException("Could not find struct 'CompileFlags'.");
        }

        var moduleContext = new ModuleContext(
            moduleRegistry.BaseModule,
            moduleRegistry,
            [projectType, compileFlagsType],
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
            [compileFlagsType.Type.PointerType()],
            EntryPoint.GetArgsGetProject,
            [moduleRegistry.BaseModule.MutContextPtr(), compileFlagsType.Type.PointerType()],
            null,
            stringRepo,
            moduleRegistry);
    }

    private static void AddSuccessFailureEntryPoint(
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

        Struct? compileFlagsType = metaModule.GetStruct(
            "CompileFlags",
            null,
            new ModuleContext(metaModule, moduleRegistry, new ConstraintProvider()));

        if (compileFlagsType == null)
        {
            throw new CompilerException("Could not find struct 'CompileFlags'.");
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
            [buildLogSliceType.PointerType(), compileFlagsType.Type.PointerType()],
            EntryPoint.GetArgsForOnSuccessFailure,
            [moduleRegistry.BaseModule.MutContextPtr(), buildLogSliceType, compileFlagsType.Type.PointerType()],
            null,
            stringRepo,
            moduleRegistry);
    }

    private static unsafe RaptorBuildLog[] GetRaptorLogs(BuildLog[] buildLogs)
    {
        var raptorLogs = new RaptorBuildLog[buildLogs.Length];
        for (int i = 0; i < raptorLogs.Length; i++)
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

        return raptorLogs;
    }

    private static unsafe (RaptorString[] flags, RaptorString[] values) GetRaptorFlags(Dictionary<string, string> flags)
    {
        var raptorFlags = new RaptorString[flags.Count];
        var raptorValues = new RaptorString[flags.Count];

        int counter = -1;
        foreach(KeyValuePair<string, string> pair in flags)
        {
            counter++;

            var raptorFlag = new RaptorString { Data = pair.Key.ToSbytes(), Length = pair.Key.Length };
            var raptorValue = new RaptorString { Data = pair.Value.ToSbytes(), Length = pair.Value.Length };
            raptorFlags[counter] = raptorFlag;
            raptorValues[counter] = raptorValue;
        }

        return (raptorFlags, raptorValues);
    }
}
