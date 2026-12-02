using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class StructInitCodeGen : ICodeGen
{
    private readonly Struct _struct;
    private readonly FieldInit[] _fields;
    private readonly ICodeGen? _spread;
    private readonly Dictionary<string, CompTimeValue> _defaultValues;

    private readonly string _variableName;
    private readonly BuildState _buildState;

    public StructInitCodeGen(
        Struct @struct,
        FieldInit[] fields,
        ICodeGen? spread,
        Dictionary<string, CompTimeValue> defaultValues,
        string variableName,
        BuildState buildState)
    {
        _struct = @struct;
        _fields = fields;
        _spread = spread;
        _defaultValues = defaultValues;
        _variableName = variableName;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        if (!context.Scope.ContainsVariable(_variableName))
        {
            context.Scope.AddVariable(_variableName, _buildState);
        }

        Variable var = context.Scope[_variableName];
        if (var.Ptr != null)
        {
            return var.Ptr.Load(context.Builder);
        }

        Struct @struct = _struct;

        ValueRef alloca = @struct.Type.Alloca(context.Builder, _variableName);
        ValueRef? spread = _spread?.GetAddress(context);

        for (uint i = 0; i < @struct.Fields.Length; i++)
        {
            StructField field = @struct.Fields[i];

            ICodeGen? expr = _fields.FirstOrDefault(x => x.Name == field.Name)?.Value;

            ValueRef val;
            if(expr != null)
            {
                val = expr.CodeGen(context);
            }
            else if(spread != null)
            {
                val = spread.StructGep(context.Builder, i, field.Type).Load(context.Builder);
            }
            else if(_defaultValues.TryGetValue(field.Name, out CompTimeValue? defaultValue))
            {
                val = defaultValue.AsConstInit(context.LlvmInfo, context.ModuleContext);
            }
            else
            {
                throw new CompilerException("Spread was expected but not provided.");
            }

            ValueRef fieldGep = alloca.StructGep(context.Builder, i, field.Type);
            fieldGep.Store(context.Builder, val);
        }

        context.Scope[_variableName].Ptr = alloca;

        return alloca.Load(context.Builder);
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        if (!context.Scope.ContainsVariable(_variableName) || context.Scope[_variableName].Ptr == null)
        {
            CodeGen(context);
        }

        return context.Scope[_variableName].Ptr;
    }

    public TypeRef Type(AnalysisContext context)
    {
        return _struct.Type;
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        // This is just to handle error scenarios, where we exit before creating the value
        if (!context.VarInfos.Contains(_variableName))
        {
            return null;
        }

        return context.VarInfos.Get(_variableName);
    }


    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        var fields = new Dictionary<string, CompTimeValue>();
        foreach (var field in _struct.Fields)
        {
            FieldInit? providedField = _fields.FirstOrDefault(x => x.Name == field.Name);
            if (providedField != null)
            {
                CompTimeValue? compTime = providedField.Value.AsCompTimeValue(analysisContext);
                if (compTime == null)
                {
                    return null;
                }
                fields.Add(field.Name, compTime);
            }
            else
            {
                CompTimeValue? defaultValue = field.GetDefaultValue(analysisContext, _buildState);
                if (defaultValue == null)
                {
                    return null;
                }

                fields.Add(field.Name, defaultValue);
            }
        }

        return new CompTimeValue(fields, Type(analysisContext));
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        TypedFieldInit* fieldInits = allocator.Alloc<TypedFieldInit>(_fields.Length);
        for (int i = 0; i < _fields.Length; i++)
        {
            FieldInit field = _fields[i];
            fieldInits[i] = new TypedFieldInit
            {
                Name = new RaptorString(field.Name),
                Value = field.Value.AsTypedExpression(context, allocator, llvmInfo),
            };
        }

        var expr = new TypedStructInitExpr
        {
            Type = context.Reflection.GetAnalysisType(_struct.Type, context.ModuleContext, allocator, llvmInfo),
            FieldInits = new RaptorSlice<TypedFieldInit> { Ptr = fieldInits, Length = _fields.Length },
            Spread = _spread != null
                ? new RaptorMaybe<IntPtr>(RaptorMaybeKind.Some, (IntPtr)_spread.AsTypedExpression(context, allocator, llvmInfo))
                : new RaptorMaybe<IntPtr>(RaptorMaybeKind.None, default),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.StructInit);
    }
}
