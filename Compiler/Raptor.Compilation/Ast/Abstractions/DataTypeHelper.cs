using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.Modules;

namespace Raptor.Compilation.Ast.Abstractions;

public class DataTypeHelper
{
    public static void ValidateStoredData(
        string dataTypeName,
        TypeRef dataType,
        bool dataTypeExport,
        string fieldName,
        TypeRef fieldType,
        AccessModifier requiredAccess,
        BuildState buildState,
        ModuleContext moduleContext,
        StructType structType)
    {
        if (fieldType == dataType)
        {
            buildState.Add(
                LogRepo.InvalidField,
                $"A type can not contain itself directly, but '{dataTypeName}' contains itself with field '{fieldName}'.");
            return;
        }

        if (fieldType == moduleContext.Void)
        {
            buildState.Add(LogRepo.InvalidField, "Field can not be of type 'void'.");
        }

        if (requiredAccess != AccessModifier.Private)
        {
            Struct? fieldStruct = moduleContext.GetStruct(fieldType);
            if (fieldStruct != null && fieldStruct.Access == AccessModifier.Private)
            {
                // This is a little bit hacky, but it means that when you have a private type from a module it's
                // allowed to be non-private. This allows for private types to be used on a generic type field
                if (fieldStruct.ModuleName() == moduleContext.ModuleName())
                {
                    switch (structType)
                    {
                        case StructType.Struct:
                            buildState.Add(
                                LogRepo.PrivateStructNonPrivateField,
                                $"Field '{fieldName}' must be private as '{fieldStruct.Name}' is private.");
                            break;
                        case StructType.Enum:
                            buildState.Add(
                                LogRepo.PrivateStructNonPrivateField,
                                $"Enum '{dataTypeName}' must be private as '{fieldName}' is private.");
                            break;
                    }
                }
            }
        }
    }
}
