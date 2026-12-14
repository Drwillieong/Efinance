using TsukidenFinancePortal.Controls;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;

namespace TsukidenFinancePortal.Forms;

public class ResourceEditor : Form
{
    public ResourceEditor(ResourceService res, PortalOptions opt, AppResource resource)
    {
        Text = resource.AppId == 0 ? "Add resource" : "Edit resource";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Font = Theme.F(10);
        BackColor = Theme.Surface;

        var grid = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(14) };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        void Row(string label, Control control) { grid.Controls.Add(Theme.FieldLabel(label)); grid.Controls.Add(control); }

        var name = Theme.StyleInput(new TextBox { Text = resource.Name, Width = 420 });
        var description = Theme.StyleInput(new TextBox { Text = resource.Description ?? "", Width = 420, Multiline = true, Height = 60 });
        var type = Theme.StyleInput(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 });
        type.Items.AddRange(ResourceService.Types);
        type.SelectedItem = ResourceService.Types.Contains(resource.ResourceType) ? resource.ResourceType : "Link";
        var path = Theme.StyleInput(new TextBox { Text = resource.Path, Width = 320 });
        var browse = Theme.MakeButton("Browse...", false);
        var category = Theme.StyleInput(new TextBox { Text = resource.Category, Width = 420 });
        var imagePreview = new PictureBox { Size = new Size(72, 72), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Background };
        var chooseImage = Theme.MakeButton("Upload image...", false);
        var clearImage = Theme.MakeButton("Remove", false);
        var order = new NumericUpDown { Minimum = 0, Maximum = 9999, Value = Math.Clamp(resource.DisplayOrder, 0, 9999) };
        var active = new CheckBox { Text = "Visible to employees", Checked = resource.AppId == 0 || resource.IsActive, AutoSize = true };
        var save = Theme.MakeButton("Save");
        var cancel = Theme.MakeButton("Cancel", false); cancel.DialogResult = DialogResult.Cancel;
        string? stagedUpload = null, imagePath = resource.IconPath;
        bool includeApplicationFolder = false;

        void ShowImage(string? file)
        {
            imagePreview.Image?.Dispose();
            imagePreview.Image = null;
            if (File.Exists(file)) try { using var source = Image.FromFile(file!); imagePreview.Image = new Bitmap(source); } catch { }
        }
        ShowImage(imagePath);

        type.SelectedIndexChanged += (_, _) => { stagedUpload = null; path.Clear(); };
        path.TextChanged += (_, _) => { if (stagedUpload != null && path.Text != stagedUpload) stagedUpload = null; };
        browse.Click += (_, _) =>
        {
            if (type.Text == "Link") { Dialogs.Info(this, "Enter the web address in the URL or path field."); return; }
            if (type.Text == "Folder")
            {
                using var folderPicker = new FolderBrowserDialog();
                if (folderPicker.ShowDialog(this) == DialogResult.OK) path.Text = folderPicker.SelectedPath;
                return;
            }
            using var picker = new OpenFileDialog { Filter = type.Text == "DesktopApp" ? "Applications (*.exe)|*.exe" : "All files|*.*" };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            if (type.Text == "DesktopApp")
                includeApplicationFolder = Dialogs.Confirm(this, "Also copy the other files in this folder (such as DLLs and settings)? Choose Yes for most applications.", "Upload application", "Copy folder");
            path.Text = picker.FileName;
            stagedUpload = picker.FileName;
            if (name.Text.Length == 0) name.Text = Path.GetFileNameWithoutExtension(picker.FileName);
        };
        chooseImage.Click += (_, _) =>
        {
            using var picker = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif" };
            if (picker.ShowDialog(this) == DialogResult.OK) { imagePath = picker.FileName; ShowImage(imagePath); }
        };
        clearImage.Click += (_, _) => { imagePath = null; ShowImage(null); };

        save.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(path.Text)) { Dialogs.Warn(this, "Name and path are required."); return; }
            grid.Enabled = false;
            UseWaitCursor = true;
            string? storedPath = null, storedImage = null, error;
            var resourceType = type.Text;
            try
            {
                if (stagedUpload != null)
                    storedPath = await Task.Run(() => resourceType == "DesktopApp" ? UploadStore.Executable(opt, stagedUpload, includeApplicationFolder) : UploadStore.Document(opt, stagedUpload));
                if (imagePath != null && imagePath != resource.IconPath) storedImage = UploadStore.Picture(opt, imagePath);
                var updated = new AppResource
                {
                    AppId = resource.AppId,
                    CreatedAt = resource.CreatedAt,
                    FileExtension = resource.FileExtension,
                    Name = name.Text.Trim(),
                    Description = description.Text,
                    ResourceType = resourceType,
                    Path = storedPath ?? path.Text.Trim(),
                    Category = category.Text.Trim(),
                    IconPath = imagePath == null ? null : storedImage ?? resource.IconPath,
                    DisplayOrder = (int)order.Value,
                    IsActive = active.Checked
                };
                error = await res.SaveAsync(updated);
            }
            catch (Exception ex) { error = ex.InnerException?.Message ?? ex.Message; }

            grid.Enabled = true;
            UseWaitCursor = false;
            if (error == null) { DialogResult = DialogResult.OK; return; }
            try
            {
                if (storedPath != null)
                {
                    if (resourceType == "DesktopApp") Directory.Delete(Path.GetDirectoryName(storedPath)!, true);
                    else File.Delete(storedPath);
                }
                if (storedImage != null) File.Delete(storedImage);
            }
            catch (IOException) { }
            Dialogs.Warn(this, error, "Could not save resource");
        };

        FlowLayoutPanel Line(params Control[] controls)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.AddRange(controls);
            return row;
        }
        Row("Name", name);
        Row("Description", description);
        Row("Type", type);
        Row("URL or path", Line(path, browse));
        Row("Category", category);
        Row("Image", Line(imagePreview, chooseImage, clearImage));
        Row("Display order", order);
        Row("", active);
        Row("", Line(save, cancel));
        Controls.Add(grid);
        CancelButton = cancel;
    }
}

