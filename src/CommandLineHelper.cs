using System;
using System.IO;
using System.Runtime.InteropServices;

namespace StartupManagerApp
{
    internal static class CommandLineHelper
    {
        public static string ResolveExecutablePath(string command)
        {
            if (string.IsNullOrEmpty(command)) return null;
            string cmd;
            try { cmd = Environment.ExpandEnvironmentVariables(command.Trim()); }
            catch { cmd = command.Trim(); }
            if (cmd.Length == 0) return null;

            string candidate = null;
            try
            {
                if (cmd[0] == '"')
                {
                    int end = cmd.IndexOf('"', 1);
                    if (end > 1) candidate = cmd.Substring(1, end - 1);
                }
                else
                {
                    int space = cmd.IndexOf(' ');
                    candidate = space > 0 ? cmd.Substring(0, space) : cmd;
                    if (!File.Exists(candidate))
                    {
                        int index = 0;
                        while ((index = cmd.IndexOf(' ', index + 1)) > 0)
                        {
                            string prefix = cmd.Substring(0, index).Trim();
                            if (File.Exists(prefix)) { candidate = prefix; break; }
                        }
                    }
                }
            }
            catch { return null; }

            if (string.IsNullOrEmpty(candidate)) return null;
            candidate = candidate.Trim().Trim('"');
            try
            {
                if (File.Exists(candidate))
                {
                    string ext = Path.GetExtension(candidate).ToLowerInvariant();
                    if (ext == ".exe" || ext == ".ico" || ext == ".dll") return candidate;
                }
            }
            catch { }
            return null;
        }

        public static string QuoteIfNeeded(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            if (path.IndexOf(' ') >= 0 && path[0] != '"') return "\"" + path + "\"";
            return path;
        }

        public static string BuildCommand(string target, string arguments)
        {
            string result = QuoteIfNeeded(target ?? string.Empty);
            if (!string.IsNullOrEmpty(arguments)) result = (result + " " + arguments).Trim();
            return result;
        }

        public static void ResolveShortcut(string shortcutPath, out string target, out string arguments)
        {
            target = null;
            arguments = null;
            object shell = null;
            object shortcut = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                if (shortcut == null) return;
                Type shortcutType = shortcut.GetType();
                target = shortcutType.InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, shortcut, null) as string;
                arguments = shortcutType.InvokeMember("Arguments", System.Reflection.BindingFlags.GetProperty, null, shortcut, null) as string;
            }
            catch
            {
                target = null;
                arguments = null;
            }
            finally
            {
                if (shortcut != null) { try { Marshal.FinalReleaseComObject(shortcut); } catch { } }
                if (shell != null) { try { Marshal.FinalReleaseComObject(shell); } catch { } }
            }
        }

        public static string TryReadInternetShortcut(string urlFilePath)
        {
            try
            {
                if (!File.Exists(urlFilePath)) return null;
                foreach (string line in File.ReadAllLines(urlFilePath))
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                    {
                        return trimmed.Substring(4).Trim();
                    }
                }
            }
            catch { }
            return null;
        }
    }
}
