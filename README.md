# 西昌学院校园网客户端 · XccWifiClient

![Build](https://github.com/UNFOX3213/xcc-wifi-client/actions/workflows/build.yml/badge.svg)

一个黑白磨砂风格的西昌学院校园网 Portal 登录客户端，使用 **C# / WPF / .NET Framework 4.8** 编写，无第三方依赖。支持登录 / 注销、加密保存密码、断网自动重连 `XC-University`、开机自启隐藏到系统托盘，以及管理员权限的“高优先级自启”Windows 服务。

![浅色界面](gui_preview.png)

![深色界面](gui_preview_dark.png)

## 下载与运行

- 直接下载：[dist/XccWifiClient.exe](dist/XccWifiClient.exe)
- 也可以在 [Releases](../../releases) 页面下载已构建的 exe 与预览图。
- 运行环境：Windows 10 / 11（自带 .NET Framework 4.8），双击 exe 即可运行，无需安装 .NET SDK 或其他运行库。

## 功能

- **门户登录与注销**：与浏览器行为一致的 `webauth.do` 表单提交流程，自动获取会话与隐藏字段、解析返回结果；注销复用登录成功时的 `JSESSIONID` 会话及 `distoken` 等字段。
- **本地保存密码**：使用 Windows DPAPI（`CurrentUser`）加密密码并保存为 base64 密文，下次启动自动填入；支持“记住账号 / 记住密码 / 显示密码”开关。
- **学号隐私保护**：
  - 界面中的账号默认以掩码显示（例如 `20******00`）；点击账号框后直接输入完整学号即可替换，失去焦点后重新掩码。
  - 运行日志和状态条会自动把当前学号替换为掩码，不会输出完整学号。
  - 源码、样例与程序中不内置真实学号，默认账号为空。
- **断网自动检测**：按可配置间隔探测百度与谷歌；普通网络优先 ping，ping 不通时用 HTTPS 复核；若域名被解析到 `198.18.0.0/15` 等 TUN 代理 fake-ip 地址段（如 FlClash / Clash），则不信任 ICMP 的本地应答，改用 HTTPS 实际请求确认。任一目标可达即视为网络正常；每轮检测都会写入运行日志（包括网络正常时）。两者都不通时读取当前 Wi-Fi SSID，必要时自动连接 `XC-University`（最多重试 5 次），随后自动提交门户凭据登录。
- **普通开机自启**：通过当前用户 Run 项（`... --startup`）在登录后启动托盘界面，不显示主窗口，并在右下角显示托盘提示条；单实例运行，再次打开会唤醒已有窗口。
- **高优先级开机自启（管理员服务）**：界面提供“高优先级自启（管理员）”开关。开启时通过 UAC 以管理员权限安装 Windows 服务 `XccWifiClientSvc`（`start= auto`），服务在开机阶段、锁屏时以 SYSTEM 权限运行，先于普通登录启动项执行断网检测与门户自动认证。服务依赖 `WlanSvc`（WLAN AutoConfig），并会在开机后等待该服务就绪（最多 60 秒）再开始检测；开机初期网络未就绪时每 60 秒重试一次。开启前需要账号已保存（勾选“记住密码”并成功登录一次）；开启时会同时开启普通开机自启，用于登录后的托盘界面。关闭开关会通过 UAC 卸载服务并清除服务密码密文。
- **旧版服务自动更新**：如果检测到已安装的服务缺少 `WlanSvc` 依赖，打开新版客户端时会弹窗提示以管理员权限一键更新并重启服务。
- **系统托盘**：支持双击图标或右键“显示主界面”，以及真正退出程序的“退出”菜单；点击窗口 `×` 或按 Alt+F4 会先隐藏到托盘。
- **黑白磨砂界面**：无边框圆角窗口、半透明卡片、模糊背景图、浅色 / 深色主题切换；左上角头像使用校徽，主图标使用自定义 Logo。

## 使用说明

1. 双击 `XccWifiClient.exe`。
2. 门户地址已默认填好，输入学号和密码后点击“登录”（或按回车 / `Ctrl+L`）。
   - 如果此前保存过账号，账号框会以掩码显示；点击后直接输入完整学号即可替换，失焦后重新隐藏。
3. 登录结果会显示在左下状态条和右侧运行日志中。
4. 需要断网自动重连时，勾选“记住密码（本机加密保存）”与“断网自动检测”的“启用”，并成功登录一次。
5. 需要开机自启时，勾选“开机自启（隐藏到托盘）”。如果此前在任务管理器 / Windows 设置中禁用过该启动项，重新开关一次即可恢复。
6. 需要开机阶段/锁屏时提前完成网络认证，勾选“高优先级自启（管理员）”，确认 UAC 管理员授权后安装并启动 `XccWifiClientSvc` 服务；它还会同时开启普通开机自启用于登录后的托盘界面。取消勾选会再次请求管理员权限并卸载该服务。

### 界面交互

- 右上角胶囊按钮：`☾` 切换浅色 / 深色主题，`—` 最小化，`×` 隐藏到托盘。
- 左侧底部工具条：九宫格图标打开配置目录；齿轮图标显示 / 隐藏右侧设置与日志面板。
- 鼠标按住窗口空白区域可拖动无边框窗口。
- 配置文件位于 `%APPDATA%\XCCWifiClient\config.json`。

## 配置字段

| 字段 | 说明 |
| --- | --- |
| `url` | 门户地址 |
| `account` | 账号（本地配置中明文保存，界面和日志中会掩码显示） |
| `remember_account` | 是否记住账号 |
| `remember_password` | 是否保存密码 |
| `password_protected` | 当前用户级 DPAPI 加密后的密码 base64 密文 |
| `auto_monitor` | 是否启用断网自动检测 |
| `monitor_interval_minutes` | 检测间隔（分钟，支持 0.1–1440） |
| `dark_theme` | 是否使用深色主题 |
| `auto_start` | 是否开机自启（与注册表 Run 项同步） |
| `high_priority_startup` | 是否启用管理员高优先级自启服务 |
| `service_password_protected` | 服务使用的机器级 DPAPI 密码密文（仅在启用高优先级自启服务时写入） |

## 项目结构

```text
.
├─ csharp/                    # C# 源码、资源与构建脚本
│  ├─ Program.cs              # 程序入口、单实例唤醒与服务模式入口
│  ├─ MainWindow.cs           # WPF 界面、托盘、自启、账号脱敏与认证逻辑
│  ├─ UiControls.cs           # 主题与自定义控件
│  ├─ Portal.cs               # 门户登录/注销与 HTML 解析
│  ├─ NetworkRecovery.cs      # ping、Wi-Fi 检测/连接、自动认证
│  ├─ Config.cs               # JSON 配置与 DPAPI
│  ├─ AutoStart.cs            # Run 项与 StartupApproved 管理
│  ├─ ServiceStartup.cs       # 管理员高优先级启动服务（安装/卸载/后台认证）
│  ├─ SelfTest.cs             # 核心离线自测（不参与主程序编译）
│  ├─ assets/                 # Logo、图标与校徽图片
│  ├─ build-csharp.ps1        # 构建脚本
│  └─ app.manifest
├─ samples/                   # 自测用抓包样例（已脱敏）
├─ dist/XccWifiClient.exe     # 预编译程序
├─ gui_preview.png            # 浅色界面预览
├─ gui_preview_dark.png       # 深色界面预览
└─ .github/workflows/build.yml
```

## 构建

构建只需要 Windows 10/11 自带的 .NET Framework 4.8 与 `csc.exe`，不需要安装 .NET SDK：

```powershell
powershell -ExecutionPolicy Bypass -File .\csharp\build-csharp.ps1
```

脚本会调用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，引用 WPF、WinForms、System.Drawing 与 System.ServiceProcess 程序集，以 `/target:winexe` 编译，并通过 `/win32icon` 设置图标、`/resource` 嵌入 `logo.png`、`app.ico` 与两版校徽图片。生成的 `XccWifiClient.exe` 位于仓库根目录。

GitHub Actions 工作流 [`.github/workflows/build.yml`](.github/workflows/build.yml) 会在推送 / Pull Request 时自动执行同样的构建，并上传 `XccWifiClient` 构建产物。

核心自测位于 `csharp/SelfTest.cs`，可单独编译为控制台程序，运行参数传入 `samples/webauth_response.html` 路径。

## 已验证

- C# 核心自测：HTML 表单/结果解析、DPAPI 加解密往返与篡改拒绝、配置读写（含中文密码）、断网恢复六个分支、`wlanuserip` 替换/追加，全部通过。
- 本地模拟门户 HTTP 测试：GET 表单、POST 登录、Cookie 会话、复用会话注销、错误密码失败提示，全部通过。
- 账号脱敏测试：界面掩码显示、输入新账号、失焦重新掩码、日志与状态条自动脱敏，全部通过。
- 高优先级自启测试：机器级 DPAPI 加解密、服务配置读写、非管理员安装被拒绝并返回“需要管理员权限”、`sc` 创建参数格式与 `WlanSvc` 依赖、旧服务依赖检测、界面开关与提示；实际安装/卸载通过 UAC 管理员授权完成。
- 服务时序修复：针对开机日志中 `WlanSvc` 未就绪导致首次连接失败的问题，添加服务依赖和启动后等待逻辑，并提供旧服务一键更新提示。
- 自动检测探测测试：FlClash TUN fake-ip 环境下能识别 `www.baidu.com` / `www.google.com` 的 `198.18.0.x` 解析并通过 HTTPS 确认在线；目标不可达时返回不可达，不再把 TUN 本地 ICMP 应答误判为在线。

## 注意

- 门户的 `/webauth.do`、`/webdisconn.do` 为 HTTP 明文传输，密码会以明文表单发送，这是门户本身机制。
- 门户服务端以实际请求来源 IP 为准，界面提供“使用本机 IP”按钮来替换 URL 中的 `wlanuserip`。
- 账号不会内置在程序中，首次使用请自行输入；本地配置文件 `%APPDATA%\XCCWifiClient\config.json` 中的账号为明文，请勿分享该文件。
- 高优先级自启服务名为 `XccWifiClientSvc`，服务日志位于 `%ProgramData%\XCCWifiClient\service.log`；也可以在管理员命令行中运行 `XccWifiClient.exe --install-service` / `--uninstall-service` 手动管理。
- 启用高优先级自启服务时，会在用户配置文件中额外写入一份机器级 DPAPI 加密的服务密码密文（`service_password_protected`），供 SYSTEM 服务在锁屏/登录前自动认证；卸载服务时会清除该字段。
- 界面风格灵感来自[PCL-Living-Fork](https://github.com/DDZmumo/PCL-Living-Fork)；本项目的认证、网络与界面代码均为独立实现。
