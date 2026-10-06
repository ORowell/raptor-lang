using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;
using System.Text;

namespace Raptor.Compilation.CodeGen;

internal class FunctionCodeGen : ICodeGen
{
    private readonly Function _func;
    private readonly ICodeGen[]? _body;

    private readonly BuildState _buildState;
    private readonly bool _forGenericAnalysis;

    public FunctionCodeGen(
        Function func,
        ICodeGen[]? body,
        BuildState buildState,
        bool forGenericAnalysis)
    {
        _func = func;
        _body = body;
        _buildState = buildState;
        _forGenericAnalysis = forGenericAnalysis;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        if (_forGenericAnalysis)
        {
            return ValueRef.ConstBool(false, context.LlvmInfo);
        }

        foreach (FunctionArgument arg in _func.Args)
        {
            if (IsGenericAnalysisType(arg.Type, context.ModuleContext))
            {
                return ValueRef.ConstBool(false, context.LlvmInfo);
            }
        }

        if (IsGenericAnalysisType(_func.ReturnType, context.ModuleContext))
        {
            return ValueRef.ConstBool(false, context.LlvmInfo);
        }

        ValueRef llvm = _func.ToLlvm(context.LlvmInfo);

        if (_body == null)
        {
            llvm.SetLinkage(LlvmLinkage.ExternalLinkage);
            return ValueRef.ConstBool(false, context.LlvmInfo);
        }

        context.Builder.PositionBuilderAtEnd(llvm.AppendBasicBlock("entry"));

        TypeRef[] argTypes = GetArgTypes();
        ValueRef[] paramArr = llvm.GetParams(argTypes);

        LlvmMetadataRef? debugScope = llvm.SetDebugMetadataForFunction(
            context.Builder,
            GetDebuggerName(),
            _buildState.Location,
            false,
            argTypes,
            context.DebugScope);

        context = context.CloneForFunction(_func.Name, _func.ReturnType, debugScope);

        context = context.CloneForNewScope(_buildState);

        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        ExtractParams(context, paramArr);

        bool branches = _body.Any(x => x.Branches(context.Primitives));
        BlockUtility.CodeGen(context, _body, false, branches);

        if (!branches)
        {
            context.Builder.CreateRetVoid();
        }

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    private string GetDebuggerName()
    {
        var sb = new StringBuilder();
        sb.Append(_func.ModuleName.Name);
        sb.Append('.');
        sb.Append(_func.Name);
        sb.Append('(');

        sb.Append(string.Join(',', _func.Args.Select(x => x.Type.DisplayString())));

        sb.Append(')');

        return sb.ToString();
    }

    private void ExtractParams(CodeGenContext context, ValueRef[] paramArr)
    {
        for (int i = 0; i < paramArr.Length; i++)
        {
            ValueRef arg = paramArr[i];
            FunctionArgument funcArg = _func.Args[i];

            TypeRef paramType = funcArg.Type;

            arg.SetName(funcArg.Name);

            ValueRef ptr = paramType.Alloca(context.Builder, funcArg.Name);
            ptr.Store(context.Builder, arg);

            context.Scope.AddVariable(funcArg.Name, _buildState);
            context.Scope[funcArg.Name].Ptr = ptr;

            LlvmMetadataRef? diVariable = context.Builder.CreateDiVariable(
                context.DebugScope, funcArg.Name, _buildState.Location, funcArg.Type.GetDiType(context.Builder, context.DebugScope));

            if (diVariable != null)
            {
                ptr.InsertDeclare(context.Builder, context.DebugScope, _buildState.Location, diVariable.Value);
            }
        }
    }

    private TypeRef[] GetArgTypes()
    {
        var args = new List<TypeRef>();

        for(int i = 0; i < _func.Args.Length; i++)
        {
            TypeRef type = _func.Args[i].Type;

            args.Add(type);
        }

        return args.ToArray();
    }

    private static bool IsGenericAnalysisType(TypeRef type, ModuleContext moduleContext)
    {
        Struct? s = moduleContext.GetStruct(type.BaseType());
        if (s == null)
        {
            return false;
        }

        return s.GeneratedGenericAnalysisType;
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedFunctionExpr
        {
            Function = context.Reflection.GetAnalysisFunction(_func, context.ModuleContext, allocator, llvmInfo, _buildState),
            Body = _body != null
                ? new RaptorMaybe<RaptorSlice<IntPtr>>(RaptorMaybeKind.Some, _body.ToAnalysisSlice(allocator, context, llvmInfo))
                : new RaptorMaybe<RaptorSlice<IntPtr>>(RaptorMaybeKind.None, default),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Function);
    }
}
