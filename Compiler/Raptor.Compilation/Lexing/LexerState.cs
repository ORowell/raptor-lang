using Raptor.Compilation.Manifests;

namespace Raptor.Compilation.Lexing;

public class LexerState
{
    private readonly string? _identifierStr;

    private readonly string? _numStr;

    private readonly string? _string;

    private LexerState(int token, string? identifierStr, string? numVal, string? @string, CodeLocation location)
    {
        Token = token;
        _identifierStr = identifierStr;
        _numStr = numVal;
        Location = location;
        _string = @string;
    }

    public int Token { get; }

    public CodeLocation Location { get; }

    public string IdentifierStr()
    {
        return _identifierStr ?? throw new CompilerException("Can not extract identifier string for non-identifier.");
    }

    public string NumStr()
    {
        return _numStr ?? throw new CompilerException("Can not extract number string for non-number.");
    }

    public string String()
    {
        return _string ?? throw new CompilerException("Can not extract string value for non-string.");
    }

    public override string ToString()
    {
        switch (Token)
        {
            case Tokens.Identifier:
                return IdentifierStr();
            default:
                return Tokens.ToString(Token);
        }
    }

    public void Serialise(ByteWriter writer)
    {
        writer.WriteInt(Token);
        if (_identifierStr != null)
        {
            writer.WriteString(_identifierStr);
        }

        if (_numStr != null)
        {
            writer.WriteString(_numStr);
        }

        if (_string != null)
        {
            writer.WriteString(_string);
        }
    }

    public static LexerState Deserialise(ByteReader reader)
    {
        int token = reader.ReadInt();

        if(token == Tokens.Identifier)
        {
            return Identifier(reader.ReadString(), CodeLocation.None);
        }

        if(token == Tokens.Number)
        {
            return Number(reader.ReadString(), CodeLocation.None);
        }

        if(token == Tokens.String)
        {
            return String(reader.ReadString(), CodeLocation.None);
        }

        return SimpleToken(token, CodeLocation.None);
    }

    public static LexerState SimpleToken(int token, CodeLocation location)
    {
        return new LexerState(token, null, null, null, location);
    }

    public static LexerState Identifier(string identifierStr, CodeLocation location)
    {
        return new LexerState(Tokens.Identifier, identifierStr, null, null, location);
    }

    public static LexerState Number(string numVal, CodeLocation location)
    {
        return new LexerState(Tokens.Number, null, numVal, null, location);
    }

    public static LexerState String(string @string, CodeLocation location)
    {
        return new LexerState(Tokens.String, null, null, @string, location);
    }
}