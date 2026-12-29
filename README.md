<div align="center">

<img src="assets/app.png" width="112" alt="icon" />

# 校园网自动登录 · CampusNet AutoLogin

**轻量、免安装的 Dr.COM 校园网自动登录小工具 —— 开机自动认证，掉线自动重连**

[![Release](https://img.shields.io/github/v/release/akapofoo/CampusNetAutoLogin?style=flat-square&label=release&color=2563eb)](https://github.com/akapofoo/CampusNetAutoLogin/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/akapofoo/CampusNetAutoLogin/total?style=flat-square&color=16b981)](https://github.com/akapofoo/CampusNetAutoLogin/releases)
[![License](https://img.shields.io/github/license/akapofoo/CampusNetAutoLogin?style=flat-square&color=16b981)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?style=flat-square&logo=windows11&logoColor=white)](#系统要求)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?style=flat-square&logo=dotnet&logoColor=white)](#从源码构建)
[![C#](https://img.shields.io/badge/C%23-WinForms-239120?style=flat-square&logo=csharp&logoColor=white)](src/)

</div>

---

每天早上打开电脑，第一件事是先连 Wi-Fi、再打开浏览器、等认证页弹出来、输账号密码、选运营商……**这个只有 90 KB 的小工具，就是来替你干这件事的。**

`CampusNetAutoLogin` 常驻在系统托盘里：开机后自动完成 Dr.COM 校园网认证；上网途中一旦掉线，它会在后台悄悄重连；登录成功或失败，右下角会弹出通知卡片。没有安装程序、没有后台服务、没有第三方依赖 —— 一个 `exe` 加一份配置就能用。

## ✨ 功能特性

- **开机自动登录** —— 登录 Windows 后自动启动并完成认证，无需打开浏览器
- **掉线自动重连** —— 后台按状态智能轮询（已连接时 60 秒一次），失败自动重试
- **系统托盘常驻** —— 关闭窗口只是缩到右下角托盘，双击图标或桌面快捷方式即可唤回
- **桌面通知卡片** —— 登录成功（绿色 ✓）或失败（红色 !）时右下角弹出通知，6 秒后自动消失
- **首次使用向导** —— 第一次运行引导填写账号、密码、运营商与登录页地址，IP 自动识别
- **密码加密保存** —— 使用 Windows 凭据接口（DPAPI，当前用户级）加密，`config.json` 中不保存明文密码
- **轻量单文件** —— 单个 exe 约 90 KB，免安装、不写系统目录，仅依赖系统自带的 .NET Framework 4.x
- **源码透明** —— 全部源码在 [`src/`](src/) 下，无混淆、无第三方库、无遥测

## 🖼️ 界面预览

| 主界面 | 首次使用向导 |
| :---: | :---: |
| <img src="docs/screenshots/main.png" width="410" alt="主界面" /> | <img src="docs/screenshots/settings.png" width="370" alt="首次使用" /> |

<p align="center">
  <img src="docs/screenshots/toast.png" width="420" alt="登录通知" />
  <br />
  <sub>登录成功 / 失败时的右下角通知卡片（截图中的账号与 IP 均为演示数据）</sub>
</p>

## 📥 下载与安装

### 系统要求

| 项目 | 要求 |
| --- | --- |
| 操作系统 | Windows 10 / Windows 11（64 位） |
| 运行环境 | .NET Framework 4.x（Windows 10 / 11 已自带，无需另外安装） |
| 网络 | 已连接学校校园网（有线 / 无线均可），且校园网使用 Dr.COM 认证门户 |
| 磁盘 | 约 200 KB（单个 exe + 配置文件） |

### 安装（三步）

1. 前往 [Releases](https://github.com/akapofoo/CampusNetAutoLogin/releases/latest) 下载 `CampusNetAutoLogin-v1.1.0.zip`
2. 解压到任意文件夹（建议放在“文档”“桌面”或 D / E 盘，**不要放在 `C:\Program Files`**，否则可能没有写入配置和日志的权限）
3. 双击 `CampusNetLogin.exe`，在“首次使用”窗口中填写：
   - **账号 / 密码**：你自己的校园网账号和密码
   - **运营商**：选你平时登录校园网时选的那一项（校园网 / 中国移动 / 中国电信）
   - **登录页地址**：保持默认 `10.10.20.2` 即可
4. 点击 **保存**，程序会自动登录一次，并弹出结果通知。IP 无需填写，程序会自动识别。

> [!TIP]
> 想放到桌面的话：右键 `CampusNetLogin.exe` → 发送到 → 桌面快捷方式。解压后尽量不要再移动文件夹；如果移动了，重新打开一次程序会自动修正开机启动路径。

## 🚀 使用方法

### 主界面

| 区域 | 说明 |
| --- | --- |
| 状态卡片 | 实时显示连接状态、本机在校园网中的 IP、上次登录时间，圆点颜色代表状态（绿 = 已连接，黄 = 等待 / 尚未登录，红 = 失败） |
| 账号行 | 显示脱敏后的账号与运营商，右侧 **设置** 可修改账号、密码、运营商、登录页地址 |
| **立即登录** | 马上执行一次“检测 + 登录”（后台线程同时也会继续守护） |
| **检测网络** | 只检查当前网络状态，不发送登录请求 |
| **运行日志** | 显示最近 200 行日志，右侧“清空”仅清空界面显示，不会删除 `app.log` |
| 开机自动登录（推荐） | 勾选后写入当前用户的启动项，下次登录 Windows 时自动启动 |
| 启动时最小化到托盘 | 开机自启时直接隐藏到托盘，不弹主窗口 |
| **退出** | 彻底退出程序；直接点窗口右上角 × 只是缩到托盘 |

### 状态与重试节奏

程序内部是一个状态机，每次检测后根据结果决定下一次检测的等待时间：

| 检测结果 | 界面状态 | 下次检测 |
| --- | --- | :---: |
| 网络已经可以上网，无需登录 | 已连接 | 60 秒 |
| 登录成功 | 登录成功 | 15 秒 |
| 账号已在其它设备登录（在线） | 已在线 | 60 秒 |
| 账号或密码错误等认证失败 | 登录失败 | 5 分钟 |
| 未填写账号密码 | 请先设置账号 | 60 秒 |
| 连不上校园网登录页（还没连 Wi-Fi / 不在校园网） | 等待校园网… | 20 秒 |
| 网络异常 | 网络未就绪 | 20 秒起指数退避，最长 80 秒 |

### 开机自启

- 开启方式：主界面勾选 **开机自动登录（推荐）**，或托盘右键菜单勾选 **开机自动登录**
- 实现位置：当前用户注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`，值名 `CampusNetAutoLogin`
- 关闭方式：在主界面取消勾选 **开机自动登录（推荐）**，或双击 `卸载.bat`（结束进程 + 删除启动项）

### 修改账号 / 密码

主界面 → **设置** → 修改后保存。保存后程序会立即用新配置尝试登录一次。

### 卸载

1. 双击文件夹里的 `卸载.bat`（结束进程并删除开机启动项）
2. 删除整个文件夹即可。本工具没有使用 Windows 安装程序，不会在系统目录留下文件

## ⚙️ 配置说明

配置文件 `config.json` 与程序位于同一目录，首次运行自动生成：

| 字段 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `version` | int | `1` | 配置格式版本 |
| `account` | string | `""` | 校园网账号 |
| `password_protected` | string | `""` | 经过 Windows DPAPI（当前用户）加密的密码，Base64 文本 |
| `portal` | string | `"10.10.20.2"` | 登录页地址（可带端口，`http://` 前缀会被自动去掉） |
| `operator` | int | `1` | 运营商：`0` 校园网 / `1` 中国移动 / `2` 中国电信（对应登录参数 `R3`） |
| `auto_start` | bool | `true` | 是否开机自动登录 |
| `start_minimized` | bool | `true` | 自启动时是否直接最小化到托盘 |
| `program_index` / `page_index` | string | 内置默认值 | 门户页面参数，每次登录前会尝试从门户 `loadConfig` 接口自动刷新 |
| `last_ip` | string | `""` | 最近一次成功登录时本机的校园网 IP |
| `last_login` | string | `""` | 最近一次登录成功的时间（`yyyy-MM-dd HH:mm:ss`） |

> [!NOTE]
> `password_protected` 由 Windows 凭据接口用**当前 Windows 用户**的密钥加密，换一个用户或换一台电脑都无法解密。这也是为什么**不要把 `config.json` 和 `app.log` 发给别人**。

## 🔐 隐私与安全

**它只访问这几个地址：**

| 地址 | 用途 |
| --- | --- |
| `http://10.10.20.2/a79.htm`、`http://10.10.20.2:803/eportal/portal/page/loadConfig` | 读取校园网认证门户页面，解析本机在校园网中的 IP 与页面参数 |
| `http://10.10.20.2/drcom/login?...` | 提交账号、密码与运营商，完成认证 |
| `http://www.baidu.com`、`http://www.163.com` | 仅用于判断“当前是否能正常上网”，据此决定是否需要登录 |

- **不联网上传任何数据**：没有统计、没有遥测、没有自动更新、没有第三方依赖库
- **密码不落明文**：`config.json` 只保存 DPAPI 加密后的 `password_protected`，只有当前 Windows 用户能解密
- **日志不含密码**：`app.log` 记录的是运行状态、门户地址与本机 IP；分享日志求助前建议自行打码
- **登录请求走 HTTP**：与你在浏览器里打开认证页登录时完全一致，流量只发生在你与校园网内网门户之间
- **普通权限运行**：`app.manifest` 声明 `asInvoker`，不需要管理员权限，不写 `Program Files`、不装服务
- **可审计**：源码集中在 [`src/`](src/) 的 9 个 `.cs` 文件，可自行通读或重新编译

## 🧠 工作原理

```
启动 / 到达检测周期
        │
        ▼
┌───────────────────────┐   能上网    ┌────────────────────────┐
│ 探测外网是否可达        │───────────▶│ 状态：已连接             │
│ (baidu.com / 163.com) │            │ 60 秒后再检测            │
└───────────┬───────────┘            └────────────────────────┘
            │ 不能上网
            ▼
┌───────────────────────┐  门户不可达  ┌────────────────────────┐
│ GET 门户页 /a79.htm    │───────────▶│ 状态：等待校园网…        │
│ 解析 v46ip / ss5       │            │ 20 秒后重试              │
└───────────┬───────────┘            └────────────────────────┘
            │ 拿到本机在校园网中的 IP
            ▼
┌─────────────────────────────────────────────────────────────┐
│ GET http://<portal>:803/eportal/portal/page/loadConfig      │
│ 获取（或刷新）program_index、page_index 页面参数              │
└───────────┬─────────────────────────────────────────────────┘
            ▼
┌─────────────────────────────────────────────────────────────┐
│ 等待 4 秒让认证服务就绪                                       │
│ GET http://<portal>/drcom/login?callback=dr1003              │
│     &DDDDD=账号&upass=密码&R3=运营商&wlan_user_ip=IP ...      │
└───────────┬─────────────────────────────────────────────────┘
            ▼
      result = 1 ? ── 是 ──▶ 轮询在线状态（最多 15 秒）──▶ 状态：登录成功（15 秒后再检测）
            │ 否
            ├─ 返回 waitsec 冷却提示 ──▶ 等待后重试（最多 3 次）
            └─ 其它失败 ──▶ 状态：登录失败（5 分钟后重试）
```

**核心实现**（[`src/PortalClient.cs`](src/PortalClient.cs)）：

1. **连通性探测**：请求 `baidu.com` / `163.com`，响应 200 且正文包含站点关键字即认为网络已通——此时程序不会向门户发送任何登录请求（换到家里、手机热点也不会误登录）。
2. **识别本机 IP**：Dr.COM 门户页会把客户端 IP 写在 JavaScript 变量 `v46ip` / `ss5` 里，正则提取；提取不到时用 UDP 套接字 `Connect(portal:80)` 取本地出口地址兜底。
3. **获取页面参数**：请求 `:803/eportal/portal/page/loadConfig`（`wlan_user_ip` 为 IP 的 Base64），拿到 `program_index`、`page_index` 并缓存到配置。
4. **提交登录**：按 Dr.COM eportal（`jsVersion=4.5.1`）的 `drcom/login` 接口拼装查询参数，包括 `DDDDD`（账号）、`upass`（密码）、`R3`（运营商）、`wlan_user_ip`、`operate=portal_login` 等。
5. **解析结果**：返回 JSON 中 `result=1` 或 `ok` 为成功；`msga` 含 `online` 视为“账号已在线”；`waitsec` / `error5` 触发等待重试；其它 `msg` 错误码（如密码错误、账号锁定、余额不足）会翻译成中文提示。
6. **确认生效**：登录接口成功后最多轮询 15 秒外网连通性；即便数据网络生效稍慢，也会给出“登录成功，网络正在生效”的提示而不是报错。
7. **后台守护**：[`src/MainForm.cs`](src/MainForm.cs) 的工作线程按上表节奏循环执行 `CheckAndLogin`，结果推送到界面状态、托盘提示与通知卡片。

## 🛠️ 从源码构建

项目只使用 **.NET Framework 4.x** 自带的类库（`System.Windows.Forms`、`System.Drawing`、`System.Web.Extensions`、`System.Security`），**不需要安装 Visual Studio，也不需要 .NET SDK**。

```bat
:: 标准版（单用户）
scripts\build.bat

:: CLEAN_BUILD 模式：使用独立的单实例互斥体名，适合分发给多人各自使用
scripts\build.bat clean
```

构建产物输出到 `dist\CampusNetLogin.exe`。构建脚本实际执行的命令（也可手动运行）：

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe ^
  /platform:anycpu /optimize+ /codepage:65001 ^
  /out:dist\CampusNetLogin.exe ^
  /win32icon:assets\app.ico /win32manifest:src\app.manifest ^
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /r:System.Web.Extensions.dll /r:System.Security.dll ^
  src\AppConfig.cs src\Controls.cs src\Logger.cs src\MainForm.cs src\Native.cs ^
  src\PortalClient.cs src\Program.cs src\SettingsForm.cs src\ToastForm.cs
```

> [!TIP]
> 发布版本编译时**不要**定义 `CLEAN_BUILD`；该条件编译宏只改变单实例互斥体的名称（`Local\CampusNetAutoLogin` → `Local\CampusNetAutoLogin_Clean`），用于让分发给舍友的多个副本与自己的副本互不干扰。

## 📁 项目结构

```text
CampusNetAutoLogin
├─ src/                          C# 源码（.NET Framework 4.x / WinForms）
│  ├─ Program.cs                 入口：单实例互斥体、--autostart 参数、DPI 感知
│  ├─ MainForm.cs                主界面、托盘、通知调度、后台守护线程与状态机
│  ├─ SettingsForm.cs            设置窗口 / 首次使用向导
│  ├─ ToastForm.cs               右下角通知卡片（6 秒自动关闭、点击关闭）
│  ├─ Controls.cs                自绘圆角按钮与圆角面板
│  ├─ PortalClient.cs            Dr.COM 门户探测、登录协议与响应解析
│  ├─ AppConfig.cs               配置读写、DPAPI 密码加解密、开机自启注册表
│  ├─ Logger.cs                  日志（1 MB 自动轮转为 app.log.old）
│  ├─ Native.cs                  Win32 API 声明（FindWindow / PostMessage / DPI）
│  └─ app.manifest               Windows 清单（asInvoker 普通权限）
├─ assets/                       图标与生成脚本
│  ├─ app.ico                    多尺寸程序图标
│  ├─ app.png                    图标源图（1024×1024）
│  └─ make_icon.py               用 Pillow 重新生成图标
├─ docs/                         使用说明与界面截图
│  ├─ 使用说明.txt                随 Release 分发的纯文本说明
│  └─ screenshots/               界面截图（演示数据）
├─ scripts/
│  ├─ build.bat                  一键编译脚本
│  └─ 卸载.bat                    取消开机自启并退出程序
├─ .gitignore
├─ LICENSE                       MIT
└─ README.md
```

## ❓ 常见问题

<details>
<summary><b>1. 我们学校的登录页不是 10.10.20.2，能用吗？</b></summary>

在“设置 → 登录页地址”里改成你们学校的认证门户 IP / 域名即可。本工具实现的是 **Dr.COM eportal**（`/drcom/login` + `:803/eportal/portal/page/loadConfig`）这一套通用协议，同款门户基本通用；不同厂商或不同版本的门户不保证适用。
</details>

<details>
<summary><b>2. 日志里提示“等待认证服务就绪”/“认证服务器要求等待 N 秒”是怎么回事？</b></summary>

Dr.COM 在你主动退出登录后有短暂冷却（`waitsec < 3` 之类）。程序会在提交前先等 4 秒，若仍被要求等待则按服务器给的秒数休眠后重试（最多 3 次），属于正常流程，不用处理。
</details>

<details>
<summary><b>3. 把电脑带到家里 / 开手机热点，它会不会乱发登录请求？</b></summary>

不会。程序先探测 `baidu.com` / `163.com`，能正常上网就只显示“已连接”，不会访问校园网门户；检测不到门户时也只是显示“等待校园网…”并安静重试。
</details>

<details>
<summary><b>4. 开机后没有自动登录？</b></summary>

- 开机自启是在**登录 Windows 账户之后**才触发，锁屏界面阶段不会运行；
- 确认主界面“开机自动登录（推荐）”已勾选，并且已经保存过账号密码；
- 移动过程序文件夹后，重新打开一次主程序会自动把启动项路径修正到新位置；
- 也可以看 `app.log` 里是否有“程序已启动（开机自启动）”。
</details>

<details>
<summary><b>5. Windows 提示“Windows 已保护你的电脑”或安全软件拦截？</b></summary>

这是未购买代码签名证书的独立小工具常见的 SmartScreen 提示，点“更多信息 → 仍要运行”即可；安全软件拦截时请选择允许 / 添加信任。程序全部源码公开，可自行审计或按上文重新编译。
</details>

<details>
<summary><b>6. 登录失败怎么排查？</b></summary>

先看界面状态和 `app.log` 最后几十行：`账号或密码错误` 请检查账号、密码和运营商是否选对（移动用户选“中国移动”）；`没有检测到校园网登录页` 请确认电脑已经连上校园网 Wi-Fi / 网线；`认证服务器要求稍等` 属于冷却重试，等待即可。
</details>

<details>
<summary><b>7. 为什么不能和别人共用同一个账号？</b></summary>

Dr.COM 账号通常限制同时在线上限，多台设备登录会互相顶下线。请每个人使用自己的账号；如需分发给舍友，可用 `scripts\build.bat clean` 构建独立互斥体版本。
</details>

<details>
<summary><b>8. 怎么彻底卸载？会残留什么？</b></summary>

双击 `卸载.bat`（结束进程并删除开机启动项），然后删除整个文件夹即可。若之前创建过桌面快捷方式，把快捷方式一并删除；除此之外不写系统目录、不装服务、不写其它注册表项。
</details>

## 📝 更新日志

### v1.1.0 — 2026-10-31

- 首次开源发布（源码 + Release 可执行文件）
- 开机自动登录、掉线自动重连、系统托盘常驻、桌面通知卡片
- 首次使用向导、设置窗口（账号 / 密码 / 运营商 / 登录页地址）
- Windows DPAPI（当前用户级）密码加密保存
- `CLEAN_BUILD` 条件编译：独立单实例互斥体，方便多人各自使用

## 🙏 致谢

- 登录协议基于 Dr.COM eportal 门户前端脚本的公开行为整理实现
- 项目代码在 AI 编程工具 **DeepSeek Harness** 的协助下完成，并整理开源

## ⚠️ 免责声明

- 本项目为个人学习与自用工具，**仅限用于本人的校园网账号**，请遵守所在学校的校园网使用管理规定。
- 本项目与 Dr.COM 公司及任何学校官方无关，未获得其授权或认可。
- 软件按“现状（AS IS）”提供，不附带任何明示或暗示的担保；因使用本软件产生的任何直接或间接后果由使用者自行承担。

## 📄 开源许可

本项目基于 [MIT License](LICENSE) 开源，欢迎 Issue / PR。