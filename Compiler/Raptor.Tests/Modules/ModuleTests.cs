using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Modules;


[TestFixture]
public class ModuleTests
{
    [TestCase("FunctionFromDifferentModule", "Hello, world!")]
    [TestCase("StructFromDifferentModule", "This is my string")]
    [TestCase("StructFromDifferentModuleGenericStruct", "This is my generic string")]
    [TestCase("SameModuleDifferentFiles", "Hello!")]
    [TestCase("CircularDependency", "Hola!\n3\n")]
    [TestCase("Overload", "5\n6\n")]
    [TestCase("SameStructDifferentModulePrivate", "5\n10\n")]
    [TestCase("SameStructDifferentModulePrivateGenericStruct", "6\n11\n")]
    [TestCase("SameFunctionDifferentModulePrivate", "Identity 1\nIdentity 2\n5\n")]
    [TestCase("FunctionReturningInaccessibleStruct", "Done")]
    [TestCase("FunctionReturningInaccessibleStructCleanup", "Done\n")]
    [TestCase("PrivateStructForPrivateField", "5\n")]
    [TestCase("PrivateStructForPrivateFieldGenericStruct", "6\n")]
    [TestCase("InitStructWithPrivateInsideModule", "5\n")]
    [TestCase("InitStructWithPrivateInsideModuleGenericStruct", "6\n")]
    [TestCase("InitStructWithPrivateInsideModuleDifferentFile", "10\n")]
    [TestCase("InitStructWithPrivateInsideModuleDifferentFileGenericStruct", "11\n")]
    [TestCase("GetInsideModule", "15\n")]
    [TestCase("GetInsideModuleGenericStruct", "16\n")]
    [TestCase("GetInsideModuleDifferentFile", "20\n")]
    [TestCase("GetInsideModuleDifferentFileGenericStruct", "21\n")]
    [TestCase("GetOutsideModule", "25\n")]
    [TestCase("GetOutsideModuleGenericStruct", "26\n")]
    [TestCase("GetMutateInsideModuleViaPointer", "2\n")]
    [TestCase("GetMutateInsideModuleViaPointerGenericStruct", "3\n")]
    [TestCase("GetMutateInsideModuleDirect", "51\n")]
    [TestCase("GetMutateInsideModuleDirectGenericStruct", "53\n")]
    [TestCase("PubMutateOutsideModuleDirect", "71\n")]
    [TestCase("PubMutateOutsideModuleDirectGenericStruct", "72\n")]
    [TestCase("PubMutateOutsideModuleViaPointer", "81\n")]
    [TestCase("PubMutateOutsideModuleViaPointerGenericStruct", "82\n")]
    [TestCase("GenericStructPubGenericTypeFromCallingModule", "Integer value: 100\nDone\n")]
    [TestCase("GenericStructPrivateGenericTypeFromCallingModule", "Integer value: 200\nDone\n")]
    [TestCase("EnumContainPublicStructDifferentModule", "5\n")]
    [TestCase("GenericEnumContainPublicStructDifferentModule", "6\n")]
    [TestCase("PrivateEnumContainPrivateStructSameModule", "42\n")]
    [TestCase("PrivateGenericEnumContainPrivateStructSameModule", "43\n")]
    [TestCase("PrivateEnumFromSameModule", "1\n")]
    [TestCase("PrivateGenericEnumFromSameModule", "2\n")]
    [TestCase("PublicEnumFromDifferentModule", "One\n")]
    [TestCase("PublicGenericEnumFromDifferentModule", "Uno\n")]
    [TestCase("PublicEnumFromSameModule", "Un\n")]
    [TestCase("PublicGenericEnumFromSameModule", "Une\n")]
    [TestCase("GenericEnumPubGenericTypeFromCallingModule", "Integer value: 100\nDone\n")]
    [TestCase("GenericEnumPrivateGenericTypeFromCallingModule", "Integer value: 200\nDone\n")]
    [TestCase("OverloadGenericFunction", "5\n20\n10\n")]
    [TestCase("SameGenericFunctionDifferentModulePrivate", "Identity 1\nIdentity 2\n5\n")]
    [TestCase("GenericFunctionPrivateGenericTypeFromCallingModule", "Here's an arbitrary number: 42\nDone\n")]
    [TestCase("GenericFunctionPubGenericTypeFromCallingModule", "Done\n")]
    [TestCase("ConstraintDifferentModulePubMet", "")]
    [TestCase("ConstraintGenericModuleCanNotSeeImplementation", "MyStruct: 42\n")]
    [TestCase("GlobalVariablePubOtherModule", "6\n")]
    [TestCase("ShorthandStructPublicFields", "71\n6\n")]
    [TestCase("ShorthandStructPublicFieldsGenericStruct", "71\n6\n")]
    [TestCase("ShorthandPrivateStructPrivateFieldType", "7\n")]
    [TestCase("DefaultValuesDifferentModule", "1, 2\n1, 20\n")]
    [TestCase("ShorthandDefaultValuesDifferentModule", "1, 2\n1, 20\n")]
    public void Run(string folderName, string result)
    {
        string dir = Path.Combine("Modules/Scripts", folderName);
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        TestRunner.TestResult([file1, file2], result);
    }

