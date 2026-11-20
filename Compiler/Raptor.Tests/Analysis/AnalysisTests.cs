using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Analysis;

[TestFixture]
public class AnalysisTests
{
    private const string OutputFile = "../../../../Raptor.Tests/Analysis/Scripts/analysis_output.txt";

    [Test]
    public void None()
    {
        TestAnalysis("None", "None\n");
    }

    [Test]
    public void ArrayBulkInit()
    {
        TestAnalysis("ArrayBulkInit", "ArrayBulkInit [3]\n  Integer [10]\n");
    }

    [Test]
    public void ArrayDirectInit()
    {
        TestAnalysis("ArrayDirectInit", "ArrayDirectInit\n  Integer [1]\n  Integer [2]\n  Integer [3]\n");
    }

    [Test]
    public void BinaryBitwise()
    {
        TestAnalysis("BinaryBitwise", "BinaryBitwise [0]\n  Variable [a]\n  Variable [b]\n");
    }

    [Test]
    public void Binary()
    {
        TestAnalysis("Binary", "Binary [0]\n  Variable [a]\n  Variable [b]\n");
    }

    [Test]
    public void BitwiseNot()
    {
        TestAnalysis("BitwiseNot", "BitwiseNot\n  Variable [a]\n");
    }

    [Test]
    public void Block()
    {
        TestAnalysis("Block", "Block\n  Integer [1]\n");
    }

    [Test]
    public void Bool()
    {
        TestAnalysis("Bool", "Bool [true]\n");
    }

    [Test]
    public void Break()
    {
        TestAnalysis("Break", "Break\n");
    }

    [Test]
    public void Call()
    {
        TestAnalysis("Call", "Call\n  Function [Callee]\n  Integer [5]\n");
    }

    [Test]
    public void Cast()
    {
        TestAnalysis("Cast", "Cast [i64]\n  Variable [a]\n");
    }

    [Test]
    public void Constraint()
    {
        TestAnalysis("Constraint", "Constraint [Printable]\n  Function [Print]\n");
    }

    [Test]
    public void Continue()
    {
        TestAnalysis("Continue", "Continue\n");
    }

    [Test]
    public void Default()
    {
        TestAnalysis("Default", "Default [i32]\n");
    }

    [Test]
    public void Defer()
    {
        TestAnalysis("Defer", "Defer\n  Call\n    Function [Cleanup]\n");
    }

    [Test]
    public void Dereference()
    {
        TestAnalysis("Dereference", "Dereference\n  Variable [p]\n");
    }

    [Test]
    public void Enum()
    {
        TestAnalysis("Enum", "Enum [AnalysisTarget.Color]\n");
    }

    [Test]
    public void EnumInit()
    {
        TestAnalysis("EnumInit", "EnumInit [Circle]\n  Field [radius]\n    Integer [5]\n");
    }

    [Test]
    public void Float()
    {
        TestAnalysis("Float", "Float [1.5]\n");
    }

    [Test]
    public void For()
    {
        TestAnalysis("For", "For\n  VariableDeclaration [i]\n  Integer [0]\n  Integer [3]\n  Break\n");
    }

    [Test]
    public void Function()
    {
        TestAnalysis(
            "Function",
            "Function [Run]\n  Arg [context]\n    Type [Context*]\n  Arg [a]\n    Type [i32]\n  Arg [b]\n    Type [bool]\n  ReturnType [i32]\n");
    }

    [Test]
    public void FunctionLookup()
    {
        TestAnalysis("FunctionLookup", "FunctionLookup [Callee]\n");
    }

    [Test]
    public void GetPtr()
    {
        TestAnalysis("GetPtr", "GetPtr\n  Variable [x]\n");
    }

    [Test]
    public void GlobalVariable()
    {
        TestAnalysis("GlobalVariable", "GlobalVariable [counter]\n  Type [i32]\n");
    }

    [Test]
    public void If()
    {
        TestAnalysis("If", "If\n  Variable [b]\n  Integer [1]\n  Else\n    Integer [2]\n");
    }

    [Test]
    public void Integer()
    {
        TestAnalysis("Integer", "Integer [42]\n");
    }

    [Test]
    public void Invert()
    {
        TestAnalysis("Invert", "Invert\n  Variable [b]\n");
    }

    [Test]
    public void MetaFunctionName()
    {
        TestAnalysis("MetaFunctionName", "MetaFunctionName\n");
    }

    [Test]
    public void Negation()
    {
        TestAnalysis("Negation", "Negation\n  Variable [a]\n");
    }

    [Test]
    public void OperatorOverload()
    {
        TestAnalysis("OperatorOverload", "OperatorOverload [0]\n  Call\n    Variable [a]\n    Variable [b]\n");
    }

    [Test]
    public void Panic()
    {
        TestAnalysis("Panic", "Panic\n  String [boom]\n");
    }

    [Test]
    public void Reflection()
    {
        TestAnalysis("Reflection", "Reflection [i32]\n");
    }

    [Test]
    public void Return()
    {
        TestAnalysis("Return", "Return\n  Integer [7]\n");
    }

    [Test]
    public void SizeOf()
    {
        TestAnalysis("SizeOf", "SizeOf [i32]\n");
    }

