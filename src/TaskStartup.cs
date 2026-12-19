using System;
using System.Collections.Generic;

namespace StartupManagerApp
{
    internal static class TaskStartup
    {
        private static dynamic Connect()
        {
            Type serviceType = Type.GetTypeFromProgID("Schedule.Service");
            if (serviceType == null) return null;
            dynamic service = Activator.CreateInstance(serviceType);
            service.Connect();
            return service;
        }

        public static void ReadTasks(List<StartupEntry> result)
        {
            dynamic service;
            try { service = Connect(); }
            catch { return; }
            if (service == null) return;

            try
            {
                dynamic root = service.GetFolder("\\");
                Walk(root, result, 0);
            }
            catch { }
        }

        private static void Walk(dynamic folder, List<StartupEntry> result, int depth)
        {
            if (folder == null || depth > 12) return;

            try
            {
                dynamic tasks = folder.GetTasks(1); // 1 = TASK_ENUM_HIDDEN
                if (tasks != null)
                {
                    foreach (dynamic task in tasks)
                    {
                        try { AddTaskEntry(task, result); }
                        catch { }
                    }
                }
            }
            catch { }

            try
            {
                dynamic children = folder.GetFolders(0);
                if (children != null)
                {
                    foreach (dynamic child in children)
                    {
                        try { Walk(child, result, depth + 1); }
                        catch { }
                    }
                }
            }
            catch { }
        }

        private static string TriggerLabel(int type)
        {
            switch (type)
            {
                case 0: return "событие";
                case 1: return "однократно";
                case 2: return "ежедневно";
                case 3: return "еженедельно";
                case 4:
                case 5: return "ежемесячно";
                case 6: return "при простое";
                case 7: return "при регистрации";
                case 8: return "при загрузке";
                case 9: return "при входе";
                case 11: return "смена сеанса";
                default: return "триггер " + type;
            }
        }

        private static string DescribeTriggers(dynamic definition)
        {
            List<string> labels = new List<string>();
            try
            {
                dynamic triggers = definition.Triggers;
                if (triggers != null)
                {
                    foreach (dynamic trigger in triggers)
                    {
                        int type = 0;
                        try { type = (int)trigger.Type; } catch { }
                        string label = TriggerLabel(type);
                        if (!labels.Contains(label)) labels.Add(label);
                    }
                }
            }
            catch { }
            if (labels.Count == 0) return "без триггера";
            if (labels.Count <= 2) return string.Join(" + ", labels.ToArray());
            return labels[0] + " + " + labels[1] + " + …";
        }

        private static void AddTaskEntry(dynamic task, List<StartupEntry> result)
        {
            string path;
            try { path = (string)task.Path; }
            catch { return; }
            if (string.IsNullOrEmpty(path)) return;

            dynamic definition = task.Definition;
            string triggerText = DescribeTriggers(definition);

            string action = null;
            try
            {
                dynamic actions = definition.Actions;
                if (actions != null)
                {
                    foreach (dynamic act in actions)
                    {
                        string candidate = null;
                        try { candidate = act.Path as string; } catch { }
                        if (!string.IsNullOrEmpty(candidate)) { action = candidate; break; }
                    }
                }
            }
            catch { }

            int slash = path.LastIndexOf('\\');
            string name = slash >= 0 && slash < path.Length - 1 ? path.Substring(slash + 1) : path;
            string command = string.IsNullOrEmpty(action) ? path : action;

            StartupEntry entry = new StartupEntry();
            entry.Id = "task:" + path.ToLowerInvariant();
            entry.Name = name;
            entry.Command = command;
            entry.ExecutablePath = CommandLineHelper.ResolveExecutablePath(command);
            entry.SourceLabel = "Планировщик · " + triggerText;
            entry.LocationDetail = "Планировщик задач: " + path;
            entry.Kind = StartupKind.ScheduledTask;
            entry.TaskPath = path;
            try { entry.Enabled = (bool)task.Enabled; } catch { entry.Enabled = false; }
            result.Add(entry);
        }

        public static void SetEnabled(StartupEntry entry, bool enabled)
        {
            string path = entry != null ? entry.TaskPath : null;
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("Некорректная задача планировщика.");

            dynamic service = Connect();
            if (service == null) throw new InvalidOperationException("Служба планировщика задач недоступна.");

            int slash = path.LastIndexOf('\\');
            string folderPath = slash <= 0 ? "\\" : path.Substring(0, slash);
            string taskName = slash >= 0 ? path.Substring(slash + 1) : path;

            dynamic folder = service.GetFolder(folderPath);
            dynamic task = folder.GetTask(taskName);
            task.Enabled = enabled;

            bool actual;
            try { actual = (bool)task.Enabled; }
            catch { return; }
            if (actual != enabled)
            {
                throw new InvalidOperationException("Планировщик задач не подтвердил изменение состояния.");
            }
        }
    }
}
