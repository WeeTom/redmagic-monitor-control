using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

internal static class ShortcutLauncher
{
    private static int Main()
    {
        try
        {
            string target, arguments;
            using (var file = File.OpenRead(Assembly.GetExecutingAssembly().Location))
            using (var reader = new BinaryReader(file))
            {
                file.Seek(-sizeof(long), SeekOrigin.End);
                file.Position = reader.ReadInt64();
                target = reader.ReadString();
                arguments = reader.ReadString();
            }

            var start = new ProcessStartInfo(target, arguments)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(target)
            };
            using (var process = Process.Start(start))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }
        catch (Exception)
        {
            return 1;
        }
    }
}
