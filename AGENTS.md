# Raptor – AI orientation

Raptor is a systems language (manual memory, Windows only) with a C# compiler that emits LLVM IR and links with `lld-link`. Read this first to avoid re-exploring the repo. Language syntax: [docs/ai/RaptorLanguage.md](docs/ai/RaptorLanguage.md) (only read when writing/reading `.raptor` code). The full human reference is `README.md` (~65 KB, avoid reading it whole).

## Repo layout

| Path | What it is |
|------|-----------|
| `Compiler/Raptor.Compilation` | The compiler library (.NET 11, nullable enabled, ~210 files). |
| `Compiler/Raptor.Console` | CLI (`Program.cs`: flags/switches, `/new` project creator). |
| `Compiler/Raptor.Tests` | NUnit tests; one folder per feature with a `Scripts/` dir of `.raptor` files. |
| `Compiler/Raptor.Llvm` | C++ `Raptor.Llvm.dll` C-layer over LLVM plus vendored LLVM headers (huge, ignore; never grep it). |
| `Compiler/TestCLibrary` | C++ lib used by extern tests (`TestCLibrary.lib`). |
| `Internals/` | Raptor-source "internals" library (string, List, Maybe, Result, Allocators, Panic, Context, Reflection, `Meta/`). Implicitly included in every project. |
| `StandardLibrary/` | Raptor-source stdlib `Raptor` library (HashMap, HashSet, LinkedList, Math, Vec2/3/4, ToString). Opt-in. |
| `TestProject/` | Scratch project for manual runs (`Meta.raptor` + `Test*.raptor`). |
| `Tools/` | `Generate-TestProgram.ps1` + `Gen*.raptor` synthetic programs for compiler profiling. |
| `raptor-vscode/` | VS Code syntax highlighting extension. |

Ignore build output: `bin/`, `obj/`, `*.lib`, `*.obj`, `*.pdb`, `*.exe`, `*.dll`, `*.ii`, `*.raptormanifest` (binary, generated).

## Compiler pipeline (`Compiler.Compile` in `Compiler.cs`)

Each phase aborts on errors (`buildLogs.Errored()`), reporting through `MetaProgram.RunToHandleResult`:

