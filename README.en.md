<p align="center">
  <img src="marque/v2/docdot-banniere.svg" width="720" alt="DocDot logo">
</p>

<p align="center"><a href="README.md">Français</a> · <strong>English</strong></p>

<h3 align="center">A color dot on your Windows folders, so you can spot what matters right away.</h3>

<p align="center">
  <a href="https://github.com/Falk-alt/Doc-dot/actions/workflows/construire.yml"><img src="https://github.com/Falk-alt/Doc-dot/actions/workflows/construire.yml/badge.svg" alt="Windows build"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-7976FF" alt="MIT"></a>
  <img src="https://img.shields.io/badge/Windows-11-151515" alt="Windows 11">
</p>

<p align="center">
  <a href="https://falk-alt.github.io/Doc-dot/"><strong>Try the demo</strong></a> ·
  <a href="#install">How to install it</a> ·
  <a href="#what-its-for">What it's for</a> ·
  <a href="../../issues">A question or a bug</a>
</p>

<p align="center">
  <img src="presentation/apercu-en.webp" width="720" alt="Animation: a client folder opens and shows its files, its size and its color dot">
</p>

<p align="center"><em>Demo animation. In File Explorer, DocDot changes the folder's icon, as below.<br><a href="https://falk-alt.github.io/Doc-dot/">The online demo</a> lets you try DocDot without installing it.</em></p>

<p align="center">
  <img src="presentation/images/Rouge-jaune.png" width="96" alt="Yellow folder with a red dot">
  <img src="presentation/images/Orange-jaune.png" width="96" alt="Yellow folder with a orange dot">
  <img src="presentation/images/Jaune-jaune.png" width="96" alt="Yellow folder with a yellow dot">
  <img src="presentation/images/Vert-jaune.png" width="96" alt="Yellow folder with a green dot">
  <img src="presentation/images/Bleu-jaune.png" width="96" alt="Yellow folder with a blue dot">
  <img src="presentation/images/Violet-jaune.png" width="96" alt="Yellow folder with a purple dot">
  <img src="presentation/images/Gris-jaune.png" width="96" alt="Yellow folder with a gray dot">
</p>

<p align="center">
  <img src="presentation/images/Rouge-colore.png" width="96" alt="Folder colored red all over">
  <img src="presentation/images/Orange-colore.png" width="96" alt="Folder colored orange all over">
  <img src="presentation/images/Jaune-colore.png" width="96" alt="Folder colored yellow all over">
  <img src="presentation/images/Vert-colore.png" width="96" alt="Folder colored green all over">
  <img src="presentation/images/Bleu-colore.png" width="96" alt="Folder colored blue all over">
  <img src="presentation/images/Violet-colore.png" width="96" alt="Folder colored purple all over">
  <img src="presentation/images/Gris-colore.png" width="96" alt="Folder colored gray all over">
</p>

<p align="center"><em>Seven colors, as a dot or on the whole folder, chosen folder by folder.</em></p>

Windows has no color tags for folders. DocDot adds them to File Explorer, with no new window to learn: right-click, pick a color, done.

**Free, open source, no ads. Nothing is sent over the Internet.**

## What it's for

When every folder is yellow, you have to read each name to find the right one. With a color, you see it at a glance.

An example, for someone who handles many client folders:

| Dot | Example |
|---|---|
| 🔴 Red | Urgent client, handle today |
| 🟠 Orange | Waiting for an answer |
| 🔵 Blue | In progress |
| 🟢 Green | Delivered, done |

You decide what each color means. There are seven (red, orange, yellow, green, blue, purple, gray), plus “Other color…” to pick your own.

## What DocDot shows

- **The dot** in the color you chose. If you prefer, “Dot or colored folder” colors the whole folder you clicked, and only that one.
- **A preview** of the latest visual file: image, video, PDF, PSD, AI… if Windows can make a thumbnail of it.
- **The size** of the folder, subfolders included. You can read it from large icons up.

The preview and size update on their own. “Remove dot” brings back the original icon.

## Install

Current version: **6.5 beta**, for Windows 11, no administrator rights needed. Menus are in French or English, following your Windows language.

> [!IMPORTANT]
> DocDot isn't code-signed yet, so Windows is wary of the downloaded file. Steps 2 and 3 are required. If Windows still blocks it, don't turn off any protection: [report it here](../../issues).

