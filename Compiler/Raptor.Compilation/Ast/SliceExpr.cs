using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

internal class SliceExpr : IExpr
{
    private readonly IExpr _arr;
    private readonly IExpr? _start;
    private readonly IExpr? _end;

    private readonly BuildState _buildState;

    public SliceExpr(IExpr arr, IExpr? start, IExpr? end, BuildState buildState)
    {
        _arr = arr;
        _start = start;
        _end = end;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        ICodeGen arr = _arr.Analyse(context, false);

        TypeRef arrType = arr.Type(context);
        bool arrIsPtr = false;
        if (arrType.IsPointer())
        {
            arrIsPtr = true;
            arrType = arrType.DereferenceType()
                ?? throw new CompilerException("Dereference type not set for pointer");
        }

        Struct? arrStruct = context.ModuleContext.GetStruct(arrType);
        if(arrStruct == null || !arrStruct.IsArray())
        {
            _buildState.Add(LogRepo.InvalidSlice, "Can not slice this expression.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        ICodeGen? start = null;
        if(_start != null)
        {
            start = _start.Analyse(context, false);
            TypeRef startType = start.Type(context);
            if(!startType.IsInt())
            {
                _buildState.Add(LogRepo.InvalidSlice, "Slice start must be an integer.");
                return new NoCodeGen(context.Primitives.Unknown);
            }
        }

        ICodeGen? end = null;
        if (_end != null)
        {
            end = _end.Analyse(context, false);
            TypeRef endType = end.Type(context);
            if (!endType.IsInt())
            {
                _buildState.Add(LogRepo.InvalidSlice, "Slice end must be an integer.");
                return new NoCodeGen(context.Primitives.Unknown);
            }
        }

        TypeArrayDetails arrayDetails = arrStruct.Fields[0].Type.ArrayDetails()
            ?? throw new CompilerException("Array type was missing array details");

        if(arrayDetails.Count == 0 && (_start != null || _end != null))
        {
            _buildState.Add(LogRepo.InvalidSlice, "Can not specify start or end for a slice of an empty array.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        TypeRef elementType = arrayDetails.ElementType;
        if(arrType.Mut)
        {
            elementType = elementType.Mutable();
        }

        TypeRef sliceType = elementType.SliceType();

        string variableName = Guid.NewGuid().ToString();
        var varInfo = new VariableInfo(variableName, sliceType, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag);

        context.VarInfos.Add(variableName, varInfo.MarkInitialised(), _buildState);

        return new SliceCodeGen(arr, start, end, arrStruct, sliceType, variableName, arrIsPtr, _buildState);
    }

}
