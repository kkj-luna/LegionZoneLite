# Legion Zone 接口与协议梳理

对联想 Legion Zone 3.0.1.12093 的只读逆向梳理，目标是弄清它如何控制硬件、用什么接口和协议，为编写轻量替代品 [LegionZoneLite](../README.md) 提供依据。

- 调查对象：Legion Zone 3.0.1.12093，安装于 `%ProgramFiles(x86)%\Lenovo\LegionZone`
- 目标机器：Lenovo Legion Y7000X IAX11（MTM 83VK，BIOS UFCN29WW），Windows 11 26200
- 调查日期：2026-12-26；**全程只读**，未运行 Legion Zone 程序、未改注册表/服务/文件、未调用任何写入类 WMI 方法
- 已剔除序列号、MAC、令牌、UUID、Wi-Fi 名、用户名及本机用户目录路径等个人数据

## 目录

| 篇 | 内容 |
| --- | --- |
| [01 架构与组件清单](01-架构与组件清单.md) | 进程/服务/插件/目录结构，提权启动链路，SmartEngine SDK，哪些组件与替代品有关 |
| [02 硬件控制接口：WMI](02-硬件控制接口-WMI.md) | **核心篇**。48 个 `LENOVO_*` 类、`GAMEZONE_DATA` 52 个方法、feature ID 编码与官方名称表、能力位、风扇表、事件、调用 JSON、已知坑 |
| [03 驱动与设备接口](03-驱动与设备接口.md) | `\\.\EnergyDrv`（充电/Fn 锁）IOCTL 与命令、`\\.\LnCoolit`（WinRing0 系）、NVAPI/ADLX/XTU、电源与显示 API |
| [04 进程间通信与插件协议](04-进程间通信与插件协议.md) | `LZPlugin*` ABI、前端三种桥（`window.LegionZone` / postMessage / `jsbridge`）、PWMI JSON、SmartEngine、PCM、IPCHost、MCP |
| [05 运行时状态与存储](05-运行时状态与存储.md) | 注册表、ProgramData、WMI 缓存、日志格式与解码、加密数据库、电源方案 |
| [06 Legion Zone 行为逻辑](06-LegionZone行为逻辑.md) | 模式切换/超能/自定义/电源联动/充电/显卡模式/游戏联动，附真实调用序列 |
| [07 对替代品的建议与差距](07-对替代品的建议与差距.md) | 与现有 LegionZoneLite 逐项对照、可补充接口、不做清单、验证顺序 |
| [附录 A 证据索引](附录A-证据索引.md) | 组件来源、导出表、方法名清单、IOCTL 反汇编片段、日志样例、开源参考、MCP tool 清单、次要程序一览 |
| [附录 B 本机 BIOS 能力表](附录B-本机BIOS能力表.md) | 由 Legion Zone 缓存直接生成的完整能力数值与风扇表 |

## 十条要点

