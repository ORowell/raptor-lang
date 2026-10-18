using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class ConstraintCodeGen : ICodeGen
{
    public readonly record struct ResolvedConstraintFunction(string Name, TypeRef ReturnType, FunctionArgument[] Args);

    private readonly string _name;
    private readonly string[] _genericArgDescriptions;
    private readonly AccessModifier _access;
    private readonly ResolvedConstraintFunction[] _functions;
    private readonly BuildState _buildState;

    public ConstraintCodeGen(
        string name,
        string[] genericArgDescriptions,
        AccessModifier access,
        ResolvedConstraintFunction[] functions,
        BuildState buildState)
    {
        _name = name;
        _genericArgDescriptions = genericArgDescriptions;
        _access = access;
        _functions = functions;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context) => ValueRef.ConstBool(false, context.LlvmInfo);

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        RaptorString* genericArgsPtr = allocator.Alloc<RaptorString>(_genericArgDescriptions.Length);
        for (int i = 0; i < _genericArgDescriptions.Length; i++)
        {
            genericArgsPtr[i] = new RaptorString(_genericArgDescriptions[i]);
        }

        TypedConstraintFunction* functionsPtr = allocator.Alloc<TypedConstraintFunction>(_functions.Length);
        for (int i = 0; i < _functions.Length; i++)
        {
            ResolvedConstraintFunction func = _functions[i];

            TypedFunctionArgument* argsPtr = allocator.Alloc<TypedFunctionArgument>(func.Args.Length);
            for (int j = 0; j < func.Args.Length; j++)
            {
                argsPtr[j] = new TypedFunctionArgument
                {
                    Name = new RaptorString(func.Args[j].Name),
                    Type = context.Reflection.GetAnalysisType(func.Args[j].Type, context.ModuleContext, allocator, llvmInfo),
                };
            }

            functionsPtr[i] = new TypedConstraintFunction
            {
                Name = new RaptorString(func.Name),
                ReturnType = context.Reflection.GetAnalysisType(func.ReturnType, context.ModuleContext, allocator, llvmInfo),
                Args = new RaptorSlice<TypedFunctionArgument> { Ptr = argsPtr, Length = func.Args.Length },
            };
        }

        var expr = new TypedConstraintExpr
        {
            Name = new RaptorString(_name),
            GenericArgDescriptions = new RaptorSlice<RaptorString> { Ptr = genericArgsPtr, Length = _genericArgDescriptions.Length },
            AccessModifier = _access,
            Functions = new RaptorSlice<TypedConstraintFunction> { Ptr = functionsPtr, Length = _functions.Length },
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Constraint);
    }
}
