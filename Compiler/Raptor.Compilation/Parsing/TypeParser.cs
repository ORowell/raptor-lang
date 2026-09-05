using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;
using Raptor.Compilation.LlvmWrappers;

namespace Raptor.Compilation.Parsing;

public static class TypeParser
{
    private static readonly int[] _validTokens = ['*', Tokens.Mut, '[', Tokens.EmptyIndex];

    public static TypeDescription ReadType(StateLexer lexer, Primitives primitives)
    {
        BuildState buildState = lexer.GetBuildState();

        LexerState state = lexer.Current();
        if(state.Token != Tokens.Identifier && state.Token != Tokens.Fn)
        {
            buildState.Add(LogRepo.UnexpectedToken, $"Unexpected token: {Tokens.ToString(state.Token)}");
            return new TypeDescription(primitives.Unknown, buildState);
        }    

        var states = new List<LexerState>();
        states.Add(state);

        GenericArgumentDescription[]? genericArgumentDescriptions = null;
        if (lexer.Peek().Token == '!')
        {
            lexer.Next();
            if(lexer.Peek().Token != '<')
            {
                buildState.Add(LogRepo.UnexpectedToken, $"Unexpected token: {Tokens.ToString(lexer.Peek().Token)}");
            }

            genericArgumentDescriptions = GenericParser.ParseGenericArgumentDescriptions(lexer, primitives);
        }

        while (_validTokens.Contains((state = lexer.Peek()).Token))
        {
            state = lexer.Next();

            if (state.Token == '[')
            {
                states.Add(state);

                if(lexer.Peek().Token == ']')
                {
                    state = lexer.Next();
                    states.Add(state);
                    continue;
                }

                if(lexer.Peek().Token == '+' || lexer.Peek().Token == '^')
                {
                    state = lexer.Next();
                    states.Add(state);
                    state = ParsingUtility.ValidateToken(lexer, lexer.Next(), ']');
                    continue;
                }

                state = ParsingUtility.ValidateToken(lexer, lexer.Next(), Tokens.Number);
                states.Add(state);

                state = ParsingUtility.ValidateToken(lexer, lexer.Next(), ']');
                states.Add(state);
                continue;
            }

            states.Add(state);
        }

        return new TypeDescription(states.ToArray(), genericArgumentDescriptions, buildState);
    }
}
