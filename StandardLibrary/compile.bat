..\Compiler\Raptor.Console\bin\Debug\net8.0\Raptor.Console.exe /meta Meta.raptor

copy "bin\Raptor.lib" "../Compiler/Raptor.Compilation/Raptor.lib" /Y
copy "bin\Raptor.raptormanifest" "../Compiler/Raptor.Compilation/Raptor.raptormanifest" /Y

copy "bin\Raptor.lib" "../TestProject/Raptor.lib" /Y
copy "bin\Raptor.raptormanifest" "../TestProject/Raptor.raptormanifest" /Y

pause