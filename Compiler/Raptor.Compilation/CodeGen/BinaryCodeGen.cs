using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Variables;
using System.Xml.Linq;

namespace Raptor.Compilation.CodeGen;

public class BinaryCodeGen : ICodeGen
{
    private readonly ICodeGen _lhs;
    private readonly ICodeGen _rhs;
    private readonly int _op;

    private readonly BuildState _buildState;
    private readonly bool _lhsIsPointer;

    public BinaryCodeGen(
        ICodeGen lhs,
        ICodeGen rhs,
        int op,
        BuildState buildState,
        bool lhsIsPointer)
    {
        _lhs = lhs;
        _rhs = rhs;
        _op = op;
        _buildState = buildState;
        _lhsIsPointer = lhsIsPointer;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        if (_op == Tokens.And)
        {
            return CodeGenAnd(context);
        }
        else if (_op == Tokens.Or)
        {
            return CodeGenOr(context);
        }
        else if(Tokens.IsCompoundAssignment(_op))
        {
            return CodeGenCompoundAssignment(context);
        }

        ValueRef lhs = _lhs.CodeGen(context);
        ValueRef rhs = _rhs.CodeGen(context);

        return _op switch
        {
            '+' => lhs.Add(context.Builder, rhs),
            '-' => lhs.Subtract(context.Builder, rhs),
            '*' => lhs.Multiply(context.Builder, rhs),
            '/' => lhs.Divide(context.Builder, rhs),
            Tokens.EqualsCheck => lhs.Equals(context.Builder, rhs),
            Tokens.NotEqualsCheck => lhs.NotEquals(context.Builder, rhs),
            '<' => lhs.LessThan(context.Builder, rhs),
            '>' => lhs.GreaterThan(context.Builder, rhs),
            Tokens.LessThanOrEqual => lhs.LessThanOrEquals(context.Builder, rhs),
            Tokens.GreaterThanOrEqual => lhs.GreaterThanOrEquals(context.Builder, rhs),
            '%' => lhs.Modulo(context.Builder, rhs),
            _ => throw new CompilerException("Unexpected binary operator was passed through to code generation phase."),
        };
    }

    private ValueRef CodeGenAnd(CodeGenContext context)
    {
        LlvmValueRef parent = context.Builder.GetInsertBlock().Parent;

        LlvmBasicBlockRef mergeBlock = parent.AppendBasicBlock("andMerge");
        LlvmBasicBlockRef rhsBlock = parent.AppendBasicBlock("andRhsBlock");
        LlvmBasicBlockRef successBlock = parent.AppendBasicBlock("andSucccessBlock");
        LlvmBasicBlockRef failBlock = parent.AppendBasicBlock("andFailBlock");

        _lhs.CodeGen(context).CondBranch(context.Builder, rhsBlock, failBlock);

        context.Builder.PositionBuilderAtEnd(rhsBlock);
        _rhs.CodeGen(context).CondBranch(context.Builder, successBlock, failBlock);

        context.Builder.PositionBuilderAtEnd(successBlock);
        context.Builder.CreateBranch(mergeBlock);

        context.Builder.PositionBuilderAtEnd(failBlock);
        context.Builder.CreateBranch(mergeBlock);

        context.Builder.PositionBuilderAtEnd(mergeBlock);

        ValueRef phi = context.Primitives.Bool.CreatePhi(context.Builder, "andPhi");
        phi.AddIncoming(new[] { ValueRef.ConstBool(true, context.LlvmInfo) }, new[] { successBlock });
        phi.AddIncoming(new[] { ValueRef.ConstBool(false, context.LlvmInfo) }, new[] { failBlock });

        return phi;
    }

