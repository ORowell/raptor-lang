<#
.SYNOPSIS
Generates a synthetic Raptor project of a configurable size for compiler profiling/benchmarking.

.DESCRIPTION
Produces a self-contained Raptor project (Meta.raptor + one or more .raptor source files) that
exercises a broad subset of the language: modules/using, structs (incl. access modifiers),
simple + tagged-union enums, switch (incl. fallthrough-free exhaustive matches), generics
(structs/functions/constraints), operator overloading (+, -, ==, []), function pointers,
for/while/break/continue, defer, arrays/slices/lists, bitwise intrinsics, casts, custom
allocators, context overriding, panic/panic handlers, and reflection.

The bulk of the generated size comes from a chain of "GenFn_N" functions which call each
other, so increasing -FunctionCount scales the program (and compile time) roughly linearly.
Use -FileCount to additionally spread those functions across multiple files/modules, which
is useful for profiling multi-file compilation.

No meta-program is generated - compile the result directly, e.g.:
    <path-to>\Raptor.Console.exe Meta.raptor -debugSymbols -noUnsafeExtern /meta

.PARAMETER OutputDir
Directory the generated project is written to. Created if it doesn't exist.

.PARAMETER FunctionCount
Total number of generated "stress" functions forming a call chain. This is the primary
size/profiling knob.

.PARAMETER FileCount
Number of files the generated functions are spread across. 1 (default) keeps everything in
a single module. Values > 1 also exercise cross-module compilation (module declarations,
'using', and 'pub').

.PARAMETER ProjectName
Name used for the generated project (Meta.raptor "name" field and, when FileCount > 1,
the module name prefix).

.PARAMETER Force
If the output directory already exists, delete it first instead of merging into it.

.EXAMPLE
.\Generate-TestProgram.ps1 -OutputDir .\GeneratedBenchmark -FunctionCount 2000

.EXAMPLE
.\Generate-TestProgram.ps1 -OutputDir .\GeneratedBenchmark -FunctionCount 5000 -FileCount 20 -Force
#>
param(
    [string]$OutputDir = (Join-Path $PSScriptRoot "..\GeneratedBenchmark"),
    [int]$FunctionCount = 100,
    [int]$FileCount = 1,
    [string]$ProjectName = "GeneratedBenchmark",
    [switch]$Force
)

$ErrorActionPreference = "Stop"

if ($FunctionCount -lt 1) { $FunctionCount = 1 }
if ($FileCount -lt 1) { $FileCount = 1 }
if ($FileCount -gt $FunctionCount) { $FileCount = $FunctionCount }

if (Test-Path $OutputDir) {
    if ($Force) {
        Remove-Item $OutputDir -Recurse -Force
    }
}
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
$OutputDir = (Resolve-Path $OutputDir).Path

$functionsPerFile = [math]::Ceiling($FunctionCount / $FileCount)
$lastFunctionIndex = $FunctionCount - 1
$lastFileIndex = $FileCount - 1

function Get-GenFunctionText {
    param([int]$i)

    $colorVariant = @("Red", "Green", "Blue")[$i % 3]
    $shapeInit = @(
        "Shape::Circle { radius: 2.0 }",
        "Shape::Rectangle { width: 2.0, height: 3.0 }",
        "Shape::Point"
    )[$i % 3]

    $prevCall = if ($i -eq 0) { "0" } else { "GenFn_$($i - 1)(x)" }

    # Every cycle declares and instantiates its own fresh generic struct + generic function
    # (rather than reusing a single shared generic), so generic declaration/instantiation
    # codegen is exercised on every iteration instead of being cached after the first use.
    $genericType = @("i32", "f32", "bool")[$i % 3]
    $genericValueExpr = @("value", "area", "(value > 0)")[$i % 3]
    $genericContributionStmt = @(
        "    genContribution = genStruct.value;",
        @"
    if(genStruct.value > 0.0)
    {
        genContribution = 1;
    }
    else
    {
        genContribution = 0;
    }
"@,
        @"
    if(genStruct.value)
    {
        genContribution = 1;
    }
    else
    {
        genContribution = 0;
    }
"@
    )[$i % 3]

    return @"
struct GenStruct_$i!<T>
{
    value T;
}

fn GenFunc_$i!<T>(val T) GenStruct_$i!<T>
{
    return GenStruct_$i!<T> { value: val };
}

pub fn GenFn_$i(x i32) i32
{
    value i32 mut = x + $i;

    color Color = Color::$colorVariant;
    switch(color)
    {
        case .Red:
            value += 1;
        case .Green:
            value += 2;
        case .Blue:
            value += 3;
    }

    shape Shape = $shapeInit;
    area f32 = AreaOf(&shape);
    if(area > 0.0)
    {
        value += 1;
    }

    genStruct GenStruct_$i!<$genericType> = GenFunc_$i!<$genericType>($genericValueExpr);
    genContribution i32 mut = 0;
$genericContributionStmt

    arr i32[4] = [value, value + 1, value + 2, value + 3];
    total i32 mut = 0;
    for(k in 0..4)
    {
        if(arr[k] % 2 == 0)
        {
            continue;
        }

        total += arr[k];

        if(total > 100000)
        {
            break;
        }
    }

    list i32[+] mut = List!<i32>();
    defer FreeList!<i32>(&list);
    Add!<i32>(&list, total);
    Add!<i32>(&list, value);

    for(k in 0..list.count)
    {
        total += list[k];
    }

    v1 Vec2 = Vec2 { x: value, y: total };
    v2 Vec2 = Vec2 { x: 1, y: 1 };
    v3 Vec2 = v1 + v2;
    firstComponent i32 = v3[0];

    doubled i32 = Identity!<i32>(firstComponent) * 2;
    bits i32 = bitAnd(doubled, 255);

    prev i32 = $prevCall;

    result i32 = total + firstComponent + bits + prev + genContribution;
    return result;
}
"@
}

