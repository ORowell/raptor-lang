namespace Raptor.Compilation.Lexing;

public struct CodeLocation
{
    public static readonly CodeLocation None = new() { File = "__raptor_internal", LineNumber = 0, };

    public int LineNumber { get; init; }

    public string File { get; init; }
}
