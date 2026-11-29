using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Struct;

[TestFixture]
public class StructTests
{
    [TestCase("BasicStruct", "5\n10\n")]
    [TestCase("StructContainingStruct", "10, 20")]
    [TestCase("EmptyStruct", "Done")]
    [TestCase("MutateStruct", "2\n3\n")]
    [TestCase("MutateStructPointer", "3\n4\n")]
    [TestCase("MutPointerFieldOnMutStruct", "10")]
    [TestCase("MutPointerFieldOnNonMutStruct", "10")]
    [TestCase("MutSliceFieldOnMutStruct", "5")]
    [TestCase("MutSliceFieldOnNonMutStruct", "5")]
    [TestCase("DoublePointerFieldOnMutStruct", "10")]
    [TestCase("DoublePointerFieldOnNonMutStruct", "10")]
    [TestCase("PointerToMutSliceFieldOnMutStruct", "5")]
    [TestCase("PointerToMutSliceFieldOnNonMutStruct", "5")]
    [TestCase("MutPointerMutSliceFieldOnMutStruct", "20")]
    [TestCase("MutPointerMutSliceFieldOnNonMutStruct", "20")]
    [TestCase("ChainedMutPointerFieldOnMutStruct", "10")]
    [TestCase("ChainedMutPointerFieldOnNonMutStruct", "10")]
    [TestCase("MutArrayMutPointerElem", "20")]
    [TestCase("MutArrayChainedStructAccess", "20")]
    [TestCase("NonMutArrayChainedStructAccess", "20")]
    [TestCase("NonMutArrayMutPointerElem", "20")]
    [TestCase("CallChainedStructAccess", "called\n42\n")]
    [TestCase("SpreadMultipleFields", "a: 5\nb: 2\nc: 1\nd: 3, 4\n")]
    [TestCase("SpreadAllFieldsProvided", "10, 20")]
    [TestCase("ShorthandStruct", "5\n10\n")]
    [TestCase("ShorthandStructWithBody", "3,2")]
    [TestCase("ShorthandGenericStruct", "5\n10\n")]
    [TestCase("DefaultValues", "1, 2, 3\n")]
    [TestCase("ShorthandDefaultValues", "1, 2, 3\n")]
    [TestCase("DefaultValuesWithSpread", "5, 20, 30\n")]
    [TestCase("ShorthandDefaultValuesWithSpread", "5, 20, 30\n")]
    [TestCase("DefaultValuesSomeProvided", "1, 20, 3\n")]
    [TestCase("ShorthandDefaultValuesSomeProvided", "1, 20, 3\n")]
    [TestCase("DefaultValueGlobalVariable", "7, 2\n")]
    [TestCase("ShorthandDefaultValueGlobalVariable", "7, 2\n")]
    [TestCase("MixedDefaultValues", "10, 2, 30\n")]
    [TestCase("ShorthandMixedDefaultValues", "10, 2, 30\n")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Struct/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("MutateStructNotMut", LogRepo.InvalidMutation)]
    [TestCase("MutateStructPointerNotMut", LogRepo.InvalidMutation)]
    [TestCase("NonMutPointerFieldOnMutStruct", LogRepo.InvalidStore)]
    [TestCase("NonMutPointerFieldOnNonMutStruct", LogRepo.InvalidStore)]
    [TestCase("NonMutSliceFieldOnMutStruct", LogRepo.InvalidMutation)]
    [TestCase("NonMutSliceFieldOnNonMutStruct", LogRepo.InvalidMutation)]
    [TestCase("FieldDoesNotExist", LogRepo.InvalidStructAccess)]
    [TestCase("InitialiserMissingArgs", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserTypesDoNotMatch", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserMutabilityDoNotMatch", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserDuplicate", LogRepo.InvalidStructInit, LogRepo.InvalidStructInit)]
    [TestCase("InitialiserUnknownAdditionalField", LogRepo.InvalidStructInit)]
    [TestCase("InitialiserUnknownReplacingField", LogRepo.InvalidStructInit, LogRepo.InvalidStructInit)]
    [TestCase("SpreadWrongType", LogRepo.InvalidStructInit)]
    [TestCase("SpreadPointer", LogRepo.InvalidStructInit)]
    [TestCase("SpreadMultiple", LogRepo.InvalidStructInit)]
    [TestCase("VoidField", LogRepo.InvalidField)]
    [TestCase("DuplicateField", LogRepo.InvalidField)]
    [TestCase("StructContainsItself", LogRepo.InvalidField)]
    [TestCase("ShorthandStructFieldInBody", LogRepo.InvalidStructMember)]
    [TestCase("ShorthandStructMissingSemicolon", LogRepo.UnexpectedToken, LogRepo.UnexpectedToken)]
    [TestCase("DefaultValueNotCompileTimeConstant", LogRepo.InvalidStructMember)]
    [TestCase("ShorthandDefaultValueNotCompileTimeConstant", LogRepo.InvalidStructMember)]
    [TestCase("DefaultValueWrongType", LogRepo.InvalidStructMember)]
    [TestCase("ShorthandDefaultValueWrongType", LogRepo.InvalidStructMember)]
    [TestCase("MixedDefaultValuesMissingRequired", LogRepo.InvalidStructInit)]
    [TestCase("ShorthandMixedDefaultValuesMissingRequired", LogRepo.InvalidStructInit)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Struct/Scripts", $"{file}.raptor")], errors);
    }
}
