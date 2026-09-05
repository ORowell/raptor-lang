using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class ArrayBulkInitExpr : IExpr
{
    private readonly IExpr _length;
    private readonly IExpr _element;

    private readonly BuildState _buildState;

    public ArrayBulkInitExpr(IExpr length, IExpr element, BuildState buildState)
    {
        _length = length;
        _element = element;
        _buildState = buildState;
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if (!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        int length = GetLength();
        if (length <= 0)
        {
            _buildState.Add(LogRepo.InvalidArrayBulkInit, "Bulk initialiser for an array must have a length greater than zero.");
            return new NoCodeGen(context.Primitives.Unknown); ;
        }

        ICodeGen element = _element.Analyse(context, false);
        TypeRef elementsType = element.Type(context);

        if (elementsType == null || elementsType == context.Primitives.Void)
        {
            _buildState.Add(LogRepo.VoidVariable, "Can not have an array of void.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        string variableName = Guid.NewGuid().ToString();

        TypeRef arrType = Internals.GetOrCreateArrayType(elementsType, context.ModuleContext, length, _buildState);

        var varInfo = new VariableInfo(variableName, arrType, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag);

        context.VarInfos.Add(variableName, varInfo.MarkInitialised(), _buildState);

        return new ArrayBulkInitCodeGen(length, element, variableName, elementsType, arrType, _buildState);
    }

    private int GetLength()
    {
        if(_length is IntegerConstantExpr numConst)
        {
            return numConst.AsConstant();
        }

        _buildState.Add(LogRepo.InvalidArrayBulkInit, "Length of array bulk initialiser must be a constant integer.");
        return 1;
    }
}