    [Test]
    public void SliceAccess()
    {
        TestAnalysis("SliceAccess", "SliceAccess\n  Variable [s]\n  Integer [0]\n");
    }

    [Test]
    public void Slice()
    {
        TestAnalysis("Slice", "Slice\n  Variable [arr]\n  Start\n    Integer [1]\n  End\n    Integer [3]\n");
    }

    [Test]
    public void Store()
    {
        TestAnalysis(
            "Store",
            "Store\n  VariableDeclaration [x]\n  Integer [1]\nStore\n  Variable [x]\n  Integer [2]\n");
    }

    [Test]
    public void String()
    {
        TestAnalysis("String", "String [hello]\n");
    }

    [Test]
    public void StructAccess()
    {
        TestAnalysis("StructAccess", "StructAccess [x]\n  Variable [v]\n");
    }

    [Test]
    public void Struct()
    {
        TestAnalysis("Struct", "Struct [AnalysisTarget.Vec2]\n");
    }

    [Test]
    public void StructInit()
    {
        TestAnalysis(
            "StructInit",
            "StructInit [AnalysisTarget.Vec2]\n  Field [x]\n    Integer [5]\n  Field [y]\n    Integer [10]\n");
    }

    [Test]
    public void Switch()
    {
        TestAnalysis("Switch", "Switch\n  Variable [x]\n  Case [1]\n    Integer [10]\n  Default\n    Integer [20]\n");
    }

    [Test]
    public void Unsafe()
    {
        TestAnalysis("Unsafe", "Unsafe\n  Call\n    Function [Dangerous]\n");
    }

    [Test]
    public void Using()
    {
        TestAnalysis(
            "Using",
            "Using\n  Call\n    Function [NewContext]\n  Block\n    Call\n      Function [Inner]\n");
    }

    [Test]
    public void Variable()
    {
        TestAnalysis("Variable", "Variable [a]\n");
    }

    [Test]
    public void VariableDeclaration()
    {
        TestAnalysis("VariableDeclaration", "VariableDeclaration [declared]\n");
    }

    [Test]
    public void While()
    {
        TestAnalysis("While", "While\n  Variable [b]\n  Break\n");
    }

    [Test]
    public void AddInfo()
    {
        BuildLog log = CompileWithLog("InfoMeta.raptor");

        Assert.AreEqual(BuildLogLevel.Info, log.LogType);
        Assert.AreEqual("Some info", log.Description);
        Assert.AreEqual("NoFile", log.Location.File);
        Assert.AreEqual(12, log.Location.LineNumber);
    }

    [Test]
    public void AddWarn()
    {
        BuildLog log = CompileWithLog("WarnMeta.raptor");

        Assert.AreEqual(BuildLogLevel.Warn, log.LogType);
        Assert.AreEqual("Some warning", log.Description);
        Assert.AreEqual("NoFile", log.Location.File);
        Assert.AreEqual(12, log.Location.LineNumber);
    }

    [Test]
    public void AddError()
    {
        BuildLog log = CompileWithLog("ErrorMeta.raptor");

        Assert.AreEqual(BuildLogLevel.Error, log.LogType);
        Assert.AreEqual("Some error", log.Description);
        Assert.AreEqual("NoFile", log.Location.File);
        Assert.AreEqual(12, log.Location.LineNumber);
    }

    private static void TestAnalysis(string element, string expected)
    {
        try
        {
            File.Delete(OutputFile);

            BuildLog[] logs = TestRunner.Compile(
                [ScriptPath("Shared.raptor"), ScriptPath($"{element}/Meta.raptor")],
                isMetaProgram: true);

            BuildLog[] errors = logs.Where(x => x.LogType == BuildLogLevel.Error).ToArray();
            Assert.IsEmpty(errors, string.Join('\n', errors.Select(x => $"{x.Code} - {x.Description}")));
            Assert.IsTrue(File.Exists(OutputFile), "The meta program did not write the analysis output.");

            Assert.AreEqual(expected, File.ReadAllText(OutputFile).Replace("\r\n", "\n"));
        }
        finally
        {
            TidyUp();
        }
    }

    private static BuildLog CompileWithLog(string metaFile)
    {
        try
        {
            BuildLog[] logs = TestRunner.Compile([ScriptPath($"BuildLogs/{metaFile}")], isMetaProgram: true);

            BuildLog[] matching = logs.Where(x => x.Code == "Test001").ToArray();
            Assert.AreEqual(1, matching.Length, $"Expected exactly one Test001 log but found logs: {string.Join(", ", logs.Select(x => x.Code))}");
            return matching[0];
        }
        finally
        {
            File.Delete("test.exe");
            File.Delete("bin/test.exe");
        }
    }

    private static string ScriptPath(string relativePath)
    {
        return Path.Combine("Analysis/Scripts", relativePath);
    }

    private static void TidyUp()
    {
        File.Delete(OutputFile);
        File.Delete("AnalysisTarget.lib");
        File.Delete("AnalysisTarget.raptormanifest");
        File.Delete("AnalysisTarget.obj");
        File.Delete("AnalysisTarget.pdb");
    }
}
