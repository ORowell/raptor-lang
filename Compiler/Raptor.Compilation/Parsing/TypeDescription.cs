using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public class TypeDescription
{
    private readonly LexerState[]? _states;
    private readonly TypeRef? _type;
    private readonly GenericArgumentDescription[]? _genericArgs;
    private readonly bool isContext;

    private readonly BuildState _buildState;

    public TypeDescription(LexerState[] states, GenericArgumentDescription[]? genericArgs, BuildState buildState)
    {
        _states = states;
        _genericArgs = genericArgs;
        _buildState = buildState;
    }

    public TypeDescription(TypeRef type, BuildState buildState)
    {
        _type = type;
        _buildState = buildState;
    }

    public TypeDescription(string str, BuildState buildState, bool pointer = false)
    {
        if (pointer)
        {
            _states = [LexerState.Identifier(str, buildState.Location), LexerState.SimpleToken('*', CodeLocation.None)];
        }
        else
        {
            _states = [LexerState.Identifier(str, buildState.Location)];
        }
        _genericArgs = null;
        _buildState = buildState;
    }

    private TypeDescription(BuildState buildState)
    {
        isContext = true;
        _buildState = buildState;
    }

    public static TypeDescription MutContextPtr(BuildState buildState)
    {
        return new TypeDescription(buildState);
    }

    public TypeRef ToType(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        if(isContext)
        {
            return moduleContext.MutContextPtr();
        }

        if(_type != null)
        {
            return _type;
        }

        if(_states == null)
        {
            throw new CompilerException("Both type and lexer states were null for TypeDescription.");
        }

        TypeRef type = ParseBaseType(_states, moduleContext, genericLookup);

        for(int i = 1; i < _states.Length; i++)
        {
            LexerState state = _states[i];
            if(state.Token == '*')
            {
                type = type.PointerType();
            }
            else if(state.Token == Tokens.Mut)
            {
                if(type.Mut)
                {
                    _buildState.Add(LogRepo.InvalidMut, "Can not declare this type as mut as it is already mut.");
                }

                type = type.Mutable();
            }
            else if(state.Token == '[')
            {
                i++;
                state = _states[i];

                if (state.Token == ']')
                {
                    type = type.SliceType();
                }
                else
                {
                    if(state.Token == '+')
                    {
                        type = GetGenericType("List", [type], moduleContext);
                        continue;
                    }

                    int length = int.Parse(state.NumStr());

                    i++;
                    state = _states[i];

                    type = Internals.GetOrCreateArrayType(type, moduleContext, length, _buildState);
                }
            }
            else if(state.Token == Tokens.EmptyIndex)
            {
                type = type.SliceType();
            }
            else
            {
                throw new CompilerException(
                    $"Invalid type modifier was passed through to the type conversion: {state.Token}.");
            }
        }

        return type;
    }

    private TypeRef GetGenericType(string structName, TypeRef[] genericArgs, ModuleContext moduleContext)
    {
        Struct? @struct = moduleContext.BaseModule().GetStruct(structName, genericArgs.Select(x => new GenericArgument(x)).ToArray(), moduleContext);
        if (@struct == null)
        {
            _buildState.Add(LogRepo.UnknownType, "Could not determine type for ArrayBox.");
            return moduleContext.Unknown;
        }

        return @struct.Type;
    }

    public Struct? ToStruct(ModuleContext moduleContext, GenericLookup genericLookup)
    {
        TypeRef t = ToType(moduleContext, genericLookup);
        return moduleContext.GetStruct(t);
    }

    private TypeRef ParseBaseType(LexerState[] states, ModuleContext moduleContext, GenericLookup genericLookup)
    {
        string baseType = states[0].Token == Tokens.Fn ? "fn" : states[0].IdentifierStr();

        if(genericLookup.TryGetValue(baseType, out TypeRef? genericLookedUp))
        {
            return genericLookedUp;
        }

        GenericArgument[]? genericArgs = _genericArgs?.Select(x => x.ToGenericArgument(moduleContext, genericLookup)).ToArray();
        if(genericArgs != null && genericArgs.Length == 0)
        {
            _buildState.Add(LogRepo.InvalidGenericArgument, "Generic argument list was provided but was empty.");
        }

        switch (baseType)
        {
            case "void":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.Void;
            case "bool":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.Bool;
            case "i8":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.I8;
            case "i16":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.I16;
            case "i32":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.I32;
            case "i64":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.I64;
            case "f32":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.F32;
            case "f64":
                ValidateNoGenericArgsOnPrimitives(baseType, genericArgs);
                return moduleContext.F64;
            case "fn":
                return ParseFunctionPointer(genericArgs, moduleContext);
        }

        Struct? s = moduleContext.GetStruct(baseType, genericArgs, _buildState, genericLookup.SourcePackage);
        if(s != null)
        {
            return s.Type;
        }

        // Error logging is handled by GetStruct
        return moduleContext.Unknown;
    }

    private void ValidateNoGenericArgsOnPrimitives(string baseType, GenericArgument[]? genericArgs)
    {
        if(genericArgs != null && genericArgs.Length > 0)
        {
            _buildState.Add(
                LogRepo.InvalidGenericArgument,
                $"Primitive type '{baseType}' can not have generic arguments.");
        }
    }

    private TypeRef ParseFunctionPointer(GenericArgument[]? genericArgs, ModuleContext moduleContext)
    {
        if(genericArgs == null || genericArgs.Length == 0)
        {
            _buildState.Add(
                LogRepo.InvalidFunctionPointer,
                "Function pointers must have at least 1 type, specifying the return type of the function.");

            return moduleContext.Unknown;
        }

        TypeRef[] types = genericArgs.Select(x => x.Type).ToArray();

        TypeRef returnType = types[types.Length - 1];
        TypeRef[] paramTypes = [moduleContext.MutContextPtr(), ..types[0..(types.Length-1)]];

        return TypeRef.FuncType(paramTypes, returnType, moduleContext.ModuleRegistry.Primitives).PointerType();
    }
}
