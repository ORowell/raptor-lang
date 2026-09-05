..\Compiler\Raptor.Console\bin\Debug\net8.0\Raptor.Console.exe -outputName:internals -outputType:Lib -noInternals -noUnsafeExtern Context.raptor String.raptor Reflection.raptor Allocators.raptor Panic.raptor Externs.raptor List.raptor CommandLine.raptor Maybe.raptor Result.raptor Meta.raptor HashCodes.raptor

copy "bin\internals.lib" "../Compiler/Raptor.Compilation/internals.lib" /Y
copy "bin\internals.raptormanifest" "../Compiler/Raptor.Compilation/internals.raptormanifest" /Y

copy "bin\internals.lib" "../TestProject/internals.lib" /Y
copy "bin\internals.raptormanifest" "../TestProject/internals.raptormanifest" /Y

pause