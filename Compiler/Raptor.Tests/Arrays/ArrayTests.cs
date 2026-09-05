using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Arrays;

[TestFixture]
public class ArrayTests
{
    [TestCase("DirectInitSingleItem", "42\n")]
    [TestCase("DirectInitMultipleItems", "1\n2\n3\n")]
    [TestCase("EmptyInit", "0\n0\n")]
    [TestCase("BulkInitSingleItem", "10\n")]
    [TestCase("BulkInitMultipleItems", "10\n10\n10\n")]
    [TestCase("Assignment", "0\n2\n3\n")]
    [TestCase("ReturnType", "1\n2\n3\n")]
    [TestCase("Parameter", "4\n5\n6\n")]
    [TestCase("SameTypeDifferentLengths", "1\n2\n3\n1\n2\n3\n4\n")]
    [TestCase("IndexNegative", "The program panicked with message: Index out of range")]
    [TestCase("IndexTooLarge", "The program panicked with message: Index out of range")]
    [TestCase("IndexZeroEmptyArray", "The program panicked with message: Index out of range")]
    [TestCase("DerefAndGetPtrViaIndex", "30\n30\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Arrays/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("VoidArray", LogRepo.VoidArray)]
    [TestCase("DirectInitInconsistentTypes", LogRepo.ArrayInitItemsDoNotMatch)]
    [TestCase("BulkInitZero", LogRepo.InvalidArrayBulkInit)]
    [TestCase("BulkInitNegative", LogRepo.InvalidArrayBulkInit)]
    [TestCase("AssignmentNonMut", LogRepo.InvalidMutation)]
    [TestCase("LengthsDoNotMatch", LogRepo.InvalidStore)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Arrays/Scripts", $"{file}.raptor")], errors);
    }
}