function Get-ShowcaseText {
    param([string]$projectName)

    return @"
extern printf(str i8*, ...);
extern malloc(size i32) i8 mut*;
extern free(ptr i8*);

piApprox f32 = 3.14159;
maxListSize i32 = 64;

pub enum Color
{
    Red,
    Green,
    Blue,
}

pub enum Shape
{
    Circle { radius f32 },
    Rectangle { width f32, height f32 },
    Point,
}

pub fn AreaOf(shape Shape*) f32
{
    switch(*shape)
    {
        case .Circle(radius):
            return radius * radius * 3.14159;
        case .Rectangle(width, height):
            return width * height;
        case .Point:
            return 0.0;
    }
}

pub struct Vec2
{
    get x i32;
    get y i32;

    fn operator+(lhs Vec2*, rhs Vec2*) Vec2
    {
        return Vec2 { x: lhs.x + rhs.x, y: lhs.y + rhs.y };
    }

    fn operator-(lhs Vec2*, rhs Vec2*) Vec2
    {
        return Vec2 { x: lhs.x - rhs.x, y: lhs.y - rhs.y };
    }

    fn operator==(lhs Vec2*, rhs Vec2*) bool
    {
        return lhs.x == rhs.x and lhs.y == rhs.y;
    }

    fn operator[](this Vec2*, i i32*, forStore bool) i32*
    {
        if(*i == 0)
        {
            return &(this.x);
        }

        return &(this.y);
    }

    fn operator[](this Vec2 mut*, i i32*, forStore bool) i32 mut*
    {
        if(*i == 0)
        {
            return &(this.x);
        }

        return &(this.y);
    }
}

pub fn Identity!<T>(val T) T
{
    return val;
}

pub fn IsEven(x i32) bool
{
    return x % 2 == 0;
}

fn PrintBool(b bool)
{
    if(b)
    {
        printf(CStr("true\n"));
    }
    else
    {
        printf(CStr("false\n"));
    }
}

struct Inner
{
    pub a i32;
    get b i32;
    c i32;
}

struct Outer
{
    inner Inner;
    name string;
}

constraint Printable<U>
{
    fn Print(val U*);
}

fn Print(val i32*)
{
    printf(CStr("%d\n"), *val);
}

fn Print(val f32*)
{
    printf(CStr("%f\n"), *val as f64);
}

struct Box!<T> where Printable<T>
{
    value T;
}

fn PrintBox!<T>(b Box!<T>*) where Printable<T>
{
    Print(&(b.value));
}

fn PrintTypeInfo(t Type*)
{
    printf(CStr(t.name));
    printf(CStr("\n"));
    printf(CStr(t.fullName));
    printf(CStr("\n"));
    printf(CStr("%d\n"), t.size);
}

struct AllocState
{
    allocCount i32;
    freeCount i32;
}

fn CustomAlloc(action AllocatorAction, state AllocState mut*, numberOfBytes i32, toFree i8*) i8 mut*
{
    switch(action)
    {
        case .Alloc:
            state.allocCount = state.allocCount + 1;
            return malloc(numberOfBytes);
        case .Free:
            state.freeCount = state.freeCount + 1;
            free(toFree);
            fake i8 mut = 0 as i8;
            return &fake;
        case .FreeAll:
            fake i8 mut = 0 as i8;
            return &fake;
    }
}

fn NewContext(name string) Context
{
    return Context
    {
        applicationName: name,
        applicationVersion: context.applicationVersion,
        panicHandler: context.panicHandler,
        globalAllocator: context.globalAllocator,
        tempAllocator: context.tempAllocator
    };
}

fn PrintContext()
{
    printf(CStr(context.applicationName));
    printf(CStr("\n"));
}

struct PanicState
{
    prefaceMessage string;
}

fn GetPanicHandler(panicState PanicState mut*) PanicHandler
{
    return PanicHandler!<PanicState>(panicState, PrintPanic, PanicStrategy::Exit);
}

fn PrintPanic(state PanicState mut*, ex Exception*)
{
    printf(CStr(state.prefaceMessage));
    printf(CStr(ex.message));
}

// Never called - exists purely so the panic/panic-handler machinery is still parsed,
// analysed, and code-generated as part of the profiling run.
fn DemoPanic()
{
    panicState PanicState mut = PanicState { prefaceMessage: "Preface: " };
    using Context { applicationName: context.applicationName, applicationVersion: context.applicationVersion, panicHandler: GetPanicHandler(&panicState), globalAllocator: context.globalAllocator, tempAllocator: context.tempAllocator }
    {
        panic "Demonstration panic (never executed)";
    }
}
"@
}

