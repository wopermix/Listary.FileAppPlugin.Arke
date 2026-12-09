# 发布与官方收录操作手册

这份文档记录把插件发布到 GitHub、以及申请被 Listary 官方收录的完整步骤。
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

## 二、申请被 Listary 官方收录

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
4. 正文建议（英文，官方仓库是英文语境）：

```markdown
Adds a file application plugin for [Arke](https://github.com/Koimsurai/Arke), the Rust file
manager for Windows.

Arke is not in Listary's built-in integration list, so its open folders are invisible to Quick
Switch. This plugin registers it through the FileAppPlugin SDK — no changes to Listary or Arke.

- Source: https://github.com/你的用户名/Listary.FileAppPlugin.Arke (MIT)
- Depends only on `Listary.FileAppPlugin` 1.0.0 from NuGet, plus the .NET Framework
- Implements `IsOpenedFolderProvider = true` so Arke's folders appear in Quick Switch, one tab
  per pane so split view offers both sides
- Reads Arke through its documented JSON integration API (v1, additive-only)
- Verified on Listary 6.x with Arke 0.12: Notepad and WPS Save As both offer the folder
- Pinned commit: <SHA>
```

### 几点提高通过率的实际建议

1. **先在社区发一次**（V2EX / Reddit r/software / Listary 官方论坛），有真实使用反馈再提 PR。
   官方看的是"这东西有人用吗"。
2. **README 里写清楚限制**（本仓库已写：仅 Windows、需手动启用）。官方最怕的是插件崩溃导致
   Listary 被投诉。
3. **保持 commitId 简短历史**。官方要求每次更新都要改 commitId 提新 PR，所以 `main` 分支
   尽量干净，功能开发走分支。
4. **不要在插件目录里塞整个 Listary 的 dll**。官方插件都用 NuGet 引用，我们也是。

---

## 三、让 Arke 作者考虑原生集成

### 现实判断

Arke 作者 Koimsurai 在 README 里明确写了 **"Pull requests, until around 1.0"** ——
1.0 之前不收 PR。所以**不要直接提 PR**，提 issue 更合适。

好消息是：Arke 的 `docs/integration.md` 开头就点名了 Listary：

> Launchers, dialog helpers and scripts (ALTRun, **Listary**, AutoHotkey, PowerShell...) can read
> what Arke shows and ask it to open a folder or run a command.

说明作者本来就考虑了 Listary 场景，只是没做对接。

### 提 issue 的建议内容

标题：`Integration with Listary Quick Switch (plugin available)`

```markdown
Listary's Quick Switch can jump a Save As / Open dialog to the folder you were just browsing, and
Arke users overlap with Listary users heavily. Right now the two cannot see each other.

I wrote a Listary file application plugin that bridges them, using only Arke's documented
integration API — no changes to Arke needed:

https://github.com/你的用户名/Listary.FileAppPlugin.Arke

It reads `{"v":1,"cmd":"state","selection":false}` over WM_COPYDATA (falling back to
`arke.exe --api -`) and reports the active pane's path when `location.kind == "folder"`.

Two things that might be worth doing on Arke's side:

1. **Mention it in docs/integration.md** next to the other launchers, so people find it.
2. **A "recently opened folders" section in state**, if you ever want Listary's history to be
   aware of what Arke opened earlier rather than only what is open now.

Questions welcome; happy to adjust the plugin if the API grows.
```

### 更可能成功的路径

比 issue 更有效的是**在 Arke 的 Discussion 或 V2EX 帖子里演示效果**——作者是中文社区活跃
用户（V2EX、小众软件都发过帖）。用截图 + 一句话说明"Arke 打开的文件夹现在能在 WPS 另存为里
直接跳转"，比技术描述更有说服力。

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
