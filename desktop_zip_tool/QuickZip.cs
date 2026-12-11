using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace QuickZip
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<string> sources = new List<string>();
        private readonly ListBox sourceList = new ListBox();
        private readonly TextBox zipOutput = new TextBox();
        private readonly ComboBox compressionLevel = new ComboBox();
        private readonly Button compressButton = new Button();
        private readonly ProgressBar compressProgress = new ProgressBar();
        private readonly Label compressStatus = new Label();

        private readonly TextBox archiveInput = new TextBox();
        private readonly TextBox extractOutput = new TextBox();
        private readonly CheckBox overwriteFiles = new CheckBox();
        private readonly Button extractButton = new Button();
        private readonly ProgressBar extractProgress = new ProgressBar();
        private readonly Label extractStatus = new Label();

        public MainForm()
        {
            Text = "轻压缩 - 免费 ZIP 工具";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            MinimumSize = new Size(720, 540);
            Size = new Size(780, 590);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(245, 247, 249);

            var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 6) };
            tabs.TabPages.Add(BuildCompressTab());
            tabs.TabPages.Add(BuildExtractTab());

            var header = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Color.White };
            var title = new Label
            {
                Text = "轻压缩",
                Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(28, 37, 46),
                AutoSize = true,
                Location = new Point(22, 10)
            };
            var subtitle = new Label
            {
                Text = "免费、离线的 ZIP 压缩与解压工具",
                ForeColor = Color.FromArgb(92, 103, 112),
                AutoSize = true,
                Location = new Point(24, 45)
            };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            Controls.Add(tabs);
            Controls.Add(header);
        }

        private TabPage BuildCompressTab()
        {
            var page = NewTab("压缩 ZIP");

            var sourceLabel = NewLabel("要压缩的文件和文件夹", 22, 22);
            sourceList.SetBounds(22, 48, 716, 205);
            sourceList.AllowDrop = true;
            sourceList.DragEnter += delegate(object sender, DragEventArgs e)
            {
                e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            };
            sourceList.DragDrop += delegate(object sender, DragEventArgs e)
            {
                AddSources((string[])e.Data.GetData(DataFormats.FileDrop));
            };

            var addFiles = NewButton("添加文件", 22, 264, 104);
            addFiles.Click += AddFilesClick;
            var addFolder = NewButton("添加文件夹", 134, 264, 112);
            addFolder.Click += AddFolderClick;
            var remove = NewButton("移除所选", 254, 264, 104);
            remove.Click += delegate { RemoveSelectedSources(); };
            var clear = NewButton("清空", 366, 264, 82);
            clear.Click += delegate { sources.Clear(); RefreshSourceList(); };

            var outputLabel = NewLabel("保存为", 22, 310);
            zipOutput.SetBounds(22, 336, 615, 30);
            var browseOutput = NewButton("浏览...", 645, 334, 93);
            browseOutput.Click += BrowseZipOutput;

            var levelLabel = NewLabel("压缩级别", 22, 380);
            compressionLevel.SetBounds(96, 376, 150, 30);
            compressionLevel.DropDownStyle = ComboBoxStyle.DropDownList;
            compressionLevel.Items.AddRange(new object[] { "标准", "最快", "仅打包" });
            compressionLevel.SelectedIndex = 0;

            compressButton.Text = "开始压缩";
            compressButton.SetBounds(614, 376, 124, 36);
            StylePrimaryButton(compressButton);
            compressButton.Click += CompressClick;

            compressProgress.SetBounds(22, 429, 716, 16);
            compressStatus.SetBounds(22, 452, 716, 24);
            compressStatus.ForeColor = Color.FromArgb(92, 103, 112);
            compressStatus.Text = "可将文件或文件夹拖放到上方列表";

            page.Controls.AddRange(new Control[]
            {
                sourceLabel, sourceList, addFiles, addFolder, remove, clear,
                outputLabel, zipOutput, browseOutput, levelLabel, compressionLevel,
                compressButton, compressProgress, compressStatus
            });
            return page;
        }

        private TabPage BuildExtractTab()
        {
            var page = NewTab("解压 ZIP");
            page.AllowDrop = true;
            page.DragEnter += ArchiveDragEnter;
            page.DragDrop += ArchiveDragDrop;
            var archiveLabel = NewLabel("ZIP 压缩包", 22, 30);
            archiveInput.SetBounds(22, 57, 615, 30);
            archiveInput.AllowDrop = true;
            archiveInput.DragEnter += ArchiveDragEnter;
            archiveInput.DragDrop += ArchiveDragDrop;
            var browseArchive = NewButton("浏览...", 645, 55, 93);
            browseArchive.Click += BrowseArchiveInput;

            var outputLabel = NewLabel("解压到", 22, 112);
            extractOutput.SetBounds(22, 139, 615, 30);
            var browseOutput = NewButton("浏览...", 645, 137, 93);
            browseOutput.Click += BrowseExtractOutput;

            overwriteFiles.Text = "覆盖已存在的文件";
            overwriteFiles.AutoSize = true;
            overwriteFiles.Location = new Point(22, 195);

            extractButton.Text = "开始解压";
            extractButton.SetBounds(614, 187, 124, 36);
            StylePrimaryButton(extractButton);
            extractButton.Click += ExtractClick;

            extractProgress.SetBounds(22, 250, 716, 18);
            extractStatus.SetBounds(22, 278, 716, 52);
            extractStatus.ForeColor = Color.FromArgb(92, 103, 112);
            extractStatus.Text = "选择 ZIP 压缩包，或将 ZIP 拖放到此页面";

            var note = new Label
            {
                Text = "安全提示：程序会阻止压缩包将文件写到所选目录之外。",
                AutoSize = true,
                ForeColor = Color.FromArgb(92, 103, 112),
                Location = new Point(22, 375)
            };

            page.Controls.AddRange(new Control[]
            {
                archiveLabel, archiveInput, browseArchive, outputLabel, extractOutput,
                browseOutput, overwriteFiles, extractButton, extractProgress, extractStatus, note
            });
            return page;
        }

        private static TabPage NewTab(string text)
        {
            return new TabPage { Text = text, BackColor = Color.White, Padding = new Padding(4) };
        }

        private static Label NewLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(48, 58, 67),
                Location = new Point(x, y)
            };
        }

        private static Button NewButton(string text, int x, int y, int width)
        {
            var button = new Button { Text = text };
            button.SetBounds(x, y, width, 32);
            button.FlatStyle = FlatStyle.System;
            return button;
        }

        private static void StylePrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.FromArgb(26, 115, 88);
            button.ForeColor = Color.White;
            button.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
        }

        private void AddFilesClick(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog { Multiselect = true, Title = "选择要压缩的文件" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    AddSources(dialog.FileNames);
            }
        }

        private void AddFolderClick(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog { Description = "选择要压缩的文件夹", ShowNewFolderButton = false })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    AddSources(new[] { dialog.SelectedPath });
            }
        }

        private void AddSources(IEnumerable<string> paths)
        {
            foreach (var path in paths)
            {
                var fullPath = Path.GetFullPath(path);
                if ((File.Exists(fullPath) || Directory.Exists(fullPath)) &&
                    !sources.Any(item => string.Equals(item, fullPath, StringComparison.OrdinalIgnoreCase)))
                    sources.Add(fullPath);
            }
            RefreshSourceList();
            SuggestZipOutput();
        }

        private void RefreshSourceList()
        {
            sourceList.BeginUpdate();
            sourceList.Items.Clear();
            foreach (var source in sources)
                sourceList.Items.Add((Directory.Exists(source) ? "[文件夹] " : "[文件] ") + source);
            sourceList.EndUpdate();
        }

        private void RemoveSelectedSources()
        {
            var indices = sourceList.SelectedIndices.Cast<int>().OrderByDescending(i => i).ToArray();
            foreach (var index in indices)
                sources.RemoveAt(index);
            RefreshSourceList();
        }

        private void SuggestZipOutput()
        {
            if (sources.Count == 0 || zipOutput.TextLength > 0) return;
            var first = sources[0].TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var parent = Directory.Exists(first) ? Directory.GetParent(first).FullName : Path.GetDirectoryName(first);
            var name = Path.GetFileName(first);
            zipOutput.Text = Path.Combine(parent, name + ".zip");
        }

        private void BrowseZipOutput(object sender, EventArgs e)
        {
            using (var dialog = new SaveFileDialog
            {
                Title = "保存 ZIP 压缩包",
                Filter = "ZIP 压缩包 (*.zip)|*.zip",
                DefaultExt = "zip",
                AddExtension = true,
                FileName = Path.GetFileName(zipOutput.Text)
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    zipOutput.Text = dialog.FileName;
            }
        }

        private void BrowseArchiveInput(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "选择 ZIP 压缩包",
                Filter = "ZIP 压缩包 (*.zip)|*.zip|所有文件 (*.*)|*.*"
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    SetArchiveInput(dialog.FileName);
            }
        }

        private void ArchiveDragEnter(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.None;
                return;
            }

            var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            e.Effect = paths.Length == 1 && File.Exists(paths[0]) &&
                string.Equals(Path.GetExtension(paths[0]), ".zip", StringComparison.OrdinalIgnoreCase)
                ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void ArchiveDragDrop(object sender, DragEventArgs e)
        {
            var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths.Length == 1 && File.Exists(paths[0]) &&
                string.Equals(Path.GetExtension(paths[0]), ".zip", StringComparison.OrdinalIgnoreCase))
                SetArchiveInput(paths[0]);
        }

        private void SetArchiveInput(string path)
        {
            var fullPath = Path.GetFullPath(path);
            archiveInput.Text = fullPath;
            extractOutput.Text = Path.GetDirectoryName(fullPath);
            extractStatus.Text = "已选择：" + Path.GetFileName(fullPath);
        }

        private void BrowseExtractOutput(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog { Description = "选择解压位置", ShowNewFolderButton = true })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    extractOutput.Text = dialog.SelectedPath;
            }
        }

        private async void CompressClick(object sender, EventArgs e)
        {
            if (sources.Count == 0)
            {
                MessageBox.Show(this, "请先添加要压缩的文件或文件夹。", "缺少内容", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string output;
            try { output = Path.GetFullPath(zipOutput.Text.Trim()); }
            catch { MessageBox.Show(this, "请选择有效的 ZIP 保存位置。", "路径无效", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) output += ".zip";
            zipOutput.Text = output;

            if (sources.Any(path => string.Equals(Path.GetFullPath(path), output, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show(this, "输出 ZIP 不能同时作为输入文件。", "路径冲突", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (File.Exists(output) && MessageBox.Show(this, "该 ZIP 已存在，是否覆盖？", "确认覆盖", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            var sourceSnapshot = sources.ToArray();
            var level = compressionLevel.SelectedIndex == 1 ? CompressionLevel.Fastest :
                compressionLevel.SelectedIndex == 2 ? CompressionLevel.NoCompression : CompressionLevel.Optimal;
            SetCompressBusy(true, "正在压缩...");

            try
            {
                await Task.Run(() => CreateZip(sourceSnapshot, output, level));
                compressProgress.Style = ProgressBarStyle.Blocks;
                compressProgress.Value = 100;
                compressStatus.Text = "压缩完成：" + output;
                MessageBox.Show(this, "ZIP 压缩包已创建。", "压缩完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                compressStatus.Text = "压缩失败";
                MessageBox.Show(this, ex.Message, "压缩失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetCompressBusy(false, compressStatus.Text); }
        }

        private static void CreateZip(IEnumerable<string> inputPaths, string outputPath, CompressionLevel level)
        {
            var outputDirectory = Path.GetDirectoryName(outputPath);
            if (!Directory.Exists(outputDirectory)) Directory.CreateDirectory(outputDirectory);
            var temporary = outputPath + ".creating";
            if (File.Exists(temporary)) File.Delete(temporary);

            try
            {
                var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    foreach (var input in inputPaths)
                    {
                        if (File.Exists(input))
                        {
                            AddFileToZip(archive, input, Path.GetFileName(input), level, usedNames);
                        }
                        else if (Directory.Exists(input))
                        {
                            var root = input.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                            var rootName = Path.GetFileName(root);
                            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
                            if (files.Length == 0)
                                archive.CreateEntry(rootName + "/");
                            foreach (var file in files)
                            {
                                var relative = file.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                                AddFileToZip(archive, file, NormalizeEntryName(Path.Combine(rootName, relative)), level, usedNames);
                            }
                        }
                        else throw new FileNotFoundException("找不到输入路径：" + input);
                    }
                }
                if (File.Exists(outputPath)) File.Delete(outputPath);
                File.Move(temporary, outputPath);
            }
            catch
            {
                if (File.Exists(temporary)) File.Delete(temporary);
                throw;
            }
        }

        private static void AddFileToZip(ZipArchive archive, string filePath, string entryName, CompressionLevel level, HashSet<string> usedNames)
        {
            entryName = NormalizeEntryName(entryName);
            if (!usedNames.Add(entryName))
                throw new IOException("压缩包内出现同名文件：" + entryName);
            var entry = archive.CreateEntry(entryName, level);
            entry.LastWriteTime = File.GetLastWriteTime(filePath);
            using (var input = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var output = entry.Open())
                input.CopyTo(output);
        }

        private static string NormalizeEntryName(string name)
        {
            return name.Replace(Path.DirectorySeparatorChar, '/').Replace(Path.AltDirectorySeparatorChar, '/');
        }

        private async void ExtractClick(object sender, EventArgs e)
        {
            string archivePath;
            string destination;
            try
            {
                archivePath = Path.GetFullPath(archiveInput.Text.Trim());
                destination = Path.GetFullPath(extractOutput.Text.Trim());
            }
            catch
            {
                MessageBox.Show(this, "请选择有效的压缩包和解压位置。", "路径无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!File.Exists(archivePath))
            {
                MessageBox.Show(this, "找不到选择的 ZIP 压缩包。", "文件不存在", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetExtractBusy(true, "正在读取压缩包...");
            var progress = new Progress<ExtractProgress>(p =>
            {
                extractProgress.Maximum = Math.Max(1, p.Total);
                extractProgress.Value = Math.Min(p.Completed, extractProgress.Maximum);
                extractStatus.Text = p.Current.Length == 0 ? "正在解压..." : "正在解压：" + p.Current;
            });

            try
            {
                await Task.Run(() => ExtractZip(archivePath, destination, overwriteFiles.Checked, progress));
                extractProgress.Value = extractProgress.Maximum;
                extractStatus.Text = "解压完成：" + destination;
                MessageBox.Show(this, "文件已解压完成。", "解压完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                extractStatus.Text = "解压失败";
                MessageBox.Show(this, ex.Message, "解压失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { SetExtractBusy(false, extractStatus.Text); }
        }

        private static void ExtractZip(string archivePath, string destination, bool overwrite, IProgress<ExtractProgress> progress)
        {
            Directory.CreateDirectory(destination);
            var destinationRoot = Path.GetFullPath(destination).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            using (var archive = ZipFile.OpenRead(archivePath))
            {
                var completed = 0;
                foreach (var entry in archive.Entries)
                {
                    var normalizedName = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                    var targetPath = Path.GetFullPath(Path.Combine(destinationRoot, normalizedName));
                    if (!targetPath.StartsWith(destinationRoot, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("压缩包包含不安全的路径，已停止解压：" + entry.FullName);

                    progress.Report(new ExtractProgress(completed, archive.Entries.Count, entry.FullName));
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(targetPath);
                    }
                    else
                    {
                        var parent = Path.GetDirectoryName(targetPath);
                        if (!Directory.Exists(parent)) Directory.CreateDirectory(parent);
                        if (File.Exists(targetPath) && !overwrite)
                            throw new IOException("文件已存在，请勾选“覆盖已存在的文件”后重试：\r\n" + targetPath);
                        using (var input = entry.Open())
                        using (var output = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
                            input.CopyTo(output);
                        File.SetLastWriteTime(targetPath, entry.LastWriteTime.LocalDateTime);
                    }
                    completed++;
                }
                progress.Report(new ExtractProgress(completed, archive.Entries.Count, string.Empty));
            }
        }

        private void SetCompressBusy(bool busy, string status)
        {
            compressButton.Enabled = !busy;
            compressProgress.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
            if (busy) compressProgress.MarqueeAnimationSpeed = 25;
            compressStatus.Text = status;
        }

        private void SetExtractBusy(bool busy, string status)
        {
            extractButton.Enabled = !busy;
            archiveInput.Enabled = !busy;
            extractOutput.Enabled = !busy;
            extractStatus.Text = status;
            if (busy) { extractProgress.Minimum = 0; extractProgress.Maximum = 1; extractProgress.Value = 0; }
        }

        private sealed class ExtractProgress
        {
            public int Completed { get; private set; }
            public int Total { get; private set; }
            public string Current { get; private set; }

            public ExtractProgress(int completed, int total, string current)
            {
                Completed = completed;
                Total = total;
                Current = current;
            }
        }
    }
}