    [Test]
    public void GenericStructGenericTypeFromOtherModule()
    {
        string dir = "Modules/Scripts/GenericStructGenericTypeFromOtherModule";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");
        string file4 = Path.Combine(dir, "File4.raptor");

        const string expectedResult = "Integer value: 100\nDone\n";

        TestRunner.TestResult([file1, file2, file3, file4], expectedResult);
    }

    [Test]
    public void GenericEnumGenericTypeFromOtherModule()
    {
        string dir = "Modules/Scripts/GenericEnumGenericTypeFromOtherModule";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");
        string file4 = Path.Combine(dir, "File4.raptor");

        const string expectedResult = "Integer value: 100\nDone\n";

        TestRunner.TestResult([file1, file2, file3, file4], expectedResult);
    }

    [Test]
    public void GenericFunctionGenericTypeFromOtherModule()
    {
        string dir = "Modules/Scripts/GenericFunctionGenericTypeFromOtherModule";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");
        string file4 = Path.Combine(dir, "File4.raptor");

        const string expectedResult = "Done\n";

        TestRunner.TestResult([file1, file2, file3, file4], expectedResult);
    }

    [Test]
    public void CleanupAndPrivacyAcrossMultipleModules()
    {
        string dir = "Modules/Scripts/CleanupAndPrivacyAcrossMultipleModules";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");
        string file4 = Path.Combine(dir, "File4.raptor");
        string file5 = Path.Combine(dir, "File5.raptor");

        const string expectedResult = "Done\n";

        TestRunner.TestResult([file1, file2, file3, file4, file5], expectedResult);
    }

    [Test]
    public void CleanupAndPrivacyAcrossMultipleModulesForGenericStructs()
    {
        string dir = "Modules/Scripts/CleanupAndPrivacyAcrossMultipleModulesForGenericStructs";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");
        string file4 = Path.Combine(dir, "File4.raptor");
        string file5 = Path.Combine(dir, "File5.raptor");
        string file6 = Path.Combine(dir, "File6.raptor");

        const string expectedResult = "";

        TestRunner.TestResult([file1, file2, file3, file4, file5, file6], expectedResult);
    }

    [Test]
    public void SubmoduleAccessContainingModule()
    {
        string dir = "Modules/Scripts/SubmoduleAccessContainingModule";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");

        const string expectedResult = "11\n22\n4\n5\n10\n7\n42\n";

        TestRunner.TestResult([file1, file2, file3], expectedResult);
    }

    [Test]
    public void ConstraintDifferentModuleMetByThirdModulePrivate()
    {
        string dir = "Modules/Scripts/ConstraintDifferentModuleMetByThirdModulePrivate";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");

        TestRunner.TestErrors([file1, file2, file3], [LogRepo.InvalidGenericArgument]);
    }

    [Test]
    public void ConstraintDifferentModuleMetByThirdModulePublic()
    {
        string dir = "Modules/Scripts/ConstraintDifferentModuleMetByThirdModulePublic";
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        string file3 = Path.Combine(dir, "File3.raptor");

        TestRunner.TestResult([file1, file2, file3], "");
    }

