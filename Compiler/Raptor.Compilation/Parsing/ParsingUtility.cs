using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Lexing;

namespace Raptor.Compilation.Parsing;

public static class ParsingUtility
{
    private static readonly Random Random = new();

    public static LexerState ValidateToken(
        StateLexer lexer,
        LexerState state,
        int expected,
        bool shouldInsertSubstitute = true)
    {
        if (state.Token == expected)
        {
            return state;
        }

        LexerState substitute;
        if (expected == Tokens.Identifier)
        {
            substitute = LexerState.Identifier($"compilerInserted{Math.Abs(Random.NextInt64())}", state.Location);
        }

        else if (expected == Tokens.Number)
        {
            substitute = LexerState.Number("0", state.Location);
        }
        else
        {
            substitute = LexerState.SimpleToken(expected, state.Location);
        }

        lexer.GetBuildState().Add(
            LogRepo.UnexpectedToken,
            $"Unexpected token. Expected '{Tokens.ToString(expected)}' but found '{state.ToString()}'.");
        if (shouldInsertSubstitute)
        {
            lexer.InsertAtCurrentPosition(substitute);
        }

        return substitute;
    }
}
