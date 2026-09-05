using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.Functions;

[TestFixture]
public class FunctionsTests
{
    [TestCase("AutoInsertReturnForVoidEmpty", "Done")]
    [TestCase("AutoInsertReturnForVoidNonEmpty", "Hello\nDone")]
    [TestCase("FunctionCall", "Hello\nDone")]
    [TestCase("ReturnValue", "5")]
    [TestCase("FunctionArgs", "3")]
    [TestCase("FunctionDeclaredAfterUse", "Done")]
    [TestCase("MutPointerUsedAsArgForNonMutPtr", "5")]
    [TestCase("SameNameDifferentParamCount", "1\n2\n3\n")]
    [TestCase("SameNameDifferentType", "1\n2\n")]
    [TestCase("GetPtrCallResult", "10\n")]
    [TestCase("FunctionPointers", "1\n2\n3\n3\n8\n")]
    [TestCase("OverloadOnPointerMutability", "i32*\ni32 mut*\n")]
    [TestCase("ExternVarargs", "1 2 3\n42\nDone")]
    [TestCase("ExternVarargsNoExtra", "Done")]
    [TestCase("NonExternVarargs", "1\n2\n3\n")]
    [TestCase("NonExternVarargsNoExtra", "0\nDone")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("Functions/Scripts", $"{file}.raptor")], result);
    }

    [TestCase("CodeAfterReturn", LogRepo.UnreachableCode)]
    [TestCase("IncorrectReturnType", LogRepo.InvalidReturn)]
    [TestCase("MissingReturnEmptyFunction", LogRepo.MissingReturn)]
    [TestCase("MissingReturnNonEmptyFunction", LogRepo.MissingReturn)]
    [TestCase("NoReturnValueWhenRequired", LogRepo.InvalidReturn, LogRepo.MissingReturn)]
    [TestCase("ReturnValueInVoid", LogRepo.InvalidReturn)]
    [TestCase("NotEnoughArgs", LogRepo.InvalidArguments, LogRepo.InvalidArguments)]
    [TestCase("TooManyArgs", LogRepo.InvalidArguments, LogRepo.InvalidArguments)]
    [TestCase("IncorrectArgs", LogRepo.InvalidArguments, LogRepo.InvalidArguments)]
    [TestCase("DuplicateParamName", LogRepo.VariableAlreadyExists)]
    [TestCase("ReturnMutabilityMustMatch", LogRepo.InvalidReturn)]
    [TestCase("MutArgument", LogRepo.InvalidMut)]
    [TestCase("VoidArgument", LogRepo.VoidParameter)]
    [TestCase("ParameterMutabilityMustMatch", LogRepo.InvalidArguments)]
    [TestCase("FunctionDoesNotExist", LogRepo.UnknownFunction)]
    [TestCase("FunctionPointersNotEnoughArgs", LogRepo.InvalidArguments)]
    [TestCase("FunctionPointersTooManyArgs", LogRepo.InvalidArguments)]
    [TestCase("FunctionPointersTypesDoNotMatchReturnType", LogRepo.InvalidStore)]
    [TestCase("FunctionPointersTypesDoNotMatchArgs", LogRepo.InvalidStore)]
    [TestCase("VarargsOnOperatorOverload", LogRepo.InvalidVarargs)]
    [TestCase("ExternWithTypedVarargs", LogRepo.InvalidVarargs)]
    [TestCase("NonExternWithUntypedVarargs", LogRepo.InvalidVarargs)]
    [TestCase("ReturnTypeMut", LogRepo.InvalidMut)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("Functions/Scripts", $"{file}.raptor")], errors);
    }
}
