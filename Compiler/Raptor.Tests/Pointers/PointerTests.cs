using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Pointers;

[TestFixture]
public class PointerTests
{
    [TestCase("BasicPointer", "5")]
    [TestCase("StoreIntoPointer", "6")]
    [TestCase("DerefAndGetPtrViaIndex", "5\n5\n")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Pointers/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("AddressNonAddressable", LogRepo.CanNotBeAddressed)]
    [TestCase("DereferenceNonPointer", LogRepo.CanNotBeDereferenced)]
    [TestCase("MutPointerToNonMut", LogRepo.InvalidStore)]
    [TestCase("StoreIntoNonMutPointer", LogRepo.InvalidMutation)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Pointers/Scripts", $"{file}.raptor")], errors);
    }
}
