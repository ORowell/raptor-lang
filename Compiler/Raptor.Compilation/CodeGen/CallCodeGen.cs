using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class CallCodeGen : ICodeGen
{
    private readonly Function? _func;
    private readonly ICodeGen[] _args;
    private readonly NamedFunctionArgumentValue[] _namedArgs;
    private readonly ICodeGen? _funcPtr;

    private readonly string? _variableName;
    private readonly TypeRef _returnType;
    private readonly ExternSource _externSource;

    private readonly BuildState _buildState;

    public CallCodeGen(
        Function? func,
        ICodeGen[] args,
        NamedFunctionArgumentValue[] namedArgs,
        ICodeGen? funcPtr,
        string? variableName,
        TypeRef returnType,
        ExternSource externSource,
        BuildState buildState)
    {
        _func = func;
        _args = args;
        _namedArgs = namedArgs;
        _funcPtr = funcPtr;
        _variableName = variableName;
        _returnType = returnType;
        _externSource = externSource;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        if (_variableName != null && _returnType != null)
        {
            context.Scope.AddVariable(_variableName, _buildState);
        }

        bool isNonExternVarargs = _func != null && _func.IsVarargs && _func.ExternSource != ExternSource.C;

        ValueRef[] args = _args.Select(x => x.CodeGen(context)).ToArray();

        if (_externSource == ExternSource.None || _externSource == ExternSource.Raptor)
        {
            ValueRef runtimeContext = Internals.ContextValueRef(context, _buildState);
            args = [runtimeContext, ..args];
        }

        if (isNonExternVarargs && _func != null)
        {
            args = PackVarargsIntoSlice(context, args, _func);
        }

        ValueRef[] optionalArgs = GetOptionalArgs(context);
        if(optionalArgs.Length > 0)
        {
            args = [..args, ..optionalArgs];
        }

        ValueRef result;
        if (_funcPtr != null && _returnType != null)
        {
            ValueRef funcPtrValue = _funcPtr.CodeGen(context)
                .CorrectFunctionPointerType();

            result = funcPtrValue.Call(context.Builder, args, _returnType, "funcPtrCall");
        }
        else if (_func != null)
        {
            result = _func.Call(context.Builder, args);
        }
        else
        {
            throw new CompilerException("Neither function nor function pointer was set in CallExpr during codegen.");
        }

        if (_returnType == null || _returnType == context.Primitives.Void)
        {
            return result;
        }

        if (_variableName == null)
        {
            throw new CompilerException("Variable name wasn't set for non-null return type.");
        }

        ValueRef alloca = _returnType.Alloca(context.Builder, "callResult");
        alloca.Store(context.Builder, result);
        context.Scope[_variableName].Ptr = alloca;

        return result;
    }

    private ValueRef[] GetOptionalArgs(CodeGenContext context)
    {
        var additionalArgs = new List<ValueRef>();
        foreach (NamedFunctionArgumentValue optionalArg in _namedArgs)
        {
            switch(optionalArg.Value)
            {
                case ICodeGen codeGen:
                    additionalArgs.Add(codeGen.CodeGen(context));
                    break;
                case CompTimeValue compTimeValue:
                    additionalArgs.Add(compTimeValue.AsConstInit(context.LlvmInfo, context.ModuleContext));
                    break;
                default:
                    throw new CompilerException("Unknown optional argument value type.");
            }
        }

        return additionalArgs.ToArray();
    }

    private ValueRef[] PackVarargsIntoSlice(CodeGenContext context, ValueRef[] args, Function func)
    {
        int fixedArgCount = func.Args.Length - 1;
        int varargCount = args.Length - fixedArgCount;

        TypeRef sliceType = func.Args[func.Args.Length - 1].Type;
        TypeRef elementType = sliceType.DereferenceType()
            ?? throw new CompilerException("Varargs slice type has no dereference type");

        TypeRef arrayType = Internals.GetOrCreateArrayType(elementType, context.ModuleContext, varargCount, _buildState);
        ValueRef arrayAlloca = arrayType.Alloca(context.Builder, "varargs_array");

        ValueRef elementsGep = arrayAlloca.StructGep(context.Builder, 0, elementType);
        for (int i = 0; i < varargCount; i++)
        {
            ValueRef elementPtr = elementsGep.Gep(context.Builder, ValueRef.ConstI32(i, context.LlvmInfo), elementType);
            elementPtr.Store(context.Builder, args[fixedArgCount + i]);
        }

        ValueRef sliceAlloca = sliceType.Alloca(context.Builder, "varargs_slice");

        ValueRef sliceDataPtr = sliceAlloca.StructGep(context.Builder, 0, elementType.PointerType());
        sliceDataPtr.Store(context.Builder, elementsGep);

        ValueRef sliceLengthPtr = sliceAlloca.StructGep(context.Builder, 1, context.Primitives.I32);
        sliceLengthPtr.Store(context.Builder, ValueRef.ConstI32(varargCount, context.LlvmInfo));

        ValueRef sliceValue = sliceAlloca.Load(context.Builder);

        ValueRef[] fixedArgs = args.Take(fixedArgCount).ToArray();
        return [..fixedArgs, sliceValue];
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        if (_returnType == null)
        {
            throw new CompilerException("Function was null when getting address of call result");
        }

        if (_returnType == context.Primitives.Void)
        {
            return null;
        }

        if (_variableName == null)
        {
            throw new CompilerException("Variable name was null for non-void call address lookup.");
        }

        CodeGen(context);
        return context.Scope[_variableName].Ptr;
    }

    public TypeRef Type(AnalysisContext context)
    {
        if (_func != null)
        {
            if (_func.Name == BaseModule.SliceFromPtrFuncName)
            {
                TypeRef derefType = _args[0].Type(context).DereferenceType()
                    ?? throw new CompilerException("SliceFromPointer expects pointer.");
                return derefType.SliceType();
            }

            return _func.ReturnType;
        }

        if (_funcPtr != null)
        {
            TypeRef type = _funcPtr.Type(context);
            TypeFunctionDetails funcDetails = type.GetFunctionDetails();
            return funcDetails.ReturnType;
        }

        return context.Primitives.Unknown;
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        if (_func == null)
        {
            throw new CompilerException("Can not determine if a CallExpr is addressable before it is analysed.");
        }

        if (_variableName == null)
        {
            return null;
        }

        return context.VarInfos.Get(_variableName);
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => !_returnType.IsVoid();

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        TypedCallProvider provider;
        if (_func != null)
        {
            provider = new TypedCallProvider(
                TypedCallProvider.TypedCallProviderKind.Function,
                context.Reflection.GetAnalysisFunction(_func, context.ModuleContext, allocator, llvmInfo, _buildState));
        }
        else if (_funcPtr != null)
        {
            provider = new TypedCallProvider(
                TypedCallProvider.TypedCallProviderKind.FunctionPtr,
                _funcPtr.AsTypedExpression(context, allocator, llvmInfo));
        }
        else
        {
            throw new CompilerException("Neither function nor function pointer was set in CallExpr during analysis.");
        }

        var expr = new TypedCallExpr
        {
            Provider = provider,
            Args = _args.ToAnalysisSlice(allocator, context, llvmInfo),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Call);
    }
}
