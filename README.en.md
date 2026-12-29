<div align="center">

![Harbor Light Town](./docs/media/banner.jpg)

# Harbor Light Town (候时小镇)

**You wait for AI. The town waits for you.**

A cozy, offline pixel-art island builder designed for the 1–5 minute gaps while your AI coding agent is running.  
The instant **OpenAI Codex, Claude Code, Google Antigravity, or DeepSeek Harness** finishes or requests approval, the game **auto-pauses and collapses** so you can jump straight back to work — without ever losing a fish on the line or a half-finished puzzle.

[Website & Play Online (houshitown.com)](https://houshitown.com) · [简体中文 README](./README.md) · [Quick Start](#quick-start) · [Download Release](https://github.com/LunarXuan/harbor-light-town/releases/latest)

</div>

<!-- When editing on GitHub Web, drag and drop web-upload-only/readme-video-720p-silent-8.39MB.mp4 below this line -->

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
  - **OpenAI Codex** (`hooks.json`: prompt submit, permission request, turn stop — never auto-approves on your behalf)
  - **Claude Code** (`settings.json`: submit, approval, stop, and `StopFailure`)
  - **Google Antigravity** (`hooks.json`: model activity, idle stop, error/cancel)
  - **DeepSeek Harness (`dsh web`)** (`cordis.patch.yml` loading local `deepseek/harbor.mjs`)
  - *Privacy-first*: 100% offline and local. Hooks inspect event types in memory only — **no prompts or replies are ever saved**, no telemetry, automatic `.bak` backups before editing configs, and one-click unlink anytime.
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
1. Download `候时小镇-街角留影-试玩版-Windows-x64.zip` from [Releases](https://github.com/LunarXuan/harbor-light-town/releases/latest) and extract it.
2. Run `Harbor.exe` (Windows x64, .NET Framework 4.8, Microsoft Edge WebView2).
3. Click **「关联 AI」** (Link AI) on the top bar to connect local hooks, or click **「试提醒」** at the bottom to test a 10-second simulated reminder.
   *(Note: `Harbor.exe` is unsigned, so Windows SmartScreen may warn on first run. Full C# host source, HTML source, and `source/重新编译.ps1` are included for inspection and local builds.)*

### Option B: Play Online / Standalone Offline HTML (~690 KB · Windows / macOS / Linux)
1. Play instantly in your browser at **[houshitown.com/play.html](https://houshitown.com/play.html)**, or download `候时小镇-街角留影-试玩版.html` from [houshitown.com](https://houshitown.com/#download) / [Releases](https://github.com/LunarXuan/harbor-light-town/releases/latest).
2. Open it directly in any modern browser — no server or build step needed. Includes built-in 3/5-minute manual focus timers.

> **Language Note**: The in-game UI is currently in Simplified Chinese, though the visual mechanics and desktop hook flow are straightforward to follow. If you'd like an English UI or a macOS menu-bar host, please open an issue or upvote!