    private ValueRef CodeGenOr(CodeGenContext context)
    {
        LlvmValueRef parent = context.Builder.GetInsertBlock().Parent;

        LlvmBasicBlockRef mergeBlock = parent.AppendBasicBlock("orMerge");
        LlvmBasicBlockRef rhsBlock = parent.AppendBasicBlock("orRhsBlock");
        LlvmBasicBlockRef successBlock = parent.AppendBasicBlock("orSucccessBlock");
        LlvmBasicBlockRef failBlock = parent.AppendBasicBlock("orFailBlock");

        _lhs.CodeGen(context).CondBranch(context.Builder, successBlock, rhsBlock);

        context.Builder.PositionBuilderAtEnd(rhsBlock);
        _rhs.CodeGen(context).CondBranch(context.Builder, successBlock, failBlock);

        context.Builder.PositionBuilderAtEnd(successBlock);
        context.Builder.CreateBranch(mergeBlock);

        context.Builder.PositionBuilderAtEnd(failBlock);
        context.Builder.CreateBranch(mergeBlock);

        context.Builder.PositionBuilderAtEnd(mergeBlock);

        ValueRef phi = context.Primitives.Bool.CreatePhi(context.Builder, "orPhi");
        phi.AddIncoming(new[] { ValueRef.ConstBool(true, context.LlvmInfo) }, new[] { successBlock });
        phi.AddIncoming(new[] { ValueRef.ConstBool(false, context.LlvmInfo) }, new[] { failBlock });

        return phi;
    }

