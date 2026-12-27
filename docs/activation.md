# MewRelay 1.3 · Offline activation / 离线激活

[English](#english) · [简体中文](#简体中文) · [Privacy / 隐私](../SECURITY.md)

## English

**Already using a background build?** From 1.3, the original Windows shortcut, basic previews, transfers and fixes stay available without activation. Background replies via **Codex (MewRelay)** now require Pro. Obtain a license before upgrading if you rely on that path. Previous releases and the [MIT license](../LICENSE) remain available. Standard users stay on the standard channel.

**Upgrading from background 1.2.3?** Its updater points to the standard installer. To keep the linked shortcut, choose `MewRelay-Background-Setup-x64.exe` from the [optional release](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v1.3.0-background.1). Finish tasks, save drafts and exit both Codex and MewRelay before installing.

To get a code first, finish work and quit both apps. Extract the [standard portable ZIP](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v1.3.0) and open the extracted `MewRelay.exe`. Open its control center from the tray, obtain a code and import the license. Quit the portable copy before installing a background build, keeping the same Windows profile.

### Import a license

1. Click the tray icon. Search for **Offline activation** or open **General → Offline activation**.
2. Select the device code and press Ctrl + C. Send only this code privately to the publisher through an agreed channel. Keep it out of issues and screenshots. Never provide a password, token, chat or account file.
3. Select **Import license**, choose the returned `.mewlicense` file and check for **Pro active**. A file issued to a different profile or with an invalid signature is rejected. The same profile can run either edition with one license.
4. For background replies, install the [optional build](background-replies.md#reply-in-the-background), finish ongoing work, fully exit Codex and start it using **Codex (MewRelay)**. Existing sessions are never silently attached.

A random installation identifier is protected by Windows for this user profile in `%USERPROFILE%\.mewrelay\device.dpapi`. The signed grant lives alongside it in `pro.mewlicense`. No hardware queries, Codex credentials, account ID, payment service or activation server are used. Changing Codex accounts does not change this Windows profile. A new profile or a lost device file needs a newly issued grant. Installing the portable ZIP still uses this profile for Pro.

### What to use

| Need | Access and behavior in the official builds |
| --- | --- |
| Chat previews, two drags, Markdown, deep links, search samples, activity, kitten counts, visible-chat replies, diagnostics and practice | Free in both editions. A deep link retains the original access rules. The practice tool uses fictional data. |
| Follow a pending question | **Pro → Attention** shows evidence, pending items and a ten-minute snooze. Sensitive approvals remain in Codex. |
| Review delivery | **Pro → Outbox** tracks each attempt separately. A queue acknowledgement, receipt and subsequent task outcome are distinct. Closing a request does not establish that a specific answer was accepted. No automatic resends. |
| Check progress before switching accounts | **Pro → Handoff** lists work, replies, recoverable drafts and staged items. Check only the chats you intend to summarize. Compare two last turns, reverse direction or undo the latest checkpoint for that pair. A staged draft still needs review. |
| Locate a message or resume reading | **Pro → Quick search → This chat only / Verify all** uses decoded messages and can be cancelled. **Changes** uses your last deliberate interaction with a pinned preview. |
| Follow work by file | **Pro → Files & tasks** groups recorded paths. Select a row for recorded edit details. Subtasks require explicit parent and child IDs. |
| Check usage | **Pro → Usage → Refresh** queries the current Codex login on request. A session reminder is offered only for a confirmed exhausted window with a reset time. It never switches accounts or retries. |
| Reply in a different or minimized desktop chat | **Pro + optional background edition** with the dedicated launcher and a connected session. |
| Verify the connection or stage an update | **Connections** shows login, signals and edition. Only a manually confirmed installer is staged. Updates take effect on a fresh manual launch after exiting. You can cancel a staged update. |

All fixes are free. The activation check applies to these distributed binaries. Source and earlier contributions stay under MIT. The public app contains only the verification key. Offline grants have no expiry, remote revocation or online check. There is no checkout or price list.

## 简体中文

**已经在用旧后台版？** 从 1.3 起，通过 **Codex (MewRelay)** 在后台收发需要 Pro。依赖这个入口的用户，请先取得授权再升级。普通版不会自动换成后台版。旧版本和 [MIT 许可证](../LICENSE) 均保留。

**从后台版 1.2.3 升级**　旧版「检查更新」指向普通版。要保留后台入口，请在[选装发布页](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v1.3.0-background.1)手动选 `MewRelay-Background-Setup-x64.exe`。等任务结束，保存草稿并完全退出 Codex 和喵传后再安装。

还没有设备码时，等旧版任务结束并完全退出 Codex 和喵传，解压[普通免安装包](https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/v1.3.0)，双击解压目录内的 `MewRelay.exe`，从托盘打开管理台取得设备码。可以先导入授权，退出免安装版后再决定是否安装后台版。请使用同一个 Windows 用户。

### 如何激活

1. 单击托盘图标，搜「离线激活」，也可以从「通用设置 → 离线激活」进入。
2. 选中设备码，按 Ctrl + C。只通过与发布者约定的私密渠道提供这个码。不要发到公开 Issue、截图或评论里。无需提供账号、密码、令牌或聊天文件。
3. 点「导入授权文件」，选发布者返回的 `.mewlicense`。看到「Pro 已激活」即可。两个版本共用一份授权，设备码不符、签名无效会拒绝导入。
4. 需要后台回复时另装[选装版](background-replies.md#用气泡在后台回复)。等任务结束，完全退出 Codex，再从 **Codex (MewRelay)** 进入。当前会话不会被自动接管。

设备码是本机随机生成的标识，使用 Windows 当前用户保护。设备文件为 `%USERPROFILE%\.mewrelay\device.dpapi`，签名授权为同目录下的 `pro.mewlicense`。激活时不扫描硬件，不读取 Codex 账号，不联网。切换 Codex 账号不影响授权。换 Windows 用户、重装系统或丢失设备文件后，需要重新签发。免安装版也使用同一用户目录。

### 使用范围

| 你想做什么 | 官方安装包内的入口和条件 |
| --- | --- |
| 看聊天、两次拖动、正文和深度链接、快查、任务中心、小猫计数、前台回复、连接检查和练习 | 两版均免费。深度链接沿用原权限。「试一次中转」只用虚构数据。 |
| 集中处理待答 | **Pro → 待我处理**。看任务状态依据、回答问题、稍后 10 分钟提醒。敏感授权仍在原客户端完成。 |
| 找回草稿、核实是否送达 | **Pro → 发送记录**。排队、收到、执行结果分别核对。问题结束不代表某个答案已采纳。不会自动重发。 |
| 跨账号接着做 | **Pro → 准备换号**。检查进行中任务、待答、草稿和暂存，只用勾选的聊天做交接。对照两边最后一轮，可换方向或撤回这对聊天的上次进度。草稿需要自己核对和发送。 |
| 找到原轮次、回来接着看 | **Pro → 快速搜索 → 核对这条聊天 / 核对全部**。随时可取消。「离开后」基于你主动阅读固定预览的位置。 |
| 从文件找任务 | **Pro → 文件与子任务**。同路径归组，点开才显示已记录的路径和差异。子任务需要明确的父子标识。 |
| 看额度和设提醒 | **Pro → 额度 → 刷新**。仅查询当前登录。额度用尽且有可靠的恢复时间时，才可在本次运行内提醒。不会切号或补发。 |
| Codex 最小化或查看其他聊天时回复 | **Pro + 选装后台版**。需从专用入口启动并成功连接。 |
| 连接体检、下次启动更新 | **连接与更新** 显示登录、任务信号和安装渠道。本人确认后才准备更新，完全退出后下次手动打开生效，可取消。 |

修复全部免费。离线激活约束这次发布的程序。项目源码和既有贡献沿用 MIT，公开程序仅含验证公钥。当前授权没有到期时间或远程撤销，不接支付，也没有定价。
