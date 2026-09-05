using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.GenericEnums;

[TestFixture]
public class GenericEnumTests
{
    [TestCase("EmptyVariant", "Done")]
    [TestCase("SettingValue", "2")]
    [TestCase("Variants", "1, 2, 3\ntrue\n")]
    [TestCase("VariantsWithValues", "1, 2, 3\n4\ntrue\n5\n")]
    [TestCase("MultipleGenericArgs", "10, 20\n30\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("GenericEnums/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("EmptyEnum", LogRepo.InvalidEnumStructure)]
    [TestCase("DuplicateEnum", LogRepo.DuplicateType)]
    [TestCase("DuplicateItem", LogRepo.DuplicateEnumItem)]
    [TestCase("InsideFunction", LogRepo.ExprAtWrongLevel)]
    [TestCase("InvalidItemLookup", LogRepo.InvalidEnumInit)]
    [TestCase("MutGenericParameter", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    [TestCase("NoGenericArgsInDefinition", LogRepo.UnexpectedToken)]
    [TestCase("TooFewGenericArgs", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    [TestCase("TooManyGenericArgs", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    [TestCase("VoidGenericParameter", LogRepo.InvalidGenericArgument, LogRepo.UnknownType)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("GenericEnums/Scripts", $"{file}.raptor")], errors);
    }
}
