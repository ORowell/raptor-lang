using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Variables;

[TestFixture]
public class VariableTests
{
    [TestCase("BasicVariable", "5")]
    [TestCase("VariableReassign", "6")]
    [TestCase("TwoStepInitialisation", "5")]
    [TestCase("PlusEqual", "15")]
    [TestCase("MinusEqual", "-5")]
    [TestCase("MultiplyEqual", "50")]
    [TestCase("DivideEqual", "5")]
    [TestCase("PlusPlus", "6\n7\n7\n")]
    [TestCase("MinusMinus", "4\n3\n3\n")]
    [TestCase("PlusPlusField", "6")]
    [TestCase("MinusMinusField", "4")]
    [TestCase("VarSimple", "5")]
    [TestCase("VarMutable", "6")]
    [TestCase("GlobalVariable", "5\n6.530000\n5, 10\n")]
    [TestCase("GlobalVariableAtCompTime", "x is five\n")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Variables/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("ReassignNonMut", LogRepo.InvalidMutation)]
    [TestCase("TypesDoNotMatch", LogRepo.InvalidStore)]
    [TestCase("UseUninitialised", LogRepo.UsedUninitialised)]
    [TestCase("VariableAlreadyExists", LogRepo.VariableAlreadyExists)]
    [TestCase("VoidVariable", LogRepo.VoidVariable)]
    [TestCase("PlusEqualNonMut", LogRepo.InvalidMutation)]
    [TestCase("MinusEqualNonMut", LogRepo.InvalidMutation)]
    [TestCase("MultiplyEqualNonMut", LogRepo.InvalidMutation)]
    [TestCase("DivideEqualNonMut", LogRepo.InvalidMutation)]
    [TestCase("PlusPlusNonMut", LogRepo.InvalidMutation)]
    [TestCase("MinusMinusNonMut", LogRepo.InvalidMutation)]
    [TestCase("VarImmutableMutate", LogRepo.InvalidMutation)]
    [TestCase("VarImmutableFromMutable", LogRepo.InvalidMutation)]
    [TestCase("VarMissingRhs", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    [TestCase("VarNoInitialiser", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    [TestCase("GlobalVariableMut", LogRepo.InvalidGlobalVariable)]
    [TestCase("GlobalVariableVar", LogRepo.InvalidGlobalVariable)]
    [TestCase("GlobalVariableDuplicate", LogRepo.VariableAlreadyExists)]
    [TestCase("GlobalVariableTypesDoNotMatch", LogRepo.InvalidGlobalVariable)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Variables/Scripts", $"{file}.raptor")], errors);
    }
}
