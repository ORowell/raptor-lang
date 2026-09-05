namespace Raptor.Compilation.Utility;

public static class CollectionExtensions
{
    public static Dictionary<U, V> Clone<U, V>(this Dictionary<U, V> orig) where U : notnull
    {
        return new Dictionary<U, V>(orig);
    }

    public static List<T> Clone<T>(this List<T> orig) where T : notnull
    {
        return new List<T>(orig);
    }
}
