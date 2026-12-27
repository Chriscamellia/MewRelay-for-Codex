<p align="center"><img src="docs/brand/mewrelay.png" width="112" alt="MewRelay"></p>
<h1 align="center">MewRelay for Codex</h1>
<p align="center"><strong>选装后台版 · 2.0.0</strong> · 最小化时收发需要激活 Pro</p>
<p align="center">
  <a href="https://github.com/Chriscamellia/MewRelay-for-Codex/releases/download/v2.0.0-background.1/MewRelay-Background-Setup-x64.exe"><img height="36" src="docs/brand/setup-zh.svg" alt="安装后台回复版 Windows x64"></a>
  <a href="https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v2.0.0-background.1"><img height="36" src="docs/brand/latest-zh.svg" alt="辅助版发布记录与校验值"></a>

</p>
<p align="center"><a href="README.md">English</a> · <strong>简体中文</strong> · <a href="docs/i18n/zh-TW.md">繁體中文</a> · <a href="docs/i18n/ja.md">日本語</a> · <a href="docs/i18n/ru.md">Русский</a> · <a href="docs/i18n/id.md">Bahasa Indonesia</a> · <a href="docs/i18n/de.md">Deutsch</a> · <a href="docs/i18n/fr.md">Français</a> · <a href="docs/i18n/ko.md">한국어</a> · <a href="docs/i18n/ar.md">العربية</a></p>

**两次拖动，把有权使用的本机聊天带到另一账号。** 先拖再换号，或换号后再找旧聊天。正文会放进目标草稿，是否发送由你决定。

| 你想做什么 | Windows x64 下载 | 使用条件 |
| --- | --- | --- |
| 预览、两次拖动、查看任务和前台回复 | [普通版 2.0.0](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v2.0.0) · [免安装 ZIP](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/download/v2.0.0/MewRelay-windows-x64.zip) | 默认推荐，基础工具与修复免费 |
| 最小化 Codex 或查看其他聊天时回复 | [选装后台版 2.0.0](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v2.0.0-background.1) | 独立预发布安装包，后台收发需 Pro，普通版不会自动切换 |

**先试再用**　单击托盘图标，搜索「试一次中转」。用虚构聊天练习拖入、换号、拖出和选择回答，全程无需登录，也不会发送。

![喵传 20 秒练习，从账号 A 到 B 的草稿，再模拟回答](docs/practice-zh.gif)

**2.0 新版**　Free 继续按 MIT 开源。预览、两次拖动、任务状态、前台回复、练习和修复免费。安装包包含 Free 和激活入口，Pro 功能以独立闭源组件交付。只用 Free 无需激活。

