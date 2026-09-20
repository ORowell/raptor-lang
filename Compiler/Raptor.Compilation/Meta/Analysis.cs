using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Meta;

public unsafe struct TypedExpression
{
    public TypedExpr* Expr;

    public RaptorType* Type;

    public RaptorCodeLocation Location;
}

public unsafe struct RaptorTypeKind
{
    public TypeVariety Value;

    private int _padding;

    private fixed long _vals[4];

    public static RaptorTypeKind Create<T>(TypeVariety variety, T val) where T : unmanaged
    {
        var result = new RaptorTypeKind { Value = variety };

        T* funcKind = (T*)&result._vals[0];
        *funcKind = val;

        return result;
    }
}

public unsafe struct RaptorTypeKindFunction
{
    public RaptorType* ReturnType;
    // IntPtr -> RaptorType* (C# generics don't like pointers annoyingly)
    public RaptorSlice<IntPtr> Args;
    public bool IsVarArgs;
}

public unsafe struct RaptorTypeKindPointer
{
    public RaptorType* DerefeType;
    public bool DerefMut;
}

public unsafe struct RaptorStructField
{
    public RaptorString Name;
    public RaptorType* Type;
    public AccessModifier Access;
}

public struct RaptorTypeKindStruct
{
    public RaptorSlice<RaptorStructField> Fields;
}

public struct RaptorEnumVariant
{
    public RaptorString Name;
    public int Value;
    public RaptorSlice<RaptorStructField> Fields;
}

public struct RaptorTypeKindEnum
{
    public RaptorSlice<RaptorEnumVariant> Variants;
}

public unsafe struct RaptorTypeKindArray
{
    public RaptorType* ElementType;
    public int Length;
    public bool ElementTypeMut;
}

public unsafe struct RaptorTypeKindSlice
{
    public RaptorType* ElementType;
    public bool ElementTypeMut;
}

public struct RaptorType
{
    public long Id;
    public RaptorString Name;
    public RaptorString ModuleName;
    public RaptorString FullName;
    public AccessModifier AccessModifier;
    public RaptorTypeKind Kind;
    public int Size;
    public bool IsExported;
}

public unsafe struct TypedExpr
{
    public TypedExpr(TypedExprKind kind, void* data)
    {
        Kind = kind;
        Data = data;
        _padding = 0;
    }

    public TypedExprKind Kind;

    // For alignment purposes, add a padding field to ensure the struct is aligned correctly in memory.
    private readonly int _padding;

    public void* Data;

    public enum TypedExprKind
    {
        ArrayBulkInit = 0,
        ArrayDirectInit = 1,
        BinaryBitwise = 2,
        Binary = 3,
        BitwiseNot = 4,
        Block = 5,
        Bool = 6,
        Break = 7,
        Call = 8,
        Cast = 9,
        Continue = 10,
        Default = 11,
        Defer = 12,
        Dereference = 13,
        Enum = 14,
        EnumInit = 15,
        Float = 16,
        For = 17,
        Function = 18,
        FunctionLookup = 19,
        GetPtr = 20,
        GlobalVariable = 21,
        If = 22,
        Integer = 23,
        Invert = 24,
        MetaFunctionName = 25,
        Negation = 26,
        OperatorOverload = 27,
        Panic = 28,
        Reflection = 29,
        Return = 30,
        SizeOf = 31,
        SliceAccess = 32,
        Slice = 33,
        Store = 34,
        String = 35,
        StructAccess = 36,
        Struct = 37,
        StructInit = 38,
        Switch = 39,
        Unsafe = 40,
        Using = 41,
        Variable = 42,
        VariableDeclaration = 43,
        While = 44,
    }
}

public unsafe struct TypedFieldInit
{
    public RaptorString Name;
    public TypedExpression* Value;
}

public unsafe struct TypedFunctionArgument
{
    public RaptorString Name;
    public RaptorType* Type;
}

public unsafe struct TypedFunction
{
    public RaptorString Name;
    public RaptorString ModuleName;
    public RaptorType* ReturnType;
    public RaptorSlice<TypedFunctionArgument> Args;
    public AccessModifier AccessModifier;
    public ExternSource ExternSource;
    public bool IsUnsafe;
    public RaptorString SourcePackage;
    public RaptorCodeLocation Location;
}

public unsafe struct TypedArrayBulkInitExpr
{
    public int Length;
    public TypedExpression* Element;
    public RaptorType* ElementsType;
    public RaptorType* ArrType;
}

public unsafe struct TypedArrayDirectInitExpr
{
    // Should be TypedExpression*
    public RaptorSlice<IntPtr> Element;
    public RaptorType* ElementsType;
    public RaptorType* ArrType;
}

public enum BinaryBitwiseOperator
{
    BitAnd = 0,
    BitOr = 1,
    BitXor = 2,
    BitShiftLeft = 3,
    BitShiftRight = 4,
}

public unsafe struct TypedBinaryBitwiseExpr
{
    public TypedExpression* Left;
    public TypedExpression* Right;
    public BinaryBitwiseOperator Operator;
}

public enum BinaryOperator
{
    Plus = 0,
    Minus = 1,
    Multiply = 2,
    Divide = 3,
    Equals = 4,
    NotEquals = 5,
    LessThan = 6,
    GreaterThan = 7,
    LessThanOrEqual = 8,
    GreaterThanOrEqual = 9,
    And = 10,
    Or = 11,
    EmptyIndex = 12,
    Modulo = 13,
    PlusEqual = 14,
    MinusEqual = 15,
    MultiplyEqual = 16,
    DivideEqual = 17,
}

public unsafe struct TypedBinaryExpr
{
    public TypedExpression* Lhs;
    public TypedExpression* Rhs;
    public BinaryOperator Operator;
}

public unsafe struct TypedBitwiseNotExpr
{
    public TypedExpression* Expr;
}

public struct TypedBlockExpr
{
    // TypedExpression*
    public RaptorSlice<IntPtr> Body;
    public bool IsNewScope;
}

public struct TypedBoolExpr
{
    public bool Value;
}

public struct TypedBreakExpr
{}

