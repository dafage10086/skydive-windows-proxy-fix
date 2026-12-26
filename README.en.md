# Couldn't connect to Skydive on Windows?

[中文说明](README.md) · [Windows download](https://github.com/dafage10086/skydive-windows-proxy-fix/releases/latest) · [Source](src)

ChatGPT or Codex desktop can chat, but **Control computer** spins and shows **Couldn't connect to Skydive**. If you use FlClash, Clash Verge or another Clash client with both TUN and Windows system proxy enabled, try a short switch during connection.

**Keep TUN on, pause the Windows manual proxy, click Retry, then restore the proxy.** You can do this without installing anything.

> [!WARNING]
> The change affects other apps under the current Windows user. Traffic may disconnect or go directly to the network. Only proceed if you know TUN works on its own and this switch is allowed. Skip this if your organization requires a proxy or your remote access depends on it.

## Try it manually

1. Leave the proxy client and TUN running. Open Skydive and get to the Retry screen. Note the current manual proxy setting.
2. Go to **Settings → Network & Internet → Proxy → Manual proxy setup**. Turn off **Use a proxy server**. Leave the server address, port and exceptions alone.
3. Click **Retry** in Skydive. If any app loses access, restore the switch immediately.
4. **Restore the original setting even if it didn't work.** Check that you can actually control the computer after restoring. If it drops again, this workaround may not suit your connection.

## Use the 60-second timer

[Download SkydiveProxyFix.exe](https://github.com/dafage10086/skydive-windows-proxy-fix/releases/latest/download/SkydiveProxyFix.exe). The portable app uses .NET Framework 4.x and supports English and Chinese. The executable is unsigned. You can also [build it locally](#build-and-test).

![The app checks the TUN adapter, local listener and Windows manual proxy](docs/en.png)

- Opening the window only checks settings. An active adapter and a listening port do not prove ChatGPT is reachable.
- Click **Pause manual proxy for 60 s** and confirm, then click **Retry** in Skydive. Use **Restore manual proxy now** once connected.
- The app attempts to restore on timeout, normal window close, or loss of the TUN adapter or local listener. It avoids overwriting a different server address or incompatible proxy mode detected during the pause.
- **Recovery** — If the process is killed, the PC loses power, another app takes over or Windows refuses a change, restore **Use a proxy server** manually and check the connection.

The button requires a recognized active adapter (Meta Tunnel, Mihomo, FlClash, Clash Verge or Clash Meta), a single local endpoint such as `127.0.0.1:7890` or `localhost:7890` with an IPv4 listener, and matching per-user manual settings. PAC, auto-detection, per-protocol and machine-wide configurations are excluded. Do not remove managed settings just to enable the button.

## Evidence and limits

One person on Windows 10 22H2 (19045), ChatGPT desktop 26.1218.6710.0 and FlClash confirmed that computer control worked after the switch and still worked after restoration. The method was tested live. The release app passed a read-only check on that system and its state transitions were tested with simulated settings. A later connection may need the same steps.

See the [FlClash discussion](https://github.com/openai/codex/issues/70280), [Clash Verge report](https://github.com/openai/codex/issues/70703) and [a case where it failed](https://github.com/openai/codex/issues/70062#issuecomment-8032030959). The message alone cannot identify WinHTTP option 195 or error 12009 as the cause. This tool cannot fix unrelated sign-in, capture, account or service issues.

## How it works

The app uses [WinINet](https://learn.microsoft.com/windows/win32/api/wininet/ns-wininet-internet_per_conn_optionw) to change the default LAN connection flags for the current user. It leaves the proxy address, exceptions and OpenAI binaries untouched. It has no telemetry, account or chat access, startup task or persistent service. Review [the restoration logic](src/ProxyPause.cs).

## Build and test

Run this from a Windows Command Prompt at the project root. No NuGet packages are required.

```bat
build.cmd test
```

Output is `dist\SkydiveProxyFix.exe`. Tests use a fake proxy. Run the executable with `--check` for read-only detection. Exit code 0 means ready, 1 means the configuration did not match, and 2 means a read error or invalid arguments.

To [report a problem](https://github.com/dafage10086/skydive-windows-proxy-fix/issues), include OS and app versions, proxy client name, the three check results and what happened after restoring. Keep credentials, subscriptions, chats and raw logs private.

[MIT license](LICENSE) · Independent community project. No affiliation with OpenAI or the proxy clients.
