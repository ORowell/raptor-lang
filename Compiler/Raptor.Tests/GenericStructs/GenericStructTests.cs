using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.GenericStructs;

[TestFixture]
public class GenericStructTests
{
    [TestCase("BasicGenericStruct", "5\n10\n15\n20\n")]
    [TestCase("Empty", "Done")]
    [TestCase("GenericStructAsArg", "5\n10\n15\n20\n")]
    [TestCase("GenericStructContainingGenericStruct", "10, 20")]
    [TestCase("GenericStructContainingStruct", "15, 25")]
    [TestCase("GenericStructInReturnType", "5\n6\n")]
    [TestCase("MultipleGenericArgs", "5, 7\n")]
    [TestCase("MutateGenericStruct", "2\n3\n")]
    [TestCase("MutateGenericStructPointer", "3\n4\n")]
    [TestCase("DefaultValues", "5, 2\n")]
    [TestCase("ShorthandDefaultValues", "5, 2\n")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("GenericStructs/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("DuplicateField", LogRepo.InvalidField)]
    [TestCase("FieldDoesNotExist", LogRepo.InvalidStructAccess)]
    [TestCase("GenericStructContainsItself", LogRepo.InvalidField)]
    [TestCase("TooFewGenericArgs", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    [TestCase("TooManyGenericArgs", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    [TestCase("InitialiserDuplicate", LogRepo.InvalidStructInit, LogRepo.InvalidStructInit)]
    [TestCase("InitialiserMissingArgs", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserMutabilityDoNotMatch", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserTypesDoNotMatch", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserUnknownAdditionalField", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserUnknownReplacingField", LogRepo.InvalidStructInit, LogRepo.InvalidStructInit)]
    [TestCase("MutateGenericStructNotMut", LogRepo.InvalidMutation)]
    [TestCase("MutateGenericStructPointerNotMut", LogRepo.InvalidMutation)]
    [TestCase("MutGenericParameter", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    [TestCase("NoGenericArgsInDefinition", LogRepo.UnexpectedToken)]
    [TestCase("VoidField", LogRepo.InvalidField)]
    [TestCase("VoidGenericParameter", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("GenericStructs/Scripts", $"{file}.raptor")], errors);
    }
}
