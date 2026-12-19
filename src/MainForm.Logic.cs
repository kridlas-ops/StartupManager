using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace StartupManagerApp
{
    public sealed partial class MainForm
    {
        private void ReloadEntries(bool preserveScroll)
        {
            int scrollY = preserveScroll ? Math.Max(0, -listPanel.AutoScrollPosition.Y) : 0;
            Cursor previous = Cursor;
            Cursor = Cursors.WaitCursor;
            try
            {
                List<StartupEntry> fresh = StartupService.GetEntries();
                entries.Clear();
                entries.AddRange(fresh);
                RebuildItems();
                UpdateCounts();
                ApplyFilter(scrollY);
            }
            catch (Exception ex)
            {
                ShowError("Не удалось прочитать список автозагрузки.\r\n\r\n" + StartupService.FriendlyError(ex));
            }
            finally
            {
                Cursor = previous;
            }
        }

        private void ShowError(string text)
        {
            MessageBox.Show(this, text, "Автозапуск", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void RebuildItems()
        {
            listPanel.SuspendLayout();
            foreach (StartupItem old in items)
            {
                listPanel.Controls.Remove(old);
                old.Dispose();
            }
            items.Clear();
            listPanel.Controls.Clear();
            userSectionHeader.Visible = false;
            systemSectionHeader.Visible = false;

            int userCount = 0;
            int systemCount = 0;
            foreach (StartupEntry entry in entries)
            {
                StartupItem item = new StartupItem(entry, scale, toolTip);
                item.ToggleRequested += OnItemToggleRequested;
                items.Add(item);
                if (entry.IsSystem) systemCount++;
                else userCount++;
            }

            if (userCount > 0)
            {
                listPanel.Controls.Add(userSectionHeader);
                foreach (StartupItem item in items)
                {
                    if (!item.Entry.IsSystem) listPanel.Controls.Add(item);
                }
            }
            if (systemCount > 0)
            {
                listPanel.Controls.Add(systemSectionHeader);
                foreach (StartupItem item in items)
                {
                    if (item.Entry.IsSystem) listPanel.Controls.Add(item);
                }
            }
            listPanel.ResumeLayout(true);
            listPanel.PerformLayout();
        }

        private void UpdateCounts()
        {
            int total = entries.Count;
            int on = 0;
            foreach (StartupEntry entry in entries)
            {
                if (entry.Enabled) on++;
            }
            int off = total - on;
            SizeFilterButton(filterAllButton, "Все", total.ToString());
            SizeFilterButton(filterOnButton, "Включены", on.ToString());
            SizeFilterButton(filterOffButton, "Отключены", off.ToString());
            LayoutFilterButtons();
        }

        private void SizeFilterButton(PillButton button, string text, string count)
        {
            button.Text = text;
            button.BadgeText = count;
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            Size textSize = TextRenderer.MeasureText(text, button.Font, new Size(S(500), S(40)), flags);
            Size countSize = TextRenderer.MeasureText(count, button.Font, new Size(S(100), S(40)), flags);
            int width = textSize.Width + countSize.Width + S(48);
            button.Size = new Size(Math.Max(S(86), width), S(34));
        }

        private void SetFilter(string filter)
        {
            if (currentFilter == filter) return;
            currentFilter = filter;
            filterAllButton.IsSelected = filter == FilterAll;
            filterOnButton.IsSelected = filter == FilterOn;
            filterOffButton.IsSelected = filter == FilterOff;
            ApplyFilter(0);
        }

        private bool MatchesFilter(StartupEntry entry)
        {
            string query = searchBox != null ? searchBox.Query : string.Empty;
            if (query.Length > 0 && (entry.Name == null ||
                entry.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)) return false;
            if (currentFilter == FilterOn) return entry.Enabled;
            if (currentFilter == FilterOff) return !entry.Enabled;
            return true;
        }

        private void ApplyFilter(int scrollY)
        {
            listPanel.SuspendLayout();
            int visibleUser = 0;
            int visibleSystem = 0;
            foreach (StartupItem item in items)
            {
                bool visible = MatchesFilter(item.Entry);
                item.Visible = visible;
                if (visible)
                {
                    if (item.Entry.IsSystem) visibleSystem++;
                    else visibleUser++;
                }
            }
            userSectionHeader.CountText = visibleUser.ToString();
            systemSectionHeader.CountText = visibleSystem.ToString();
            userSectionHeader.Visible = visibleUser > 0;
            systemSectionHeader.Visible = visibleSystem > 0;
            listPanel.ResumeLayout(true);
            listPanel.PerformLayout();
            UpdateEmptyState();
            AdjustRowWidths();
            listPanel.AutoScrollPosition = new Point(0, Math.Max(0, scrollY));
        }

        private void UpdateEmptyState()
        {
            int visible = 0;
            foreach (StartupItem item in items)
            {
                if (MatchesFilter(item.Entry)) visible++;
            }

            if (visible > 0)
            {
                emptyState.Visible = false;
                listPanel.Visible = true;
                return;
            }

            string query = searchBox != null ? searchBox.Query : string.Empty;
            if (query.Length > 0)
            {
                emptyState.TitleText = "Ничего не найдено";
                emptyState.SubtitleText = "Попробуйте изменить запрос или выбрать другой фильтр.";
            }
            else if (currentFilter == FilterOn)
            {
                emptyState.TitleText = "Включённых программ нет";
                emptyState.SubtitleText = "Попробуйте выбрать другой фильтр.";
            }
            else if (currentFilter == FilterOff)
            {
                emptyState.TitleText = "Отключённых программ нет";
                emptyState.SubtitleText = "Все найденные программы автозагрузки включены.";
            }
            else
            {
                emptyState.TitleText = "Здесь пока пусто";
                emptyState.SubtitleText = "Программы, добавленные в автозагрузку, появятся в этом списке.";
            }
            listPanel.Visible = false;
            emptyState.Visible = true;
            emptyState.BringToFront();
        }

        private void AdjustRowWidths()
        {
            if (adjustingWidths || listPanel == null || items.Count == 0) return;
            adjustingWidths = true;
            try
            {
                for (int pass = 0; pass < 3; pass++)
                {
                    int scroll = listPanel.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0;
                    int width = Math.Max(S(320), listPanel.ClientSize.Width - ListPadLeft - ListPadRight - scroll);
                    bool changed = false;
                    listPanel.SuspendLayout();
                    foreach (StartupItem item in items)
                    {
                        if (item.Width != width)
                        {
                            item.Width = width;
                            changed = true;
                        }
                    }
                    if (userSectionHeader.Width != width)
                    {
                        userSectionHeader.Width = width;
                        changed = true;
                    }
                    if (systemSectionHeader.Width != width)
                    {
                        systemSectionHeader.Width = width;
                        changed = true;
                    }
                    listPanel.ResumeLayout(true);
                    if (!changed) break;
                }
            }
            finally
            {
                adjustingWidths = false;
            }
        }

        private void OnRestoreButtonClicked(object sender, EventArgs e)
        {
            if (restoreInProgress) return;
            DialogResult answer = MessageBox.Show(this,
                "Создать точку восстановления системы?\r\n\r\n" +
                "Она позволит откатить изменения автозагрузки, если что-то пойдёт не так.",
                "Автозапуск", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            StartRestorePointCreation(delegate(string error)
            {
                if (error == null)
                {
                    MessageBox.Show(this, "Точка восстановления системы создана.", "Автозапуск",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    ShowError("Не удалось создать точку восстановления системы.\r\n\r\n" + error);
                }
            });
        }

        private void StartRestorePointCreation(Action<string> completed)
        {
            if (restoreInProgress)
            {
                if (completed != null) completed("Создание точки восстановления уже выполняется.");
                return;
            }
            restoreInProgress = true;
            restoreButton.Enabled = false;
            refreshButton.Enabled = false;
            restoreButton.Text = "Создаю точку…";
            listPanel.Enabled = false;
            Cursor = Cursors.WaitCursor;

            ThreadPool.QueueUserWorkItem(delegate
            {
                string error = null;
                try
                {
                    SystemRestore.Create(RestorePointDescription);
                }
                catch (Exception ex)
                {
                    error = StartupService.FriendlyError(ex);
                }
                try
                {
                    BeginInvoke((MethodInvoker)delegate { OnRestoreFinished(error, completed); });
                }
                catch { }
            });
        }

        private void OnRestoreFinished(string error, Action<string> completed)
        {
            restoreInProgress = false;
            restoreButton.Enabled = true;
            refreshButton.Enabled = true;
            restoreButton.Text = "Точка восстановления";
            listPanel.Enabled = true;
            Cursor = Cursors.Default;
            if (error == null)
            {
                restorePointCreated = true;
                restorePromptAnswered = true;
                toolTip.SetToolTip(restoreButton, "Точка восстановления создана в этом сеансе");
            }
            if (completed != null) completed(error);
        }

        private void OnItemToggleRequested(object sender, EventArgs e)
        {
            StartupItem item = sender as StartupItem;
            if (item == null) return;
            StartupEntry entry = item.Entry;
            bool target = item.Toggle.Checked;
            if (entry.Enabled == target) return;

            if (restoreInProgress)
            {
                RevertToggle(item, entry);
                return;
            }

            if (!restorePointCreated && !restorePromptAnswered)
            {
                DialogResult answer = MessageBox.Show(this,
                    "Создать точку восстановления системы перед изменениями?\r\n\r\n" +
                    "Точка восстановления позволит откатить изменения автозагрузки, если что-то пойдёт не так.\r\n\r\n" +
                    "Да — создать точку и продолжить\r\n" +
                    "Нет — продолжить без точки восстановления\r\n" +
                    "Отмена — не менять автозагрузку",
                    "Автозапуск", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (answer == DialogResult.Cancel)
                {
                    RevertToggle(item, entry);
                    return;
                }
                restorePromptAnswered = true;
                if (answer == DialogResult.Yes)
                {
                    StartupItem pendingItem = item;
                    StartupEntry pendingEntry = entry;
                    bool pendingTarget = target;
                    StartRestorePointCreation(delegate(string error)
                    {
                        if (error == null)
                        {
                            ApplyToggle(pendingItem, pendingEntry, pendingTarget);
                            return;
                        }
                        DialogResult again = MessageBox.Show(this,
                            "Не удалось создать точку восстановления системы.\r\n\r\n" + error +
                            "\r\n\r\nВсё равно применить изменение?",
                            "Автозапуск", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (again == DialogResult.Yes) ApplyToggle(pendingItem, pendingEntry, pendingTarget);
                        else RevertToggle(pendingItem, pendingEntry);
                    });
                    return;
                }
            }

            ApplyToggle(item, entry, target);
        }

        private void RevertToggle(StartupItem item, StartupEntry entry)
        {
            item.UpdateState(entry.Enabled, true);
            toolTip.SetToolTip(item.Toggle, (entry.Enabled ? "Включено" : "Отключено") + ": " + entry.Name);
        }

        private void ApplyToggle(StartupItem item, StartupEntry entry, bool target)
        {
            try
            {
                StartupService.SetEnabled(entry, target);
                entry.Enabled = target;
                item.Invalidate();
                toolTip.SetToolTip(item.Toggle, (target ? "Включено" : "Отключено") + ": " + entry.Name);
                UpdateCounts();
                if (currentFilter != FilterAll) ApplyFilter(0);
            }
            catch (Exception ex)
            {
                item.UpdateState(entry.Enabled, true);
                toolTip.SetToolTip(item.Toggle, (entry.Enabled ? "Включено" : "Отключено") + ": " + entry.Name);
                ShowError("Не удалось изменить автозагрузку для «" + entry.Name + "».\r\n\r\n" + StartupService.FriendlyError(ex));
            }
        }
    }
}
