namespace Raptor.Compilation.BuildLogging;

public class LogRepo
{
    // 0xx - Internal/Not code related
    public const string InternalCompilerError = "RAP000";
    public const string MissingEntryPoint = "RAP001";
    public const string MissingLibrary = "RAP002";
    public const string UnknownFile = "RAP003";
    public const string MissingLibraryDependency = "RAP004";
    public const string IncompatibleLibraryDependencies = "RAP005";

    // 1xx - Parsing
    public const string UnexpectedToken = "RAP100";
    public const string InvalidNumericValue = "RAP101";
    public const string ExprAtWrongLevel = "RAP102";
    public const string UnexpectedExpression = "RAP103";

    // 2xx - Top level
    public const string UnknownType = "RAP200";
    public const string UnknownFunction = "RAP201";
    public const string UnknownConstraint = "RAP202";
    public const string AmbiguousType = "RAP203";
    public const string AmbiguousFunctionOrVariable = "RAP204";
    public const string AmbiguousConstraint = "RAP205";
    public const string DuplicateType = "RAP206";
    public const string DuplicateFunction = "RAP207";
    public const string InvalidGet = "RAP208";
    public const string InaccessibleType = "RAP209";
    public const string InaccessibleFunction = "RAP210";
    public const string InaccessibleField = "RAP211";
    public const string InaccessibleConstraint = "RAP212";
    public const string PrivateStructNonPrivateField = "RAP213";
    public const string ExportedStructRequiresExportedFields = "RAP214";
    public const string ExportedFunctionRequiresExportedTypes = "RAP215";
    public const string InvalidStructMember = "RAP216";
    public const string TypeContainsItself = "RAP217";
    public const string DuplicateEnumItem = "RAP218";
    public const string InvalidEnumStructure = "RAP219";
    public const string InvalidGenericArgumentDefinition = "RAP220";
    public const string InvalidGenericArgument = "RAP221";
    public const string InvalidGenericConstraints = "RAP222";
    public const string ConstraintWithoutGenericParameters = "RAP223";
    public const string DuplicateConstraint = "RAP224";
    public const string InvalidFunctionPointer = "RAP225";
    public const string InvalidOperatorOverload = "RAP226";
    public const string InvalidVarargs = "RAP227";
    public const string UseUnsafeFunctionOutsideUnsafe = "RAP228";
    public const string InvalidGlobalVariable = "RAP229";
    public const string ExportedGlobalVariableRequiresExportedType = "RAP230";
    public const string InvalidFunctionParameter = "RAP231";

    // 3xx - Inside functions
    public const string VariableAlreadyExists = "RAP300";
    public const string VoidParameter = "RAP301";
    public const string VoidVariable = "RAP302";
    public const string UnknownVariableOrFunction = "RAP303";
    public const string InvalidArguments = "RAP304";
    public const string InvalidReturn = "RAP305";
    public const string MissingReturn = "RAP306";
    public const string InvalidBinaryOperation = "RAP307";
    public const string InvalidBitwiseOperation = "RAP308";
    public const string InvalidCast = "RAP309";
    public const string InvalidStore = "RAP310";
    public const string InvalidMut = "RAP311";
    public const string InvalidMutation = "RAP312";
    public const string InvalidField = "RAP313";
    public const string InvalidStructInit = "RAP314";
    public const string InvalidStructAccess = "RAP315";
    public const string InvalidEnumInit = "RAP316";
    public const string UnreachableCode = "RAP317";
    public const string UsedUninitialised = "RAP318";
    public const string MaybeInitialisedAtEnd = "RAP319";
    public const string InvalidIfCondition = "RAP320";
    public const string InvalidWhileCondition = "RAP321";
    public const string BreakOutsideLoop = "RAP322";
    public const string ContinueOutsideLoop = "RAP323";
    public const string InvalidForRange = "RAP324";
    public const string InvalidSwitch = "RAP325";
    public const string InvalidCaseLabel = "RAP326";
    public const string DuplicateSwitchCases = "RAP327";
    public const string InvalidFallThrough = "RAP328";
    public const string IncompleteSwitch = "RAP329";
    public const string DefaultNotLast = "RAP330";
    public const string MultipleDefaultsInSwitch = "RAP331";
    public const string CanNotBeAddressed = "RAP332";
    public const string CanNotBeDereferenced = "RAP333";
    public const string PointerCastOutsideUnsafe = "RAP334";
    public const string DefaultOutsideUnsafe = "RAP335";
    public const string InvalidUnsafeFlag = "RAP336";
    public const string InvalidEmptyArray = "RAP337";
    public const string InvalidPanic = "RAP338";
    public const string InvalidUsingBlock = "RAP339";
    public const string ArrayInitItemsDoNotMatch = "RAP340";
    public const string InvalidArrayBulkInit = "RAP341";
    public const string VoidArray = "RAP342";
    public const string InvalidSlice = "RAP343";

    // 4xx - Modules/Files
    public const string MissingModuleDeclaration = "RAP400";
    public const string UsingCurrentModule = "RAP401";
    public const string DuplicateUsing = "RAP402";
    public const string UndeclaredModule = "RAP403";
    public const string EmptyFile = "RAP404";
    public const string MainModuleInLibrary = "RAP405";
    public const string UnterminatedString = "RAP406";
    public const string InvalidModuleName = "RAP407";

    // 5xx - Meta
    public const string MetaLog = "RAP500";
    public const string ValueNotMeta = "RAP501";
    public const string FieldNotAvailableAtCompileTime = "RAP502";
    public const string InvalidCompFlag = "RAP503";
}
