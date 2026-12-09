# 发布与官方收录操作手册

这份文档记录把插件发布到 GitHub、以及提交到 Listary 官方收录的完整步骤。
所有内容都在本仓库内，不需要额外的私密信息。

---

## 一、上传到 GitHub

### 需要先准备

| 项目 | 说明 |
| --- | --- |
| GitHub 账号 | 你的用户名，例如 `wumingjiang` |
| Personal Access Token 或 gh CLI | 用来推送；没有也能用网页上传 zip 解压后的文件 |
| git 用户名与邮箱 | `git config --global user.name` / `user.email` |

### 仓库命名

建议 **`Listary.FileAppPlugin.Arke`**。原因：Listary 官方收录索引里所有第三方插件
（Explzh、Files、FilePilot）都用这个前缀，看起来一致，也便于搜索。

### 用 git 推送（推荐）

在 `D:\coding\Arke-Listary-Plugin-Source` 目录下打开 PowerShell：

```powershell
cd D:\coding\Arke-Listary-Plugin-Source

git init -b main
git config user.name  "你的名字"
git config user.email "你的邮箱"

git add .
git commit -m "Initial commit: Listary FileAppPlugin for Arke"

# 先在 GitHub 网页上建一个空仓库（不要勾选 README/.gitignore/LICENSE）
git remote add origin https://github.com/你的用户名/Listary.FileAppPlugin.Arke.git
git push -u origin main
```

推送时会要求输入凭据：用户名填 GitHub 用户名，密码位置填 **Personal Access Token**
（Settings → Developer settings → Personal access tokens → Fine-grained tokens，勾选
该仓库的 `Contents: Read and write`）。

### 用网页上传（不想碰命令行）

1. GitHub 新建仓库 `Listary.FileAppPlugin.Arke`，**不要**初始化 README。
2. 把 `D:\coding\Arke-Listary-Plugin-Source` 整个文件夹压成 zip。
3. 在仓库页点 **Add file → Upload files**，把 zip 里的**内容**（不是 zip 本身）拖进去。
4. 提交。

> 注意：网页上传对 `.github/` 目录和 `.gitignore` 这类以点开头的文件不友好。
> 用 git 推送更稳妥。

### 建 Release（放单文件安装器）

1. 仓库页 → **Releases → Draft a new release**
2. Tag 填 `v0.1.0`，标题 `Arke plugin 0.1.0`
3. 上传 `Arke-Listary-Setup-0.1.0.exe`
4. 正文写：

```markdown
First release. Makes the folders Arke has open available to Listary's Quick Switch.

**Install:** download `Arke-Listary-Setup-0.1.0.exe`, run it, click 安装.
Then tick *Arke* under Listary *Options → Integration* and restart Listary.

Requires Listary 6+ and Arke 0.9+ on Windows 10/11.
```

### 需要替换的占位符

上传前把这两处改掉：

| 文件 | 位置 | 改成 |
| --- | --- | --- |
| `README.md` | 安装章节里的 `github.com/USER/...` | 你的仓库地址 |
| `LICENSE` | `Copyright (c) 2026 <YOUR NAME>` | 你的名字或 GitHub 用户名 |

---

## 二、提交到 Listary 官方收录

### 官方是怎么收录的

