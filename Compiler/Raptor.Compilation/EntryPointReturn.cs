using Raptor.Compilation.Modules;

namespace Raptor.Compilation;

public union EntryPointReturn(ReturnsCallResult, ReturnsExitCode, ReturnsBuildLogs);

public readonly record struct ReturnsCallResult;

public readonly record struct ReturnsExitCode;

// The build log slice argument at ListPosition is passed to the called function as a list, which is then returned promoted to the heap
public readonly record struct ReturnsBuildLogs(int ListPosition, Module MetaModule);