1. [Download the zip](https://github.com/Falk-alt/Doc-dot/archive/refs/heads/main.zip), without opening it.
2. Right-click the zip > **Properties**.
3. At the bottom of the General tab, tick **Unblock**, then **OK**.
4. Right-click the zip > **Extract All** > **Extract**.
5. In the `app` folder, double-click **Installer DocDot**. When the window says “DocDot is installed”, press any key.

Then: right-click a folder > **Show more options** > **DocDot** > pick a color.

**Uninstall:** double-click `app\Desinstaller.cmd`.

<details>
<summary><strong>What the installer changes on your PC</strong></summary>

<br>

For your Windows account only:

- a “DocDot” entry in the right-click menu of folders;
- a small app that starts with Windows and keeps previews and sizes up to date;
- a `%LOCALAPPDATA%\DocDot` folder;
- a hidden `desktop.ini` file in each colored folder.

Details and limits: [app/LISEZ-MOI.txt](app/LISEZ-MOI.txt). If something goes wrong, the log is in `%LOCALAPPDATA%\DocDot\journal.txt`.

</details>

> [!WARNING]
> **The 7.0 beta (`DocDot.exe`, on the [Releases](../../releases) page) isn't code-signed yet.**
> - Windows usually shows “Windows protected your PC”: click **More info**, then **Run anyway**.
> - If **Smart App Control** is on, Windows blocks it and allows no exception for a single file. Don't turn it off for DocDot: wait for the signed version.
> - On a company-managed PC, “Run anyway” may not be allowed.

<details>
<summary><strong>Version 7.0, in the works</strong></summary>

<br>

A single `DocDot.exe` file, with no PowerShell or VBScript. The background app uses 43 MB of memory, against 108 MB for the current version, on the same test machine.

It is built and tested on Windows by GitHub, and available as a pre-release on the [Releases](../../releases) page.

</details>

## How it was built

DocDot was born on January 1, 2027. Each version was tried on a real PC or on Windows by GitHub, fixed, then replaced by the next one.

| Version | What it brought |
|---|---|
| 6.1 | Dot, preview and size, updated without pressing F5 |
| 6.2 | Bigger content, visible white logos |
| 6.3 | Icons and logos placed straight on the folder |
| 6.4 | Windows 11 folder tones, new logos |
| 6.5 | English, a page to try it, style chosen folder by folder |
| 7.0 (pre-release) | A single `.exe` file, less memory |

[Builds](https://github.com/Falk-alt/Doc-dot/actions) · [Detailed history, in French](CHANGELOG.md) · [7.0 pre-release](../../releases) · [Every change](../../commits/main)

## What's next

- Code signing, to install without extra steps ([current status, in French](docs/signature.md)).
- A signed version 7.0, lighter on memory.
- Size on files, not just on folders.
- Choosing a folder's cover image.

An idea, a bug? [Open an issue](../../issues). Your message will be public there.

<details>
<summary><strong>For developers: what's in the repository</strong></summary>

<br>

| Folder | Role |
|---|---|
| `app/` | The program and its installer |
| `app/moteur/` | C# engine (`DocDot.cs`), 7.0 program (`Programme.cs`), Inter font |
| `marque/v2/` | Current logo |
| `presentation/` | Animated page with a demo to try (`index.html`, open it in a browser) and its images |
| `tests/` | Engine tests (Linux, mono) and full `.exe` test (`windows.ps1`, GitHub) |

Changes in each version, in French: [CHANGELOG.md](CHANGELOG.md).

A click is applied in 0.13 to 0.23 s, measured on January 1, 2027 on a Windows 11 PC.

</details>

## Credits and license

Idea and logo: **Falkland**. Code developed with the help of [Claude](https://claude.ai), an AI.

Code and logos under the [MIT](LICENSE) license: use, change and share them, keeping the notice “Copyright (c) 2027 Falkland”. The name “DocDot” stays reserved ([details, in French](marque/LICENCE.md)). Inter font under the [SIL OFL](app/moteur/Inter-LICENCE.txt) license.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

**Not active yet:** the application hasn't been sent and DocDot is not signed. Author, reviewer and approver: [Falk-alt](https://github.com/Falk-alt). DocDot sends nothing over the network. [Full policy](CODE_SIGNING_POLICY.md).