Listary 的第三方插件全部来自一个索引文件
[`listary/Listary.FileAppPlugin.Repository`](https://github.com/listary/Listary.FileAppPlugin.Repository/blob/master/FileAppPlugins.json)：

```json
[
    {
        "repository": "https://github.com/listary/Listary.FileAppPlugin.WinRAR.git",
        "commitId": "96d685570cb88041f2cb1a4a41fd0557bc42c0d6"
    },
    {
        "repository": "https://github.com/AidenTHu/Listary.FileAppPlugin.FilePilot.git",
        "commitId": "979cb7cbdfd5ede0a80adb7fa22c59c26b79a625"
    }
]
```

收录流程就是**往这个 JSON 里加一条，然后提 PR**。

### 官方明确的两条要求

> Please note that we do not accept any closed-source plugins for security reasons.
> In addition, if you reference any untrustworthy closed-source components, we will not accept
> your plugin even if it is open source.

所以：**必须开源**（本仓库是 MIT，满足），**不能依赖不可信的闭源组件**（本插件只依赖
Listary 自己的 NuGet 包，满足）。

### 提 PR 的步骤

1. Fork `listary/Listary.FileAppPlugin.Repository`
2. 编辑 `FileAppPlugins.json`，追加一条（注意 JSON 逗号）：

```json
    {
        "repository": "https://github.com/你的用户名/Listary.FileAppPlugin.Arke.git",
        "commitId": "你的仓库 main 分支最新提交的完整 SHA"
    }
```

取 SHA：在你自己仓库页点最新提交，地址栏最后那串 40 位十六进制就是。

3. 提 PR，标题建议：
   `Add Arke file application plugin`
4. 正文建议（英文，官方仓库是英文语境）。

**写法原则：只陈述事实，不做推销。** 这个 PR 的唯一目的是往索引里加一条，任何"希望官方做 X"
的句子都会让 PR 看起来像在谈条件。技术合规性摆清楚就够，判断权留给他们。

```markdown
Adds an index entry for a file application plugin for
[Arke](https://github.com/Koimsurai/Arke), the file manager for Windows written in Rust.

- Repository: https://github.com/你的用户名/Listary.FileAppPlugin.Arke
- License: MIT
- Depends on: `Listary.FileAppPlugin` 1.0.0 from NuGet, .NET Framework 4.8. No other
  third-party components, and no bundled copy of Listary's assemblies.
- Behaviour: `IsOpenedFolderProvider = true`, `IsQuickSwitchTarget = false`,
  `IsSharedAcrossApplications = false`, `SearchBarType.Floating` — the configuration documented
  for file managers. One `IFileTab` per pane, so a split view offers both folders.
- Arke side: reads only the JSON interface in Arke's `docs/integration.md` (version 1). No
  patching, no injection, no reading of Arke's own configuration or index files.
- Resolved window binding: matches the `ArkeWindow` window class (popups use
  `ArkeWindow.Popup` and are not bound).
- Tested on Windows 11 with Listary 6.x and Arke 0.12: Notepad and WPS Writer Save As dialogs
  both offer the folder open in Arke.
- Pinned commit: `<SHA>`
```

如果维护者提问，如实回答即可；不需要主动补充"这对生态有多大价值"这类论证——他们是最终
判断者，不是评审团。

### 维护者通常关注什么（就这些，不必额外包装）

1. **是否有人在用。** 官方收录意味着要为这个插件的稳定性背书。先在 V2EX、Reddit r/software
   或 Listary 论坛发一次，让真实反馈先存在，比在 PR 里论证价值更有效——也避免把一个没人
   验证过的东西塞给官方。
2. **出问题会不会算到他们头上。** README 里把限制写清楚（本仓库已写：仅 Windows、需手动
   启用），是让维护者知道最坏情况长什么样。
3. **提交历史干净。** 官方要求每次更新都改 `commitId` 提新 PR，所以 `main` 保持可读，
   功能开发走分支。
4. **不夹带别人的二进制。** 官方插件一律用 NuGet 引用；我们也是，插件目录里只有自己的 dll
   和两个公开许可的依赖。

这四条其实不是"技巧"，是"别让对方替你承担风险"。做到就行，做不到就等做到再提。

---

## 三、告知 Arke 作者存在这样一个插件

### 现实判断

Arke 作者 Koimsurai 在 README 里明确写了 **"Pull requests, until around 1.0"** ——
1.0 之前不收 PR。所以**不要直接提 PR**，提 issue 更合适。

好消息是：Arke 的 `docs/integration.md` 开头就点名了 Listary：

> Launchers, dialog helpers and scripts (ALTRun, **Listary**, AutoHotkey, PowerShell...) can read
> what Arke shows and ask it to open a folder or run a command.

说明作者本来就考虑了 Listary 场景，只是没做对接。

### 提 issue 的建议内容

**先想清楚这条 issue 的定位。** 它不是在提需求，而是在**告知**：
作者不知道有人在消费他的接口，也知道一下无妨。所以全文不出现 "could you" / "would be nice" /
"hope you can" 这类句式，只做三件事——说明存在、说明没有后续义务、把决定权交回去。

标题：`Listary Quick Switch integration plugin (using the documented JSON API)`

```markdown
Not an issue with Arke — just letting you know there is now an external consumer of
`docs/integration.md`, in case it is useful when you plan changes to the JSON interface.

A Listary file application plugin that makes Arke's open folder available to Listary's Quick
Switch, so a Save As dialog can jump to it:

https://github.com/你的用户名/Listary.FileAppPlugin.Arke  (MIT)

How it uses Arke, for reference:

- Sends `{"v":1,"cmd":"state","selection":false}` — `WM_COPYDATA` to the `ArkeWindow` window
  class first, `arke.exe --api -` as a fallback.
- Reports the active pane's `location.path` only when `location.kind == "folder"`; Home, search,
  the Recycle Bin, Settings and remote locations are reported as "no folder".
- Binds windows by exact class name `ArkeWindow`, so `ArkeWindow.Popup` menus are ignored.
- Nothing else: no reads of Arke's settings or index, no hooks, no injection, no patches.

**Nothing needed from you.** No change, no reply, and no mention anywhere is fine. If the JSON
interface changes, the fix belongs in the plugin repository and I will keep it working.

Two things I am happy to do if you prefer, either way:

- Change the plugin's name or how it presents itself, if `Listary.FileAppPlugin.Arke` or any
  wording reads as claiming affiliation.
- Take the plugin down, if you would rather users not rely on this yet at 0.x.

And if a "recently opened folders" list ever appears in `state`, the plugin would use it to offer
frecency rather than only the currently open folder — that is a feature note, not a request.
```

### 更可能成功的路径

比 issue 更有效的是**在作者能看到的社区场合演示效果**——他是中文社区活跃用户（V2EX、
小众软件都发过自荐帖）。用一张截图加一句话："Arke 打开的文件夹，现在能在 WPS 另存为里
直接 Ctrl+G 跳过去"，比任何技术描述都有说服力。

这类帖子还有一个副作用：**它同时也是给 Arke 做的宣传**。作者对"有人愿意为他写插件"的
接受度，通常远高于"有人来提需求"。

---

## 四、上线后的维护清单

| 频率 | 事项 |
| --- | --- |
| 每次改代码 | 推 `main` → 记下新 commit SHA → 去 Listary 仓库提 PR 更新 `commitId` |
| 每次发版 | 打 tag、传 exe、更新 README 里的版本号 |
| 收到 issue | 先让对方发 `arke-plugin.log`——四种状态能直接定位问题（见 README 排错表） |

---

## 五、法律与合规提醒

- **本插件是 MIT**，与 Arke 的 AGPL-3.0 无冲突：插件通过 Arke 公开的 JSON 接口通信，
  是独立作品而非衍生作品。
- **不要**把 Arke 的源码或二进制打包进本仓库。
- **不要**把 Listary 的 `Listary.exe` 等文件打包进本仓库；只用 NuGet 包
  `Listary.FileAppPlugin`（MIT）。
- 声明与两家均无隶属关系（README 末尾已写）。
