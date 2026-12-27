# MewRelay 2.0 · Pro activation / Pro 激活

[English](#english) · [简体中文](#简体中文) · [Privacy / 隐私](../SECURITY.md)

## English

**Free works without a code.** Both installers contain the MIT-licensed Free app and an activation screen. Advanced tools are in a separate closed-source component. To reply while Codex is minimized or another chat is in view, choose the [optional background edition](background-replies.md#reply-in-the-background). A Pro code never switches editions.

### Activate with one code

1. Obtain an MR2 code privately from the issuer. Keep the full code out of screenshots, issues and chat logs. MewRelay has no checkout or billing.
2. Click the tray icon and choose **General → Activate Pro**. Enter the code and select **Activate & install**. The app downloads the component for your exact version and edition, verifies the publisher signature and saves it in your Windows profile.
3. Save drafts and finish current tasks. Exit MewRelay and any linked Codex instance, including the tray. Reopen MewRelay, or open **Codex (MewRelay)** for the optional background edition. Wait for **Connected** before sending in the background.
4. One Windows profile uses one device seat across both editions. Changing Codex accounts leaves that seat in place. After switching editions, choose **Refresh license** to fetch the matching component if needed. A link preserves the original chat permissions. Use authorized local text to carry context between accounts.

**Coming from 1.x.** Existing 1.3 license files stay with 1.3. Obtain an MR2 code before upgrading if you depend on Pro. A 1.2.3 background installation checks the standard channel, so use the [background installer](background-replies.md#reply-in-the-background) manually. The [earlier MIT releases](https://github.com/Chriscamellia/MewRelay-for-Codex/releases) and their contributor notices remain available.

### Expiration, offline use and device changes

- Terms start at first activation. Trials last 7 days, monthly codes 30 days and annual codes 365 days. Lifetime codes have no subscription end. All customer codes use signed, renewable offline tickets.
- The app attempts renewal after 12 hours when running. Offline access lasts up to 7 days from the last successful check, or 24 hours for a trial, and never beyond the subscription. Free remains available when a ticket expires. Connect and select **Refresh license** to renew. If the component is ready but not running, reopen the app.
- A freeze, revocation or device removal stops renewal and further downloads. A previously issued offline ticket can remain valid until its cutoff. For a replacement PC, ask the issuer to unbind the old device. If a code leaked, request a replacement. Share only the last four characters through your regular private channel.
- The licensing service handles a code digest, random device public key, entitlement identifier and release details. Keep the local Windows user profile secure. No chat text, Codex login, project paths or prompts are included. See [privacy and verification](../SECURITY.md).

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

## 简体中文

**Free 无需激活。** 两个安装包都包含 MIT 开源的 Free 和激活入口。高级工具通过独立闭源组件交付。需要在 Codex 最小化或切到其他聊天时收发，请单独安装[后台版](background-replies.md#用气泡在后台回复)。激活不会替你切换渠道。

### 如何激活

1. 私下向签发人取得 MR2 激活码。请勿把完整激活码发到公开 Issue、截图或聊天记录。软件没有接入购买或自动扣费。
2. 单击托盘图标，打开「通用设置 → 激活 Pro」，输入激活码，点「激活并安装」。喵传自动下载与当前版本、渠道对应的组件，核对发布签名后保存到本机。
3. 保存草稿，等任务完成后完全退出喵传与联动的 Codex，包括系统托盘。重新打开喵传。选装后台版请从 **Codex (MewRelay)** 启动，看到「已连接」再用后台回复。
4. 同一台电脑的同一 Windows 用户在两版间共用一个设备名额。切换 Codex 账号不用重新激活。换渠道后如果缺少组件，点「刷新授权」再重开。深度链接沿用原聊天权限。跨账号交接正文请使用获准使用的本机记录。

**从 1.x 升级**　1.3 的授权文件继续用于旧版。依赖 Pro 的用户请先取得 MR2 激活码。1.2.3 后台版的更新入口指向普通版，保留后台功能时需要手动选择[后台安装包](background-replies.md#用气泡在后台回复)。[历史 MIT 版本](https://github.com/Chriscamellia/MewRelay-for-Codex/releases)和贡献者署名保留。

### 有效期、断网和换电脑

- 从首次激活起算，试用 7 天，月度 30 天，年度 365 天。永久码没有订阅到期日。客户授权均需定期联网续验。
- 程序运行时会在上次成功校验 12 小时后尝试续验。断网最多使用 7 天，试用最多 24 小时，且不超过授权截止日。过期后仍可使用 Free。联网后点「刷新授权」，若组件就绪但尚未载入，请重开喵传。
- 冻结、停用、解绑会阻止新的续验和下载。已离线的设备可能用到本轮截止。换电脑请联系签发人解绑。若激活码泄露，请申请换码。联系时先私下提供尾号四位。
- 授权服务处理激活码校验值、随机设备公钥、授权编号和版本信息。聊天、提示词、项目路径和 Codex 登录信息均不随激活请求发送。详见[隐私和校验说明](../SECURITY.md)。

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
