using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;

namespace CleanBrowse;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new BrowserWindow());
    }
}

internal sealed class BrowserWindow : Form
{
    private readonly WebView2 browser = new() { Dock = DockStyle.Fill };
    private readonly TextBox address = new() { Dock = DockStyle.Fill };
    private readonly Label status = new() { AutoSize = true, Padding = new Padding(8) };
    private readonly Label count = new() { AutoSize = true, Padding = new Padding(8) };
    private readonly HashSet<string> blocked = new(StringComparer.OrdinalIgnoreCase);
    private int blockedCount;
    private bool enabled = true;

    public BrowserWindow()
    {
        Text = "CleanBrowse — Ad-filtering Browser";
        Width = 1280;
        Height = 820;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(15, 18, 28);
        ForeColor = Color.White;
        ShowIcon = true;
        try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application; }
        catch { Icon = SystemIcons.Application; }

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false, Padding = new Padding(8), BackColor = Color.FromArgb(24, 29, 43) };
        Button Make(string label, Action action)
        {
            var b = new Button { Text = label, AutoSize = true, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(38, 48, 68), ForeColor = Color.White, Margin = new Padding(3) };
            b.Click += (_, _) => action();
            return b;
        }
        bar.Controls.Add(Make("←", () => { if (browser.CoreWebView2?.CanGoBack == true) browser.CoreWebView2.GoBack(); }));
        bar.Controls.Add(Make("→", () => { if (browser.CoreWebView2?.CanGoForward == true) browser.CoreWebView2.GoForward(); }));
        bar.Controls.Add(Make("⟳", () => browser.CoreWebView2?.Reload()));
        bar.Controls.Add(Make("Home", () => Go("https://duckduckgo.com/")));
        address.Width = 700;
        address.Text = "https://duckduckgo.com/";
        address.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { Go(address.Text); e.SuppressKeyPress = true; } };
        bar.Controls.Add(address);
        bar.Controls.Add(Make("Go", () => Go(address.Text)));
        bar.Controls.Add(Make("Blocking ON/OFF", () => { enabled = !enabled; status.Text = enabled ? "Blocking enabled" : "Blocking paused"; }));
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, BackColor = Color.FromArgb(24, 29, 43) };
        footer.Controls.Add(status);
        footer.Controls.Add(count);
        Controls.Add(browser);
        Controls.Add(bar);
        Controls.Add(footer);
        LoadDomains();
        Shown += async (_, _) => await StartBrowser();
    }

    private void LoadDomains()
    {
        LoadDomainFile(Path.Combine(AppContext.BaseDirectory, "blocked-domains.txt"), false);
        // EasyList and EasyPrivacy are downloaded by the free GitHub Actions build.
        // Convert their network rules into a fast hostname deny-list for WebView2.
        LoadDomainFile(Path.Combine(AppContext.BaseDirectory, "adblock-filters.txt"), true);
    }

    private void LoadDomainFile(string path, bool parseFilterSyntax)
    {
        if (!File.Exists(path)) return;
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith('!') || line.StartsWith("@@")) continue;
            if (parseFilterSyntax)
            {
                if (!line.StartsWith("||", StringComparison.Ordinal)) continue;
                var tail = line[2..];
                var end = tail.IndexOfAny(new[] { '/', '^', '$', '?', '*' });
                var host = (end >= 0 ? tail[..end] : tail).Trim('.');
                if (host.Contains('.') && Regex.IsMatch(host, @"^[a-zA-Z0-9.-]+$")) blocked.Add(host);
            }
            else
            {
                var host = line.TrimStart('.');
                if (host.Length > 0 && !host.StartsWith('#')) blocked.Add(host);
            }
        }
    }

    private async Task StartBrowser()
    {
        try
        {
            var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CleanBrowse", "WebView2Profile");
            Directory.CreateDirectory(profile);
            var env = await CoreWebView2Environment.CreateAsync(null, profile);
            await browser.EnsureCoreWebView2Async(env);
            var core = browser.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = false;
            core.WebResourceRequested += (_, e) =>
            {
                if (!enabled || !Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri) || !IsBlocked(uri)) return;
                try { e.Response = core.Environment.CreateWebResourceResponse(null, 204, "Blocked by CleanBrowse", ""); } catch { }
                Interlocked.Increment(ref blockedCount);
                BeginInvoke(() => count.Text = $"Blocked: {Volatile.Read(ref blockedCount)}");
            };
            core.NavigationStarting += (_, e) =>
            {
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && enabled && IsBlocked(uri))
                {
                    e.Cancel = true;
                    Interlocked.Increment(ref blockedCount);
                    count.Text = $"Blocked: {Volatile.Read(ref blockedCount)}";
                }
                else address.Text = e.Uri;
            };
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && (uri.Scheme == "https" || uri.Scheme == "http") && (!enabled || !IsBlocked(uri))) core.Navigate(uri.AbsoluteUri);
            };
            Go(address.Text);
            status.Text = $"Ready • {blocked.Count:N0} ad/tracker host rules loaded";
        }
        catch (Exception ex)
        {
            status.Text = "WebView2 Runtime is required";
            MessageBox.Show("Install the free Microsoft Edge WebView2 Evergreen Runtime, then reopen CleanBrowse.\n\n" + ex.Message, "CleanBrowse", MessageBoxButtons.OK, MessageBoxIcon.Information);
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true }); } catch { }
        }
    }

    private bool IsBlocked(Uri uri)
    {
        var host = uri.Host.TrimEnd('.');
        if (blocked.Any(domain => host.Equals(domain, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase))) return true;
        var path = uri.AbsolutePath.ToLowerInvariant();
        var majorHost = host == "google.com" || host.EndsWith(".google.com") || host == "youtube.com" || host.EndsWith(".youtube.com");
        return majorHost && (path.StartsWith("/pagead/") || path.Contains("/api/stats/ads") || path.Contains("/ptracking"));
    }

    private void Go(string input)
    {
        input = input.Trim();
        if (input.Length == 0) return;
        if (!input.Contains("://") && !input.Contains(' ')) input = "https://" + input;
        else if (input.Contains(' ') && !input.Contains("://")) input = "https://duckduckgo.com/?q=" + Uri.EscapeDataString(input);
        if (Uri.TryCreate(input, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https"))
        {
            address.Text = uri.AbsoluteUri;
            if (browser.CoreWebView2 != null) browser.CoreWebView2.Navigate(uri.AbsoluteUri);
        }
        else status.Text = "Enter a valid http:// or https:// address";
    }
}