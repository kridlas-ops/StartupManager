using System;
using Microsoft.Win32;

namespace StartupManagerApp
{
    public enum StartupKind
    {
        UserRun,
        UserStartupFolder,
        MachineRun,
        MachineRun32,
        MachineStartupFolder,
        ScheduledTask
    }

    public sealed class StartupEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Command { get; set; }
        public string ExecutablePath { get; set; }
        public string SourceLabel { get; set; }
        public string LocationDetail { get; set; }
        public StartupKind Kind { get; set; }
        public bool Enabled { get; set; }
        public RegistryHive Hive { get; set; }
        public string ApprovedKeyPath { get; set; }
        public string RegistryValueName { get; set; }
        public string TaskPath { get; set; }

        public bool MachineScope
        {
            get
            {
                if (Kind == StartupKind.ScheduledTask) return true;
                return Hive == RegistryHive.LocalMachine;
            }
        }

        public bool IsRegistryKind
        {
            get
            {
                return Kind == StartupKind.UserRun || Kind == StartupKind.MachineRun ||
                       Kind == StartupKind.MachineRun32 || Kind == StartupKind.UserStartupFolder ||
                       Kind == StartupKind.MachineStartupFolder;
            }
        }

        public bool IsSystem
        {
            get
            {
                if (Kind == StartupKind.ScheduledTask)
                {
                    return !string.IsNullOrEmpty(TaskPath) &&
                           TaskPath.StartsWith(@"\Microsoft\", StringComparison.OrdinalIgnoreCase);
                }
                return Kind == StartupKind.MachineStartupFolder;
            }
        }
    }
}
