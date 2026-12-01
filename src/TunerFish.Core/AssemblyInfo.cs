using System.Runtime.InteropServices;

// CA5392: a P/Invoke whose library the resolver leaves to the runtime (it returns Zero) is searched for only
// beside Core's DLL and, on Windows, in System32: never PATH or the working directory. Today that's kernel32 on
// Windows (LoadLibraryExW) and libc on Linux (setlocale), where the System32 flag means nothing and the system's
// usual search still runs. libmpv on Windows never gets that far: MpvNative.Resolve loads it by full path or throws.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