function Get-MainFunctionText {
    param([string]$projectName, [int]$lastFunctionIndex)

    return @"
fn Main()
{
    applicationTitle string = "$projectName benchmark";
    printf(CStr(applicationTitle));
    printf(CStr("\n"));

    innerVal Inner mut = Inner { a: 1, b: 2, c: 3 };
    innerVal.a += 1;
    innerVal.c += 1;
    outerVal Outer = Outer { inner: innerVal, name: "outer" };
    printf(CStr("Outer.inner.a = %d\n"), outerVal.inner.a);

    bitAndResult i32 = bitAnd(12, 10);
    bitOrResult i32 = bitOr(12, 10);
    bitXorResult i32 = bitXor(12, 10);
    bitNotResult i32 = bitNot(12);
    shiftLeftResult i32 = bitShiftLeft(1, 4);
    shiftRightResult i32 = bitShiftRight(16, 2);
    printf(CStr("Bitwise: %d %d %d %d %d %d\n"), bitAndResult, bitOrResult, bitXorResult, bitNotResult, shiftLeftResult, shiftRightResult);

    isEvenFunc fn!<i32, bool> = IsEven;
    PrintBool(isEvenFunc(maxListSize));

    numbers i32[5] = [1, 2, 3, 4, 5];
    slice i32[] = numbers[1:4];
    printf(CStr("Array len: %d, slice len: %d, slice[0]: %d\n"), len(&numbers), len(&slice), slice[0]);

    boxedInt Box!<i32> = Box!<i32> { value: 42 };
    PrintBox!<i32>(&boxedInt);

    boxedFloat Box!<f32> = Box!<f32> { value: piApprox };
    PrintBox!<f32>(&boxedFloat);

    intType Type* = typeof!<i32>();
    PrintTypeInfo(intType);

    allocState AllocState mut = AllocState { allocCount: 0, freeCount: 0 };
    customAllocator Allocator mut = Allocator!<AllocState>(&allocState, CustomAlloc);
    allocatedPtr i32 mut* = Make!<i32>(123, customAllocator);
    printf(CStr("Custom alloc value: %d\n"), *allocatedPtr);
    Free!<i32>(allocatedPtr, customAllocator);
    printf(CStr("Custom alloc count: %d, free count: %d\n"), allocState.allocCount, allocState.freeCount);

    PrintContext();
    using NewContext("$($projectName)Context")
    {
        PrintContext();
    }
    PrintContext();

    finalResult i32 = GenFn_$lastFunctionIndex(1);
    printf(CStr("Final generated result: %d\n"), finalResult);
}
"@
}

# ---- Assemble files ----

$sourceFiles = New-Object System.Collections.Generic.List[string]

