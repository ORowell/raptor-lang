using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.Utility;

namespace Raptor.Compilation.Variables;

public class VariableInfos
{
    private readonly Dictionary<string, VariableInfo> _data;
    private readonly List<string> _newVars;
    private readonly VariableInfos? _parent;
    private readonly bool _forLoop;

    public VariableInfos()
        : this(new Dictionary<string, VariableInfo>(), null, false)
    { }

    private VariableInfos(Dictionary<string, VariableInfo> data, VariableInfos? parent, bool forLoop)
    {
        _data = data;
        _newVars = new List<string>();
        _parent = parent;
        _forLoop = forLoop;
    }

    public VariableInfos CloneForNewScope(bool forLoop)
    {
        return new VariableInfos(_data.Clone(), this, forLoop);
    }

    public bool Contains(string name)
    {
        return _data.ContainsKey(name);
    }

    public void Add(string name, VariableInfo value, BuildState buildState)
    {
        if(_data.ContainsKey(name))
        {
            buildState.Add(LogRepo.VariableAlreadyExists, $"A variable with the name '{name}' already exists in scope.");
            return;
        }

        _data.Add(name, value);
        _newVars.Add(name);
    }

    public VariableInfo Get(string name)
    {
        return _data[name];
    }

    public IEnumerable<KeyValuePair<string, VariableInfo>> Where(Func<KeyValuePair<string, VariableInfo>, bool> func)
    {
        return _data.Where(func);
    }

    public Dictionary<U, V> ToDictionary<U, V>(
        Func<KeyValuePair<string, VariableInfo>, U> value1,
        Func<KeyValuePair<string, VariableInfo>, V> value2)
        where U : notnull
    {
        return _data.ToDictionary(value1, value2);
    }
}
