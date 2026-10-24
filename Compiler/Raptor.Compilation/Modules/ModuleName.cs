using System.Text;

namespace Raptor.Compilation.Modules;

public class ModuleName
{
    public static readonly ModuleName Empty = new ModuleName(string.Empty);

    public ModuleName(string name)
    {
        Name = name;
        
        if(name != string.Empty)
        {
            string[] moduleSegments = name.Split('.');

            var sb = new StringBuilder();
            sb.Append(moduleSegments.Length);
            sb.Append('_');

            foreach (string segment in moduleSegments)
            {
                sb.Append(segment.Length);
                sb.Append(segment);
            }

            MangledName = sb.ToString();
        }
        else
        {
            MangledName = "0";
        }
    }

    public string Name { get; }

    public string MangledName { get; }

    public bool IsWithin(ModuleName containingModule)
    {
        if(containingModule.Name == string.Empty && Name != string.Empty)
        {
            return false;
        }

        return Name.StartsWith(containingModule.Name);
    }
}
