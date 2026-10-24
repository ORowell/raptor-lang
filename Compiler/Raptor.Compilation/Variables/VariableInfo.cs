using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Utility;

namespace Raptor.Compilation.Variables;

public class VariableInfo
{
    private readonly string _name;
    private readonly Dictionary<string, VariableInfo> _fields;

    public VariableInfo(string name, TypeRef type, ModuleName callingModule, ModuleRegistry moduleRegistry, UnsafeFlag unsafeFlag)
    {
        _name = name;
        Type = type;
        Initialised = Possible.No;

        _fields = new Dictionary<string, VariableInfo>();

        Module module = moduleRegistry.Get(type.ModuleName.Name, false);
        Struct? s = module.GetStruct(type);
        if (s != null)
        {
            foreach (StructField field in s.Fields)
            {
                bool mut = type.Mut;
                if(field.Access == AccessModifier.Get && !callingModule.IsWithin(s.ModuleName()) && !unsafeFlag.HasFlag(UnsafeFlag.StructInternals))
                {
                    mut = false;
                }

                var varInfo = new VariableInfo(
                    field.Name,
                    mut ? field.Type.Mutable() : field.Type.Immutable(),
                    callingModule,
                    moduleRegistry,
                    unsafeFlag);

                varInfo.Initialised = Possible.Yes;
                _fields.Add(field.Name, varInfo);
            }
        }
    }

    public TypeRef Type { get; }

    public Possible Initialised { get; set; }

    public bool IsInitialised()
    {
        return Initialised != Possible.No;
    }

    public void ValidateUse(BuildState buildState)
    {
        if(Initialised == Possible.No)
        {
            buildState.Add(LogRepo.UsedUninitialised, $"Can not use '{_name}' as it is not initialised here.");
        }
        else if(Initialised == Possible.Maybe)
        {
            buildState.Add(LogRepo.UsedUninitialised, $"Can not use '{_name}' as it may not be initialised here.");
        }
    }

    public void ValidateMutation(BuildState buildState)
    {
        if (Initialised != Possible.No && !Type.Mut)
        {
            buildState.Add(LogRepo.InvalidMutation, "Can not reassign a non-mut variable.");
        }

        Initialised = Possible.Yes;
    }

    public VariableInfo MarkInitialised()
    {
        Initialised = Possible.Yes;
        return this;
    }

    public VariableInfo? GetField(string fieldName)
    {
        if (!_fields.ContainsKey(fieldName))
        {
            return null;
        }

        return _fields[fieldName];
    }

    public override string ToString()
    {
        return $"{_name}: Init={Initialised}";
    }
}
