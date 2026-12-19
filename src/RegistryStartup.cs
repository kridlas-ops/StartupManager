using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace StartupManagerApp
{
    internal static class RegistryStartup
    {
        private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Run32Path = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedBase = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";
        public const string ApprovedRun = ApprovedBase + @"\Run";
        public const string ApprovedRun32 = ApprovedBase + @"\Run32";
        public const string ApprovedFolder = ApprovedBase + @"\StartupFolder";

        public static void ReadRunEntries(RegistryHive hive, string runPath, string approvedPath, StartupKind kind,
            string sourceLabel, string idTag, List<StartupEntry> result)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                using (RegistryKey runKey = baseKey.OpenSubKey(runPath, false))
                {
                    if (runKey == null) return;
                    string[] names = runKey.GetValueNames();
                    foreach (string valueName in names)
                    {
                        string command = null;
                        try
                        {
                            object raw = runKey.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                            command = raw as string;
                        }
                        catch { }
                        if (command == null) continue;

                        string id = "run:" + idTag + ":" + valueName;
                        StartupEntry entry = new StartupEntry();
                        entry.Id = id;
                        entry.Name = string.IsNullOrEmpty(valueName) ? "(Без имени)" : valueName;
                        entry.Command = command;
                        entry.ExecutablePath = CommandLineHelper.ResolveExecutablePath(command);
                        entry.SourceLabel = sourceLabel;
                        entry.LocationDetail = (hive == RegistryHive.CurrentUser ? "HKCU\\" : "HKLM\\") + runPath;
                        entry.Kind = kind;
                        entry.Hive = hive;
                        entry.ApprovedKeyPath = approvedPath;
                        entry.RegistryValueName = valueName;
                        entry.Enabled = ReadApproval(hive, approvedPath, valueName);
                        result.Add(entry);
                    }
                }
            }
            catch { }
        }

        public static void ReadStartupFolder(bool machine, List<StartupEntry> result)
        {
            string dir = machine ? GetCommonStartupFolder() : GetUserStartupFolder();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;

            string[] files;
            try { files = Directory.GetFiles(dir); }
            catch { return; }

            foreach (string file in files)
            {
                try
                {
                    FileInfo info = new FileInfo(file);
                    string fileName = info.Name;
                    if (fileName.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    if (fileName.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase)) continue;
                    if ((info.Attributes & FileAttributes.System) == FileAttributes.System) continue;

                    string ext = info.Extension.ToLowerInvariant();
                    string target = null;
                    string arguments = null;
                    string command = null;
                    string exePath = null;
                    if (ext == ".lnk")
                    {
                        CommandLineHelper.ResolveShortcut(file, out target, out arguments);
                        if (!string.IsNullOrEmpty(target))
                        {
                            command = CommandLineHelper.BuildCommand(target, arguments);
                            exePath = CommandLineHelper.ResolveExecutablePath(target);
                        }
                        else command = file;
                    }
                    else if (ext == ".url")
                    {
                        command = CommandLineHelper.TryReadInternetShortcut(file) ?? file;
                    }
                    else
                    {
                        command = file;
                        if (ext == ".exe") exePath = file;
                    }

                    RegistryHive hive = machine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
                    string approvedPath = ApprovedFolder;
                    StartupEntry entry = new StartupEntry();
                    entry.Id = "folder:" + (machine ? "hklm" : "hkcu") + ":" + fileName;
                    entry.Name = Path.GetFileNameWithoutExtension(fileName);
                    if (string.IsNullOrEmpty(entry.Name)) entry.Name = fileName;
                    entry.Command = string.IsNullOrEmpty(command) ? file : command;
                    entry.ExecutablePath = exePath;
                    entry.SourceLabel = machine ? "Папка автозагрузки · система" : "Папка автозагрузки · пользователь";
                    entry.LocationDetail = file;
                    entry.Kind = machine ? StartupKind.MachineStartupFolder : StartupKind.UserStartupFolder;
                    entry.Hive = hive;
                    entry.ApprovedKeyPath = approvedPath;
                    entry.RegistryValueName = fileName;
                    entry.Enabled = ReadApproval(hive, approvedPath, fileName);
                    result.Add(entry);
                }
                catch { }
            }
        }

        public static string GetUserStartupFolder()
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            if (string.IsNullOrEmpty(path))
            {
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Windows\Start Menu\Programs\Startup");
            }
            return path;
        }

        public static string GetCommonStartupFolder()
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
            if (string.IsNullOrEmpty(path))
            {
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    @"Microsoft\Windows\Start Menu\Programs\StartUp");
            }
            return path;
        }

        public static bool ReadApproval(RegistryHive hive, string approvedPath, string valueName)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                using (RegistryKey key = baseKey.OpenSubKey(approvedPath, false))
                {
                    if (key == null) return true;
                    object value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    byte[] data = value as byte[];
                    if (data == null || data.Length == 0) return true;
                    // Windows хранит состояние в младшем бите первого байта:
                    // 02/06 — включено, 03/07 — отключено.
                    return (data[0] & 1) == 0;
                }
            }
            catch { return true; }
        }

        public static void SetApproval(StartupEntry entry, bool enabled)
        {
            if (entry == null || string.IsNullOrEmpty(entry.ApprovedKeyPath)) throw new ArgumentException("Некорректная запись автозагрузки.");
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(entry.Hive, RegistryView.Registry64))
            using (RegistryKey key = baseKey.CreateSubKey(entry.ApprovedKeyPath))
            {
                if (key == null) throw new InvalidOperationException("Не удалось открыть раздел StartupApproved.");
                key.SetValue(entry.RegistryValueName, BuildApprovalData(enabled), RegistryValueKind.Binary);
            }
        }

        public static byte[] BuildApprovalData(bool enabled)
        {
            byte[] data = new byte[12];
            if (enabled)
            {
                data[0] = 0x02;
            }
            else
            {
                data[0] = 0x03;
                byte[] stamp = BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc());
                Buffer.BlockCopy(stamp, 0, data, 4, 8);
            }
            return data;
        }
    }
}
