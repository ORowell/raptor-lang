using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;

namespace Raptor.Compilation.Ast;

public class CastExpr : IExpr
{
    private readonly IExpr _toCast;
    private readonly TypeDescription _toCastTo;

    private readonly BuildState _buildState;

    public CastExpr(IExpr toCast, TypeDescription toCastTo, BuildState buildState)
    {
        _toCast = toCast;
        _toCastTo = toCastTo;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        ICodeGen toCast = _toCast.Analyse(context, false);

        TypeRef toCastToType = _toCastTo.ToType(context.ModuleContext, context.GenericLookup);
        TypeRef toCastType = toCast.Type(context);

        if(toCastToType.IsPointer() || toCastType.IsPointer())
        {
            AnalysePointerCast(toCastToType, toCastType, context.UnsafeFlag.HasFlag(UnsafeFlag.PointerCast));
            return new CastCodeGen(toCast, toCastToType, null, _buildState);
        }

        Struct? toCastStruct = context.ModuleContext.GetStruct(toCastType);
        if(toCastStruct != null && toCastStruct.StructType == StructType.Enum && toCastToType == context.ModuleContext.I32)
        {
            if(!toCast.IsAddressable())
            {
                _buildState.Add(LogRepo.InvalidCast, "Can not cast enum here as it is not addressable.");
            }

            return new CastCodeGen(toCast, toCastToType, toCastStruct, _buildState);
        }

        if (!toCastToType.IsPrimitive() || !toCastType.IsPrimitive())
        {
            _buildState.Add(LogRepo.InvalidCast, $"Can not cast from {toCastType.DisplayString()} to {toCastToType.DisplayString()}.");
            return new CastCodeGen(toCast, toCastToType, toCastStruct, _buildState);
        }

        if (toCastToType == context.Primitives.Bool)
        {
            _buildState.Add(LogRepo.InvalidCast, "Can not cast to bool.");
            return new CastCodeGen(toCast, toCastToType, toCastStruct, _buildState);
        }

        if (toCastType == context.Primitives.Bool)
        {
            _buildState.Add(LogRepo.InvalidCast, "Can not cast from bool.");
            return new CastCodeGen(toCast, toCastToType, toCastStruct, _buildState);
        }

        if(toCastType.IsInt() != toCastType.IsInt())
        {
            _buildState.Add(LogRepo.InvalidCast, "Can not cast between integers and floats.");
            return new CastCodeGen(toCast, toCastToType, toCastStruct, _buildState);
        }

        return new CastCodeGen(toCast, toCastToType, toCastStruct, _buildState);
    }

    private void AnalysePointerCast(TypeRef toCastToType, TypeRef toCastType, bool allowPointerCast)
    {
        if(!toCastToType.IsPointer())
        {
            _buildState.Add(LogRepo.InvalidCast, "Can not cast pointer to non-pointer.");
        }

        if(!toCastType.IsPointer())
        {
            _buildState.Add(LogRepo.InvalidCast, "Can not cast non-pointer to pointer.");
        }

        if(!allowPointerCast)
        {
            _buildState.Add(LogRepo.PointerCastOutsideUnsafe, "Pointer casts are only allowed inside unsafe blocks or functions.");
            return;
        }
    }
}
