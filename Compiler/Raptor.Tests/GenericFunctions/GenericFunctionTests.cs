using Raptor.Compilation.BuildLogging;

namespace Raptor.Tests.GenericFunctions;

[TestFixture]
public class GenericFunctionsTests
{
    [TestCase("AutoInsertReturnForVoidEmpty", "Done")]
    [TestCase("AutoInsertReturnForVoidNonEmpty", "Hello\nDone")]
    [TestCase("InSignature", "1")]
    [TestCase("FunctionDeclaredAfterUse", "Done")]
    [TestCase("MutPointerUsedAsArgForNonMutPtr", "5")]
    [TestCase("SameNameDifferentParamCount", "1 param\n2 params\n")]
    [TestCase("SameNameDifferentType", "T\nT*\n")]
    [TestCase("GetPtrCallResult", "10\n")]
    [TestCase("OverloadOnPointerMutability", "T*\nT mut*\n")]
    [TestCase("VarargsGenericFunction", "1\n2\n3\n")]
    public void Run(string file, string result)
    {
        TestRunner.TestResult([Path.Combine("GenericFunctions/Scripts", $"{file}.raptor")], result);
    }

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
    [TestCase("VoidGenericArgument", LogRepo.InvalidGenericArgument, LogRepo.UnknownFunction)]
    [TestCase("ConstructValueForGenericType", LogRepo.InvalidStructInit)]
    public void Error(string file, params string[] errors)
    {
        TestRunner.TestErrors([Path.Combine("GenericFunctions/Scripts", $"{file}.raptor")], errors);
    }
}
