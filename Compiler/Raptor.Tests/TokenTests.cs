using Raptor.Compilation.Lexing;
using System.Reflection;

namespace Raptor.Tests;

public class TokenTests
{
    [Test]
    public void AllTokensToStringProducesMultipleCharacters()
    {
        var fields = typeof(Tokens)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(int))
            .ToList();

        Assert.IsNotEmpty(fields, "No const int fields found in Tokens class");

        foreach (var field in fields)
        {
            int tokenValue = (int)field.GetValue(null)!;
            string tokenString = Tokens.ToString(tokenValue);
            Assert.IsTrue(
                tokenString.Length > 1, 
                $"Token '{field.Name}' (value: {tokenValue}) produces string '{tokenString}' which is not more than one character");
        }
    }
}
