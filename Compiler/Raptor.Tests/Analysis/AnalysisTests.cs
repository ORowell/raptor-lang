using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Analysis;

[TestFixture]
public class AnalysisTests
{
    private const string OutputFile = "analysis_elements.txt";

    private Dictionary<string, string[]> _modules = new();

    [OneTimeSetUp]
    public void CompileMetaProgram()
    {
        File.Delete(OutputFile);

        TestRunner.Compile([ElementPath("Meta.raptor")], isMetaProgram: true);

        Assert.IsTrue(File.Exists(OutputFile), "The meta program did not write the analysis output.");

        // The output is a series of "module <name>" headers, each followed by that module's expression lines.
        _modules = new Dictionary<string, string[]>();
        string? current = null;
        var lines = new List<string>();
        foreach (string line in File.ReadAllLines(OutputFile))
        {
            if (line.StartsWith("module "))
            {
                if (current != null)
                {
                    _modules[current] = lines.ToArray();
                }

                current = line["module ".Length..].Trim();
                lines = new List<string>();
            }
            else if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line.Trim());
            }
        }

        if (current != null)
        {
            _modules[current] = lines.ToArray();
        }
    }

    [OneTimeTearDown]
    public void TidyUp()
    {
        File.Delete(OutputFile);
        File.Delete("bin/analysiselements.lib");
        File.Delete("bin/analysiselements.raptormanifest");
    }

    [Test]
    public void None()
    {
        AssertHasKind("None");
    }

    [Test]
    public void ArrayBulkInit()
    {
        AssertHasLine("ArrayBulkInit", "ArrayBulkInit [3]");
    }

    [Test]
    public void ArrayDirectInit()
    {
        AssertHasKind("ArrayDirectInit");
    }

    [Test]
    public void BinaryBitwise()
    {
        AssertHasLine("BinaryBitwise", "BinaryBitwise [0]");
    }

    [Test]
    public void Binary()
    {
        AssertHasLine("Binary", "Binary [0]");
    }

    [Test]
    public void BitwiseNot()
    {
        AssertHasKind("BitwiseNot");
    }

    [Test]
    public void Block()
    {
        AssertHasKind("Block");
    }

    [Test]
    public void Bool()
    {
        AssertHasLine("Bool", "Bool [true]");
    }

    [Test]
    public void Break()
    {
        AssertHasKind("Break");
    }

    [Test]
    public void Call()
    {
        AssertHasKind("Call");
        AssertHasLine("Call", "Function [Callee]");
    }

    [Test]
    public void Cast()
    {
        AssertHasKind("Cast");
    }

    [Test]
    public void Continue()
    {
        AssertHasKind("Continue");
    }

    [Test]
    public void Default()
    {
        AssertHasKind("Default");
    }

    [Test]
    public void Defer()
    {
        AssertHasKind("Defer");
    }

    [Test]
    public void Dereference()
    {
        AssertHasKind("Dereference");
    }

    [Test]
    public void Enum()
    {
        AssertHasKind("Enum");
    }

    [Test]
    public void EnumInit()
    {
        AssertHasLine("EnumInit", "EnumInit [Circle]");
        AssertHasLine("EnumInit", "Field [radius]");
    }

    [Test]
    public void Float()
    {
        AssertHasKind("Float");
    }

    [Test]
    public void For()
    {
        AssertHasKind("For");
    }

    [Test]
    public void Function()
    {
        AssertHasLine("Function", "Function [SomeFunction]");
    }

    [Test]
    public void FunctionLookup()
    {
        AssertHasLine("FunctionLookup", "FunctionLookup [Target]");
    }

    [Test]
    public void GetPtr()
    {
        AssertHasKind("GetPtr");
    }

    [Test]
    public void GlobalVariable()
    {
        AssertHasLine("GlobalVariable", "GlobalVariable [counter]");
    }

    [Test]
    public void If()
    {
        AssertHasKind("If");
        AssertHasKind("If", "Else");
    }

    [Test]
    public void Integer()
    {
        AssertHasLine("Integer", "Integer [42]");
    }

    [Test]
    public void Invert()
    {
        AssertHasKind("Invert");
    }

    [Test]
    public void MetaFunctionName()
    {
        AssertHasKind("MetaFunctionName");
    }

    [Test]
    public void Negation()
    {
        AssertHasKind("Negation");
    }

    [Test]
    public void OperatorOverload()
    {
        AssertHasLine("OperatorOverload", "OperatorOverload [0]");
    }

    [Test]
    public void Panic()
    {
        AssertHasKind("Panic");
    }

    [Test]
    public void Reflection()
    {
        AssertHasKind("Reflection");
    }

    [Test]
    public void Return()
    {
        AssertHasKind("Return");
    }

    [Test]
    public void SizeOf()
    {
        AssertHasKind("SizeOf");
    }

    [Test]
    public void SliceAccess()
    {
        AssertHasKind("SliceAccess");
    }

    [Test]
    public void Slice()
    {
        AssertHasKind("Slice");
        AssertHasKind("Slice", "Start");
        AssertHasKind("Slice", "End");
    }

    [Test]
    public void Store()
    {
        AssertHasKind("Store");
    }

    [Test]
    public void String()
    {
        AssertHasLine("String", "String [hello]");
    }

    [Test]
    public void StructAccess()
    {
        AssertHasLine("StructAccess", "StructAccess [x]");
    }

    [Test]
    public void Struct()
    {
        AssertHasKind("Struct");
    }

    [Test]
    public void StructInit()
    {
        AssertHasKind("StructInit");
        AssertHasLine("StructInit", "Field [x]");
        AssertHasLine("StructInit", "Field [y]");
    }

    [Test]
    public void Switch()
    {
        AssertHasKind("Switch");
        AssertHasLine("Switch", "Case [1]");
        AssertHasKind("Switch", "Default");
    }

    [Test]
    public void Unsafe()
    {
        AssertHasKind("Unsafe");
    }

    [Test]
    public void Using()
    {
        AssertHasKind("Using");
    }

    [Test]
    public void Variable()
    {
        AssertHasLine("Variable", "Variable [a]");
    }

    [Test]
    public void VariableDeclaration()
    {
        AssertHasLine("VariableDeclaration", "VariableDeclaration [declared]");
    }

    [Test]
    public void While()
    {
        AssertHasKind("While");
    }

    [Test]
    public void Constraint()
    {
        AssertHasLine("Constraint", "Constraint [Printable]");
    }

    [Test]
    public void AddInfo()
    {
        BuildLog log = CompileWithLog("InfoMeta.raptor");

        Assert.AreEqual(BuildLogLevel.Info, log.LogType);
        Assert.AreEqual("Some info", log.Description);
        Assert.AreEqual("NoFile", log.Location.File);
    }

    [Test]
    public void AddWarn()
    {
        BuildLog log = CompileWithLog("WarnMeta.raptor");

        Assert.AreEqual(BuildLogLevel.Warning, log.LogType);
        Assert.AreEqual("Some warning", log.Description);
        Assert.AreEqual("NoFile", log.Location.File);
    }

    [Test]
    public void AddError()
    {
        BuildLog log = CompileWithLog("ErrorMeta.raptor");

        Assert.AreEqual(BuildLogLevel.Error, log.LogType);
        Assert.AreEqual("Some error", log.Description);
        Assert.AreEqual("NoFile", log.Location.File);
    }

    private static BuildLog CompileWithLog(string metaFile)
    {
        try
        {
            BuildLog[] logs = TestRunner.Compile([Path.Combine("Analysis/Scripts/Logs", metaFile)], isMetaProgram: true);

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

    private static string ElementPath(string file)
    {
        return Path.Combine("Analysis/Scripts/Elements", file);
    }

    private string[] Lines(string element)
    {
        Assert.IsTrue(_modules.TryGetValue($"Elem{element}", out string[]? lines), $"No analysis output found for module Elem{element}.");
        return lines!;
    }

    private void AssertHasLine(string element, string line)
    {
        Assert.Contains(line, Lines(element), $"Expected '{line}' in analysis of Elem{element}:\n{string.Join('\n', Lines(element))}");
    }

    private void AssertHasKind(string element, string? kind = null)
    {
        kind ??= element;
        Assert.IsTrue(
            Lines(element).Any(x => x == kind || x.StartsWith($"{kind} [")),
            $"Expected an element of kind '{kind}' in analysis of Elem{element}:\n{string.Join('\n', Lines(element))}");
    }
}
