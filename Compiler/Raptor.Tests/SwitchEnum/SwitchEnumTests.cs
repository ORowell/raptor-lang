using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.SwitchEnum;

[TestFixture]
public class SwitchEnumTests
{
    [TestCase("EnumSwitch", "Two\n")]
    [TestCase("EnumSwitchDefaultAllCases", "Two\n")]
    [TestCase("EnumSwitchNoDefaultAllCases", "Two\n")]
    [TestCase("EnumSwitchNoDefaultAllCasesFallThroughs", "Two or three\n")]
    [TestCase("FallingThroughOnEnum", "One or two\nTwo or three\n")]
    [TestCase("ReturnInAllNoDefaultBlock", "Two\n")]
    [TestCase("SwitchOnEnumPointer", "Two\nDone\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("SwitchEnum/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("DuplicateLabelEnum", LogRepo.DuplicateSwitchCases)]
    [TestCase("EnumMissingDot", LogRepo.InvalidCaseLabel)]
    [TestCase("EnumSwitchNoDefaultMissingCases", LogRepo.IncompleteSwitch)]
    [TestCase("EnumValueDoesNotExist", LogRepo.InvalidCaseLabel)]
    [TestCase("FallingThroughToDefaultOnEnum", LogRepo.InvalidFallThrough)]
    [TestCase("MixIntAndEnumOnEnum", LogRepo.InvalidCaseLabel)]
    [TestCase("NoExtractsWhenRequired", LogRepo.InvalidCaseLabel)]
    [TestCase("TooFewExtracts", LogRepo.InvalidCaseLabel)]
    [TestCase("TooManyExtracts", LogRepo.InvalidCaseLabel)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("SwitchEnum/Scripts", $"{file}.raptor")], errors);
    }
}