1. **硬件控制全部走 BIOS 的 ACPI-WMI**：`root\wmi` 下 48 个 `LENOVO_*` 类由 Windows 自带的 `wmiacpi.sys` 提供，不依赖 Legion Zone 的任何服务或 DLL。
2. **必须管理员**：非管理员连实例都读不到（实测全部“拒绝访问”）。Legion Zone 用 SYSTEM 服务 `LZService` 拉起提权的托盘与主窗口来绕过 UAC；该服务不做任何硬件读写。
3. **本机是新式 feature-ID 接口**：读写都用 `LENOVO_OTHER_METHOD.GetFeatureValue / SetFeatureValue(IDs, value)`，没有旧 BIOS 的具名功耗方法。Legion Zone 官方的 68 项 ID→名称表已完整恢复。
4. **模式值**：1 安静、2 均衡、3 野兽、**224 超能、255 自定义**。超能在 Legion Zone 内部就是“自定义配置 #2”。
5. **本机能力**：PL2 65/80/100/120 W、PL1 45/65/90/100 W（安静/均衡/野兽/超能）、cTGP 45–115 W 离散档、CPU 温度墙 103 °C、GPU 87 °C；风扇表 5 模式 × 3 传感器 × 10 节点。
6. **充电模式走 `\\.\EnergyDrv`**（`AcpiVpc.sys`，IOCTL `0x831020F8`，命令 3/5/7/8 = 养护开/关、快充开/关）；读取也可用 WMI `GetPowerChargeMode`。
7. **Legion Zone 自带 WinRing0 系驱动** `LnCoolit.sys`（SYSTEM_START 常驻），仅用于读 CPU 温度——替代品不需要。
8. **前端是 CEF + 原生插件**：JS 经 `window.LegionZone.nativeCall(module, method, json)` 调 `plugin\*.dll`，WMI 调用以 JSON 形式经 `PWMI.dll` 转发，单次 10–20 ms。
9. **行为可借鉴**：事件只作提示、以回读为准；能力表缓存并按 BIOS 版本失效；自定义参数先整份保存再在 255 模式下发；电源模式联动默认关闭。
10. **高风险未验证项**：风扇曲线写入（`Fan_Set_Table`，其他机型有写入后断电的公开案例）、GPU/CPU 超频——在取得 UFCN BIOS 的可靠依据前不要尝试。

## 证据标记

| 标记 | 含义 |
| --- | --- |
| 〔实测〕 | 本次在真机上的只读查询（WMI 元数据、注册表、服务、驱动、管道、`powercfg`） |
| 〔静态〕 | 二进制字符串 / 导出表 / 反汇编（未运行） |
| 〔前端〕 | `localhtml\js\*.js` 静态阅读 |
| 〔缓存〕 | Legion Zone 自己缓存的 WMI 结果（`%ProgramData%\Lenovo\LENOVO_ZONE\Data\LZKVFile`） |
| 〔日志〕 | 解码后的 Legion Zone 日志（2026-06，LZ 2.0.x 时期） |
| 〔开源〕 | LenovoLegionToolkit / legion-linux 源码 |
| 〔推断〕 | 由上述证据推出，尚未在真机验证 |

## 未验证事项

- 管理员身份下的实时 WMI 实例读取（能力表数值来自 Legion Zone 缓存，缓存于 2026-12-25 / 10-28）。
- 若干未命名 ID 的含义、`GetPowerChargeMode()==2` 在超能检查中的语义、`Fan_Set_Table` 在本机 BIOS 上的字节语义。
- Legion Zone 3.0.1 的运行时日志（详细日志止于 6 月的 2.0.x）。
- MCP 各 tool 的描述与 `inputSchema`（本机缺少 `mcptools.cfg`）；安装器 `LZInstall.exe` 的 7z 负载未解包。
- 完整清单见 [07 篇 7.7](07-对替代品的建议与差距.md)。

## 复现只读查询

以下命令均为只读，可在 PowerShell 中复核（WMI 实例需管理员）：

```powershell
# 类定义（非管理员即可）
Get-CimClass -Namespace root\wmi -ClassName LENOVO_* | Select-Object CimClassName
Get-CimClass -Namespace root\wmi -ClassName LENOVO_GAMEZONE_DATA | Select-Object -ExpandProperty CimClassMethods

# 实例（需管理员）
Get-CimInstance -Namespace root\wmi -ClassName LENOVO_CAPABILITY_DATA_01
Get-CimInstance -Namespace root\wmi -ClassName LENOVO_DISCRETE_DATA
Get-CimInstance -Namespace root\wmi -ClassName LENOVO_FAN_TABLE_DATA

# 组件与驱动
Get-CimInstance Win32_Service | Where-Object Name -match 'LZ|GAService|LenovoSmart|LenovoLighting'
Get-CimInstance Win32_SystemDriver | Where-Object Name -in 'AcpiVpc','LnCoolit','WmiAcpi'
```

WMI 调用方式、JSON 报文与回读时序见 [02 篇 2.12](02-硬件控制接口-WMI.md)；Legion Zone 缓存文件的解析结果见[附录 B](附录B-本机BIOS能力表.md)。
