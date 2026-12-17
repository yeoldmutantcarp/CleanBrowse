# CleanBrowse — free Windows ad-blocking browser setup

**Recommended edition: CleanBrowse Browser Edition.** It configures Mozilla Firefox with the official, full **uBlock Origin** extension. This uses a maintained ad-blocking engine instead of the old hostname-only filter code.

## What the Browser Edition sets up

- Mozilla Firefox, downloaded from Mozilla's official download service if it is not already installed.
- The official uBlock Origin extension, installed and updated through Mozilla Add-ons.
- uBlock Origin's full network and cosmetic filtering engine.
- A broad set of 23 uBlock filter-list selections: EasyList, EasyPrivacy, uBlock's default security/privacy and quick-fix lists, plus additional cookie, social-widget, popup, chat, newsletter, notification and annoyance filters.
- A CleanBrowse desktop shortcut using the CleanBrowse shield icon.

The expanded filter-list set is selected through uBlock Origin's supported managed-settings interface. The lists themselves update from their maintainers; CleanBrowse does not download or interpret adblock rules itself.

## Download and install

1. Open the repository's **Actions** tab.
2. Select **Build CleanBrowse Browser Edition**.
3. Open the latest successful run and download the **CleanBrowse-Browser-Windows-x64** artifact.
4. Extract the ZIP file.
5. Run CleanBrowseSetup.exe and approve the Windows administrator prompt.
6. Use the new **CleanBrowse** desktop shortcut. The first launch needs internet access so Firefox can install uBlock Origin and fetch its filter lists.

The build uses free GitHub-hosted Actions and .NET. No Node.js, subscription, paid filter service, proxy, or account is required.

## Important limits

No browser can honestly promise that literally every advertisement on every website will disappear. Some promotions are part of a site's own content or are delivered in ways a filter cannot reliably distinguish. The selected annoyance lists are deliberately broad and can also hide legitimate cookie dialogs, widgets, or popups. When that happens, use uBlock Origin's per-site control or adjust its filter lists.

CleanBrowse does not change Chrome, does not change your Windows default browser, and does not replace your existing Firefox profile. Use the CleanBrowse desktop shortcut to open Firefox with the configured blocker.

## Legacy Windows edition

The earlier WebView2-based CleanBrowse EXE is still in src/CleanBrowse/ and can still be built with **Build CleanBrowse for Windows**. It only approximates filter rules as hostname blocks, so it is **not** the recommended edition for strong ad blocking.

## Source and official references

- [uBlock Origin on Firefox Add-ons](https://addons.mozilla.org/firefox/addon/ublock-origin/)
- [uBlock Origin source code and license](https://github.com/gorhill/uBlock)
- [uBlock Origin filter-list configuration](https://github.com/gorhill/uBlock/wiki/Deploying-uBlock-Origin)
- [Mozilla Firefox downloads](https://www.firefox.com/download/all/desktop-release/)
- [Mozilla Firefox enterprise policy reference](https://mozilla.github.io/enterprise-admin-reference/)

The setup application configures Firefox to install the official extension from Mozilla Add-ons and does not bundle a modified copy of uBlock Origin.
