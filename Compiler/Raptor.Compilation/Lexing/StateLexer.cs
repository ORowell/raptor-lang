using Raptor.Compilation.BuildLogging;

namespace Raptor.Compilation.Lexing;

public class StateLexer
{
    private readonly List<LexerState> _states;
    private readonly int _lastLineNumber;
    private readonly string _lastFile;

    public StateLexer(List<LexerState> states, BuildLogs buildLogs)
    {
        _states = states;
        Progress = 0;
        _lastLineNumber = _states.Last().Location.LineNumber;
        _lastFile = _states.Last().Location.File;
        BuildLogs = buildLogs;
    }

    public BuildLogs BuildLogs { get; }

    public int Progress { get; private set; }

    public void SetProgress(int progress)
    {
        Progress = progress;
    }

    public LexerState Current()
    {
        if (Progress - 1 >= _states.Count)
        {
            return LexerState.SimpleToken(Tokens.Eof, LastCodeLocation());
        }

        return _states[Progress - 1];
    }

    public LexerState Next()
    {
        if (!HasNext())
        {
            Progress++;
            return LexerState.SimpleToken(Tokens.Eof, LastCodeLocation());
        }

        return _states[Progress++];
    }

    public LexerState Back()
    {
        if (Progress - 1 >= _states.Count)
        {
            return LexerState.SimpleToken(Tokens.Eof, LastCodeLocation());
        }

        return _states[--Progress];
    }

    public LexerState Peek()
    {
        if (Progress >= _states.Count)
        {
            return LexerState.SimpleToken(Tokens.Eof, LastCodeLocation());
        }

        return _states[Progress];
    }

    public bool HasNext()
    {
        return Progress < _states.Count;
    }

    public BuildState GetBuildState()
    {
        return new BuildState(Current().Location, BuildLogs);
    }

    public void InsertAtCurrentPosition(LexerState substitute)
    {
        if (Progress - 1 < _states.Count)
        {
            _states.Insert(Progress - 1, substitute);
        }
    }

    public void SkipToAfterCharPair(char c1, char c2, int openCount = 1)
    {
        bool haveStarted = openCount > 1;
        do
        {
            if (Current().Token == Tokens.Eof)
            {
                return;
            }

            if (Current().Token == c1)
            {
                openCount++;
                haveStarted = true;
            }
            if (Current().Token == c2)
            {
                openCount--;
            }

            Next();
        } while (openCount > 0 || !haveStarted);
    }

    private CodeLocation LastCodeLocation()
    {
        return new CodeLocation
        {
            File = _lastFile,
            LineNumber = _lastLineNumber,
        };
    }

    internal LexerState[] ReadStateBetweenPositions(int startProgress, int endProgress)
    {
        var results = new List<LexerState>();
        for(int i = startProgress; i < endProgress && i < _states.Count; i++)
        {
            results.Add(_states[i]);
        }

        return results.ToArray();
    }
}