1. **Lex** – `Lexing/StringLexer.cs` -> `StateLexer`; token ids in `Lexing/Tokens.cs`.
2. **Load libraries** – reads `.raptormanifest` + `.lib` (`Manifests/ByteReader|ByteWriter`, `LoadingLibrary.cs`).
3. **Parse** – `Parsing/Parser.cs` (recursive descent, Pratt-style `ParseBinOpRhs`; `ParseTopLevel` for top-level items, `ParsePrimary` for expressions), plus `TypeParser`, `GenericParser`.
4. **Register types / process definitions** – `Modules/` (`Module`, `ModuleRegistry`, `Struct`, `Function`, `GenericFunction`, `GenericStruct`, `GenericConstraint`, `NameMangler`).
5. **Analyse** – each AST node's `IExpr.Analyse(AnalysisContext, forStore)` type-checks and returns an `ICodeGen`.
6. **Meta analysis** – `Meta/` (`MetaProgram`, `Analysis.cs` builds the typed AST for the meta program's `Analyse`).
7. **CodeGen** – `ICodeGen.CodeGen(CodeGenContext)` emits LLVM through `LlvmWrappers/` (`IrBuilder`, `TypeRef`, `ValueRef`, `CLayer/Llvm.cs` P/Invokes).
8. **Entry point, bitcode, link, manifest** – `EntryPoint.cs`, `OutputBitcode`, `PerformLinking`, `OutputManifest` (libs only).

## Conventions

- **AST/CodeGen pairs**: `Ast/FooExpr.cs` (`IExpr`, immutable because generics re-analyse the same instance with different contexts) pairs with `CodeGen/FooCodeGen.cs` (`ICodeGen`). New syntax usually needs: token (`Tokens.cs`/lexer) -> parser method -> `FooExpr` -> `FooCodeGen` -> typed-AST support in `ICodeGen.AsTypedExpression` and `Internals/Meta/Analysis.raptor`.
- **Errors**: every diagnostic has a constant in `BuildLogging/LogRepo.cs` (`RAP000` internal, `RAP1xx` parse, `RAP2xx` declarations/modules/types, `RAP3xx` expression analysis, more above). Report with `buildState.Add(LogRepo.X, "message")`. Add a new constant instead of reusing an unrelated one.
- **Fatal internal errors** throw `CompilerException`.
- `Possible` (Yes/No/Maybe) in `Utility/` tracks definite-initialisation.
- Style per `Compiler/.editorconfig`: nullable warnings CS86xx are **errors**; unused variables/params are warnings. File-scoped namespaces, 4-space indent in C#, Raptor sources use 2 or 4 spaces/tabs (follow the file).
- Only comment code that needs clarification.

## C# <-> Raptor sync (important)

Structs/enums in `Internals/*.raptor` marked `// If you're updating this, you also need to update the C# to match` are mirrored by hand in C# (`Meta/RaptorTypes.cs`, `Meta/Analysis.cs`, `Modules/BaseModule.cs`, `ReflectionRepo.cs`, `Internals.cs`). Change both sides together or memory layouts silently diverge. Examples: `string`, `Context`, `Allocator`, `List`, `Type`/`TypeKind`, `Meta/Meta.raptor`, `Meta/Analysis.raptor`.

## Build, test, run (PowerShell, from repo root)

```powershell
dotnet build Compiler\Raptor.sln                       # builds compiler + console + tests
dotnet test Compiler\Raptor.Tests                      # all tests (slow: each compiles+runs an exe)
dotnet test Compiler\Raptor.Tests --filter "FullyQualifiedName~Variables"   # one fixture/namespace
Compiler\Raptor.Console\bin\Debug\net11.0\Raptor.Console.exe /meta Meta.raptor   # compile a project (run in its folder)
```

CLI: files are positional; `-flag` / `-flag:value` flags (`-outputName:x`, `-outputType:Lib|Exe`, `-debugSymbols`, `-noInternals`, `-noUnsafeExtern`, `-emitIiToFile`); `/meta` compiles a meta program (`Meta.raptor`) that returns the project config; `/new <name> <exe|lib>` scaffolds a project. Output goes to the project's `bin/` (exe/lib) and `obj/`; the compiler wipes both on every run.

### Rebuilding the Raptor-source libraries

If you change `Internals/*.raptor` or `StandardLibrary/*.raptor`, rebuild and copy the artefacts into `Compiler/Raptor.Compilation/` (they are embedded via `CopyToOutputDirectory`). Use the bats (they `pause` at the end; run from their own folder):
- `Internals\compile.bat` -> `internals.lib` + `internals.raptormanifest` (note it lists files explicitly: add new files there).
- `StandardLibrary\compile.bat` -> `Raptor.lib` + `Raptor.raptormanifest` (files listed in `StandardLibrary\Meta.raptor`).
These need an already-built `Raptor.Console` (Debug, net11.0).

## Writing tests

Tests live in `Compiler/Raptor.Tests/<Feature>/<Feature>Tests.cs` with scripts in `<Feature>/Scripts/<Name>.raptor`:

```csharp
[TestCase("BasicVariable", "5")]                       // run script, compare stdout
public void Run(string file, string result)
    => TestRunner.TestResult([Path.Combine("Variables/Scripts", $"{file}.raptor")], result);

[TestCase("ReassignNonMut", LogRepo.InvalidMutation)]  // expect exactly these error codes, in order
public void Error(string file, params string[] errors)
    => TestRunner.TestErrors([Path.Combine("Variables/Scripts", $"{file}.raptor")], errors);
```

`TestRunner` also supports `libraries:`, `isMetaProgram:`, `includeStandardLibrary:`, `arguments:`; library tests use `PersistLibrary`. Scripts normally `extern printf(...)` for output and declare `module Main;`. A new feature needs a success script and an error script per diagnostic.

## Gotchas

- Windows only (LLVM, `lld-link.exe`, `.exe`/`.lib`/`.bat`); use PowerShell, backslash paths.
- `internals.lib`/`Raptor.lib` checked into `Compiler/Raptor.Compilation` must match the `Internals`/`StandardLibrary` sources.
- `Parser.cs` (~2300 lines), `Module.cs`, `MetaProgram.cs`, `GenericConstraint.cs` are large: use `grep -n` for method names (listed above) and `view_range` rather than reading whole files.
- `README.md` documents language behaviour and is the spec; update it when changing language semantics.
- Several README examples contain small typos; trust the tests' `Scripts/` for compilable syntax.
