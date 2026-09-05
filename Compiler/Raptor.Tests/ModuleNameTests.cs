using Raptor.Compilation.Modules;

namespace Raptor.Tests;

[TestFixture]
public class ModuleNameTests
{
    [TestCase("", "0")]
    [TestCase("Test", "1_4Test")]
    [TestCase("Two.Segments", "2_3Two8Segments")]
    [TestCase("Three.Different.Segments", "3_5Three9Different8Segments")]
    public void CheckModuleName(string rawName, string expectedMangledName)
    {
        var moduleName = new ModuleName(rawName);
        Assert.AreEqual(rawName, moduleName.Name);
        Assert.AreEqual(expectedMangledName, moduleName.MangledName);
    }
}
