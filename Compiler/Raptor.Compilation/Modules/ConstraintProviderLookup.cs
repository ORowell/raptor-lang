using Raptor.Compilation.BuildLogging;

namespace Raptor.Compilation.Modules;

public class ConstraintProviderLookup
{
    private readonly GenericConstraint _constraint;
    private readonly ModuleContext _callingModuleContext;
    private readonly GenericLookup _genericLookup;
    private readonly BuildState _buildState;

    private Function[]? _cached;

    public ConstraintProviderLookup(
        GenericConstraint constraint,
        ModuleContext callingModuleContext,
        GenericLookup genericLookup,
        BuildState buildState)
    {
        _constraint = constraint;
        _callingModuleContext = callingModuleContext;
        _genericLookup = genericLookup;
        _buildState = buildState;
    }

    public Function[] GetProviders(out bool errored)
    {
        if(_cached != null)
        {
            errored = false;
            return _cached;
        }

        int errorsBefore = _buildState.BuildLogs.ErrorCount();
        _cached = _constraint.GetProviders(_callingModuleContext, _genericLookup, _buildState);
        errored = _buildState.BuildLogs.ErrorCount() > errorsBefore;

        return _cached;
    }
}
