using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Misc;

[TestFixture]
public class MiscTests
{
    [TestCase("IntegerMaths", "-5\n5\n18\n2147483647\n-2147483648\n")]
    [TestCase("FloatMaths", "-5.000000\n5.000000\n23.315865\n")]
    [TestCase("Modulo", "1\n8\n-1\n3\n5\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Misc/Scripts", $"{file}.raptor")], result);
    }

    [Test]
    // [Ignore("This used to work but has mysteriously started failing today for reasons I cannot fathom. Seems to work when run manually.")]
    public void CommandLineArgs()
    {
        TestRunner.TestResult(["Misc/Scripts/CommandLineArgs.raptor"], "3\nhello\nworld\n", arguments: "hello world");
    }

    [TestCase("MissingEntryPoint", LogRepo.MissingEntryPoint)]
    [TestCase("EntryPointWrongModule", LogRepo.MissingEntryPoint)]
    [TestCase("UnterminatedString", LogRepo.UnterminatedString)]
    [TestCase("ModuloFloats", LogRepo.InvalidBinaryOperation, LogRepo.InvalidBinaryOperation, LogRepo.InvalidBinaryOperation)]
    [TestCase("DoesNotExist", LogRepo.UnknownFile)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Misc/Scripts", $"{file}.raptor")], errors);
    }
}
