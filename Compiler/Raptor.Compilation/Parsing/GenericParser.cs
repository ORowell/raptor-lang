using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Parsing;

public class GenericParser
{
    public static string[]? ParseGenericArgumentDefinitions(StateLexer lexer)
    {
        LexerState state = lexer.Peek();

        // '!' is optional for generic argument definitions, but if it is present, it must be followed by a '<'
        if (state.Token == '!')
        {
            lexer.Next();
            state = lexer.Peek();
            if (state.Token != '<')
            {
                lexer.GetBuildState().Add(LogRepo.InvalidGenericArgumentDefinition, "Generic argument definition list was not started correctly.");
                return null;
            }
        }

        if (state.Token != '<')
        {
            return null;
        }

        state = lexer.Next();

        var results = new List<string>();
        while (true)
        {
            state = lexer.Next();

            state = ParsingUtility.ValidateToken(lexer, state, Tokens.Identifier);
            string name = state.IdentifierStr();

            results.Add(name);

            state = lexer.Next();

            if (state.Token == '>')
            {
                break;
            }

            if (state.Token == Tokens.Eof)
            {
                lexer.GetBuildState().Add(LogRepo.InvalidGenericArgumentDefinition, "Generic argument definition list was not ended correctly.");
                break;
            }

            state = ParsingUtility.ValidateToken(lexer, state, ',');
        }

        return results.ToArray();
    }

    public static GenericArgumentDescription[]? ParseGenericArgumentDescriptions(StateLexer lexer, Primitives primitives)
    {
        int saved = lexer.Progress;
        LexerState state = lexer.Peek();
        if (state.Token != '<')
        {
            return null;
        }

        state = lexer.Next();

        var results = new List<GenericArgumentDescription>();
        while (true)
        {
            state = lexer.Next();

            if (state.Token == Tokens.Identifier || state.Token == Tokens.Fn)
            {
                TypeDescription type = TypeParser.ReadType(lexer, primitives);
                results.Add(new GenericArgumentDescription(type));
            }
            else
            {
                lexer.SetProgress(saved);
                return null;
            }

            state = lexer.Next();

            if (state.Token == '>')
            {
                break;
            }

            if (state.Token != ',')
            {
                lexer.SetProgress(saved);
                return null;
            }

            state = ParsingUtility.ValidateToken(lexer, state, ',');
        }

        return results.ToArray();
    }

    public static GenericConstraint[] ParseGenericArgumentDefinitionConstraints(
        StateLexer lexer,
        string[]? genericArgDefinitions,
        Primitives primitives)
    {
        if (genericArgDefinitions == null || genericArgDefinitions.Length == 0)
        {
            lexer.GetBuildState().Add(
                LogRepo.InvalidGenericConstraints,
                "Generic constraints can only be specified when generic arguments are defined.");
        }

        LexerState state = lexer.Next();

        var constraints = new List<GenericConstraint>();
        while (true)
        {
            state = ParsingUtility.ValidateToken(lexer, lexer.Current(), Tokens.Identifier);
            string constraintTypeName = state.IdentifierStr();

            // ! is optional for constraints
            if(lexer.Peek().Token == '!')
            {
                lexer.Next();
            }

            state = ParsingUtility.ValidateToken(lexer, lexer.Peek(), '<');
            GenericArgumentDescription[]? constraintArgDefinitions = ParseGenericArgumentDescriptions(lexer, primitives);

            if(constraintArgDefinitions == null || constraintArgDefinitions.Length == 0)
            {
                lexer.GetBuildState().Add(
                    LogRepo.InvalidGenericConstraints,
                    $"Generic constraint '{constraintTypeName}' must specify at least one generic argument.");
            }

            GenericConstraint? constraint = CreateConstraint(
                lexer.GetBuildState(),
                constraintTypeName,
                constraintArgDefinitions ?? new GenericArgumentDescription[0]);
            if (constraint != null && genericArgDefinitions != null)
            {
                constraints.Add(constraint);
            }

            state = lexer.Next();
            if(state.Token == '{' || state.Token == Tokens.Eof)
            {
                break;
            }

            state = ParsingUtility.ValidateToken(lexer, state, ',');
            lexer.Next();
        }

        return constraints.ToArray();
    }

    private static GenericConstraint? CreateConstraint(
        BuildState buildState,
        string constraintTypeName,
        GenericArgumentDescription[] genericArgs)
    {
        // Known 1 arg
        if(constraintTypeName == "comparison")
        {
            if(genericArgs.Length != 1)
            {
                buildState.Add(
                    LogRepo.InvalidGenericConstraints,
                    $"The '{constraintTypeName}' generic constraint must specify exactly one generic argument.");
                return null;
            }

            return constraintTypeName switch
            {
                "comparison" => GenericConstraint.Comparison(genericArgs[0]),
                _ => throw new InvalidOperationException($"Unexpected constraint type: {constraintTypeName}")
            };
        }

        // Known 3 args
        if (constraintTypeName == "addition" || constraintTypeName == "subtraction"
           || constraintTypeName == "multiplication" || constraintTypeName == "division"
           || constraintTypeName == "index")
        {
            if (genericArgs.Length != 3)
            {
                buildState.Add(
                    LogRepo.InvalidGenericConstraints,
                    $"The '{constraintTypeName}' generic constraint must specify exactly three generic arguments.");
                return null;
            }
            return constraintTypeName switch
            {
                "addition" => GenericConstraint.Addition(genericArgs[0], genericArgs[1], genericArgs[2]),
                "subtraction" => GenericConstraint.Subtraction(genericArgs[0], genericArgs[1], genericArgs[2]),
                "multiplication" => GenericConstraint.Multiplication(genericArgs[0], genericArgs[1], genericArgs[2]),
                "division" => GenericConstraint.Division(genericArgs[0], genericArgs[1], genericArgs[2]),
                "index" => GenericConstraint.Index(genericArgs[0], genericArgs[1], genericArgs[2]),
                _ => throw new InvalidOperationException($"Unexpected constraint type: {constraintTypeName}")
            };
        }

        return GenericConstraint.Custom(constraintTypeName, genericArgs);
    }
}
