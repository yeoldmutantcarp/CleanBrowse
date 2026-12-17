using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace CleanBrowseSetup;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new SetupWindow());
    }
}

internal sealed class SetupWindow : Form
{
    private const string FirefoxInstallerUrl =
        "https://download.mozilla.org/?product=firefox-latest-ssl&os=win64&lang=en-US";

    private const string UBlockId = "uBlock0@raymondhill.net";
    private const string UBlockInstallUrl =
        "https://addons.mozilla.org/firefox/downloads/latest/uBlock0@raymondhill.net/latest.xpi";

    // These are current stock asset identifiers from uBlock Origin's assets.json.
    // The larger annoyance selection is intentionally broad and can make some sites
    // hide legitimate popups, widgets, cookie banners, or social embeds.
    private static readonly string[] FilterListIds =
    [
        "ublock-filters",
        "ublock-badware",
        "ublock-privacy",
        "ublock-unbreak",
        "ublock-quick-fixes",
        "easylist",
        "easyprivacy",
        "urlhaus-1",
        "plowe-0",
        "ublock-annoyances",
        "easylist-annoyances",
        "easylist-chat",
        "easylist-newsletters",
        "easylist-notifications",
        "fanboy-cookiemonster",
        "fanboy-social",
        "fanboy-ai-suggestions",
        "adguard-cookies",
        "adguard-social",
        "adguard-popup-overlays",
        "adguard-mobile-app-banners",
        "adguard-other-annoyances",
        "adguard-widgets"
    ];

    private readonly Label heading = new()
    {
        Text = "CleanBrowse",
        AutoSize = true,
        Font = new Font("Segoe UI", 24, FontStyle.Bold),
        ForeColor = Color.FromArgb(0, 226, 255),
        BackColor = Color.Transparent
    };

    private readonly Label subtitle = new()
    {
        Text = "Installing Firefox + full uBlock Origin filtering",
        AutoSize = true,
        Font = new Font("Segoe UI", 10),
        ForeColor = Color.FromArgb(210, 225, 245),
        BackColor = Color.Transparent
    };

    private readonly ProgressBar progress = new()
    {
        Dock = DockStyle.Top,
        Height = 18,
        Style = ProgressBarStyle.Continuous,
        Minimum = 0,
        Maximum = 100,
        Value = 0
    };

