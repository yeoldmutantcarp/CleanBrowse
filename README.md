# CleanBrowse — standalone ad-filtering browser

CleanBrowse is a small Windows desktop browser. Paste a website address into the top bar and open it inside the app. It uses Microsoft's WebView2 browser engine and blocks requests to hostnames listed in `src/CleanBrowse/blocked-domains.txt`, plus a few known ad paths on Google and YouTube hosts.

## Features
- Opens websites in its own desktop window; no browser extension required.
- Filters requests to listed advertising and tracking domains.
- Shows a running blocked-request count.
- Lets you pause or resume blocking.
- Includes back, forward, reload, home, and address bar controls.

## Important limitation
No browser filter can honestly guarantee 0% ads on every website. Some websites serve ads from the same domains as normal content, change ad delivery systems frequently, or use first-party placements that a domain list cannot reliably distinguish. This is a starter blocker, not a guarantee that every advertisement disappears. Blocking tracking domains can also affect analytics, sign-in widgets, or embedded features.

## Build a Windows EXE using free GitHub Actions
The included GitHub Actions workflow builds the app on a hosted Windows runner. You do not need Node.js or a compiler installed on your PC.

1. Open the repository's **Actions** tab.
2. Select **Build CleanBrowse for Windows**.
3. Choose **Run workflow** and run it on `main`.
4. Open the completed workflow run.
5. Under **Artifacts**, download `CleanBrowse-Windows-x64` and extract the ZIP.
6. Run `CleanBrowse.exe`.

The workflow uses the standard GitHub-hosted runner. Do not select a paid larger runner.

## WebView2 Runtime
The app bundles the .NET runtime, but uses Microsoft's free Edge WebView2 Runtime for its embedded browser. Many Windows PCs already have it. If CleanBrowse says it is missing, install the **Evergreen Runtime** from Microsoft's official WebView2 page, then start CleanBrowse again.

## Edit the block list
Edit `src/CleanBrowse/blocked-domains.txt`. Use one hostname per line, such as `ads.example.com`. Lines beginning with `#` are comments. A hostname blocks that domain and its subdomains. Re-run the workflow after changing the list.

## Privacy notes
- The browser profile is stored locally under `%LOCALAPPDATA%\CleanBrowse\WebView2Profile`.
- The project does not include a remote proxy, account system, paid API, or telemetry service.

## Official references
- [Microsoft WebView2 documentation](https://learn.microsoft.com/microsoft-edge/webview2/)
- [Microsoft WebView2 Runtime downloads](https://developer.microsoft.com/microsoft-edge/webview2/)
- [GitHub Actions billing and usage](https://docs.github.com/en/actions/concepts/billing-and-usage)
