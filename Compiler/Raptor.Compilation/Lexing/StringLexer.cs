using System.Text;

namespace Raptor.Compilation.Lexing;

public class StringLexer
{
    private const char Eof = (char)0;

    private static readonly IReadOnlyDictionary<string, int> ReservedWords = new Dictionary<string, int>
    {
        { "extern", Tokens.Extern },
        { "mut", Tokens.Mut },
        { "module", Tokens.Module },
        { "using", Tokens.Using },
        { "struct", Tokens.Struct },
        { "pub", Tokens.Pub },
        { "get", Tokens.Get },
        { "export", Tokens.Export },
        { "return", Tokens.Return },
        { "true", Tokens.True },
        { "false", Tokens.False },
        { "as", Tokens.As },
        { "if", Tokens.If },
        { "else", Tokens.Else },
        { "and", Tokens.And },
        { "or", Tokens.Or },
        { "while", Tokens.While },
        { "continue", Tokens.Continue },
        { "break", Tokens.Break },
        { "for", Tokens.For },
        { "in", Tokens.In },
        { "switch", Tokens.Switch },
        { "case", Tokens.Case },
        { "default", Tokens.Default },
        { "where", Tokens.Where },
        { "enum", Tokens.Enum },
        { "unsafe", Tokens.Unsafe },
        { "constraint", Tokens.Constraint },
        { "panic", Tokens.Panic },
        { "operator", Tokens.Operator },
        { "fn", Tokens.Fn },
        { "typeof", Tokens.Typeof },
        { "sizeof", Tokens.Sizeof },
        { "bitAnd", Tokens.BitAnd },
        { "bitOr", Tokens.BitOr },
        { "bitXor", Tokens.BitXor },
        { "bitNot", Tokens.BitNot },
        { "bitShiftLeft", Tokens.BitShiftLeft },
        { "bitShiftRight", Tokens.BitShiftRight },
        { "var", Tokens.Var },
        { "defer", Tokens.Defer },
    };

    private static readonly IReadOnlyDictionary<string, int> ReservedMetaWords = new Dictionary<string, int>
    {
        { "info", Tokens.MetaInfo },
        { "warn", Tokens.MetaWarn },
        { "error", Tokens.MetaError },
        { "log", Tokens.MetaLog },
        { "function", Tokens.MetaFunctionName },
        { "if", Tokens.MetaIf },
        { "else", Tokens.MetaElse },
        { "compileFlag", Tokens.MetaCompileFlag },
    };

    private readonly string _inputStr;
    private readonly string _file;
    private readonly StringBuilder _stringBuilder;

    private char _lastChar;
    private int _progress;
    private int _lineNumber;

    public StringLexer(string file)
    {
        _inputStr = File.ReadAllText(file);
        _progress = 0;
        _lastChar = ' ';
        _lineNumber = 1;
        _file = Path.GetFullPath(file);
        _stringBuilder = new StringBuilder();
        UnterminatedStringLocation = null;
    }

    public CodeLocation? UnterminatedStringLocation { get; private set; }

    public List<LexerState> ReadStates()
    {
        _progress = 0;
        _lastChar = ' ';

        var result = new List<LexerState>();

        LexerState state;
        while ((state = NextToken()).Token != Tokens.Eof)
        {
            result.Add(state);
        }

        return result;
    }

    private LexerState NextToken()
    {
        return ProcessNextToken();
    }

