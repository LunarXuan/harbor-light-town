<div align="center">

![Harbor Light Town](./docs/media/banner.jpg)

# Harbor Light Town (候时小镇)

**You wait for AI. The town waits for you.**

A cozy, offline pixel-art island builder designed for the 1–5 minute gaps while your AI coding agent is running.  
The instant **OpenAI Codex, Claude Code, Google Antigravity, or DeepSeek Harness** finishes a turn, the game **auto-pauses and collapses** so you can jump straight back to work — without ever losing a fish on the line or a half-finished puzzle.

[Website & Play Online (houshitown.com)](https://houshitown.com) · [简体中文 README](./README.md) · [Quick Start](#quick-start) · [Download Release](https://github.com/LunarXuan/harbor-light-town/releases)

</div>

https://github.com/user-attachments/assets/98844e5a-050d-4a50-8b7d-718b8ca65f6c

---

## Why Harbor Light Town?

Waiting 1–3 minutes on an AI coding agent leaves an awkward gap:
- **Staring at streaming logs** is tiring;
- **Picking up your phone** easily breaks flow while the agent sits idle on a permission prompt;
- **Regular games** can't be dropped mid-round the second your agent replies.

**Harbor Light Town** is built around zero-penalty interruptions: every activity pauses cleanly when you switch back to work, and resumes right where you left off.

| Fish in a floating window while waiting on Codex | Auto-pauses the moment AI finishes |
| :---: | :---: |
| ![Desktop Split View](./docs/media/01-desktop-split.png) | ![Auto Pause](./docs/media/02-auto-pause.png) |

---

## Highlights

- **Local Hooks for 4 AI Coding Tools (No API Keys)**:
  - **OpenAI Codex** (`hooks.json`: prompt submit, permission request, turn stop). By default, the first permission request per turn shows a silent six-second status hint. To pause instead, enable **Codex 请求权限时暂停** under **关联 AI** or **AI 设置**. Updates keep your choice. The game never approves requests for you.
  - **Claude Code** (`settings.json`: submit, approval, stop, and `StopFailure`)
  - **Google Antigravity** (`hooks.json`: model activity, idle stop, error/cancel)
  - **DeepSeek Harness (`dsh web`)** (`cordis.patch.yml` loading local `deepseek/harbor.mjs`)
  - **Privacy.** Hook events may contain prompts or replies. The game processes them in memory on your device and **never saves or uploads conversation text**. Only the tool name, status and session identifier reach the game window. Unlink at any time in **AI 设置**.
- **6 Pause-Safe Mini-Games**: Farming (crops keep maturing while you code), streetlamp circuits, untimed deliveries, fishing (fish never escape on pause), postcard puzzles (highlighted piece stays selected), and harbor tile-matching.
- **4 Seas & 12+ Islands**: Explore across four seas, rebuild bridges, shoot aurora postcards, customize tier-3 buildings, decorate streets, and flip through an illustrated town diary with before/after sliders.
- **Scenic Zoom Mode**: Zoom up to 300% to watch villagers stroll around town while still receiving AI reminders.
- **A Living Island That Rewards Curiosity (Without Demanding It)**: Look closely and you'll notice your actions leave logical, visible changes across the archipelago, along with quiet Easter eggs, clickable details, and time-passing touches. Don't feel like inspecting every corner? Nothing here gates your progress—playing casually just for the core loop and stories works just as well.

| Illustrated Letters & Town Diary | 12-Lot Sunset Scenic View |
| :---: | :---: |
| ![Town Diary](./docs/media/05-diary-letter.png) | ![Scenic Sunset](./docs/media/06-scenic-sunset.png) |

---

## Quick Start

### Option A: Windows Floating Window (~0.9 MB ZIP · Recommended)
1. Download the Windows x64 ZIP from [Releases](https://github.com/LunarXuan/harbor-light-town/releases) and extract the entire package into a private local folder.
2. Run `Harbor.exe` (Windows x64, .NET Framework 4.8, Microsoft Edge WebView2).
3. Click **「关联 AI」** (Link AI) on the top bar to connect local hooks, or click **「试提醒」** at the bottom to test a 10-second simulated reminder.

#### Updating the Windows app

**On 3.1.0, update manually once. You can go straight to the latest version.**

1. Export your save under **图鉴 → 迁移存档** and store it outside the app folder.
2. Download and extract the new Windows x64 ZIP from [Releases](https://github.com/LunarXuan/harbor-light-town/releases).
3. Quit the old app. Open the extracted folder containing `Harbor.exe` and copy all its contents into your existing app folder, replacing matching files. Keep the full path to `Harbor.exe` unchanged and reopen it under the same Windows account to keep your local progress and AI hooks.

Starting with 3.1.1-preview, only the main window automatically checks GitHub for public release information, at most once a day. Opening **关联 AI → 检查更新** runs an immediate check. To turn off automatic checks, clear **每天自动检查更新**. The first button reads **AI 设置** when a tool is linked.

The app downloads an update only when you select **下载并安装** (Download and install). Updates replace the bundled files. If you edited source/ or deepseek/, save your changes outside the game folder first. It verifies the version and the file digest provided by GitHub before installing in place and restarting. Gameplay and local AI notifications work offline. Update requests never send your saves or conversations.

> **Windows security**　`Harbor.exe` is unsigned and Windows SmartScreen may display a warning. A matching digest confirms that your download matches the file on GitHub. It does not verify the publisher’s identity.

### Option B: Play Online / Standalone Offline HTML (~691 KB · Windows / macOS / Linux)
1. Play instantly in your browser at **[houshitown.com/play.html](https://houshitown.com/play.html)**, or download the standalone HTML file from [houshitown.com](https://houshitown.com/#download) or [Releases](https://github.com/LunarXuan/harbor-light-town/releases).
2. Open it directly in any modern browser — no server or build step needed. Includes built-in 3/5-minute manual focus timers.

> **Returning web players**　Your browser keeps separate saves for HTTP, HTTPS and different hostnames. If you can still open the original page, export your save under **图鉴 → 迁移存档** in the original browser and import it on the [HTTPS game page](https://houshitown.com/play.html). If the old page redirects, keep your browser data and use a previous export if available.

> **Language Note**: The in-game UI is currently in Simplified Chinese, though the visual mechanics and desktop hook flow are straightforward to follow. If you'd like an English UI or a macOS menu-bar host, please open an issue or upvote!

## Configuration backups

When linking or unlinking a tool requires changing an existing configuration file, the game saves a complete copy before the change. It skips backups for new or unchanged files. The confirmation window shows the original path. Look in that folder for `<original filename>.HarborLight-<timestamp>.bak`, for example `hooks.json.HarborLight-20261229-153000-1234567.bak`.

Backups may contain existing API keys. Keep the folder private and never attach backups to public issues. **Backups stay on disk until you delete them, even after unlinking.** Reopen the tool and check its settings and notifications. Then use the filenames and timestamps to remove only your own unneeded backups. Keep the original configuration file.

## Building on Windows

See [source/Updater.cs](source/Updater.cs) for the version check, package verification and in-place installation code.

1. If building from a checkout, extract the matching Windows x64 ZIP and copy `Microsoft.Web.WebView2.Core.dll`, `Microsoft.Web.WebView2.WinForms.dll` and `WebView2Loader.dll` into the repository root alongside `source/`. Skip this step if building in the extracted package.
2. Quit the game. Open PowerShell in the folder containing `source/` and run `.\source\重新编译.ps1`. The script creates or replaces `Harbor.exe` in that folder.

---

## Community Links

[LINUX DO](https://linux.do/)
