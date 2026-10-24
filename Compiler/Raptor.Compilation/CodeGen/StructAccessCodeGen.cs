using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

internal class StructAccessCodeGen : ICodeGen
{
    private readonly ICodeGen _toAccess;
    private readonly string _fieldName;

    private readonly TypeRef _toAccessType;
    private readonly BuildState _buildState;

    public StructAccessCodeGen(ICodeGen toAccess, string fieldName, TypeRef toAccessType, BuildState buildState)
    {
        _toAccess = toAccess;
        _fieldName = fieldName;
        _toAccessType = toAccessType;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);
        ValueRef address = GetAddress(context)
            ?? throw new CompilerException("Non-addressable item found during ClassAccessExpr code generation.");

        return address.Load(context.Builder);
    }

    public ValueRef? GetAddress(CodeGenContext context)
    {
        TypeRef toAccessType = _toAccessType
            ?? throw new CompilerException("Type to be accessed was not determined during analysis.");

        ValueRef toAccess;
        if (toAccessType.IsPointer())
        {
            toAccess = _toAccess.CodeGen(context);
        }
        else
        {
            toAccess = _toAccess.GetAddress(context)
                ?? throw new CompilerException("Pointer for variable being accessed was null even after code generation.");
        }

        if (toAccessType.IsPointer())
        {
            toAccessType = toAccessType.DereferenceType()
                ?? throw new CompilerException("Dereference type not set on pointer");
        }

        Struct? s = context.ModuleContext.GetStruct(toAccessType);
        if (s == null)
        {
            throw new CompilerException("Struct could not be determined for item being accessed.");
        }

        (StructField, uint)? fieldPair = s.GetField(_fieldName);
        TypeRef? fieldType = fieldPair?.Item1.Type;
        uint? fieldIndex = fieldPair?.Item2;

        if (fieldIndex == null || fieldType == null)
        {
            throw new CompilerException("Could not determine location or type of field being accessed.");
        }

        return toAccess.StructGep(context.Builder, fieldIndex.Value, fieldType);
    }

    public TypeRef Type(AnalysisContext context)
    {
        TypeRef? toAccessType = _toAccess.Type(context);
        if (toAccessType == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, "Can not access this expression.");
            return context.Primitives.Unknown;
        }

        if (toAccessType.IsPointer())
        {
            toAccessType = toAccessType.DereferenceType()
                ?? throw new CompilerException("Dereference type not set on pointer");
        }

        Struct? s = context.ModuleContext.GetStruct(toAccessType);
        if (s == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, "Can not access this expression.");
            return context.Primitives.Unknown;
        }

        StructField? field = s.Fields.FirstOrDefault(x => x.Name == _fieldName);
        if (field == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, $"Field '{_fieldName}' does not exist on type {s.Name}.");
            return context.Primitives.Unknown;
        }

        bool modulesMatch = ModulesMatch(context.ModuleContext, s);

        TypeRef fieldType = field.Type;

        if (toAccessType.Mut && (modulesMatch || field.Access != AccessModifier.Get || context.UnsafeFlag.HasFlag(UnsafeFlag.StructInternals)))
        {
            return fieldType.Mutable();
        }

        return field.Type.Immutable();
    }

    public VariableInfo? GetVarInfo(AnalysisContext context)
    {
        VariableInfo? toAccessInfo = _toAccess.GetVarInfo(context);
        if (toAccessInfo == null)
        {
            return null;
        }

        TypeRef type = Type(context);
        if (type == context.Primitives.Unknown)
        {
            // Type() will handle logging the errors
            return null;
        }

        VariableInfo? fieldInfo = toAccessInfo.GetField(_fieldName);
        if (fieldInfo != null)
        {
            return fieldInfo;
        }

        TypeRef? derefType = toAccessInfo.Type.DereferenceType();
        if (derefType == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, "Can not access this type");
            return null;
        }

        Struct? s = context.ModuleContext.GetStruct(derefType);
        (StructField, uint)? fieldPair = s?.GetField(_fieldName);
        if (s == null || fieldPair == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, "Can not access this type");
            return null;
        }

        StructField field = fieldPair.Value.Item1;

        bool mutable = derefType.Mut
            && (ModulesMatch(context.ModuleContext, s)
                || field.Access == AccessModifier.Public
                || field.Access == AccessModifier.Export
                || context.UnsafeFlag.HasFlag(UnsafeFlag.StructInternals));

        // It's being accessed via a pointer so need to generate a new one
        return
            new VariableInfo(
                _fieldName,
                mutable ? type.Mutable() : type,
                context.ModuleContext.ModuleName(),
                context.ModuleRegistry,
                context.UnsafeFlag)
            .MarkInitialised();
    }

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext)
    {
        CompTimeValue? toAccess = _toAccess.AsCompTimeValue(analysisContext);
        if (toAccess == null)
        {
            return null;
        }

        CompTimeValue? field = toAccess.GetField(_fieldName);

        if(field == null)
        {
            _buildState.Add(
                LogRepo.FieldNotAvailableAtCompileTime,
                $"Field '{_fieldName}' is not available at compile time.");
        }

        return field;
    }

    private bool ModulesMatch(ModuleContext moduleContext, Struct s)
    {
        return moduleContext.ModuleName().IsWithin(s.ModuleName());
    }

    public bool IsViaPointer(ModuleContext moduleContext)
    {
        TypeRef toAccessType = _toAccessType ?? moduleContext.Unknown;

        if (toAccessType.IsPointer() || _toAccess is DereferenceCodeGen)
        {
            return true;
        }

        if (_toAccess is StructAccessCodeGen classAccess)
        {
            return classAccess.IsViaPointer(moduleContext);
        }

        return false;
    }

    public bool Returns(Primitives primitives) => false;

    public bool Branches(Primitives primitives) => false;

    public bool IsAddressable() => true;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        var expr = new TypedStructAccessExpr
        {
            Struct = _toAccess.AsTypedExpression(context, allocator, llvmInfo),
            FieldName = new RaptorString(_fieldName),
            ToAccessType = context.Reflection.GetAnalysisType(_toAccessType, context.ModuleContext, allocator, llvmInfo)
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.StructAccess);
    }
}
