# CleanBrowse — standalone ad-filtering browser

CleanBrowse is a free Windows desktop browser with network filtering built in. It uses Microsoft's WebView2 engine and combines a local hostname list with EasyList and EasyPrivacy network filter sources downloaded during the GitHub Actions build.

## Features
- Opens websites in its own desktop window; no browser extension required.
- Loads free EasyList + EasyPrivacy rules at build time and blocks matching ad/tracker hostnames.
- Shows a running blocked-request count and the number of loaded host rules.
- Lets you pause or resume blocking.
- Back, forward, reload, home, and address bar controls.
- Updated CleanBrowse shield logo is embedded as the EXE icon and used for the window/taskbar icon.

## Important limitation
This is substantially broader than the original starter blocklist, but it is not a full browser extension engine and cannot promise 0% ads. The app currently converts EasyList network rules into hostname blocks; it does not implement every cosmetic, scriptlet, exception, or advanced filter rule. Some websites serve ads from the same domains as normal content, and some sites may break when ad/tracker hosts are blocked.

## Build a Windows EXE using free GitHub Actions
1. Open the repository's **Actions** tab.
2. Select **Build CleanBrowse for Windows**.
3. Choose **Run workflow** and run it on `main`.
4. Open the completed workflow run.
5. Under **Artifacts**, download `CleanBrowse-Windows-x64` and extract the ZIP.
6. Run `CleanBrowse.exe`.

The workflow uses the standard GitHub-hosted runner. No Node.js or local compiler is required, and no paid service is used.

## WebView2 Runtime
The app bundles the .NET runtime but uses Microsoft's free Edge WebView2 Runtime for its embedded browser. Many Windows PCs already have it. If CleanBrowse says it is missing, install the **Evergreen Runtime** from Microsoft's official WebView2 page, then start CleanBrowse again.

## Edit the local block list
Edit `src/CleanBrowse/blocked-domains.txt`. Use one hostname per line. Lines beginning with `#` are comments. The build downloads fresh EasyList and EasyPrivacy files, so do not edit the generated `adblock-filters.txt`.

## Privacy notes
- The browser profile is stored locally under `%LOCALAPPDATA%\CleanBrowse\WebView2Profile`.
- No proxy, account system, paid API, or telemetry service is included.
- EasyList and EasyPrivacy are downloaded by the build workflow from their public filter-list endpoints.

## Official references
- [EasyList](https://easylist.to/)
- [Microsoft WebView2 documentation](https://learn.microsoft.com/microsoft-edge/webview2/)
- [Microsoft WebView2 Runtime downloads](https://developer.microsoft.com/microsoft-edge/webview2/)
