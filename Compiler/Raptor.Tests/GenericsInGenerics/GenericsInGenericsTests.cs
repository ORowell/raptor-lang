namespace Raptor.Tests.GenericsInGenerics;

[TestFixture]
public class GenericsInGenericsTests
{
    [TestCase("GenericEnumInGenericStructDirectly", "5\ntrue\n")]
    [TestCase("GenericEnumInGenericStructViaGenericParam", "5\n")]
    [TestCase("GenericEnumInGenericStructDerivedFromGenericParam", "6\n")]
    [TestCase("GenericStructInGenericEnumDirectly", "15\n16\n")]
    [TestCase("GenericStructInGenericEnumViaGenericParam", "15\n")]
    [TestCase("GenericStructInGenericEnumDerivedFromGenericParam", "16\n")]
    [TestCase("GenericEnumInGenericEnumDirectly", "25\n26\n")]
    [TestCase("GenericEnumInGenericEnumViaGenericParam", "25\n")]
    [TestCase("GenericEnumInGenericEnumDerivedFromGenericParam", "26\n")]
    [TestCase("GenericStructInGenericStructDirectly", "35\n36\n")]
    [TestCase("GenericStructInGenericStructViaGenericParam", "35\n")]
    [TestCase("GenericStructInGenericStructDerivedFromGenericParam", "36\n")]
    [TestCase("GenericStructInGenericFunctionDerivedFromGenericParam", "42\nDone\n")]
    [TestCase("GenericStructInGenericFunctionDirectly", "Identity: 5\n5\nDrop: 5\nDone\n")]
    [TestCase("GenericStructInGenericFunctionViaGenericParam", "43\nDone\n")]
    [TestCase("GenericEnumInGenericFunctionDerivedFromGenericParam", "50\nCleanup\nDone\n")]
    [TestCase("GenericEnumInGenericFunctionDirectly", "Identity: 51\n51\nDrop: 51\nDone\n")]
    [TestCase("GenericEnumInGenericFunctionViaGenericParam", "52\nCleanup\nDone\n")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("GenericsInGenerics/Scripts", $"{file}.raptor")], result);
    }
}
