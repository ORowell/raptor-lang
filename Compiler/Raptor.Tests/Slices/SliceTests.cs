using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Slices;

[TestFixture]
public class SliceTests
{
    [TestCase("Mutate", "0\n20\n30\n")]
    [TestCase("StartEnd", "20\n30\n")]
    [TestCase("StartNoEnd", "30\n40\n50\n")]
    [TestCase("NoStartEnd", "10\n20\n30\n")]
    [TestCase("NoStartNoEnd", "10\n20\n30\n40\n50\n")]
    [TestCase("NonConstantStartEnd", "30\n40\n")]
    [TestCase("EmptyArrayNoStartNoEnd", "0")]
    [TestCase("SliceArrayPointer", "20\n30\n40\n")]
    [TestCase("StartEqualsEnd", "The program panicked with message: Slice start was greater than or equal to end")]
    [TestCase("StartLessThanZero", "The program panicked with message: Slice start was less than zero")]
    [TestCase("EndGreaterThanLength", "The program panicked with message: Slice end was greater than the length")]
    [TestCase("IndexLessThanZero", "The program panicked with message: Index out of range")]
    [TestCase("IndexTooLarge", "The program panicked with message: Index out of range")]
    [TestCase("IndexEmpty", "The program panicked with message: Index out of range")]
    [TestCase("SliceFromPointerNotMut", "5\n")]
    [TestCase("SliceFromPointerMut", "6\n")]
    [TestCase("ImplicitCastMutSliceToNonMutSlice", "10\n20\n30\n")]
    [TestCase("InStruct", "1\n2\n3\n")]
    [TestCase("InEnum", "4\n5\n6\n")]
    [TestCase("SliceChainedStructAccess", "10\n20\n30\n")]
    public void TestResult(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Slices/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("MutateNonMutSlice", LogRepo.InvalidMutation)]
    [TestCase("MutSliceFromNonMutArray", LogRepo.InvalidStore)]
    [TestCase("EmptyArrayStartEnd", LogRepo.InvalidSlice, LogRepo.InvalidStore)]
    [TestCase("EmptyArrayStart", LogRepo.InvalidSlice, LogRepo.InvalidStore)]
    [TestCase("EmptyArrayEnd", LogRepo.InvalidSlice, LogRepo.InvalidStore)]
    [TestCase("SliceNonArray", LogRepo.InvalidSlice)]
    [TestCase("SliceFromPointerOutsideUnsafe", LogRepo.UseUnsafeFunctionOutsideUnsafe)]
    public void TestError(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Slices/Scripts", $"{file}.raptor")], errors);
    }
}