**激活 Pro**　点托盘图标，打开「通用设置 → 激活 Pro」，输入 `MR2` 激活码，点「激活并安装」。程序自动下载并验证本渠道组件。等任务完成，完全退出喵传与联动的 Codex，再按原入口打开。同一 Windows 用户在两个渠道、多个 Codex 账号间共用一个名额。1.3 的离线文件仍用于旧版，依赖 Pro 的用户请先向签发人取得 2.0 激活码。[功能与激活](docs/activation.md#简体中文) · [后台版说明](docs/background-replies.md#用气泡在后台回复) · [更新记录](CHANGELOG.md)

<details>
<summary>查看真实预览样式</summary>

<p align="center"><img src="docs/preview-zh.png" width="740" alt="虚构聊天的悬停预览"></p>

</details>

## 单击打开管理台，右键用快捷项

<p align="center"><img src="docs/control-zh.png" width="760" alt="功能管理台，包含搜索、任务中心、常用开关和托盘快捷项"></p>

单击托盘蓝绿图标，或打开桌面快捷方式。按 **Ctrl + F** 搜「换号」「小猫」「免打扰」就能找到对应开关，灰色功能会提示先开哪一项。右键托盘可用最多 6 个常用项，在「托盘快捷项」里替换、排序。隐私模式和退出入口始终保留。

## 跨账号引用，先拖还是先换号都可以

**同一 Windows 用户下，只要本机还保留着可读的聊天记录，并且你有权使用，就能把正文带到其他账号。** 不需要创建公开分享链接。

| 你的习惯 | 怎么操作 |
| --- | --- |
| **先拖，再换账号** | 在 A 账号把左侧聊天拖进 **MD**，或从预览挑几条消息。核对标题，保持 MewRelay 运行。切到 B 账号，从中转条或暂存架拖进目标聊天的输入框。 |
| **先换账号，再拖** | 在 B 账号打开「隐私与账号 → 跨账号预览」。从「快速搜索」或「搜索本机聊天」找到旧聊天，核对工作区和标题，直接拖正文或先放到暂存架。如果侧栏还能看见旧聊天，也可直接拖它。 |
| **多个聊天一起带走** | 连续拖入 A、B、C。在「暂存架」按住 Ctrl 多选，点 ↑ ↓ 排序，一次拖出。也可以在右侧或下方的正文区只选需要的几句话。 |

想让目标 AI 读到内容，选**正文或片段**。深度链接只定位原聊天，换号后能否打开仍取决于原有权限。拖出只填入草稿，请核对内容再发送。工作区有分享限制时，请遵守所属组织的规定。

## 安装后第一次用

1. 等任务完成，保存草稿，从系统托盘完全退出 Codex 和喵传，然后运行 [后台回复版安装包](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/download/v2.0.0-background.1/MewRelay-Background-Setup-x64.exe)。它会原位更新喵传，不改变 Codex 的普通启动方式。后台回复版在 GitHub 单独提供，普通版不会主动升级到它。
2. 在「通用设置 → 激活 Pro」输入 MR2 激活码，安装后退出喵传。打开 **Codex (MewRelay)**，确认管理台显示「已连接」。在客户端的「置顶」「项目」「最近」里悬停聊天标题，把鼠标移入气泡，用滚轮上下看历史。点右上角固定后，可以拖动标题栏、调整大小，切到其他软件也能看进度。[深色示例](docs/dark-zh.png) · [气泡内输入示例](docs/prompt-zh.png)
3. 在「常用功能」打开「暂存架」「快速搜索」「任务中心」或「消息中心」。可在「通用设置」启用 **Ctrl + Alt + 空格**，查聊天、历史回答、代码块、文件名和收藏。需要按工作区、项目和日期筛选时用「搜索本机聊天」。[快速搜索示例](docs/quick-zh.png)

如提示无法验证 ChatGPT 启动入口，请在 Windows 设置中搜索「应用执行别名」，确认已启用 `chatgpt-desktop.exe`。若该项缺失，请更新 ChatGPT 后重试。

## 在气泡里发送提示词和回答问题

<p align="center"><img src="docs/answers-zh.png" width="400" alt="预览里的待答问题，可选择选项、翻题和手动输入"></p>

在悬停、固定预览或小猫任务预览里点「写提示词」或「回答问题」。输入框在气泡底部展开，上方保留原对话。核对标题，悬停状态文字可看聊天编号末尾。点圆角选项，或者自己输入。多题用左右箭头切换，选项只填到编辑框，答完再统一提交。

**普通提示词可以直接发送，也可以排队。** 点绿色箭头或按 Ctrl + Enter 直接发，单按 Enter 换行。希望等这一轮结束再处理时，点「排到下轮」。点选项只填入答案，确认后点箭头提交。回答问题不会自动排到下一轮。

<p align="center"><img src="docs/prompt-zh.png" width="360" alt="跨账号发送气泡，绿色箭头直接发送，另有排到下轮按钮"></p>

**想在 Codex 最小化或查看其他聊天时回复？** 激活 Pro 后，等任务结束并从系统托盘完全退出 Codex。打开 **Codex (MewRelay)**，在管理台确认「已连接」。原快捷方式仍可用于普通启动。

- 有固定气泡时，直接在里面写提示词或回答问题。没有固定气泡时，用「快速搜索」找到聊天并固定预览，或点击小猫任务列表里的聊天。
- **怎样确认送达？** 气泡会核对原聊记录。「问题已结束」只表示请求已关闭。可能是其他端回答或取消了问题。未确认时请先看原聊天，程序不会自动重发。
- **文字还在怎么办？** 如果核对约 8 秒后仍未确认，草稿会恢复可编辑。先点「刷新」或查看原聊天，避免重发。迟到的回执不会清空你新写的内容。任务暂停、额度不足和执行失败会分别提示。
- **跨账号只发一次**时，在气泡里点「确认发送」或「确认排队」。改动文字后需要重新确认。
- 要恢复普通模式，完全退出 Codex，再用它原来的图标启动。普通模式下，桌面端正在处理的聊天仍需在未最小化的窗口中显示才能使用原生控件。
- 权限、键鼠控制、密码等敏感请求仍在 Codex 里处理。后台连接只在本机转发消息，模型请求仍由 Codex 通过当前登录发出。详见[隐私说明](SECURITY.md)。

**换号后继续本机聊天**　打开「功能管理台 → 隐私与账号」，开启「跨账号预览」。需要经常从气泡回复时，再开启「跨账号直接发送」，以后点发送即可，无需每条确认。此项默认关闭，关闭跨账号预览时也会关闭。换号后重新打开气泡，发送使用当前登录，Codex 可能将原聊天历史用于模型请求。只继续你有权使用的记录。

## 切到其他软件，小猫帮你看进度

<p align="center"><img src="docs/desktop-zh.png" width="660" alt="杏桃绒帽、奶油花猫与极简状态条"></p>

在「小猫与提醒」开启「桌面提醒」，选择杏桃绒帽、奶油花猫或极简状态条，切到其他软件就能看到。新安装默认关闭。

- **点标题看进度**。开启「点击小猫查看运行任务」，点聊天名就能看当前轮次、文件操作和之前的对话。小猫沿用任务中心的本机读取范围。打开「有新任务时展开列表」后，开始新任务或切换账号会短暂展开列表。
- **切换账号后继续查看**。开启「跨账号预览」就能查看有权使用的本机旧聊天。读取不到标题的运行任务可能只计入数量。自动显示聊天详情和其他工作区主动提醒可单独控制。

- **分清状态**。等你回答、等待授权、暂停、失败和完成分开显示。转圈停止不会单独触发完成。开启完成提醒后，刚刚跟踪过的结果可在列表再看 10 分钟。
- **查看文件和异常**。点「文件」看本轮记录的新增、修改、移动和删除。两个任务操作同一路径、同一命令连续失败三次、长时间没有新操作时会提示核对。长命令本身也可能暂时没有输出。
- **只关注需要的聊天**。在预览里点 ☆，再到「小猫与提醒」打开「只提醒已关注的聊天」。任务中心仍保留有权查看的总览。共享屏幕前可以开启隐私模式。

[任务中心示例](docs/tasks-zh.png) · [原创小猫和 3D 建模脚本](art/README.md)

## 控制带走多少内容

<p align="center"><img src="docs/shelf-zh.png" width="400" alt="三条虚构聊天放在暂存架上，可排序、截取和合并"></p>

| 功能 | 适合什么时候用 |
| --- | --- |
| 自动链接 | 本机聊天默认带标题拖出，支持富文本的输入框可显示为带名称的链接，纯文本输入框收到 Markdown 链接。需要原始地址可在「聊天中转」关闭「用聊天标题显示链接」。云端和来源不明确时，可选正文或手动匹配本机记录。 |
| 完整正文、最近一轮、最近五轮 | 以 Markdown 中转本机可见消息，附件、原始命令输出不会自动带走。 |
| 交接摘要 | 按本机规则整理最初目标、近期决定、测试、失败尝试、文件和下一步。发送前可自行检查。 |
| 仅新增内容 | 按来源和接收聊天分别记录。首次带全文需确认，旧版未知目标记录不会自动沿用。中途取消和节选不推进进度。 |
| 文件清单 | 取最近一轮成功变更的文件名。 |
| 选片段 | 从预览里挑一句、代码或多条消息，拖进能接收纯文本的输入框，也适用于支持拖放的 Claude、Gemini、DeepSeek 等界面。 |

暂存架在内存中最多放 40 项，每项保留 30 分钟。要长期保留，主动点「收藏」。收藏、关注和增量记录使用 Windows 当前用户加密。拖出后如果无法核实，请检查目标草稿，再到暂存架点「已送达」。检查工具会提示可能的邮箱、电话和私人路径，隐藏识别到的密钥。Token 估算和长度选项仅供参考。

**云端聊天没有本机正文时**，可把选中的文字拖到暂存架，也可在原窗口选好后点[私密选文](docs/auto-share-zh.png)。后一种方式依赖客户端提供选区，不能读取没加载的历史。已有标准分享链接可直接拖入。「链接 60 秒」仅作手动备用，点开后请在原生「分享」里核对范围再复制。个人分享链接可能让所有拿到它的人看到快照。[官方分享说明](https://help.openai.com/en/articles/7925741-sharing-conversations-and-scheduled-tasks-in-chatgpt)

**从后台版 1.2.3 升级**　旧版「检查更新」指向普通版。要保留后台入口，请在[选装发布页](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v2.0.0-background.1)手动选 `MewRelay-Background-Setup-x64.exe`。等任务结束，保存草稿并完全退出 Codex 和喵传后再安装。

## 从 ChatRelay 升级

仓库地址和安装包已经改名，ChatRelay 0.x 和 1.0.0 的旧更新入口可能找不到新版。

1. 完成中转和由旧版启动的任务，保存要保留的草稿或收藏，右键托盘退出 ChatRelay。
2. 用原来的 Windows 用户运行 [MewRelay-Background-Setup-x64.exe](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/download/v2.0.0-background.1/MewRelay-Background-Setup-x64.exe)，无需先卸载。安装程序会识别原来的标准安装位置，迁移快捷方式，沿用设置和加密收藏。
3. 从桌面、开始菜单或喵传管理台打开 **Codex (MewRelay)**。要恢复普通模式，完全退出 Codex 后从原图标启动。

## 更新和使用范围

- 2.0 安装版只检查本渠道。确认下载和校验后，可选择下次手动启动时安装，或在「连接与更新」取消。保存草稿，等任务结束再退出。免安装版打开发布页。2.0 更新时会验证发布者清单签名。安装包没有 Windows Authenticode 签名，可核对 [SHA-256](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v2.0.0-background.1)。
- 需要 Windows x64、.NET Framework 4.8 和兼容的桌面客户端。本地识别优先使用辅助功能和聊天记录，必要时只识别局部画面。「旧版菜单接收」可能移动指针，「拖不进去时自动粘贴」会使用剪贴板。「实景」仅适用于已打开的匹配窗口。
- 本机记录可能延迟，重要状态请回到原聊天确认。截图使用虚构示例。公开源码和原创小猫资源使用 MIT 许可证。单独下发的 Pro 组件为闭源软件，旧版 MIT 授权和贡献者署名保留。

[排障与兼容性](docs/compatibility.md) · [隐私与安全](SECURITY.md) · [构建与贡献](CONTRIBUTING.md) · [MIT](LICENSE) · [Windows 测试](https://github.com/Chriscamellia/MewRelay-for-Codex/actions/workflows/windows.yml)