    [TestCase("DuplicateFunction", LogRepo.DuplicateFunction)]
    [TestCase("DuplicateStruct", LogRepo.DuplicateType)]
    [TestCase("DuplicateGenericStruct", LogRepo.DuplicateType)]
    [TestCase("DuplicateEnum", LogRepo.DuplicateType)]
    [TestCase("DuplicateGenericEnum", LogRepo.DuplicateType)]
    [TestCase("AmbiguousFunction", LogRepo.AmbiguousFunctionOrVariable)]
    [TestCase("AmbiguousStruct", LogRepo.AmbiguousType)]
    [TestCase("AmbiguousGenericStruct", LogRepo.AmbiguousType)]
    [TestCase("AmbiguousEnum", LogRepo.AmbiguousType)]
    [TestCase("AmbiguousGenericEnum", LogRepo.AmbiguousType)]
    [TestCase("ModuleDeclarationMissing", LogRepo.MissingModuleDeclaration)]
    [TestCase("ModuleMissing", LogRepo.UndeclaredModule)]
    [TestCase("UsingCurrentModule", LogRepo.UsingCurrentModule)]
    [TestCase("EmptyFile", LogRepo.EmptyFile)]
    [TestCase("DuplicateUsing", LogRepo.DuplicateUsing)]
    [TestCase("FunctionFromDifferentModuleNoUsing", LogRepo.UnknownFunction)]
    [TestCase("StructFromDifferentModuleNoUsing", LogRepo.UnknownType)]
    [TestCase("StructFromDifferentModuleNoUsingGenericStruct", LogRepo.UnknownType)]
    [TestCase("StructFromDifferentModulePrivate", LogRepo.InaccessibleType)]
    [TestCase("StructFromDifferentModulePrivateGenericStruct", LogRepo.InaccessibleType)]
    [TestCase("FunctionFromDifferentModulePrivate", LogRepo.UnknownFunction)]
    [TestCase("InitStructWithPrivateOutsideModule", LogRepo.InvalidStructInit)]
    [TestCase("InitStructWithPrivateOutsideModuleGenericStruct", LogRepo.InvalidStructInit)]
    [TestCase("GetMutateOutsideModuleDirect", LogRepo.InvalidMutation)]
    [TestCase("GetMutateOutsideModuleDirectGenericStruct", LogRepo.InvalidMutation)]
    [TestCase("GetMutateOutsideModuleViaPointer", LogRepo.InvalidMutation)]
    [TestCase("GetMutateOutsideModuleViaPointerGenericStruct", LogRepo.InvalidMutation)]
    [TestCase("PrivateStructForGet", LogRepo.PrivateStructNonPrivateField)]
    [TestCase("PrivateStructForGetGenericStruct", LogRepo.PrivateStructNonPrivateField)]
    [TestCase("PrivateStructForPub", LogRepo.PrivateStructNonPrivateField)]
    [TestCase("PrivateStructForPubGenericStruct", LogRepo.PrivateStructNonPrivateField)]
    [TestCase("FunctionPointerPrivateOtherModule", LogRepo.UnknownVariableOrFunction, LogRepo.InvalidStore)]
    [TestCase("EnumContainPrivateStructDifferentModule", LogRepo.InaccessibleType, LogRepo.InaccessibleType)]
    [TestCase("GenericEnumContainPrivateStructDifferentModule", LogRepo.InaccessibleType)]
    [TestCase("PrivateEnumFromDifferentModule", LogRepo.InaccessibleType)]
    [TestCase("PrivateGenericEnumFromDifferentModule", LogRepo.InaccessibleType)]
    [TestCase("PublicEnumContainPrivateStruct", LogRepo.PrivateStructNonPrivateField)]
    [TestCase("AmbiguousGenericFunction", LogRepo.AmbiguousFunctionOrVariable)]
    [TestCase("DuplicateGenericFunction", LogRepo.DuplicateFunction)]
    [TestCase("GenericFunctionFromDifferentModulePrivate", LogRepo.UnknownFunction)]
    [TestCase("ConstraintDifferentModulePubNotMet", LogRepo.InvalidGenericArgument)]
    [TestCase("ConstraintDifferentModuleNotPubMet", LogRepo.InaccessibleConstraint)]
    [TestCase("ConstraintDifferentModuleNotPubNotMet", LogRepo.InaccessibleConstraint)]
    [TestCase("GenericStructOtherModuleConstraintNotMet", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericEnumOtherModuleConstraintNotMet", LogRepo.InvalidGenericArgument)]
    [TestCase("GenericFunctionOtherModuleConstraintNotMet", LogRepo.InvalidGenericArgument)]
    [TestCase("GlobalVariablePrivateOtherModule", LogRepo.UnknownVariableOrFunction)]
    [TestCase("AmbiguousGlobalVariable", LogRepo.AmbiguousFunctionOrVariable)]
    [TestCase("DefaultValuesPrivateFieldOutsideModule", LogRepo.InvalidStructInit)]
    public void Error(string folderName, params string[] errors)
    {
        string dir = Path.Combine("Modules/Scripts", folderName);
        string file1 = Path.Combine(dir, "File1.raptor");
        string file2 = Path.Combine(dir, "File2.raptor");
        TestRunner.TestErrors([file1, file2], errors);
    }
}
