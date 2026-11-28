using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;

namespace Raptor.Compilation.Modules;

public record NotAnalysed(IExpr Init);
public record Analysing;
public record Analysed(CompTimeValue Value, bool FromLibrary);

public union CompTimeAnalysisState(
    NotAnalysed,
    Analysing,
    Analysed);
