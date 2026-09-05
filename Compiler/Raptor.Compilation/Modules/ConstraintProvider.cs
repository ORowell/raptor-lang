namespace Raptor.Compilation.Modules;

public class ConstraintProvider
{
    private readonly List<ConstraintProviderLookup> _lookups = new();

    private Dictionary<string, List<Function>>? _cached = null;

    public void Add(ConstraintProviderLookup lookup)
    {
        _lookups.Add(lookup);

        // There are two hard things in computer science: cache invalidation and naming things. So we just invalidate the cache here.
        _cached = null;
    }

    public bool ConstraintsFailed { get; private set; } = false;

    public List<Function>? Get(string name)
    {
        var dict = GetDict();
        if (dict.TryGetValue(name, out var functions))
        {
            return functions;
        }
        
        return null;
    }

    public void Validate()
    {
        // Force an evaluation of all the constraints
        GetDict();
    }

    private Dictionary<string, List<Function>> GetDict()
    {
        if(_cached != null)
        {
            return _cached;
        }

        _cached = new Dictionary<string, List<Function>>();
        foreach (ConstraintProviderLookup lookup in _lookups)
        {
            Function[] providers = lookup.GetProviders(out bool errored);
            if(errored)
            {
                ConstraintsFailed = true;
            }

            foreach(Function func in providers)
            {
                if(!_cached.ContainsKey(func.Name))
                {
                    _cached[func.Name] = new List<Function>();
                }

                _cached[func.Name].Add(func);
            }
        }

        return _cached;
    }
}