    private readonly TextBox log = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.FromArgb(10, 17, 36),
        ForeColor = Color.FromArgb(220, 235, 250),
        Font = new Font("Consolas", 9),
        WordWrap = true
    };

    private readonly Button closeButton = new()
    {
        Text = "Close",
        Width = 110,
        Height = 34,
        Enabled = false,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(24, 105, 150),
        ForeColor = Color.White,
        Anchor = AnchorStyles.Right | AnchorStyles.Bottom
    };

    public SetupWindow()
    {
        Text = "CleanBrowse Setup";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(690, 455);
        MinimumSize = new Size(690, 455);
        MaximumSize = new Size(690, 455);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(8, 15, 34);
        ForeColor = Color.White;
        ShowIcon = true;

        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        }
        catch
        {
            Icon = SystemIcons.Application;
        }

        var top = new Panel
        {
            Dock = DockStyle.Top,
            Height = 92,
            Padding = new Padding(22, 13, 20, 8),
            BackColor = Color.FromArgb(17, 29, 58)
        };
        top.Controls.Add(heading);
        subtitle.Location = new Point(25, 58);
        top.Controls.Add(subtitle);

        var progressPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(22, 8, 22, 8),
            BackColor = Color.FromArgb(17, 29, 58)
        };
        progressPanel.Controls.Add(progress);

        var bottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(17, 29, 58)
        };
        closeButton.Location = new Point(Width - 165, 10);
        closeButton.Click += (_, _) => Close();
        bottom.Controls.Add(closeButton);

        Controls.Add(log);
        Controls.Add(bottom);
        Controls.Add(progressPanel);
        Controls.Add(top);

        Shown += async (_, _) => await RunSetupAsync();
    }

    private void WriteLog(string message)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => WriteLog(message));
            return;
        }

        log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private void SetProgress(int value, string message)
    {
        progress.Value = Math.Clamp(value, progress.Minimum, progress.Maximum);
        subtitle.Text = message;
        WriteLog(message);
    }

    private async Task RunSetupAsync()
    {
        try
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10))
                throw new InvalidOperationException("CleanBrowse requires Windows 10 or newer.");

            SetProgress(5, "Checking for Firefox…");
            string? firefoxPath = FindFirefox();

            if (firefoxPath is null)
            {
                SetProgress(12, "Downloading Firefox from Mozilla…");
                string installerPath = Path.Combine(
                    Path.GetTempPath(),
                    "CleanBrowse-Firefox-Installer.exe");

                try
                {
                    using var handler = new HttpClientHandler
                    {
                        AutomaticDecompression = DecompressionMethods.All
                    };
                    using var http = new HttpClient(handler)
                    {
                        Timeout = TimeSpan.FromMinutes(10)
                    };
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("CleanBrowseSetup/1.0");

                    using var response = await http.GetAsync(
                        FirefoxInstallerUrl,
                        HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();

                    await using (var source = await response.Content.ReadAsStreamAsync())
                    await using (var destination = new FileStream(
                        installerPath,
                        FileMode.Create,
                        FileAccess.Write,
                        FileShare.None,
                        81920,
                        useAsync: true))
                    {
                        await source.CopyToAsync(destination);
                    }

                    SetProgress(55, "Installing Firefox…");
                    using var installProcess = Process.Start(new ProcessStartInfo
                    {
                        FileName = installerPath,
                        Arguments = "/S",
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetTempPath()
                    }) ?? throw new InvalidOperationException("The Mozilla installer could not be started.");

                    await installProcess.WaitForExitAsync();
                    if (installProcess.ExitCode != 0)
                        WriteLog($"Firefox installer returned exit code {installProcess.ExitCode}; checking whether installation completed.");

                    for (int attempt = 0; attempt < 15 && firefoxPath is null; attempt++)
                    {
                        await Task.Delay(1000);
                        firefoxPath = FindFirefox();
                    }
                }
                finally
                {
                    try { if (File.Exists(installerPath)) File.Delete(installerPath); } catch { }
                }
            }

            if (firefoxPath is null || !File.Exists(firefoxPath))
                throw new InvalidOperationException(
                    "Firefox was not found after installation. Install Firefox from https://www.firefox.com/ and run CleanBrowse Setup again.");

            SetProgress(68, "Configuring the official uBlock Origin extension…");
            string browserFolder = Path.GetDirectoryName(firefoxPath)!;
            string distributionFolder = Path.Combine(browserFolder, "distribution");
            Directory.CreateDirectory(distributionFolder);

            string policyPath = Path.Combine(distributionFolder, "policies.json");
            JsonObject root = LoadOrCreatePolicy(policyPath);
            JsonObject policies = GetOrCreateObject(root, "policies");

            JsonObject extensionSettings = GetOrCreateObject(policies, "ExtensionSettings");
            JsonObject uBlockInstallSettings = GetOrCreateObject(extensionSettings, UBlockId);
            uBlockInstallSettings["installation_mode"] = "force_installed";
            uBlockInstallSettings["install_url"] = UBlockInstallUrl;
            uBlockInstallSettings["default_area"] = "navbar";
            uBlockInstallSettings["private_browsing"] = true;

            // Firefox's 3rdparty policy exposes this object through the WebExtension
            // storage.managed API. uBlock Origin documents adminSettings/toOverwrite
            // as the supported way to preconfigure filter-list selections.
            JsonObject thirdParty = GetOrCreateObject(policies, "3rdparty");
            JsonObject managedExtensions = GetOrCreateObject(thirdParty, "Extensions");
            JsonObject managedUBlock = GetOrCreateObject(managedExtensions, UBlockId);

            string adminSettings = JsonSerializer.Serialize(new
            {
                toOverwrite = new
                {
                    filterLists = FilterListIds
                }
            });

            managedUBlock["adminSettings"] = adminSettings;

            if (File.Exists(policyPath))
            {
                string backupPath = policyPath + ".cleanbrowse-backup-" +
                    DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Copy(policyPath, backupPath, overwrite: false);
                WriteLog("Saved a backup of the previous Firefox policies file.");
            }

            File.WriteAllText(
                policyPath,
                root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            SetProgress(84, "Creating CleanBrowse shortcuts…");
            string cleanBrowseFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CleanBrowse");
            Directory.CreateDirectory(cleanBrowseFolder);

            string iconSource = Path.Combine(AppContext.BaseDirectory, "CleanBrowse.ico");
            string iconDestination = Path.Combine(cleanBrowseFolder, "CleanBrowse.ico");
            if (File.Exists(iconSource))
                File.Copy(iconSource, iconDestination, overwrite: true);
            else
                iconDestination = Application.ExecutablePath;

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string startMenu = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                "Programs",
                "CleanBrowse");

            CreateShortcut(
                Path.Combine(desktop, "CleanBrowse.lnk"),
                firefoxPath,
                iconDestination,
                "CleanBrowse — Firefox with uBlock Origin",
                "-new-window https://duckduckgo.com/");

            Directory.CreateDirectory(startMenu);
            CreateShortcut(
                Path.Combine(startMenu, "CleanBrowse.lnk"),
                firefoxPath,
                iconDestination,
                "CleanBrowse — Firefox with uBlock Origin",
                "-new-window https://duckduckgo.com/");

            SetProgress(94, "Opening CleanBrowse…");
            Process.Start(new ProcessStartInfo
            {
                FileName = firefoxPath,
                Arguments = "-new-window https://duckduckgo.com/",
                UseShellExecute = true
            });

            SetProgress(100, "Setup complete — uBlock Origin will finish installing on Firefox's first start.");
            WriteLog($"Firefox: {firefoxPath}");
            WriteLog($"Filter lists configured: {FilterListIds.Length}.");
            WriteLog("The extension and its filter lists update through their official maintainers.");
            WriteLog("Chrome has not been changed, and Firefox has not been made the Windows default browser.");

            closeButton.Enabled = true;
        }
        catch (Exception ex)
        {
            WriteLog("SETUP FAILED: " + ex.Message);
            subtitle.Text = "Setup did not finish. Read the message below.";
            MessageBox.Show(
                this,
                ex.Message + Environment.NewLine + Environment.NewLine +
                "No changes were made to Chrome. You can retry CleanBrowse Setup after fixing the issue.",
                "CleanBrowse Setup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            closeButton.Enabled = true;
        }
    }

    private static string? FindFirefox()
    {
        string[] candidates =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Mozilla Firefox", "firefox.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Mozilla Firefox", "firefox.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Mozilla Firefox", "firefox.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mozilla Firefox", "firefox.exe")
        ];

        foreach (string candidate in candidates)
            if (File.Exists(candidate))
                return candidate;

        string? fromRegistry =
            ReadAppPath(Registry.LocalMachine, RegistryView.Registry64) ??
            ReadAppPath(Registry.LocalMachine, RegistryView.Registry32) ??
            ReadAppPath(Registry.CurrentUser, RegistryView.Registry64) ??
            ReadAppPath(Registry.CurrentUser, RegistryView.Registry32);

        return !string.IsNullOrWhiteSpace(fromRegistry) && File.Exists(fromRegistry)
            ? fromRegistry
            : null;
    }

    private static string? ReadAppPath(RegistryKey hive, RegistryView view)
    {
        try
        {
            using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive == Registry.LocalMachine
                ? RegistryHive.LocalMachine
                : RegistryHive.CurrentUser, view);
            using RegistryKey? key = baseKey.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\firefox.exe");
            return key?.GetValue(null) as string;
        }
        catch
        {
            return null;
        }
    }

    private static JsonObject LoadOrCreatePolicy(string path)
    {
        if (!File.Exists(path))
            return new JsonObject();

        JsonNode? parsed = JsonNode.Parse(File.ReadAllText(path));
        if (parsed is not JsonObject root)
            throw new InvalidOperationException(
                "The existing Firefox policies.json is not a JSON object. It was left untouched.");

        return root;
    }

    private static JsonObject GetOrCreateObject(JsonObject parent, string key)
    {
        if (parent[key] is JsonObject existing)
            return existing;

        if (parent[key] is not null)
            throw new InvalidOperationException(
                $"The existing Firefox policy section '{key}' is not an object. It was left untouched.");

        var created = new JsonObject();
        parent[key] = created;
        return created;
    }

    private static void CreateShortcut(
        string shortcutPath,
        string targetPath,
        string iconPath,
        string description,
        string arguments)
    {
        Type shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("Windows Script Host is unavailable; shortcuts could not be created.");

        object shellObject = Activator.CreateInstance(shellType)
            ?? throw new InvalidOperationException("Windows could not create a shortcut helper.");

        try
        {
            dynamic shell = shellObject;
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = targetPath;
            shortcut.Arguments = arguments;
            shortcut.WorkingDirectory = Path.GetDirectoryName(targetPath);
            shortcut.IconLocation = iconPath + ",0";
            shortcut.Description = description;
            shortcut.Save();
        }
        finally
        {
            if (Marshal.IsComObject(shellObject))
                Marshal.FinalReleaseComObject(shellObject);
        }
    }
}
