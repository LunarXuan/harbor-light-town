<div align="center">

![候时小镇 · 街角留影](./docs/media/banner.jpg)

# 候时小镇 · 街角留影（Harbor Light Town）

**把等 AI 干活的几分钟，交给一座小岛。**

一款专为「等 AI 编程助手跑任务的那几分钟」做的离线像素风海岛建设小游戏。  
**联动你电脑上的 AI 助手后，任务一完成，小镇就会自动暂停并收起，让你放心切回工作窗口；切回来时，刚才那一竿鱼、那块拼图还在原地等你。**

[官网在线试玩 & 国内高速下载（houshitown.com）](https://houshitown.com) · [English README](./README.en.md) · [快速开始](#快速开始) · [GitHub Releases](https://github.com/LunarXuan/harbor-light-town/releases)

</div>

https://github.com/user-attachments/assets/98844e5a-050d-4a50-8b7d-718b8ca65f6c

---

## 为什么做这个小游戏？

把任务交给 AI 编程助手后，往往要等上一两分钟。这段碎片时间其实很尴尬：

- **干盯着终端输出**，眼睛累、心也浮躁；
- **掏出手机刷短视频**，一刷入迷，等抬头时 AI 早就跑完卡在审批弹窗里了；
- **开一局普通游戏**，AI 一回复，手头那局却没法立刻停下来。

《候时小镇》就是为这几分钟设计的：**所有玩法都天然支持随时打断，绝不因为你突然切回写代码而惩罚你。**

| 写代码等 AI 干活时，悬浮窗钓一会儿鱼 | 联动 AI 助手，任务完成自动暂停收起 |
| :---: | :---: |
| ![桌面分屏实机](./docs/media/01-desktop-split.png) | ![AI回复自动暂停](./docs/media/02-auto-pause.png) |

---

## 核心特性

### 1. 本机直连 4 款主流 AI 编程工具（无需 API Key）

在 Windows 悬浮窗版中点击顶栏 **「关联 AI」**，即可基于各工具官方本机钩子（Hooks / 插件）接收状态提醒：

- **OpenAI Codex**：通过本机 `hooks.json` 接收提交、权限请求（`PermissionRequest`）与本轮停止信号。默认每轮只在首次请求时无声提示 6 秒，不会暂停游戏。要逐次暂停，可在「关联 AI」或「AI 设置」中开启「Codex 请求权限时暂停」。升级会保留你手动选过的设置。小镇不会替你审批。
- **Claude Code**：通过本机 `settings.json` 接收提交、审批、停止与 `StopFailure` 错误提醒
- **Google Antigravity**：通过本机 `hooks.json` 接收模型调用、空闲停止、异常与取消状态
- **DeepSeek Harness (`dsh web`)**：通过本机 `cordis.patch.yml` 自动加载随包附带的 `deepseek/harbor.mjs`

> **AI 联动与隐私**　小镇无需 API 密钥。工具发来的事件可能包含提示词或回复，接收器只在本机内存中处理，**不保存或上传对话正文**。传给游戏窗口的只有工具名、状态和会话标识。可随时在「AI 设置」中解除关联。

**配置备份与清理**

关联或解除时，小镇会在修改已有配置前完整备份原文件。首次创建文件或配置没有变化时不生成备份。授权窗口会显示原文件路径，备份就在同一目录，命名为 `原文件名.HarborLight-时间戳.bak`，例如 `hooks.json.HarborLight-20261229-153000-1234567.bak`。

备份可能含有原配置中的密钥。请放在个人受控目录，不要上传到公开 Issue。**小镇不会自动清理备份，解除关联后也会保留。** 重新打开工具，确认设置和提醒状态符合预期，再按文件名和日期手动删除自己不再需要的备份。保留原配置文件。

### 2. 随时可停、绝不催人的海岛慢节奏玩法

- **6 种随时能停的轻量小玩法**：
  - **种植**：播下小麦，切回去写代码也照常成熟，十秒就能收一茬；
  - **点灯**：旋转电路给整条街的小屋通电；
  - **配送**：沿街送货不限时，按最短步数送达还能多拿金币；
  - **钓鱼**：切走工作不会脱钩，回来接着拉线；
  - **拼图**：收藏群岛明信片，暂停回来时刚选中的那块依然亮着；
  - **码头理货**：轻度消除装船，攒木头和金币。
- **4 片海域 · 12 座以上可探索岛屿**：初晴海域（1~3 岛）→ 季风海域（修归帆桥、换早市棚布）→ 极光海域（望远镜拍极光寄明信片）→ 星落海域（建展馆或中央灯塔），第 13 岛起仍可自由建设。
- **「街角留影」与候时日记**：9 位街坊会在岛上出门散步，27 封故事回信会自动拍下当天的街景收入日记；你也可以手动「留下这一刻」（最多 30 张），用「今昔对照」滑杆看一座空岛一步步亮起灯火。
- **赏景模式 & 建筑改造**：点击「赏景」可放大到 100%–300% 细看小岛夜景与街坊动静（放大时仍正常接收 AI 提醒）；三级房屋支持外观改造，街道可自由摆放花箱与路灯。
- **用心看处处有回响，随手玩也毫无负担**：你在岛上帮过的忙、修好的设施、寄回的照片都会留下合乎逻辑的前后变化，地图里也藏了不少可点击的小彩蛋、细微互动与随时间悄悄流转的景致；但这些设计都不绑架数值或进度——即便不去细究，只是等 AI 时随手玩玩、推推剧情，一样能轻松享受完整乐趣。

| 谷婆婆的回信与候时日记 | 赏景模式：12 块地晚霞全景 |
| :---: | :---: |
| ![候时日记](./docs/media/05-diary-letter.png) | ![赏景模式](./docs/media/06-scenic-sunset.png) |

<div align="center">
  <img src="./docs/media/08-villager-walk.gif" alt="街坊出门散步动图" width="360" />
  <br />
  <sub>3.1「街角留影」：街坊会在岛上沿着小路出门散步</sub>
</div>

---

## 快速开始

Windows 悬浮窗版和下载后的单文件网页版都可以离线游玩，无需安装开发环境。Windows 版的本机 AI 提醒也可离线工作，检查和下载更新时会连接 GitHub。

### 方式 A：Windows 悬浮窗版（推荐 · 约 0.9 MB）
适合希望自动联动 AI 工具、在代码窗口旁挂一个轻量悬浮窗的玩家：
1. 前往 **[官网直连下载（houshitown.com）](https://houshitown.com/#download)** 或 [GitHub Releases](https://github.com/LunarXuan/harbor-light-town/releases) 下载 Windows x64 试玩包（ZIP），完整解压到个人的本地目录。
2. 双击运行 `Harbor.exe`（需 Windows x64 + .NET Framework 4.8 + 系统自带的 Microsoft Edge WebView2）。
3. 点击顶栏 **「关联 AI」** 按引导绑定本机工具；想先看效果，也可以直接点底部 **「试提醒」** 跑一次 10 秒模拟任务。

#### 更新 Windows 悬浮窗版

**3.1.0 用户需要手动更新一次，可以直接安装最新版。**

1. 在「图鉴 → 迁移存档」导出备份，存到程序目录以外。
2. 从[官网](https://houshitown.com/#download)或 [GitHub Releases](https://github.com/LunarXuan/harbor-light-town/releases) 下载新版 Windows x64 ZIP，完整解压。
3. 退出旧版。打开解压后含 `Harbor.exe` 的文件夹，把里面的文件和子文件夹全部复制到原程序目录，替换同名文件。保持 `Harbor.exe` 的完整路径不变，用同一 Windows 用户重新打开，即可沿用本地存档和 AI 关联。

从 3.1.1-preview 起，只有主窗口会向 GitHub 自动查询公开版本信息，每天最多一次。打开「关联 AI → 检查更新」会立即检查一次。若要关闭自动检查，取消勾选「每天自动检查更新」。已关联工具时，顶栏入口显示「AI 设置」。

只有点击「下载并安装」后，程序才会下载更新包。更新会替换随包文件。改过 source/ 或 deepseek/ 的玩家，请先把自己的修改另存到程序目录外。它会核对 GitHub 提供的文件摘要和版本，校验通过后在原目录安装并重启。更新过程不会上传存档或对话。

> **Windows 安全提示**　`Harbor.exe` 尚未签名，首次运行时 Windows SmartScreen 可能会提示。文件摘要可核对下载内容是否与 GitHub 上的文件一致，不能证明发布者身份。

### 方式 B：在线试玩 / 单文件离线网页版（约 691 KB · 跨平台）
适合 macOS / Linux 用户，或只想先点开逛逛海岛的朋友：
1. 直接打开 **[houshitown.com/play.html](https://houshitown.com/play.html)** 免下载立即试玩；
2. 或下载单文件离线版（HTML），双击用浏览器打开，内置 3 分钟 / 5 分钟手动倒计时与 10 秒模拟提醒，不关联 AI 也能体验完整游戏内容。

> **在官网玩过旧版？** 浏览器会分别保存 HTTP、HTTPS 以及不同域名下的进度。如果原页面仍能打开，先在原浏览器的「图鉴 → 迁移存档」中导出，再到 [HTTPS 试玩页](https://houshitown.com/play.html) 导入。若旧地址已跳转，请保留浏览器数据，优先使用此前导出的备份。

---

## 仓库目录与本机编译

```text
.
├── source/
│   ├── Harbor.cs           # Windows 悬浮窗与 WebView2 宿主
│   ├── Connect.cs          # 4 款 AI 工具本机配置读写与自动备份
│   ├── Signals.cs          # 本地事件监听与状态派发
│   ├── CodexReview.cs      # Codex hooks/list 授权状态检查
│   ├── Consent.cs          # 关联确认对话框
│   ├── Updater.cs         # 检查版本、校验更新包与原地安装
│   ├── town.html           # 单文件像素风游戏本体
│   └── 重新编译.ps1         # Windows 本机一键编译脚本
├── deepseek/
│   ├── harbor.mjs          # DeepSeek Harness (dsh web) 本地状态插件
│   └── README.md
└── 使用说明.txt             # 完整玩法、存档迁移与关联指南
```

1. 从仓库源码编译时，先解压对应的 Windows x64 试玩包，将 `Microsoft.Web.WebView2.Core.dll`、`Microsoft.Web.WebView2.WinForms.dll`、`WebView2Loader.dll` 复制到仓库根目录，与 `source/` 并列。直接在解压后的试玩包中编译可跳过此步。
2. 退出小镇，在仓库根目录或解压后含 `source/` 的目录打开 PowerShell，运行 `.\source\重新编译.ps1`。脚本会在该目录生成或覆盖 `Harbor.exe`。

---

## 反馈与交流

当前为 **3.1「街角留影」试玩版**。欢迎在 Issues 里分享你的海岛留影、反馈问题，或留言告诉我还想适配哪些 AI 工具（例如 Cursor、OpenCode、Gemini CLI 或 macOS 原生菜单栏版）。

如果这几分钟的小岛陪伴帮到了你，点个 Star 就是对我最大的鼓励 ✨

---

## 友情链接

[LINUX DO](https://linux.do/)
