..\Compiler\Raptor.Console\bin\Debug\net11.0\Raptor.Console.exe /meta Meta.raptor -noStandardLibrary

copy "bin\Raptor.lib" "../Compiler/Raptor.Compilation/Raptor.lib" /Y
copy "bin\Raptor.raptormanifest" "../Compiler/Raptor.Compilation/Raptor.raptormanifest" /Y

pause