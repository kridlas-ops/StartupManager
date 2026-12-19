using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace StartupManagerApp
{
    internal static class SystemRestore
    {
        private const int BeginSystemChange = 100;
        private const int EndSystemChange = 101;
        private const int ModifySettings = 12;
        private const string RestoreKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
        private const string FrequencyValueName = "SystemRestorePointCreationFrequency";

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct RESTOREPOINTINFO
        {
            public int dwEventType;
            public int dwRestorePtType;
            public long llSequenceNumber;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szDescription;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct STATEMGRSTATUS
        {
            public int nStatus;
            public long llSequenceNumber;
        }

        [DllImport("srclient.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SRSetRestorePointW(ref RESTOREPOINTINFO pRestorePtSpec, out STATEMGRSTATUS pSMgrStatus);

        public static void Create(string description)
        {
            if (string.IsNullOrEmpty(description)) description = "Точка восстановления";
            if (description.Length > 255) description = description.Substring(0, 255);

            int originalFrequency;
            bool changedFrequency = TryDisableFrequencyLimit(out originalFrequency);
            try
            {
                string error = TryCreate(description);
                if (error == null) return;

                string retryError = error;
                if (TryEnableProtection())
                {
                    retryError = TryCreate(description);
                    if (retryError == null) return;
                }
                throw new InvalidOperationException(retryError);
            }
            finally
            {
                if (changedFrequency) RestoreFrequencyLimit(originalFrequency);
            }
        }

        private static bool TryDisableFrequencyLimit(out int originalValue)
        {
            originalValue = -1;
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(RestoreKeyPath, true))
                {
                    if (key == null) return false;
                    object raw = key.GetValue(FrequencyValueName, null);
                    if (raw == null)
                    {
                        key.SetValue(FrequencyValueName, 0, RegistryValueKind.DWord);
                        return true;
                    }
                    originalValue = Convert.ToInt32(raw);
                    if (originalValue == 0) return false;
                    key.SetValue(FrequencyValueName, 0, RegistryValueKind.DWord);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void RestoreFrequencyLimit(int originalValue)
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(RestoreKeyPath, true))
                {
                    if (key == null) return;
                    if (originalValue < 0)
                    {
                        key.DeleteValue(FrequencyValueName, false);
                    }
                    else
                    {
                        key.SetValue(FrequencyValueName, originalValue, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        private static string TryCreate(string description)
        {
            RESTOREPOINTINFO info = new RESTOREPOINTINFO();
            info.dwEventType = BeginSystemChange;
            info.dwRestorePtType = ModifySettings;
            info.llSequenceNumber = 0;
            info.szDescription = description;

            STATEMGRSTATUS status;
            bool ok;
            try
            {
                ok = SRSetRestorePointW(ref info, out status);
            }
            catch (Exception ex)
            {
                return "Не удалось обратиться к службе восстановления системы: " + ex.Message;
            }
            if (!ok)
            {
                return DescribeError(status.nStatus != 0 ? status.nStatus : Marshal.GetLastWin32Error());
            }

            RESTOREPOINTINFO endInfo = new RESTOREPOINTINFO();
            endInfo.dwEventType = EndSystemChange;
            endInfo.dwRestorePtType = ModifySettings;
            endInfo.llSequenceNumber = status.llSequenceNumber;
            endInfo.szDescription = description;

            STATEMGRSTATUS endStatus;
            bool endOk;
            try
            {
                endOk = SRSetRestorePointW(ref endInfo, out endStatus);
            }
            catch (Exception ex)
            {
                return "Не удалось завершить создание точки восстановления: " + ex.Message;
            }
            if (!endOk)
            {
                return DescribeError(endStatus.nStatus != 0 ? endStatus.nStatus : Marshal.GetLastWin32Error());
            }
            return null;
        }

        private static string DescribeError(int code)
        {
            uint value = unchecked((uint)code);
            if (value == 0x80070005u || value == 5u)
            {
                return "Недостаточно прав для создания точки восстановления. Запустите программу от имени администратора.";
            }
            return "Windows отклонила создание точки восстановления (код 0x" + value.ToString("X8") +
                   "). Проверьте, что защита системы включена для системного диска.";
        }

        private static bool TryEnableProtection()
        {
            try
            {
                string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                string drive = Path.GetPathRoot(windows);
                if (string.IsNullOrEmpty(drive)) drive = "C:\\";
                if (!drive.EndsWith("\\", StringComparison.Ordinal)) drive += "\\";
                string script = "$ErrorActionPreference = 'Stop'; Enable-ComputerRestore -Drive '" +
                                drive.Replace("'", "''") + "'";
                return RunPowerShell(script, 60000);
            }
            catch
            {
                return false;
            }
        }

        private static bool RunPowerShell(string script, int timeoutMs)
        {
            try
            {
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = "powershell.exe";
                startInfo.Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded;
                startInfo.UseShellExecute = false;
                startInfo.CreateNoWindow = true;
                startInfo.WindowStyle = ProcessWindowStyle.Hidden;
                startInfo.RedirectStandardOutput = true;
                startInfo.RedirectStandardError = true;

                using (Process process = Process.Start(startInfo))
                {
                    if (process == null) return false;
                    process.OutputDataReceived += delegate { };
                    process.ErrorDataReceived += delegate { };
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    if (!process.WaitForExit(timeoutMs))
                    {
                        try { process.Kill(); } catch { }
                        return false;
                    }
                    process.WaitForExit();
                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
