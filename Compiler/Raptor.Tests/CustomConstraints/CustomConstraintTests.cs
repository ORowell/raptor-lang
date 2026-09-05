using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.CustomConstraints;

[TestFixture]
public class CustomConstraintTests
{
    [TestCase("GenericFunction", "Hello!\n5\n5, 5\n")]
    [TestCase("GenericFunctionSameTypeName", "Hello!\n5\n5, 5\n")]
    [TestCase("GenericFunctionWithSameFunctionOnMultipleConstraints", "Hello!\n6\n6, 6\n")]
    [TestCase("GenericStruct", "Hello!\n10\n10, 10\n")]
    [TestCase("GenericStructSameTypeName", "Hello!\n10\n10, 10\n")]
    [TestCase("GenericStructWithSameFunctionOnMultipleConstraints", "Hello!\n11\n11, 11\n")]
    [TestCase("GenericEnum", "Hello!\n15\n15, 15\n")]
    [TestCase("GenericEnumSameTypeName", "Hello!\n15\n15, 15\n")]
    [TestCase("GenericEnumWithSameFunctionOnMultipleConstraints", "Hello!\n16\n16, 16\n")]
    [TestCase("ForParameterOutOfOrder", "5\n")]
    [TestCase("ForReturnTypeOutOfOrder", "6\n")]
    [TestCase("ForStructFieldOutOfOrder", "7\n")]
    [TestCase("SameNameGenericFunctionWithConstraint", "Doing thing...\nTest2 do thing\n5, 10\n")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("CustomConstraints/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("GenericFunctionPublicWithPrivateConstraint", LogRepo.InvalidGenericConstraints)]
    [TestCase("GenericFunctionNotMet", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericStructPublicWithPrivateConstraint", LogRepo.InvalidGenericConstraints)]
    [TestCase("GenericStructNotMet", LogRepo.InvalidGenericArgument, LogRepo.InvalidGenericArgument)]
    [TestCase("GenericEnumPublicWithPrivateConstraint", LogRepo.InvalidGenericConstraints)]
    [TestCase("GenericEnumNotMet", LogRepo.InvalidGenericArgument, LogRepo.InvalidGenericArgument)]
    [TestCase("GenericStructNoGenericAnalysisTypes", LogRepo.ConstraintWithoutGenericParameters)]
    [TestCase("GenericEnumNoGenericAnalysisTypes", LogRepo.ConstraintWithoutGenericParameters)]
    [TestCase("GenericFunctionNoGenericAnalysisTypes", LogRepo.ConstraintWithoutGenericParameters)]
    [TestCase("GenericStructConstraintArgsTooHigh", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericStructConstraintArgsTooLow", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericFunctionConstraintArgsTooHigh", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericFunctionConstraintArgsTooLow", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericEnumConstraintArgsTooHigh", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericEnumConstraintArgsTooLow", LogRepo.InvalidGenericArgument)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("CustomConstraints/Scripts", $"{file}.raptor")], errors);
    }
}