    private LexerState ProcessNextToken()
    {
        while (char.IsWhiteSpace(_lastChar))
        {
            if (_lastChar == '\n')
            {
                _lineNumber++;
            }

            _lastChar = NextChar();
        }

        if (char.IsLetter(_lastChar) || _lastChar == '_')
        {
            string identifierStr = ReadIdentifier();

            if (ReservedWords.TryGetValue(identifierStr, out int value))
            {
                return LexerState.SimpleToken(value, CodeLocation());
            }

            return LexerState.Identifier(identifierStr, CodeLocation());
        }

        if (char.IsDigit(_lastChar) || _lastChar == '-' && char.IsDigit(Peek()))
        {
            string numStr = string.Empty;
            do
            {
                if (_lastChar == '.' && Peek() == '.')
                {
                    break;
                }

                numStr += _lastChar;
                _lastChar = NextChar();
            } while (char.IsDigit(_lastChar) || _lastChar == '.');

            return LexerState.Number(numStr, CodeLocation());
        }

        if(_lastChar == '#')
        {
            int line = _lineNumber;
            _lastChar = NextChar();
            int progress = _progress;

            string identifierStr = ReadIdentifier();

            switch(identifierStr)
            {
                case "line":
                    return LexerState.Number(line.ToString(), CodeLocation());
                case "filepath":
                    return LexerState.String(Path.GetFullPath(_file), CodeLocation());
                case "filename":
                    return LexerState.String(Path.GetFileName(Path.GetFullPath(_file)), CodeLocation());
            }

            if (ReservedMetaWords.TryGetValue(identifierStr, out int value))
            {
                return LexerState.SimpleToken(value, CodeLocation());
            }

            _progress = progress;
            return LexerState.SimpleToken('#', CodeLocation());
        }

        if (_lastChar == '/')
        {
            _lastChar = NextChar();

            // Comments
            if (_lastChar == '/')
            {
                do
                {
                    _lastChar = NextChar();
                    if (_lastChar == '\n')
                    {
                        _lineNumber++;
                    }
                }
                while (_lastChar != Eof && _lastChar != '\n' && _lastChar != '\r');

                if (_lastChar != Eof)
                {
                    return NextToken();
                }
            }
            else if(_lastChar == '=')
            {
                _lastChar = NextChar();
                return LexerState.SimpleToken(Tokens.DivideEqual, CodeLocation());
            }
            else
            {
                return LexerState.SimpleToken('/', CodeLocation());
            }
        }

        if (_lastChar == '"')
        {
            CodeLocation stringStartLocation = CodeLocation();
            string str = string.Empty;
            while ((_lastChar = NextChar()) != '"')
            {
                if(_lastChar == Eof)
                {
                    UnterminatedStringLocation = stringStartLocation;
                    break;
                }

                if (_lastChar == '\\')
                {
                    _lastChar = NextChar();
                    switch (_lastChar)
                    {
                        case '\"':
                            str += '\"';
                            break;
                        case '\'':
                            str += '\'';
                            break;
                        case 'n':
                            str += '\n';
                            break;
                        case 't':
                            str += '\t';
                            break;
                        default:
                            break;
                    }

                    continue;
                }

                str += _lastChar;
            }

            _lastChar = NextChar();
            return LexerState.String(str, CodeLocation());
        }

        if (_lastChar == '=')
        {
            return ParsePair('=', '=', Tokens.EqualsCheck);
        }

        if (_lastChar == '!')
        {
            return ParsePair('!', '=', Tokens.NotEqualsCheck);
        }

        if (_lastChar == '+')
        {
            if (Peek() == '+')
            {
                CodeLocation location = CodeLocation();
                _lastChar = NextChar();
                _lastChar = NextChar();
                return LexerState.SimpleToken(Tokens.PlusPlus, location);
            }

            return ParsePair('+', '=', Tokens.PlusEqual);
        }

        if (_lastChar == '-')
        {
            if (Peek() == '-')
            {
                CodeLocation location = CodeLocation();
                _lastChar = NextChar();
                _lastChar = NextChar();
                return LexerState.SimpleToken(Tokens.MinusMinus, location);
            }

            return ParsePair('-', '=', Tokens.MinusEqual);
        }

        if (_lastChar == '*')
        {
            return ParsePair('*', '=', Tokens.MultiplyEqual);
        }

        if(_lastChar == '[')
        {
            return ParsePair('[', ']', Tokens.EmptyIndex);
        }

        if(_lastChar == '.')
        {
            if (Peek() == '.' && _progress + 1 < _inputStr.Length && _inputStr[_progress + 1] == '.')
            {
                CodeLocation location = CodeLocation();
                _lastChar = NextChar();
                _lastChar = NextChar();
                _lastChar = NextChar();
                return LexerState.SimpleToken(Tokens.Varargs, location);
            }
        }

        if(_lastChar == ':')
        {
            return ParsePair(':', ':', Tokens.DoubleColon);
        }

        if (_lastChar == Eof)
        {
            return LexerState.SimpleToken(Tokens.Eof, CodeLocation());
        }

        int thisChar = _lastChar;
        _lastChar = NextChar();
        return LexerState.SimpleToken(thisChar, CodeLocation());
    }

    private string ReadIdentifier()
    {
        _stringBuilder.Clear();
        _stringBuilder.Append(_lastChar);
        while (char.IsLetterOrDigit(_lastChar = NextChar()) || _lastChar == '_')
        {
            _stringBuilder.Append(_lastChar);
        }

        return _stringBuilder.ToString();
    }
    private LexerState ParsePair(char c1, char c2, int result)
    {
        _lastChar = NextChar();
        if (_lastChar == c2)
        {
            _lastChar = NextChar();
            return LexerState.SimpleToken(result, CodeLocation());
        }

        return LexerState.SimpleToken(c1, CodeLocation());
    }

    private char NextChar()
    {
        if (_progress >= _inputStr.Length)
        {
            return Eof;
        }

        return _inputStr[_progress++];
    }

    private char Peek()
    {
        if (_progress >= _inputStr.Length)
        {
            return Eof;
        }

        return _inputStr[_progress];
    }

    private CodeLocation CodeLocation()
    {
        return new CodeLocation
        {
            File = _file,
            LineNumber = _lineNumber,
        };
    }
}
