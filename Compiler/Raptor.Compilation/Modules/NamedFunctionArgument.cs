using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Modules;

public record NamedFunctionArgumentDescription(string Name, IExpr Value);

public record NamedFunctionArgumentTyped(string Name, TypeRef Type);

public record NamedFunctionArgument(string Name, ICodeGen Value);

public union NamedFunctionArgumentValue(ICodeGen, CompTimeValue);