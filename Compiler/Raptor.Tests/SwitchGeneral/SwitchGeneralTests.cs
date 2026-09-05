
using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.SwitchGeneral;

[TestFixture]
public class SwitchGeneralTests
{
    [TestCase("BasicSwitch", "Two\n")]
    [TestCase("BasicSwitchDefault", "Something else\n")]
    [TestCase("EmptyCase", "Done\n")]
    [TestCase("FallingThrough", "Two or three\nOne, two or three\n")]
    [TestCase("ReturnInCase", "Two\n")]
    [TestCase("ReturnInDefault", "Two\nDone\n")]
    [TestCase("VariableInitialisedInAllCases", "Two\n20\n")]
    [TestCase("VariableInitialisedInSomeCasesMutReassign", "Two\n5")]
    [TestCase("SwitchOnI32Pointer", "Ten\nDone\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("SwitchGeneral/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("DefaultNotLast", LogRepo.DefaultNotLast)]
    [TestCase("DuplicateDefault", LogRepo.MultipleDefaultsInSwitch)]
    [TestCase("DuplicateLabel", LogRepo.DuplicateSwitchCases)]
    [TestCase("FallingThroughToDefault", LogRepo.InvalidFallThrough)]
    [TestCase("MissingDefault", LogRepo.IncompleteSwitch)]
    [TestCase("NonIntInput", LogRepo.InvalidCaseLabel)]
    [TestCase("ReturnInAll", LogRepo.UnreachableCode)]
    [TestCase("VariableInitialisedInSomeCases", LogRepo.UsedUninitialised)]
    [TestCase("VariableNotInitialisedInDefault", LogRepo.UsedUninitialised)]
    [TestCase("VariableOnlyInitialisedInDefault", LogRepo.UsedUninitialised)]
    [TestCase("VariableInitialisedInSomeCasesNonMutReassign", LogRepo.InvalidMutation)]
    [TestCase("SwitchOnStruct", LogRepo.InvalidSwitch)]
    [TestCase("MixIntAndEnumOnInt", LogRepo.InvalidCaseLabel, LogRepo.InvalidCaseLabel)]
    [TestCase("ExtractOnInt", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken, LogRepo.UnexpectedToken, LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("SwitchGeneral/Scripts", $"{file}.raptor")], errors);
    }
}