if ($FileCount -eq 1) {
    $mainBuilder = New-Object System.Text.StringBuilder
    [void]$mainBuilder.AppendLine("module Main;")
    [void]$mainBuilder.AppendLine("")
    [void]$mainBuilder.AppendLine((Get-ShowcaseText -projectName $ProjectName))
    [void]$mainBuilder.AppendLine("")

    for ($i = 0; $i -lt $FunctionCount; $i++) {
        [void]$mainBuilder.AppendLine((Get-GenFunctionText -i $i))
        [void]$mainBuilder.AppendLine("")
    }

    [void]$mainBuilder.AppendLine((Get-MainFunctionText -projectName $ProjectName -lastFunctionIndex $lastFunctionIndex))

    $mainPath = Join-Path $OutputDir "Main.raptor"
    [System.IO.File]::WriteAllText($mainPath, $mainBuilder.ToString())
    $sourceFiles.Add("Main.raptor")
}
else {
    $mainBuilder = New-Object System.Text.StringBuilder
    [void]$mainBuilder.AppendLine("module Main;")
    [void]$mainBuilder.AppendLine("")
    [void]$mainBuilder.AppendLine("using $ProjectName.Gen$lastFileIndex;")
    [void]$mainBuilder.AppendLine("")
    [void]$mainBuilder.AppendLine((Get-ShowcaseText -projectName $ProjectName))
    [void]$mainBuilder.AppendLine("")
    [void]$mainBuilder.AppendLine((Get-MainFunctionText -projectName $ProjectName -lastFunctionIndex $lastFunctionIndex))

    $mainPath = Join-Path $OutputDir "Main.raptor"
    [System.IO.File]::WriteAllText($mainPath, $mainBuilder.ToString())
    $sourceFiles.Add("Main.raptor")

    for ($f = 0; $f -lt $FileCount; $f++) {
        $startIdx = $f * $functionsPerFile
        $endIdx = [math]::Min($startIdx + $functionsPerFile, $FunctionCount) - 1
        if ($startIdx -gt $endIdx) { continue }

        $genBuilder = New-Object System.Text.StringBuilder
        [void]$genBuilder.AppendLine("module $ProjectName.Gen$f;")
        [void]$genBuilder.AppendLine("")
        [void]$genBuilder.AppendLine("using Main;")
        if ($f -gt 0) {
            [void]$genBuilder.AppendLine("using $ProjectName.Gen$($f - 1);")
        }
        [void]$genBuilder.AppendLine("")

        for ($i = $startIdx; $i -le $endIdx; $i++) {
            [void]$genBuilder.AppendLine((Get-GenFunctionText -i $i))
            [void]$genBuilder.AppendLine("")
        }

        $genFileName = "Gen$f.raptor"
        $genPath = Join-Path $OutputDir $genFileName
        [System.IO.File]::WriteAllText($genPath, $genBuilder.ToString())
        $sourceFiles.Add($genFileName)
    }
}

# ---- Meta.raptor (standard project file, no meta-program logic needed) ----

$fileListLines = ($sourceFiles | ForEach-Object { "    Add!<string>(&files, `"$_`");" }) -join "`n"

$metaContent = @"
module Main;

using Meta;

fn GetProject(flags CompileFlags*) Project*
{
    files var mut = List!<string>();
    libs var mut = List!<IncludedLibrary>();

$fileListLines

    Add!<IncludedLibrary>(
        &libs,
        IncludedLibrary { name: "Raptor", minimumVersion: MinProjectVersion(), maximumVersion: MaxProjectVersion(), source: LibrarySource::Raptor });

    additionalCompileFlags var mut = List!<AdditionalCompileFlag>();

    return Make!<Project>(Project
    {
        name: "$ProjectName",
        version: ProjectVersion { major: 0, minor: 0, patch: 1, description: "prerelease" },
        outputType: OutputType::Exe,
        debugSymbols: true,
        optimisationLevel: OptimisationLevel::None,
        externUnsafe: false,
        files: files,
        libraries: libs,
        isMetaProgram: false,
        additionalCompileFlags: additionalCompileFlags,
		emitIiToFile: false
    });
}

fn Analyse(buildLogs BuildLog[+] mut*, flags CompileFlags*, ast TypedAst*)
{}

fn OnSuccess(buildLogs BuildLog[], flags CompileFlags*)
{
}

fn OnFailure(buildLogs BuildLog[], flags CompileFlags*)
{
}
"@

[System.IO.File]::WriteAllText((Join-Path $OutputDir "Meta.raptor"), $metaContent)

Write-Host "Generated Raptor project '$ProjectName' at '$OutputDir'"
Write-Host "  Functions : $FunctionCount"
Write-Host "  Files     : $($sourceFiles.Count + 1) (Meta.raptor + $($sourceFiles.Count) source file(s))"
Write-Host ""
Write-Host "To compile (from the output directory), run the Raptor compiler against Meta.raptor, e.g.:"
Write-Host "  <path-to-compiler>\Raptor.Console.exe Meta.raptor -debugSymbols -noUnsafeExtern /meta"