static class UploadStore
{
    static string StorageFolder(PortalOptions options, string name)
    {
        if (string.IsNullOrWhiteSpace(options.FileStorageRoot)) throw new InvalidOperationException("Set FileStorageRoot in appsettings.json first.");
        var folder = Path.GetFullPath(Path.Combine(options.FileStorageRoot, name));
        Directory.CreateDirectory(folder);
        return folder;
    }

    static void CheckSize(PortalOptions options, long bytes)
    {
        if (bytes > options.MaxUploadMB * 1024L * 1024) throw new InvalidOperationException($"Upload exceeds {options.MaxUploadMB} MB (see MaxUploadMB).");
    }

    public static string Executable(PortalOptions options, string exe, bool includeFolder)
    {
        if (!Path.GetExtension(exe).Equals(".exe", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Choose an .exe file.");
        var source = Path.GetDirectoryName(Path.GetFullPath(exe))!;
        if (includeFolder)
        {
            string[] tooBroad = [Path.GetPathRoot(source)!, Environment.GetFolderPath(Environment.SpecialFolder.Desktop), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")];
            if (tooBroad.Contains(source, StringComparer.OrdinalIgnoreCase)) throw new InvalidOperationException("Move the app into its own folder first, then upload it.");
        }
        var files = includeFolder ? Directory.GetFiles(source, "*", SearchOption.AllDirectories) : [Path.GetFullPath(exe)];
        CheckSize(options, files.Sum(file => new FileInfo(file).Length));
        var target = Path.Combine(StorageFolder(options, "Applications"), Guid.NewGuid().ToString("N"));
        foreach (var file in files)
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }
        return Path.Combine(target, Path.GetFileName(exe));
    }

    public static string Document(PortalOptions options, string file)
    {
        var extension = Path.GetExtension(file).ToLowerInvariant();
        if (!options.AllowedExtensions.Contains(extension)) throw new InvalidOperationException($"Extension '{extension}' is not allowed.");
        CheckSize(options, new FileInfo(file).Length);
        var destination = Path.Combine(StorageFolder(options, "Documents"), $"{Guid.NewGuid():N}{extension}");
        File.Copy(file, destination);
        return destination;
    }

    public static string Picture(PortalOptions options, string file)
    {
        CheckSize(options, new FileInfo(file).Length);
        using (Image.FromFile(file)) { }
        var destination = Path.Combine(StorageFolder(options, "Icons"), $"{Guid.NewGuid():N}{Path.GetExtension(file).ToLowerInvariant()}");
        File.Copy(file, destination);
        return destination;
    }
}
