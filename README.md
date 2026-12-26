# Skydive 连不上？Windows 代理修复助手

**Couldn't connect to Skydive** · [English guide](README.en.md) · [下载 Windows 版](https://github.com/dafage10086/skydive-windows-proxy-fix/releases/latest) · [查看源码](src)

ChatGPT / Codex 桌面版能正常聊天，点 **Control computer（控制电脑）** 却一直转圈，最后报 **Couldn't connect to Skydive**？如果你用 FlClash、Clash Verge 或其他 Clash 客户端，同时开着 **TUN** 和 **系统代理**，可以试试下面这个办法。

**保留 TUN，暂时关掉 Windows 手动代理，点 Retry。连上后，把手动代理开回来。** 你可以全程手动操作，不用下载软件。

> [!WARNING]
> Windows 手动代理会影响当前用户的其他应用。切换期间部分连接可能中断或直连。只有在你确认 TUN 单独可用、允许这样切换时才试。公司网络强制用代理、依赖代理才能维持远程桌面，或者不知道 TUN 是什么，请先别动。

## 不装软件怎么试

1. **先别退出代理软件。** 确认 TUN 模式已打开，记下 Windows 手动代理原来的状态。先把 Skydive 打开，停在报错页面。
2. 打开 Windows **设置 → 网络和 Internet → 代理 → 手动设置代理**，只关掉“使用代理服务器”。保留 TUN、节点、端口、地址和例外列表。
3. 马上回到 Skydive 点 **Retry（重试）**。如果 ChatGPT 或其他应用掉线，立刻把开关开回来。
4. **无论成败，都把开关恢复原样。** 再试一次实际操作，确认控制功能还能用。如果恢复后又断了，这个办法不适合你的环境。

## 想让电脑帮你记得恢复？

[从 Releases 下载 SkydiveProxyFix.exe](https://github.com/dafage10086/skydive-windows-proxy-fix/releases/latest/download/SkydiveProxyFix.exe)。单文件，免安装，中英文界面，运行时依赖 Windows 自带或已安装的 .NET Framework 4.x。文件未做代码签名，可[自行编译](#从源码编译)，无需关闭安全防护。

![Skydive 连接助手显示 TUN、代理端口和 Windows 手动代理的检查结果](docs/zh.png)

1. 双击打开，先看三项检测。**打开窗口不会改设置。** 检测只能看到网卡和监听端口，无法保证节点能访问 ChatGPT。
2. 确认 TUN 可用，再点 **暂停手动代理 60 秒** 并确认。回到 Skydive 点 **Retry**。
3. 连上就点 **立即恢复手动代理**。正常运行时，倒计时结束、关闭窗口或检测到 TUN / 本地监听消失都会触发恢复。最后检查开关和 Skydive 是否正常。

**万一没恢复**，例如电脑断电、进程被强制结束、系统拒绝写入或代理软件接管设置，请回到 Windows 代理页面，把“使用代理服务器”调回之前的状态。工具不会强行覆盖检测到的其他代理地址或不兼容的代理模式。

## 按钮为什么是灰色的？

| 检测项 | 目前支持的情况 |
| --- | --- |
| TUN 虚拟网卡 | 网卡处于启用状态，名称或描述包含 Meta Tunnel、Mihomo、FlClash、Clash Verge 或 Clash Meta |
| 本地代理端口 | 单个 `127.0.0.1:端口` 或 `localhost:端口`，对应 IPv4 端口正在监听 |
| Windows 手动代理 | 当前用户开启了普通手动代理，系统读到的地址一致。跳过 PAC 自动配置、自动检测、按协议配置和机器级代理策略 |

检查不通过时，请勿为了点亮按钮去改公司策略或删掉原有配置。没有使用代理、聊天也打不开、遇到登录问题或屏幕捕获权限错误时，建议先排查相应问题。

## 这个办法到底有没有用？

我们在一台 Windows 10 22H2（19045）、ChatGPT 桌面版 26.1218.6710.0、FlClash 环境中实测了上面的切换方法。此前聊天正常，Skydive 无法连接。保留 TUN 并短暂暂停手动代理后，Skydive 建立了连接。开关恢复原样后，用户确认控制电脑功能可以正常使用。

这个案例验证了切换方法。发布工具在同一台电脑做了只读自检，自动恢复和出错分支用模拟设置测试。**它只帮助这次连接，重启或下次连接仍可能复发。**

社区也有 [FlClash 的反馈](https://github.com/openai/codex/issues/70280) 和 [Clash Verge 的反馈](https://github.com/openai/codex/issues/70703)，也有[按相同步骤仍然失败的案例](https://github.com/openai/codex/issues/70062#issuecomment-8032030959)。仅凭这个报错，无法断定是 WinHTTP 选项 195 或错误 12009 引起的。

## 隐私和实现

程序通过 Windows [WinINet 接口](https://learn.microsoft.com/windows/win32/api/wininet/ns-wininet-internet_per_conn_optionw)切换当前用户默认 LAN 连接的手动代理标志。它不改代理地址、例外列表或 OpenAI 程序文件，不读取账号、聊天、密码或订阅链接，不上传数据，也不添加开机任务或常驻服务。源码中的 [ProxyPause.cs](src/ProxyPause.cs) 负责检查和恢复。

## 从源码编译

在 Windows 的命令提示符中进入项目文件夹，运行以下命令。无需下载 NuGet 包。

```bat
build.cmd test
```

输出为 `dist\SkydiveProxyFix.exe`。测试使用模拟代理，不修改系统。可用 `SkydiveProxyFix.exe --check` 只读检查本机，退出码 0 表示检测通过，1 表示当前设置不适用，2 表示读取失败或参数无效。

如果愿意[反馈问题](https://github.com/dafage10086/skydive-windows-proxy-fix/issues)，请写明 Windows 版本、桌面版版本、代理软件名称、三项检测结果和恢复后是否断线。请勿附上代理订阅、账号、聊天记录或未脱敏日志。

[MIT 许可证](LICENSE) · 社区独立工具，与 OpenAI 和代理软件开发者无隶属关系。
