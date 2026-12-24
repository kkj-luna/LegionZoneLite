# LegionZoneLite

面向联想拯救者笔记本的非官方 Windows 控制台。集中查看硬件状态、切换性能模式和管理本地调校方案，不包含游戏库、广告或账号系统。

> **开发中。** 当前联想专用硬件控制仅针对机型代码 `83VK` 开放。其他机型可用功能取决于 Windows、驱动和固件。请勿通过修改机型判断来强行启用写入。

## 功能与限制

- **资源监控**：CPU、GPU、内存、存储等。温度、频率、功耗和转速以设备能提供的数据为准。
- **性能模式**：安静、均衡、野兽、自定义，支持 Fn+Q 状态同步。支持超能模式的设备可在自定义菜单中查看官方预设。
- **设备控制**：显卡模式、充电策略、触摸板、Windows 电源模式等，按设备能力开放。
- **本地方案**：按固件提供的可选档位调整 CPU / GPU 参数。保存方案与应用到硬件是两个独立操作。
- **风扇曲线**：支持拖动节点并保存本地预览，**尚不支持将自定义曲线写入风扇控制器**。全速风扇是独立开关。
- **界面主题**：暗黑电竞、现代简约。

## 从源码运行

在 Windows 上安装 .NET 10 SDK（支持 WPF 桌面开发），从仓库根目录运行 PowerShell：

```powershell
dotnet build .\LegionZoneLite.csproj -c Release
.\bin\Release\LegionZoneLite.exe
```

部分联想接口需要管理员权限。调校前请保存工作、接入合适的电源适配器，并核对确认框中的参数。更改功耗限制可能增加发热、噪声或导致不稳定。请勿同时使用多个工具写入同一硬件设置。

## 离线界面检查

使用模拟数据检查方案列表、主题和模式渲染，不用于验证真实硬件写入：

```powershell
dotnet .\bin\Release\LegionZoneLite.dll --check-gallery
dotnet .\bin\Release\LegionZoneLite.dll --preview-modes .\obj\preview
```

配置保存在 `%LOCALAPPDATA%\LegionZoneLite\`。本项目使用 C# 和原生 WPF；源码仓库不包含编译产物、个人方案或本机调试脚本。

## 目录结构

| 路径 | 内容 |
| --- | --- |
| `LegionZoneLite.csproj` | 项目入口，保留在根目录，方便直接构建 |
| `src/UI/` | 主窗口、主题、性能模式、设备控制、方案管理与风扇曲线 |
| `src/Hardware/` | 联想固件接口、设备信息、Windows 电源和内屏刷新率 |
| `src/Monitoring/` | 资源采样、CPU 频率、Fn+Q 事件与后台回读 |

## 许可证

本项目采用 GNU 通用公共许可证第 3 版（仅第 3 版，`GPL-3.0-only`）。完整条款见 [LICENSE](LICENSE)。