    private ValueRef CodeGenCompoundAssignment(CodeGenContext context)
    {
        ValueRef lhsPtr = _lhsIsPointer
            ? _lhs.CodeGen(context)
            : _lhs.GetAddress(context) ?? throw new CompilerException("Can't store into non-addressable");
        ValueRef rhs = _rhs.CodeGen(context);

        ValueRef result = _op switch
        {
            Tokens.PlusEqual => lhsPtr.Load(context.Builder).Add(context.Builder, rhs),
            Tokens.MinusEqual => lhsPtr.Load(context.Builder).Subtract(context.Builder, rhs),
            Tokens.MultiplyEqual => lhsPtr.Load(context.Builder).Multiply(context.Builder, rhs),
            Tokens.DivideEqual => lhsPtr.Load(context.Builder).Divide(context.Builder, rhs),
            _ => throw new NotImplementedException(),
        };

        lhsPtr.Store(context.Builder, result);

        return result;
    }
    
    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context)
    {
        switch (_op)
        {
            case '+':
            case '-':
            case '*':
            case '/':
            case '%':
            case Tokens.PlusEqual:
            case Tokens.MinusEqual:
            case Tokens.MultiplyEqual:
            case Tokens.DivideEqual:
                TypeRef lhsType = _lhs.Type(context);
                return lhsType;

            case Tokens.EqualsCheck:
            case Tokens.NotEqualsCheck:
            case '<':
            case '>':
            case Tokens.LessThanOrEqual:
            case Tokens.GreaterThanOrEqual:
            case Tokens.And:
            case Tokens.Or:
                return context.Primitives.Bool;

            case Tokens.Module:
                return context.Primitives.I32;

            default:
                _buildState.Add(LogRepo.InvalidBinaryOperation, $"Invalid binary operator: '{Tokens.ToString(_op)}'");
                return context.Primitives.Void;
        }
    }

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        CompTimeValue? lhs = _lhs.AsCompTimeValue(analysisContext);
        if(lhs == null)
        {
            return null;
        }

        CompTimeValue? rhs = _rhs.AsCompTimeValue(analysisContext);
        if(rhs == null)
        {
            return null;
        }

        if (lhs.Type != rhs.Type)
        {
            return null;
        }

        var primitives = analysisContext.ModuleRegistry.Primitives;

        TypeRef? expectedType = null;
        switch (_op)
        {
            case '+':
            case '-':
            case '*':
            case '/':
            case Tokens.EqualsCheck:
            case Tokens.NotEqualsCheck:
            case '<':
            case '>':
            case Tokens.LessThanOrEqual:
            case Tokens.GreaterThanOrEqual:
                expectedType = primitives.I32;
                break;
            case Tokens.And:
            case Tokens.Or:
                expectedType = analysisContext.Primitives.Bool;
                break;
        }

        if(expectedType == null || expectedType != lhs.Type)
        {
            return null;
        }

        switch (_op)
        {
            case '+':
                return new CompTimeValue(lhs.AsValueType<int>() + rhs.AsValueType<int>(), primitives.I32, analysisContext.ModuleContext);
            case '-':
                return new CompTimeValue(lhs.AsValueType<int>() - rhs.AsValueType<int>(), primitives.I32, analysisContext.ModuleContext);
            case '*':
                return new CompTimeValue(lhs.AsValueType<int>() * rhs.AsValueType<int>(), primitives.I32, analysisContext.ModuleContext);
            case '/':
                return new CompTimeValue(lhs.AsValueType<int>() / rhs.AsValueType<int>(), primitives.I32, analysisContext.ModuleContext);
            case Tokens.EqualsCheck:
                return new CompTimeValue(lhs.AsValueType<int>() == rhs.AsValueType<int>(), primitives.Bool, analysisContext.ModuleContext);
            case Tokens.NotEqualsCheck:
                return new CompTimeValue(lhs.AsValueType<int>() != rhs.AsValueType<int>(), primitives.Bool, analysisContext.ModuleContext);
            case '<':
                return new CompTimeValue(lhs.AsValueType<int>() < rhs.AsValueType<int>(), primitives.Bool, analysisContext.ModuleContext);
            case '>':
                return new CompTimeValue(lhs.AsValueType<int>() > rhs.AsValueType<int>(), primitives.Bool, analysisContext.ModuleContext);
            case Tokens.LessThanOrEqual:
                return new CompTimeValue(lhs.AsValueType<int>() <= rhs.AsValueType<int>(), primitives.Bool, analysisContext.ModuleContext);
            case Tokens.GreaterThanOrEqual:
                return new CompTimeValue(lhs.AsValueType<int>() >= rhs.AsValueType<int>(), primitives.Bool, analysisContext.ModuleContext);
            case Tokens.And:
                return new CompTimeValue(lhs.AsValueType<bool>() && rhs.AsValueType<bool>(), primitives.Bool, analysisContext.ModuleContext);
            case Tokens.Or:
                return new CompTimeValue(lhs.AsValueType<bool>() || rhs.AsValueType<bool>(), primitives.Bool, analysisContext.ModuleContext);
        }

        return null;
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedBinaryExpr
        {
            Lhs = _lhs.AsTypedExpression(context, allocator, llvmInfo),
            Rhs = _rhs.AsTypedExpression(context, allocator, llvmInfo),
            Operator = _op switch
            {
                '+' => BinaryOperator.Plus,
                '-' => BinaryOperator.Minus,
                '*' => BinaryOperator.Multiply,
                '/' => BinaryOperator.Divide,
                Tokens.EqualsCheck => BinaryOperator.Equals,
                Tokens.NotEqualsCheck => BinaryOperator.NotEquals,
                '<' => BinaryOperator.LessThan,
                '>' => BinaryOperator.GreaterThan,
                Tokens.LessThanOrEqual => BinaryOperator.LessThanOrEqual,
                Tokens.GreaterThanOrEqual => BinaryOperator.GreaterThanOrEqual,
                Tokens.And => BinaryOperator.And,
                Tokens.Or => BinaryOperator.Or,
                '%' => BinaryOperator.Modulo,
                Tokens.PlusEqual => BinaryOperator.PlusEqual,
                Tokens.MinusEqual => BinaryOperator.MinusEqual,
                Tokens.MultiplyEqual => BinaryOperator.MultiplyEqual,
                Tokens.DivideEqual => BinaryOperator.DivideEqual,
                _ => throw new CompilerException("Unexpected binary operator was passed through to analysis serialisation phase."),
            }
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Binary);
    }
}
