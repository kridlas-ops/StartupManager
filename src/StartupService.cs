using System;
using System.Collections.Generic;
using System.Security;
using System.Security.Principal;
using Microsoft.Win32;

namespace StartupManagerApp
{
    public static class StartupService
    {
        public static List<StartupEntry> GetEntries()
        {
            List<StartupEntry> list = new List<StartupEntry>();
            RegistryStartup.ReadRunEntries(RegistryHive.CurrentUser,
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                RegistryStartup.ApprovedRun,
                StartupKind.UserRun,
                "Реестр · пользователь",
                "hkcu", list);
            RegistryStartup.ReadStartupFolder(false, list);
            RegistryStartup.ReadRunEntries(RegistryHive.LocalMachine,
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                RegistryStartup.ApprovedRun,
                StartupKind.MachineRun,
                "Реестр · система",
                "hklm", list);
            if (Environment.Is64BitOperatingSystem)
            {
                RegistryStartup.ReadRunEntries(RegistryHive.LocalMachine,
                    @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run",
                    RegistryStartup.ApprovedRun32,
                    StartupKind.MachineRun32,
                    "Реестр · система (32 бита)",
                    "hklm32", list);
            }
            RegistryStartup.ReadStartupFolder(true, list);
            TaskStartup.ReadTasks(list);

            list.Sort(delegate(StartupEntry a, StartupEntry b)
            {
                int byKind = ((int)a.Kind).CompareTo((int)b.Kind);
                if (byKind != 0) return byKind;
                return StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name);
            });
            return list;
        }

        public static void SetEnabled(StartupEntry entry, bool enabled)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            if (entry.Kind == StartupKind.ScheduledTask)
            {
                TaskStartup.SetEnabled(entry, enabled);
            }
            else
            {
                RegistryStartup.SetApproval(entry, enabled);
            }
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        public static string FriendlyError(Exception ex)
        {
            if (ex is UnauthorizedAccessException || ex is SecurityException)
            {
                return "Недостаточно прав. Запустите программу от имени администратора.";
            }
            if (ex is System.Runtime.InteropServices.COMException)
            {
                return "Система отклонила изменение (код 0x" + ex.HResult.ToString("X8") + ").";
            }
            if (ex is InvalidOperationException || ex is ArgumentException)
            {
                return ex.Message;
            }
            if (ex is System.IO.IOException)
            {
                return "Ошибка доступа к файлу или реестру: " + ex.Message;
            }
            return ex.Message;
        }
    }
}
