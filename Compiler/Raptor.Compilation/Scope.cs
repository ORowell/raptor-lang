using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Utility;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation;

public class Scope
{
    private readonly Dictionary<string, Variable> _vars;
    private readonly List<ICodeGen> _defers;

    private readonly Scope? _parent;

    public Scope()
        : this(new Dictionary<string, Variable>(), new List<ICodeGen>(), null, null, null)
    { }

    private Scope(
        Dictionary<string, Variable> vars,
        List<ICodeGen> defers,
        LlvmMetadataRef? debugScope,
        ILoop? loop,
        Scope? parent)
    {
        _vars = vars;
        _defers = defers;
        DebugScope = debugScope;
        Loop = loop;
        _parent = parent;
    }

    public LlvmMetadataRef? DebugScope { get; }

    public ILoop? Loop { get; }

    public void AddDefer(ICodeGen defer)
    {
        _defers.Add(defer);
    }

    public void RunDefersForScope(CodeGenContext context)
    {
        for(int i = _defers.Count - 1; i >= 0; i--)
        {
            _defers[i].CodeGen(context);
        }
    }

    public void RunDefersForFunction(CodeGenContext context)
    {
        RunDefersForScope(context);

        if (_parent != null)
        {
            CodeGenContext parentContext = context.CloneForDefer(_parent);
            _parent.RunDefersForFunction(parentContext);
        }
    }

    public void RunDefersForLoop(CodeGenContext context)
    {
        if(Loop == null)
        {
            throw new CompilerException("Tried to run defers for loop outside loop.");
        }

        RunDefersForLoop(context, Loop);
    }

    private void RunDefersForLoop(CodeGenContext context, ILoop expectedLoop)
    {
        if(Loop != expectedLoop)
        {
            return;
        }

        RunDefersForScope(context);
        if (_parent != null)
        {
            CodeGenContext parentContext = context.CloneForDefer(_parent);
            _parent.RunDefersForLoop(parentContext, expectedLoop);
        }
    }

    public void AddVariable(string name, BuildState buildState)
    {
        if (_vars.ContainsKey(name) )
        {
            buildState.Add(
                LogRepo.VariableAlreadyExists,
                $"A variable already exists with the name '{name}'.");
            return;
        }

        _vars.Add(name, new Variable());
    }

    public void ReplaceVariable(string name)
    {
        _vars[name] = new Variable();
    }

    // TODO: this is kinda questionable since defers got added, but I can't be bothered to go refactor everything right now
    public Variable this[string s] => GetVariable(s) ?? throw new CompilerException($"Unknown variable: {s}.");

    public bool ContainsVariable(string name)
    {
        return GetVariable(name) != null;
    }

    // Things like CallExpr add variables later, have to go up the parent chain occassionally to find them.
    private Variable? GetVariable(string name)
    {
        if(_vars.TryGetValue(name, out Variable? result))
        {
            return result;
        }

        if(_parent != null)
        {
            return _parent.GetVariable(name);
        }

        return null;
    }

    public Scope CloneForNewScope(CodeGenContext context, BuildState buildState)
    {
        LlvmMetadataRef? debugScope = context.Builder.CreateDiScope(context.DebugScope, buildState.Location);
        return new Scope(_vars.Clone(), new List<ICodeGen>(), debugScope, Loop, this);
    }

    public Scope CloneForFunction(LlvmMetadataRef? debugScope)
    {
        return new Scope(_vars.Clone(), new List<ICodeGen>(), debugScope, Loop, this);
    }

    public Scope CloneForLoop(CodeGenContext context, BuildState buildState, ILoop loop)
    {
        LlvmMetadataRef? debugScope = context.Builder.CreateDiScope(context.DebugScope, buildState.Location);
        return new Scope(_vars.Clone(), new List<ICodeGen>(), debugScope, loop, this);
    }
}
