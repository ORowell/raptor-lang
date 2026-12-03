using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class StructAccessExpr : IExpr
{
    private readonly IExpr _toAccess;
    private readonly string _fieldName;

    private readonly BuildState _buildState;

    public StructAccessExpr(IExpr toAccess, string fieldName, BuildState buildState)
    {
        // TODO: could potentially improve the handling of normal dereferencing here
        _toAccess = toAccess is DereferenceExpr deref && deref.IsIndexExpr()
            ? deref.GetIndexExpr()
            : toAccess;

        _fieldName = fieldName;
        _buildState = buildState;
    }

    public string? GetContextAccessField()
    {
        if(_toAccess is not IdentifierLookupExpr identifier)
        {
            return null;
        }

        if(identifier.Name != "context")
        {
            return null;
        }

        return _fieldName;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        int errorCount = _buildState.BuildLogs.ErrorCount();
        ICodeGen toAccess = _toAccess.Analyse(context, false);
        TypeRef toAccessType = toAccess.Type(context);

        TypeRef type = Type(context, toAccess);

        if (_buildState.BuildLogs.ErrorCount() != errorCount)
        {
            return new NoCodeGen(type);
        }

        if (type == context.Primitives.Unknown)
        {
            // Type will handle logging the errors
            return new NoCodeGen(type);
        }

        VariableInfo? toAccessVarInfo = toAccess.GetVarInfo(context);
        if (toAccessVarInfo == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, "Member access is not supported on this expression.");
            return new NoCodeGen(type);
        }

        toAccessVarInfo.ValidateUse(_buildState);

        var result = new StructAccessCodeGen(toAccess, _fieldName, toAccessType, _buildState);

        VariableInfo? varInfo = result.GetVarInfo(context);
        if (varInfo == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, "Member access is not supported on this expression.");
            return new NoCodeGen(type);
        }

        varInfo.ValidateUse(_buildState);
        return result;
    }

    private TypeRef Type(AnalysisContext context, ICodeGen toAccess)
    {
        TypeRef? toAccessType = toAccess.Type(context);
        if (toAccessType == null)
        {
            _buildState.Add(LogRepo.InvalidStructAccess, "Can not access this expression.");
            return context.Primitives.Unknown;
        }

        if(toAccessType.IsPointer())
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
        if (!modulesMatch && field.Access == AccessModifier.Private && !context.UnsafeFlag.HasFlag(Abstractions.UnsafeFlag.StructInternals))
        {
            _buildState.Add(
                LogRepo.InaccessibleField,
                $"Can not access the field '{field.Name}' outside of its module as it is private.");
        }

        TypeRef fieldType = field.Type;

        if (toAccessType.Mut && (modulesMatch || field.Access != AccessModifier.Get))
        {
            return fieldType.Mutable();
        }

        return field.Type.Immutable();
    }

    private bool ModulesMatch(ModuleContext moduleContext, Struct s)
    {
        return moduleContext.ModuleName().IsWithin(s.ModuleName());
    }
}
