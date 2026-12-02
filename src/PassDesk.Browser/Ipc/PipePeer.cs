using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PassDesk.Browser.Ipc;

/// <summary>
/// Identifica el programa al otro lado de la tubería por la ruta de su ejecutable. Lo usan los dos extremos: PassDesk para
/// admitir solo al conector, y el conector para hablar solo con PassDesk. Ante cualquier duda, no es el esperado.
/// </summary>
public static class PipePeer
{
    /// <summary>Proceso que atiende la tubería, o null si no se puede saber o no es Windows.</summary>
    public static uint? ServerProcessId(NamedPipeClientStream pipe)
    {
        ArgumentNullException.ThrowIfNull(pipe);
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        return GetNamedPipeServerProcessId(pipe.SafePipeHandle, out uint processId) ? processId : null;
    }

    /// <summary>Si el proceso <paramref name="processId"/> ejecuta exactamente <paramref name="expectedPath"/>. Si no se puede comprobar, no.</summary>
    public static bool RunsExecutable(uint processId, string expectedPath) => IsExpectedExecutable(ImagePath(processId), expectedPath);

    /// <summary>
    /// Ejecutable del proceso según el archivo que Windows abrió al lanzarlo, o null si no se puede saber (o no es Windows).
    /// No se usa la ruta que da el propio proceso (<c>MainModule</c>, <c>Environment.ProcessPath</c>): si se lanzó por un
    /// enlace simbólico, como hace winget desde <c>WinGet\Links</c>, esa es la del enlace. Y no se resuelve el enlace a mano:
    /// podría haberse redirigido a otro programa después de lanzarlo.
    /// </summary>
    public static string? ImagePath(uint processId)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        using var process = OpenProcess(ProcessQueryLimitedInformation, inheritHandle: false, processId);
        if (process.IsInvalid)
        {
            return null;
        }

        var buffer = new char[32768];
        int length = buffer.Length;
        return QueryFullProcessImageNameW(process, 0, buffer, ref length) ? new string(buffer, 0, length) : null;
    }

    /// <summary>Carpeta del ejecutable de este proceso, con los enlaces simbólicos resueltos (ver <see cref="ImagePath"/>).</summary>
    public static string ExecutableDirectory() =>
        Path.GetDirectoryName(ImagePath((uint)Environment.ProcessId) ?? Environment.ProcessPath) ?? AppContext.BaseDirectory;

    public static bool IsExpectedExecutable(string? candidatePath, string expectedPath)
    {
        if (string.IsNullOrWhiteSpace(candidatePath) || string.IsNullOrWhiteSpace(expectedPath))
        {
            return false;
        }

        return string.Equals(Path.GetFullPath(candidatePath), Path.GetFullPath(expectedPath), StringComparison.OrdinalIgnoreCase);
    }

    // DllImport y no LibraryImport: esta biblioteca no habilita código unsafe, que es lo que necesita el generador.
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint serverProcessId);

    private const uint ProcessQueryLimitedInformation = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageNameW(SafeProcessHandle process, uint flags, [Out] char[] exeName, ref int size);
}
