using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Parsing;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.Ast;

public class ArrayDirectInitExpr : IExpr
{
    private readonly IExpr[] _elements;
    private readonly TypeDescription? _typeForEmpty;

    private readonly BuildState _buildState;

    private ArrayDirectInitExpr(IExpr[] elements, TypeDescription? typeForEmpty, BuildState buildState)
    {
        _elements = elements;
        _typeForEmpty = typeForEmpty;
        _buildState = buildState;
    }

    public static ArrayDirectInitExpr ForElements(IExpr[] elements, BuildState buildState)
    {
        return new ArrayDirectInitExpr(elements, null, buildState);
    }

    public static ArrayDirectInitExpr Empty(TypeDescription type, BuildState buildState)
    {
        return new ArrayDirectInitExpr(Array.Empty<IExpr>(), type, buildState);
    }

    public ICodeGen Analyse(AnalysisContext context, bool forStore)
    {
        if(!context.ValidateLevel(ExprLevel.InsideFunction, _buildState))
        {
            return new NoCodeGen(context.Primitives.Unknown);
        }

        TypeRef? _elementsType = null;

        var elements = new List<ICodeGen>();
        if (_elements.Length == 0)
        {
            if (_typeForEmpty == null)
            {
                _buildState.Add(
                    LogRepo.AmbiguousType,
                    "Empty array initialisers must specify the type via a cast.");
                return new NoCodeGen(context.Primitives.Unknown);
            }

            TypeRef typeForEmpty = _typeForEmpty.ToType(context.ModuleContext, context.GenericLookup);
            TypeArrayDetails? arrayDetails = GetTypeArrayDetails(typeForEmpty, context.ModuleContext);
            if(arrayDetails == null || arrayDetails.Count != 0)
            {
                _buildState.Add(
                    LogRepo.InvalidEmptyArray,
                    "Empty array initialisers can only be cast to empty array types.");
                return new NoCodeGen(context.Primitives.Unknown);
            }

            _elementsType = arrayDetails.ElementType;
        }
        else
        {
            foreach (IExpr element in _elements)
            {
                ICodeGen analysed = element.Analyse(context, false);
                elements.Add(analysed);
                TypeRef type = analysed.Type(context);

                if (_elementsType == null)
                {
                    _elementsType = type;
                    continue;
                }

                if (type != _elementsType)
                {
                    _buildState.Add(
                        LogRepo.ArrayInitItemsDoNotMatch,
                        "All items in an array initialiser must have matching types.");
                    return new NoCodeGen(context.Primitives.Unknown);
                }
            }
        }

        if(_elementsType == null || _elementsType == context.Primitives.Void)
        {
            _buildState.Add(LogRepo.VoidVariable, "Can not have an array of void.");
            return new NoCodeGen(context.Primitives.Unknown);
        }

        TypeRef arrType = Internals.GetOrCreateArrayType(_elementsType, context.ModuleContext, _elements.Length, _buildState);

        string variableName = Guid.NewGuid().ToString();
        var varInfo = new VariableInfo(variableName, arrType, context.ModuleContext.ModuleName(), context.ModuleRegistry, context.UnsafeFlag);

        context.VarInfos.Add(variableName, varInfo.MarkInitialised(), _buildState);

        return new ArrayDirectInitCodeGen(elements.ToArray(), _elementsType, arrType, _buildState, variableName);
    }

    private TypeArrayDetails? GetTypeArrayDetails(TypeRef type, ModuleContext moduleContext)
    {
        Struct? s = moduleContext.GetStruct(type);
        if(s == null)
        {
            return null;
        }

        if(s.Fields.Length == 0)
        {
            return null;
        }

        StructField dataField = s.Fields[0];
        TypeArrayDetails? arrayDetails = dataField.Type.ArrayDetails();
        if(arrayDetails == null)
        {
            return null;
        }

        return arrayDetails;
    }

}
