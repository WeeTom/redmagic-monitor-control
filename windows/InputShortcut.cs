using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace RedMagicMonitor;

internal static class InputShortcut
{
    internal static void Save(string destination, string executable, InputSource source, bool overwrite)
    {
        string path = Path.GetFullPath(destination);
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".exe" or ".lnk"))
            throw new ArgumentException(L.T("快捷方式文件名需要以 .exe 或 .lnk 结尾。"));
        if (!Path.IsPathFullyQualified(executable) || !File.Exists(executable))
            throw new FileNotFoundException(L.T("找不到快捷方式的目标程序。"), executable);

        string arguments = $"--switch-input {InputSources.CommandToken(source)}";
        string directory = TraySettings.DirectoryPath;
        if (!string.Equals(directory, TraySettings.DefaultDirectoryPath, StringComparison.OrdinalIgnoreCase))
        {
            // Windows doubles trailing backslashes before a closing argument quote.
            if (directory.Contains('"')) throw new ArgumentException(L.T("配置目录路径包含无效的引号。"));
            int trailingSlashes = directory.Length - directory.TrimEnd('\\').Length;
            arguments += $" --data-dir \"{directory}{new string('\\', trailingSlashes)}\"";
        }

        string temporary = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}{extension}");
        try
        {
            if (extension == ".exe")
                WriteLauncher(temporary, executable, arguments);
            else
                WriteShellLink(temporary, executable, arguments, L.T("切换红魔显示器到 {0}", InputSources.Name(source)));
            try { File.Move(temporary, path, overwrite); }
            catch (UnauthorizedAccessException) when (overwrite && extension == ".exe")
            {
                // Windows can briefly keep a just-exited launcher mapped.
                System.Threading.Thread.Sleep(100);
                File.Move(temporary, path, overwrite: true);
            }
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static void WriteLauncher(string path, string executable, string arguments)
    {
        using var template = typeof(InputShortcut).Assembly.GetManifestResourceStream("ShortcutLauncher.exe")
            ?? throw new InvalidOperationException(L.T("找不到快捷方式的目标程序。"));
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        template.CopyTo(file);
        // The launcher reads the offset of these two strings from the last eight bytes.
        long offset = file.Position;
        using var writer = new BinaryWriter(file);
        writer.Write(executable);
        writer.Write(arguments);
        writer.Write(offset);
    }

    private static void WriteShellLink(string path, string executable, string arguments, string description)
    {
        var link = (IShellLinkW)new ShellLinkObject();
        try
        {
            link.SetPath(executable);
            link.SetArguments(arguments);
            link.SetWorkingDirectory(Path.GetDirectoryName(executable)!);
            link.SetDescription(description);
            link.SetIconLocation(executable, 0);
            ((IPersistFile)link).Save(path, true);
        }
        finally { Marshal.FinalReleaseComObject(link); }
    }
}
