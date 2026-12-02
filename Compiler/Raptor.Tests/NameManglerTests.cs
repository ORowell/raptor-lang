using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;

namespace Raptor.Tests;

[TestFixture]
public class NameManglerTests
{
    [Test]
    public void FunctionNoArguments()
    {
        string mangled = NameMangler.MangleIdentifier("NoArguments", new TypeRef[0], [], ExternSource.None, new ModuleName("A.Module"), false);

        Assert.AreEqual("__2_1A6Module11NoArguments0", mangled);
    }

    [Test]
    public void FunctionGlobalNamespace()
    {
        string mangled = NameMangler.MangleIdentifier("GlobalNamespace", new TypeRef[0], [], ExternSource.None, ModuleName.Empty, false);

        Assert.AreEqual("__015GlobalNamespace0", mangled);
    }

    [Test]
    public void FunctionSinglePrimitive()
    {
        string mangled = NameMangler.MangleIdentifier(
            "SinglePrimitive",
            [new Primitives().I32],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module15SinglePrimitive1_0_3i32", mangled);
    }

    [Test]
    public void FunctionSingleStruct()
    {
        string mangled = NameMangler.MangleIdentifier(
            "SingleStruct",
            [TypeRef.Struct("MyStruct", new ModuleName("Another.Module"))],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module12SingleStruct1_2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void FunctionMultipleArguments()
    {
        string mangled = NameMangler.MangleIdentifier(
            "MultipleArguments",
            [new Primitives().Bool, TypeRef.Struct("MyStruct", new ModuleName("Another.Module"))],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module17MultipleArguments2_0_4bool_2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void FunctionPrimitivePointer()
    {
        var primitives = new Primitives();

        string mangled = NameMangler.MangleIdentifier(
            "PrimitivePointer",
            [primitives.I64.PointerType(), primitives.Bool.PointerType().PointerType()],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module16PrimitivePointer2_P0_3i64_PP0_4bool", mangled);
    }

    [Test]
    public void FunctionStructPointer()
    {
        string mangled = NameMangler.MangleIdentifier(
            "StructPointer",
            [TypeRef.Struct("MyStruct", new ModuleName("Another.Module")).PointerType()],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module13StructPointer1_P2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void FunctionMutablePointer()
    {
        string mangled = NameMangler.MangleIdentifier(
            "MutablePointer",
            [TypeRef.Struct("MyStruct", new ModuleName("Another.Module")).Mutable().PointerType()],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module14MutablePointer1_MP2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void FunctionMutablePointerPointer()
    {
        string mangled = NameMangler.MangleIdentifier(
            "MutablePointer",
            [TypeRef.Struct("MyStruct", new ModuleName("Another.Module")).Mutable().PointerType().PointerType().Mutable().PointerType()],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module14MutablePointer1_MPPMP2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void GenericPrimitiveArgument()
    {
        string mangled = NameMangler.MangleGeneric(
            "GenericPrimitive",
            [new GenericArgument(new Primitives().I32)]);

        Assert.AreEqual("GenericPrimitive$1$0_3i32", mangled);
    }

    [Test]
    public void GenericStructArgument()
    {
        string mangled = NameMangler.MangleGeneric(
            "GenericStruct",
            [new GenericArgument(TypeRef.Struct("MyStruct", new ModuleName("Another.Module")))]);

        Assert.AreEqual("GenericStruct$1$2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void GenericPointerArgument()
    {
        string mangled = NameMangler.MangleGeneric(
            "GenericPointer",
            [new GenericArgument(TypeRef.Struct("MyStruct", new ModuleName("Another.Module")).PointerType())]);

        Assert.AreEqual("GenericPointer$1$P2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void GenericMutablePointerArgument()
    {
        string mangled = NameMangler.MangleGeneric(
            "GenericMutablePointer",
            [new GenericArgument(TypeRef.Struct("MyStruct", new ModuleName("Another.Module")).Mutable().PointerType())]);

        Assert.AreEqual("GenericMutablePointer$1$MP2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void GenericThreeArguments()
    {
        string mangled = NameMangler.MangleGeneric(
            "GenericThreeArguments",
            [
                new GenericArgument(TypeRef.Struct("MyStruct", new ModuleName("Another.Module"))),
                new GenericArgument(new Primitives().I32),
                new GenericArgument(new Primitives().I32.Mutable().PointerType()),
            ]);

        Assert.AreEqual("GenericThreeArguments$3$2_7Another6Module_8MyStruct$0_3i32$MP0_3i32", mangled);
    }

    [Test]
    public void GenericGenericArgument()
    {
        string mangledOriginal = NameMangler.MangleGeneric(
            "GenericGenericArgument",
            [new GenericArgument(TypeRef.Struct("MyStruct", new ModuleName("Another.Module")))]);

        string mangled = NameMangler.MangleGeneric(
            "GenericThreeArguments",
            [new GenericArgument(TypeRef.Struct(mangledOriginal, new ModuleName("Another.Module")))]);

        Assert.AreEqual("GenericThreeArguments$1$2_7Another6Module_52GenericGenericArgument$1$2_7Another6Module_8MyStruct", mangled);
    }

    [Test]
    public void FunctionPrimitiveSlice()
    {
        string mangled = NameMangler.MangleIdentifier(
            "PrimitiveSlice",
            [new Primitives().I32.SliceType()],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module14PrimitiveSlice1_S0_3i32", mangled);
    }

    [Test]
    public void FunctionSlicePointer()
    {
        string mangled = NameMangler.MangleIdentifier(
            "SlicePointer",
            [new Primitives().I32.SliceType().PointerType()],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module12SlicePointer1_SP0_3i32", mangled);
    }

    [Test]
    public void FunctionMutableSlice()
    {
        string mangled = NameMangler.MangleIdentifier(
            "MutableSlice",
            [new Primitives().I32.Mutable().SliceType()],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module12MutableSlice1_MS0_3i32", mangled);
    }

    [Test]
    public void GenericSliceArgument()
    {
        string mangled = NameMangler.MangleGeneric(
            "GenericSlice",
            [new GenericArgument(new Primitives().I32.SliceType())]);

        Assert.AreEqual("GenericSlice$1$S0_3i32", mangled);
    }

    [Test]
    public void FunctionVarargs()
    {
        string mangled = NameMangler.MangleIdentifier(
            "VarargsFunction",
            [new Primitives().I32],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            true);

        Assert.AreEqual("__3_1A4Test6Module15VarargsFunction1_0_3i32_V", mangled);
    }

    [Test]
    public void FunctionVarargsNoArgs()
    {
        string mangled = NameMangler.MangleIdentifier(
            "VarargsNoArgs",
            new TypeRef[0],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            true);

        Assert.AreEqual("__3_1A4Test6Module13VarargsNoArgs0_V", mangled);
    }

    [Test]
    public void FunctionVarargsMultipleArgs()
    {
        string mangled = NameMangler.MangleIdentifier(
            "VarargsMulti",
            [new Primitives().I32, new Primitives().Bool],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            true);

        Assert.AreEqual("__3_1A4Test6Module12VarargsMulti2_0_3i32_0_4bool_V", mangled);
    }

    [Test]
    public void FunctionNonVarargsUnchanged()
    {
        string mangled = NameMangler.MangleIdentifier(
            "NonVarargs",
            [new Primitives().I32],
            [],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module10NonVarargs1_0_3i32", mangled);
    }

    [Test]
    public void FunctionExternVarargs()
    {
        string mangled = NameMangler.MangleIdentifier(
            "printf",
            [new Primitives().I8.PointerType()],
            [],
            ExternSource.C,
            new ModuleName("A.Test.Module"),
            true);

        Assert.AreEqual("printf", mangled);
    }

    [Test]
    public void FunctionNamedArgumentOnly()
    {
        string mangled = NameMangler.MangleIdentifier(
            "Named",
            [],
            [new NamedFunctionArgumentTyped("x", new Primitives().I32)],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module5Named0_1x~0_3i32", mangled);
    }

    [Test]
    public void FunctionPositionalAndNamedArguments()
    {
        string mangled = NameMangler.MangleIdentifier(
            "Mixed",
            [new Primitives().I32],
            [new NamedFunctionArgumentTyped("count", new Primitives().I32)],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module5Mixed1_0_3i32_5count~0_3i32", mangled);
    }

    [Test]
    public void FunctionMultipleNamedArguments()
    {
        var primitives = new Primitives();

        string mangled = NameMangler.MangleIdentifier(
            "MultiNamed",
            [],
            [new NamedFunctionArgumentTyped("a", primitives.I32), new NamedFunctionArgumentTyped("b", primitives.Bool)],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module10MultiNamed0_1a~0_3i32_1b~0_4bool", mangled);
    }

    [Test]
    public void FunctionNamedArgumentPointerAndStruct()
    {
        TypeRef myStruct = TypeRef.Struct("MyStruct", new ModuleName("Another.Module"));

        string mangled = NameMangler.MangleIdentifier(
            "NamedTypes",
            [],
            [
                new NamedFunctionArgumentTyped("ptr", myStruct.Mutable().PointerType()),
                new NamedFunctionArgumentTyped("slice", new Primitives().I32.SliceType()),
            ],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual(
            "__3_1A4Test6Module10NamedTypes0_3ptr~MP2_7Another6Module_8MyStruct_5slice~S0_3i32",
            mangled);
    }

    [Test]
    public void FunctionNamedArgumentsWithVarargs()
    {
        string mangled = NameMangler.MangleIdentifier(
            "NamedVarargs",
            [new Primitives().I32],
            [new NamedFunctionArgumentTyped("x", new Primitives().I32)],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            true);

        Assert.AreEqual("__3_1A4Test6Module12NamedVarargs1_0_3i32_1x~0_3i32_V", mangled);
    }

    [Test]
    public void FunctionNamedArgumentsOnGenericFunctionName()
    {
        string genericName = NameMangler.MangleGeneric("Gen", [new GenericArgument(new Primitives().I32)]);

        string mangled = NameMangler.MangleIdentifier(
            genericName,
            [new Primitives().I32],
            [new NamedFunctionArgumentTyped("extra", new Primitives().I32)],
            ExternSource.None,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("__3_1A4Test6Module12Gen$1$0_3i321_0_3i32_5extra~0_3i32", mangled);
    }

    [Test]
    public void FunctionNamedArgumentsIgnoredForExtern()
    {
        string mangled = NameMangler.MangleIdentifier(
            "externFunc",
            [],
            [new NamedFunctionArgumentTyped("x", new Primitives().I32)],
            ExternSource.C,
            new ModuleName("A.Test.Module"),
            false);

        Assert.AreEqual("externFunc", mangled);
    }

    [Test]
    public void FunctionNamedArgumentsDifferentNamesProduceDifferentNames()
    {
        var primitives = new Primitives();

        string a = NameMangler.MangleIdentifier(
            "Test", [], [new NamedFunctionArgumentTyped("a", primitives.I32)], ExternSource.None, new ModuleName("A.Module"), false);
        string b = NameMangler.MangleIdentifier(
            "Test", [], [new NamedFunctionArgumentTyped("b", primitives.I32)], ExternSource.None, new ModuleName("A.Module"), false);

        Assert.AreNotEqual(a, b);
    }

    [Test]
    public void FunctionNamedArgumentsDifferentTypesProduceDifferentNames()
    {
        var primitives = new Primitives();

        string intArg = NameMangler.MangleIdentifier(
            "Test", [], [new NamedFunctionArgumentTyped("x", primitives.I32)], ExternSource.None, new ModuleName("A.Module"), false);
        string boolArg = NameMangler.MangleIdentifier(
            "Test", [], [new NamedFunctionArgumentTyped("x", primitives.Bool)], ExternSource.None, new ModuleName("A.Module"), false);

        Assert.AreNotEqual(intArg, boolArg);
    }

    [Test]
    public void FunctionNamedArgumentsDifferFromPositionalWithSameType()
    {
        var primitives = new Primitives();

        string named = NameMangler.MangleIdentifier(
            "Test", [], [new NamedFunctionArgumentTyped("x", primitives.I32)], ExternSource.None, new ModuleName("A.Module"), false);
        string positional = NameMangler.MangleIdentifier(
            "Test", [primitives.I32], [], ExternSource.None, new ModuleName("A.Module"), false);

        Assert.AreNotEqual(named, positional);
    }
}
