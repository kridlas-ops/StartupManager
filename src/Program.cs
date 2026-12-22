using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace StartupManagerApp
{
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0)
            {
                return RunCommandLine(args);
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\StartupManagerApp.058F6D0B-6C4A-4F8B-9A5F-4D4C6D8E1A2B", out createdNew))
            {
                if (!createdNew) return 0;

                Application.SetHighDpiMode(HighDpiMode.SystemAware);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    MessageBox.Show("Произошла непредвиденная ошибка.\r\n\r\n" + e.Exception.Message,
                        "Автозапуск", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };
                Application.Run(new MainForm());
            }
            return 0;
        }

        private static int RunCommandLine(string[] args)
        {
            try
            {
                if (args[0] == "--list")
                {
                    string file = args.Length > 1 ? args[1] : null;
                    List<StartupEntry> entries = StartupService.GetEntries();
                    StringBuilder sb = new StringBuilder();
                    foreach (StartupEntry entry in entries)
                    {
                        sb.Append(entry.Enabled ? "1" : "0").Append('\t');
                        sb.Append(entry.Kind.ToString()).Append('\t');
                        sb.Append(entry.Id).Append('\t');
                        sb.Append(entry.SourceLabel).Append('\t');
                        sb.Append(entry.Name).Append('\t');
                        sb.Append(entry.Command).Append('\t');
                        sb.Append(entry.LocationDetail).Append('\n');
                    }
                    WriteOutput(sb.ToString(), file);
                    return 0;
                }
                if (args[0] == "--set" && args.Length >= 3)
                {
                    string id = args[1];
                    string state = args[2].Trim().ToLowerInvariant();
                    bool enabled = state == "on" || state == "1" || state == "true";
                    bool disabled = state == "off" || state == "0" || state == "false";
                    if (!enabled && !disabled) throw new ArgumentException("Состояние должно быть on или off.");
                    StartupEntry found = null;
                    foreach (StartupEntry entry in StartupService.GetEntries())
                    {
                        if (string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase)) { found = entry; break; }
                    }
                    if (found == null) throw new ArgumentException("Запись не найдена: " + id);
                    StartupService.SetEnabled(found, enabled);
                    WriteOutput("OK\n", args.Length > 3 ? args[3] : null);
                    return 0;
                }
                return 2;
            }
            catch (Exception ex)
            {
                string logFile = null;
                if (args.Length > 0 && args[0] == "--list" && args.Length > 1) logFile = args[1];
                else if (args.Length > 0 && args[0] == "--set" && args.Length > 3) logFile = args[3];
                WriteOutput("ERROR: " + StartupService.FriendlyError(ex) + "\n", logFile);
                return 1;
            }
        }

        private static void WriteOutput(string text, string file)
        {
            if (!string.IsNullOrEmpty(file))
            {
                File.WriteAllText(file, text, new UTF8Encoding(false));
                return;
            }
            try
            {
                AttachConsole(-1);
                Console.OutputEncoding = Encoding.UTF8;
                Console.Write(text);
            }
            catch { }
        }
    }
}
