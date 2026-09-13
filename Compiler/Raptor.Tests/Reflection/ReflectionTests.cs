namespace Raptor.Tests.Reflection;

[TestFixture]
public class ReflectionTests
{
    [TestCase("ReflectI8", "i8\n\ni8\n2\n1\n1\ntrue\n")]
    [TestCase("ReflectI16", "i16\n\ni16\n2\n2\n2\ntrue\n")]
    [TestCase("ReflectI32", "i32\n\ni32\n2\n3\n4\ntrue\n")]
    [TestCase("ReflectI64", "i64\n\ni64\n2\n4\n8\ntrue\n")]
    [TestCase("ReflectF32", "f32\n\nf32\n2\n5\n4\ntrue\n")]
    [TestCase("ReflectF64", "f64\n\nf64\n2\n6\n8\ntrue\n")]
    [TestCase("ReflectPointer", "i32*\n\ni32*\n2\n8\n8\ntrue\ni32\n\ni32\n2\n3\n4\ntrue\nfalse\n")]
    [TestCase("ReflectMutPointer", "i32*\n\ni32*\n2\n8\n8\ntrue\ni32\n\ni32\n2\n3\n4\ntrue\ntrue\n")]
    [TestCase("ReflectStruct", "Foo\nMain\nMain.Foo\n0\n9\n16\nfalse\n2\nx\ni32\n\ni32\n2\n3\n4\ntrue\n0\ny\ni64\n\ni64\n2\n4\n8\ntrue\n2\n")]
    [TestCase("ReflectEnum", "Bar\nMain\nMain.Bar\n0\n10\n16\nfalse\n3\nOne\n5\n0\nTwo\n10\n1\nval\ni32\n\ni32\n2\n3\n4\ntrue\n2\nThree\n15\n0\n")]
    [TestCase("ReflectArray", "internal-array-3$1$0_3i32\n\ninternal-array-3$1$0_3i32\n3\n11\n12\ntrue\ni32\n\ni32\n2\n3\n4\ntrue\n3\nfalse\n")]
    [TestCase("ReflectSlice", "i32[]\n\ni32[]\n2\n12\n16\ntrue\ni32\n\ni32\n2\n3\n4\ntrue\nfalse\n")]
    [TestCase("ReflectMutSlice", "i32[]\n\ni32[]\n2\n12\n16\ntrue\ni32\n\ni32\n2\n3\n4\ntrue\ntrue\n")]
    [TestCase("ReflectFunction", "fn<i32, Context mut*, i64>*\n\nfn<i32, Context mut*, i64>*\n2\n8\n8\ntrue\nfn<i32, Context mut*, i64>\n\nfn<i32, Context mut*, i64>\n2\n7\n0\ntrue\ni32\n\ni32\n2\n3\n4\ntrue\n1\ni64\n\ni64\n2\n4\n8\ntrue\nfalse\nfalse\n")]
    [TestCase("ReflectTypeFields", "i32\n\ni32\n2\n3\n4\ntrue\n")]
    public void TestResult(string file, string result)
    {
        string shared = Path.Combine("Reflection/Scripts", "Shared.raptor");
        string test = Path.Combine("Reflection/Scripts", $"{file}.raptor");
        TestRunner.TestResult([shared, test], result);
    }
}
