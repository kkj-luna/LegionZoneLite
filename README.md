# LegionZoneLite

面向联想拯救者笔记本的非官方 Windows 控制台。集中查看硬件状态、切换性能模式和管理本地调校方案，不包含游戏库、广告或账号系统。

> **开发中。** 当前联想专用硬件控制仅针对机型代码 `83VK` 开放。其他机型可用功能取决于 Windows、驱动和固件。请勿通过修改机型判断来强行启用写入。

## 功能与限制

- **资源监控**：CPU、GPU、内存、存储等。温度、频率、功耗和转速以设备能提供的数据为准。
- **性能模式**：安静、均衡、野兽、自定义，支持 Fn+Q 状态同步。支持超能模式的设备可在自定义菜单中查看官方预设。
- **设备控制**：显卡模式、充电策略、触摸板、Windows 电源模式等，按设备能力开放。
- **本地方案**：按固件提供的可选档位调整 CPU / GPU 参数。保存方案与应用到硬件是两个独立操作。
- **风扇曲线**：支持拖动节点并保存本地预览，**尚不支持将自定义曲线写入风扇控制器**。全速风扇是独立开关。
- **界面主题**：暗黑电竞、现代简约。现代简约可在右上角或主题设置中切换浅色和深色，并记住上次选择。

## 从源码运行

在 Windows 上安装 .NET 10 SDK（支持 WPF 桌面开发），从仓库根目录运行 PowerShell：

```powershell
dotnet build .\LegionZoneLite.csproj -c Release
.\bin\Release\LegionZoneLite.exe
```

部分联想接口需要管理员权限，因此直接启动 `LegionZoneLite.exe` 时会请求管理员权限。如果 Windows 显示用户账户控制（UAC）提示，取消授权将不会启动程序。调校前请保存工作、接入合适的电源适配器，并核对确认框中的参数。更改功耗限制可能增加发热、噪声或导致不稳定。请勿同时使用多个工具写入同一硬件设置。

## 运行已构建的程序

`dotnet build` 的产物和 CI 自动构建生成的文件**不自带运行时**，目标电脑需要已安装 **.NET 10 桌面运行时（Desktop Runtime，x64）**。没有安装时双击 `LegionZoneLite.exe`，Windows 会提示需要安装 .NET。可从 [dotnet.microsoft.com/download/dotnet/10.0](https://dotnet.microsoft.com/download/dotnet/10.0) 下载 “.NET Desktop Runtime 10.0”（x64）。已安装 .NET 10 SDK 的电脑无需另行安装。

## 离线界面检查

使用模拟数据检查方案列表、主题和模式渲染，不用于验证真实硬件写入：

```powershell
dotnet .\bin\Release\LegionZoneLite.dll --check-gallery
dotnet .\bin\Release\LegionZoneLite.dll --preview-modes .\obj\preview
```

配置保存在 `%LOCALAPPDATA%\LegionZoneLite\`，未处理的异常会记录到同一目录下的 `error.log`。本项目使用 C# 和原生 WPF；源码仓库不包含编译产物、个人方案或本机调试脚本。

## 目录结构

| 路径 | 内容 |
| --- | --- |
| `LegionZoneLite.csproj` | 项目入口，保留在根目录，方便直接构建 |
| `src/App/` | `Program.cs`：启动窗口或分发命令行检查与预览参数 |
| `src/UI/` | 窗口与采样调度（`MainWindow.cs`）、导航（`Navigation.cs`）、Fn+Q 状态同步（`Realtime.cs`）、写入确认（`HardwareChanges.cs`） |
| `src/UI/Dashboard/`、`src/UI/Devices/` | 两套主题的首页、设备信息和内屏设置 |
| `src/UI/Tuning/` | 方案列表、参数编辑和风扇曲线预览 |
| `src/UI/Themes/`、`src/UI/Components/` | 主题设置、配色及跨页面共享的控件和模式入口 |
| `src/Hardware/` | 硬件快照、联想固件与充电接口、NVIDIA、Windows 电源和内屏控制 |
| `src/Monitoring/` | 系统资源采集、历史数据和 CPU 频率估算 |
| `src/Storage/` | 主题与内屏偏好（`AppSettings.cs`）、本地方案读写（`ProfileStore.cs`） |
| `src/Diagnostics/` | 离线界面检查、只读硬件自检和预览导出 |

## 许可证

本项目采用 GNU 通用公共许可证第 3 版（仅第 3 版，`GPL-3.0-only`）。完整条款见 [LICENSE](LICENSE)。
