# 02 · 硬件控制接口：WMI（ACPI-WMI / BIOS）

> 适用环境：Legion Zone 3.0.1.12093 · Legion Y7000X IAX11（MTM 83VK，BIOS UFCN29WW）· Windows 11 26200。调查日期 2026-12-26。
> 证据标记：**〔实测〕** 本次在真机上只读查询；**〔静态〕** 二进制字符串/导出表/反汇编；**〔缓存〕** Legion Zone 自己缓存的 WMI 结果；**〔日志〕** 解码后的 Legion Zone 日志（2026-06，旧版 LZ 2.0.x 时期）；**〔开源〕** LenovoLegionToolkit（MIT）/ legion-linux 源码；**〔推断〕** 需进一步验证。

## 2.1 结论先行

1. Legion Zone 的性能模式、自定义功耗、风扇、独显直连、充电状态、温度读数，最终全部落在 BIOS 通过 ACPI-WMI 暴露的 `root\wmi\LENOVO_*` 类上。〔静态〕`plugin\phwcap.dll` 内静态链接了 LZ 的 WMI 基础库 `LZBase\wmi\LZWmiX80.cpp`、`LZWmiMethod.cpp`（`LZTrayPlugin.dll`、`LZ2SE.dll` 内也各有一份；查询函数 `Query_CAPABILITY_DATA_00/01`、`Query_DisCreteData`、`Query_CAPABILITY_Refresh_Rate`，写入函数 `SetSmartFanMode`、`SetIntelligentSubMode`、`SetTPStatus`）；〔日志〕`PWMI` 插件记录了每一次调用。
2. 这 48 个类全部由 Windows 自带的 `wmiacpi.sys`（提供程序 `WMIProv`）直接从 BIOS 提供，**不依赖 Legion Zone 的任何服务、驱动或 DLL**。替代品以管理员身份调用 WMI 即可，不需要经过 `LZService`。
3. **权限是硬门槛**：非管理员可以读类定义，但读取实例、执行方法全部“拒绝访问”。〔实测〕
4. 本机 BIOS 属于“新式 feature-ID”接口：只有 `LENOVO_OTHER_METHOD.GetFeatureValue / SetFeatureValue`。旧 BIOS 上的具名方法（`Fan_Set_FullSpeed`、`GPU_Set_cTGP_PowerLimit` 等）本机不存在，Legion Zone 代码里同时保留了两套路径。
5. Legion Zone 官方的 ID→名称对照表（68 项）已从 `phwcap.dll` 完整恢复，见 2.7。本机的完整能力数值见[附录 B](附录B-本机BIOS能力表.md)。
6. 前端并不直接拼 WMI 调用细节：H5 页面通过 `PWMI.dll.CallWMIMethod({class, method, paramsIn, paramsOut})` 以 JSON 发起调用，单次约 10–20 ms。〔日志〕

## 2.2 提供机制

| 项 | 值 | 证据 |
| --- | --- | --- |
| 命名空间 | `root\wmi` | 〔实测〕 |
| 提供程序 | `WMIProv`（CLSID `D2D588B5-D081-11D0-99E0-00C04FC2F8EC`），HostingModel `LocalSystemHost` | 〔实测〕`Get-CimClass` 限定符 `provider=WmiProv` |
| 内核组件 | 服务 `WmiAcpi` → `%SystemRoot%\System32\drivers\wmiacpi.sys`（Start=Manual，随 PNP 设备启动） | 〔实测〕 |
| ACPI-WMI 设备 | `ACPI\PNP0C14\` 下 6 个：`DSarDev`、`TestDev`、`LSK20`、`LSR`、`GMZN`、`0x00` | 〔实测〕`Services\WmiAcpi\Enum` |
| 类定义来源 | BIOS 的 ACPI `_WDG` 数据块（二进制 MOF），`System32\wbem\` 下没有任何 LENOVO 的 `.mof` | 〔实测〕 |
| Lenovo 用户态 WMI 提供程序 | 无（`__Win32Provider` 中没有 Lenovo 项） | 〔实测〕 |

含义：**类结构随 BIOS/机型变化**。Legion Zone 用 `GetVersion`、`Get_Support_LegionZone_Version`、`GetHardwareInfoSupportVersion`、注册表 `BIOS_VERSION` 等做版本分叉，并把查询结果缓存在 `%ProgramData%\Lenovo\LENOVO_ZONE\Data\LZKVFile\`，检测到 BIOS 版本变化即删除重建（字符串 `Bios Update, so delete Bios Cache`）。〔静态〕

## 2.3 权限（实测，2026-12-26，非管理员）

| 操作 | 结果 |
| --- | --- |
| `Get-CimClass root\wmi`（类元数据） | 成功，48 个 `LENOVO_*` 类 |
| `Get-CimInstance` 任一 `LENOVO_*` 数据类/方法类 | **拒绝访问**（0x80070005） |
| `LENOVO_FEATURE_STATUS_DATA`、`LENOVO_FAN_MAX_SPEED_DATA`、`LENOVO_PANEL_METHOD` | “不支持”（类存在，但本机 BIOS 无对应数据块/方法） |
| 零权限 `CreateFile("\\.\EnergyDrv", 0, …)` | 成功；`\\.\LnCoolit` 拒绝访问（错误 5） |

Legion Zone 的对策：`LZService`（SYSTEM 服务）在登录后以当前用户身份启动**提权的** `LZTray.exe --admin --from=LZService`，托盘再拉起同样提权的主窗口；快捷方式 `LZMain.exe` 非管理员时执行 `ControlService(_LZService, 0x99)` 让服务代为启动主程序，绕过 UAC。〔静态〕

## 2.4 类总览（48 个 = 28 个数据/方法类 + 20 个事件类）

| 类别 | 类名 | 本机方法数 | 用途 |
| --- | --- | --- | --- |
| **核心方法** | `LENOVO_GAMEZONE_DATA` | 52 | 散热模式、G-Sync、触控板/Win 键、温度、OC 能力 |
| | `LENOVO_OTHER_METHOD` | 4 | **通用读写：`GetFeatureValue` / `SetFeatureValue`** |
| | `LENOVO_FAN_METHOD` | 2 | `Fan_Get_Table`、`Fan_Set_Table`（风扇曲线） |
| | `LENOVO_CPU_METHOD` | 1 | `CPU_Set_OC_Data(mode, TuneID, value)` |
| | `LENOVO_GPU_METHOD` | 0 | 本机无方法（旧 BIOS 有 cTGP/PPAB 方法） |
| | `LENOVO_MEMORY_METHOD` | 3 | 内存 OC（XMP/时序） |
| | `LENOVO_PANEL_METHOD` | 22 | 面板 OD/低延迟/PIP/色域/MPRT（本机“不支持”） |
| | `LENOVO_LIGHTING_METHOD` | 2 | 键盘灯状态读写 |
| | `LENOVO_SR_DATA` | 6 | Super Resolution 相关 |
| | `LENOVO_UTILITY_DATA` | 2 | `GetIfSupportOrVersion`、`SetFeature`（Fn 键功能） |
| **能力/数据** | `LENOVO_CAPABILITY_DATA_00` | – | 开关类能力（ID / Capability / DefaultValue） |
| | `LENOVO_CAPABILITY_DATA_01` | – | 数值类能力（ID / Cap / Def / Min / Max / Step） |
| | `LENOVO_CAPABILITY_DATA_02` | – | 二进制默认值 |
| | `LENOVO_DISCRETE_DATA` | – | 离散档位（IDs / Value） |
| | `LENOVO_FAN_TABLE_DATA` | – | 固件风扇表（模式 × 风扇 × 传感器） |
| | `LENOVO_FAN_MAX_SPEED_DATA`、`LENOVO_FAN_TEST_DATA` | – | 风扇上限/测试 |
| | `LENOVO_FEATURE_STATUS_DATA` | – | 按 ID 的状态 |
| | `LENOVO_INTERNAL_PANEL_REFRESH_RATE_DATA` | – | 各模式刷新率上下限 |
| | `LENOVO_GAMEZONE_CPU_OC_DATA`、`LENOVO_GAMEZONE_GPU_OC_DATA`、`LENOVO_CPU_OVERCLOCKING_DATA`、`LENOVO_GPU_OVERCLOCKING_DATA`、`LENOVO_MEMORY_OC_DATA` | – | 超频参数表 |
| | `LENOVO_MACHINE_LEARNING_LIST` | – | AI 场景游戏名单 |
| | `LENOVO_LIGHTING_DATA` | – | 灯效设备列表 |
| | `LENOVO_REPORT_DBDC_DATA`、`LENOVO_REPORT_DIRECT_BIOS_DATA` | – | AI 功耗调度 / BIOS 直读 |
| **事件** | `LENOVO_GAMEZONE_THERMAL_MODE_EVENT`（`mode`） | – | **真实散热模式变化（Fn+Q）** |
| | `LENOVO_GAMEZONE_SMART_FAN_MODE_EVENT`（`mode`, `version`） | – | Smart Fan 模式变化，通常与上一事件同时到达 |
| | `LENOVO_GAMEZONE_POWER_CHARGE_MODE_EVENT`（`mode`） | – | 充电模式变化 |
| | `LENOVO_GAMEZONE_KEYLOCK_STATUS_EVENT`（`KeyLockState`） | – | 触控板/Win 键锁定变化 |
| | `LENOVO_GAMEZONE_SMART_FAN_SETTING_EVENT`、`…_FAN_COOLING_EVENT`、`…_LIGHT_PROFILE_CHANGE_EVENT`、`LENOVO_LIGHTING_EVENT`（`Key_ID`） | – | 风扇设置/散热完成/灯效 |
| | `LENOVO_AC_PD_EVENT`（`AC_PD_Status`）、`LENOVO_AI_CHIP_EVENT`、`LENOVO_AI_SCENARIO_TYPE_EVENT`、`LENOVO_DISPATCHER_EVENT`、`LENOVO_SMART_THERMAL_MONITOR_EVENT` | – | 电源/AI 芯片/调度 |
| | `LENOVO_REPORT_2D3D_STATUS_EVENT`、`…_POWER_CONSUMPTION_CHANGE_EVENT`、`…_REFRESH_RATE_EVENT`、`…_STATUS_TO_DISPATCHER_EVENT`、`LENOVO_SR_EVENT`、`LENOVO_BTKBD_EVENT`、`LENOVO_UTILITY_EVENT`（`PressTypeDataVal`） | – | 上报类事件 |

事件类均含标准属性 `SECURITY_DESCRIPTOR`、`TIME_CREATED`、`Active`、`InstanceName`。订阅方式：`SELECT * FROM LENOVO_GAMEZONE_THERMAL_MODE_EVENT` 配合 `ExecNotificationQuery(Async)`（Legion Zone 即如此，〔静态〕`LZWmiEvent.cpp`）。

## 2.5 `LENOVO_GAMEZONE_DATA` 方法（本机 BIOS，52 个）

返回值均为 `Boolean`（方法是否成功），数据经 `out` 参数返回。`WmiMethodId` 是 BIOS 侧编号，仅作参考。

| 方法 | ID | 参数 | 说明 |
| --- | --- | --- | --- |
| `IsSupportGpuOC` | 4 | out `Data` | 是否支持 GPU 超频 |
| `GetVersion` | 11 | out `Data` | ASL 代码版本 |
| `IsSupportFanCooling` | 12 | out `Data` | 风扇散热能力 |
| `SetFanCooling` | 13 | in `Data` | 开关风扇散热 |
| `IsSupportCpuOC` | 14 | out `Data` | CPU 超频能力 |
| `IsBIOSSupportOC` | 15 | out `Data` | BIOS 是否有超频能力 |
| `SetBIOSOC` | 16 | in `Data` | 启用/关闭 BIOS 超频 |
| `GetCPUTemp` / `GetGPUTemp` | 18 / 19 | out `Data` | CPU / GPU 温度 |
| `GetFanCoolingStatus` | 20 | out `Data` | 风扇散热状态 |
| `IsSupportDisableWinKey` | 21 | out `Data` | 是否支持禁用 Win 键 |
| `SetWinKeyStatus` / `GetWinKeyStatus` | 22 / 23 | in/out `Data` | Win 键禁用（1=禁用） |
| `IsSupportDisableTP` | 24 | out `Data` | 是否支持禁用触控板 |
| `SetTPStatus` / `GetTPStatus` | 25 / 26 | in/out `Data` | 触控板禁用（1=禁用） |
| `GetKeyboardfeaturelist` | 30 | out `Data` | 键盘功能列表 |
| `GetMemoryOCInfo` | 31 | out `Data` | 内存 OC 信息 |
| `IsSupportWaterCooling` / `SetWaterCoolingStatus` / `GetWaterCoolingStatus` | 32 / 33 / 34 | `Data` | 水冷 |
| `IsSupportLightingFeature` | 35 | out `Data` | 灯光能力 |
| `SetKeyboardLight` / `GetKeyboardLight` | 36 / 37 | `Data` | 键盘背光开关 |
| `GetMacrokeyScancode` / `GetMacrokeyCount` | 38 / 39 | `idx`→`scancode` / out `Data` | 宏键 |
| `IsSupportGSync` | 40 | out `Data` | 支持 G-Sync/独显直连（本机读回 2）〔日志〕 |
| `GetGSyncStatus` / `SetGSyncStatus` | 41 / 42 | out/in `Data` | MUX 状态（1=独显直连） |
| `IsSupportSmartFan` | 43 | out `Data` | **返回的是版本号**（本机 6），不是布尔值〔日志/缓存〕 |
| `SetSmartFanMode` | 44 | in `Data` | **设置散热模式：1 安静 / 2 均衡 / 3 野兽 / 224 超能 / 255 自定义** |
| `GetSmartFanMode` | 45 | out `Data` | 读取散热模式设置 |
| `GetSmartFanSetting` | 46 | out `Data` | Smart Fan 设置 |
| `GetPowerChargeMode` | 47 | out `Data` | 充电模式（0 普通 / 1 快充 / 2 养护） |
| `GetProductInfo` | 48 | out `Data` | 产品信息 |
| `IsSupportOD` / `GetODStatus` / `SetODStatus` | 49 / 50 / 51 | `Data` | OverDrive（本机 `IsSupportOD`=0）〔日志〕 |
| `SetLightControlOwner` / `SetDDSControlOwner` | 52 / 53 | in `Data` | 灯光/DDS 控制权移交 |
| `IsRestoreOCValue` | 54 | in `idx`，out `Data` | 是否需恢复 OC 值 |
| `GetThermalMode` | 55 | out `Data` | **真实散热模式** |
| `GetBIOSOCMode` | 56 | out `Data` | BIOS OC 开关 |
| `GetHardwareInfoSupportVersion` | 59 | out `Data` | 硬件信息支持版本 |
| `GetCpuFrequency` | 60 | out `Data` | CPU 核心 0 最高频率（高/低 16 位各一值，取大者） |
| `IsACFitForOC` | 62 | out `Data` | 适配器是否满足 OC |
| `IsSupportIGPUMode` | 63 | out `Data` | 支持 iGPU 模式（返回可选模式数） |
| `GetIGPUModeStatus` | 64 | out `Data` | iGPU 模式状态 |
| `SetIGPUModeStatus` | 65 | in `mode`，out `Data` | 设置 iGPU 模式，返回码 |
| `NotifyDGPUStatus` | 66 | in `status`，out `Data` | 向 EC 通报独显在位状态 |
| `IsChangedYLog` / `GetDGPUHWId` | 67 / 68 | out `Data` / out `String` | Y Log / 独显硬件 ID |

本机**不存在**但 Legion Zone 仍会调用的方法：`IsSupportFanStopFunction`、`GetFanStopFunctionStatus`（〔日志〕调用 29 次，全部 `nRet=1` 失败）。前端还会尝试 `GetSupportThermalMode`、`GetVideoMode`、`SetVideoMode`、`SetLED`、`IsSupportVideoMode`（`localhtml\js\main.*.js`），同样不在本机 BIOS 内。

## 2.6 `LENOVO_OTHER_METHOD`（本机 4 个方法）

| 方法 | ID | 参数 | 用途 |
| --- | --- | --- | --- |
| `GetFeatureValue` | 17 | in `IDs: UInt32`，out `value: UInt32` | 按 ID 读状态 |
| `SetFeatureValue` | 18 | in `IDs`、`value` | 按 ID 写状态 |
| `GetDataByCommand` | 19 | in `IDs`、`Command`，out `Data[]`、`DataSize` | 批量取数 |
| `GetDataByPackage` | 99 | in `Input[100]`，out `Data[]`、`DataSize` | TAC 透传 |

旧 BIOS/其他机型另有 `GetSupportThermalMode`、`Get_Support_LegionZone_Version`、`Get_Legion_Device_Support_Feature`、`Get_Device_Current_Support_Feature`、`Set_Device_Current_Support_Feature`、`Set_DGPU_Device_Status`、`Get_DGPU_Device_DIDVID`（〔静态〕LZ `LZWmiMethod.cpp`、〔开源〕LLT `WMI.LenovoOtherMethod.cs`），本机均无。

注意输出参数名大小写：本机类定义中为小写 `value`（〔实测〕`Get-CimClass`），LLT 读取的是 `Value`；WMI 属性查找不区分大小写，但严格按名取值时要留意。

## 2.7 Feature ID 编码规律与官方名称表

**编码规律**（`GetFeatureValue/SetFeatureValue` 的 `IDs`）：

```
0x TT II MM SS
     │  │  │  └ 子项（00 默认；01 = 混合负载/第二组）
     │  │  └─── 模式：01 安静 · 02 均衡 · 03 野兽 · E0 超能(224) · FF 自定义(255)
     │  └────── 项（CPU：01 PL2 · 02 PL1 · 03 Peak · 04 温度墙 · 05 APU sPPT · 06 混合负载 · 07 Tau · 08 OC 状态
     │              GPU：01 PPAB · 02 cTGP · 03 温度墙 · 04 PPAB 触发点 · 05 OC 状态 · 0B GPU→CPU）
     └───────── 类别：00 开关/状态（在 CAPABILITY_DATA_00）· 01 CPU 功耗 · 02 GPU 功耗 · 03 电源/开机 · 04 风扇 · 05 温度传感器
```

预设模式项（`0x0101xx00` 等）是只读的“该模式出厂值”，只有 `xxFF00`（自定义）可写；`xxE000` 是超能模式的出厂值。

**Legion Zone 官方 ID→名称表**（〔静态〕`phwcap.dll` / `LZTrayPlugin.dll` / `LZ2SE.dll` 内 `LZWmiX80.cpp`，68 项，原样英文）：

| ID | LZ 官方名称 | ID | LZ 官方名称 |
| --- | --- | --- | --- |
| `0x00010000` | iGPU Mode | `0x0101FF00` | CPU ShortTerm Power Limit -- Custom Mode |
| `0x00020000` | Fn+R | `0x01020100` | CPU LongTerm Power Limit -- Quiet Mode |
| `0x00030000` | Flip boot | `0x01020200` | CPU LongTerm Power Limit -- Balance Mode |
| `0x00040000` | Nvidia GPU DDS | `0x01020300` | CPU LongTerm Power Limit -- Performance Mode |
| `0x00050001` | AMD A+A Smart Shift Mode | `0x0102FF00` | CPU LongTerm Power Limit -- Custom Mode |
| `0x00050002` | AMD STT | `0x01030100` | CPU Peak Power Limit -- Quiet Mode |
| `0x00060000` | Bluetooth Keyboard | `0x01030200` | CPU Peak Power Limit -- Balance Mode |
| `0x03010001` | AC Instant boot | `0x01030300` | CPU Peak Power Limit -- Performance Mod |
| `0x03010002` | PD Instant boot | `0x0103FF00` | CPU Peak Power Limit -- Custom Mode |
| `0x03020000` | Charging Mode | `0x01040000` | CPU Thermal Control |
| `0x03030000` | AC and PD Status | `0x01050100` | APU Slow Power Limit -- Quiet Mode |
| `0x04010000` | Fan Table | `0x01050200` | APU Slow Power Limit -- Balance Mode |
| `0x04020000` | Fan Full Speed | `0x01050300` | APU Slow Power Limit -- Performance Mode |
| `0x04030001` | Current Fan Speed - CPU Fan | `0x0105FF00` | APU Slow Power Limit -- Custom Mode |
| `0x04030002` | Current Fan Speed - GPU Fan ID | `0x01060100` | Cross Loading CPU Power Limit -- Quiet Mode |
| `0x05010000` | Thermistor CPU Sensor Temperature | `0x01060200` | Cross Loading CPU Power Limit -- Balance Mod |
| `0x05040000` | CPU DTS Sensor Temperature | `0x01060300` | Cross Loading CPU Power Limit -- Performance Mode |
| `0x05050000` | GPU DTS Sensor Temperature | `0x0106FF00` | Cross Loading CPU Power Limit -- Custom Mode |
| `0x01010100` | CPU ShortTerm Power Limit -- Quiet Mode | `0x01070100` | CPU PL1 Tau -- Quiet Mode |
| `0x01010200` | CPU ShortTerm Power Limit -- Balance Mode | `0x01070200` | CPU PL1 Tau -- Balance Mode |
| `0x01010300` | CPU ShortTerm Power Limit -- Performance Mode | `0x01070300` | CPU PL1 Tau -- Performance Mode |
| `0x0107FF00` | CPU PL1 Tau -- Custom Mode | `0x0204FF00` | The trigger point value of PPAB -- Custom Mode |
| `0x01080100` | CPU Overclocking Status -- Quiet Mode | `0x02040100` | The trigger point value of PPAB -- Quiet Mode |
| `0x01080200` | CPU Overclocking Status -- Balance Mode | `0x02040200` | The trigger point value of PPAB -- Balance Mode |
| `0x01080300` | CPU Overclocking Status -- Performance Mode | `0x02040300` | The trigger point value of PPAB -- Performance Mode |
| `0x0108FF00` | CPU Overclocking Status -- Custom Mode | `0x02050100` | GPU Overclocking Status -- Quiet Mode |
| `0x02010100` | Nvidia GPU PPAB -- Quiet Mode | `0x02050200` | GPU Overclocking Status -- Balance Mode |
| `0x02010200` | Nvidia GPU PPAB -- Balance Mode | `0x02050300` | GPU Overclocking Status -- Performance Mode |
| `0x02010300` | Nvidia GPU PPAB -- Performance Mode | `0x0205FF00` | GPU Overclocking Status -- Custom Mode |
| `0x0201FF00` | Nvidia GPU PPAB -- Custom Mode | `0x02020100` | Nvidia GPU cTGP -- Quiet Mode |
| `0x02020200` | Nvidia GPU cTGP -- Balance Mode | `0x02020300` | Nvidia GPU cTGP -- Performance Mode |
| `0x0202FF00` | Nvidia GPU cTGP -- Custom Mode | `0x02030100` | Nvidia GPU Thermal Limit -- Quiet Mode |
| `0x02030200` | Nvidia GPU Thermal Limit -- Balance Mode | `0x02030300` | Nvidia GPU Thermal Limit -- Performance Mode |
| `0x0203FF00` | Nvidia GPU Thermal Limit-- Custom Mode | | |

**LZ 表之外、由开源实现或前端补全的名称**：

| ID | 名称 | 来源 |
| --- | --- | --- |
| `0x00070000` | SupportedPowerModes：bit0 安静、bit1 均衡、bit2 野兽、bit16 自定义（本机读回 `0x10007`） | 〔开源〕LLT `Compatibility.cs`；〔日志〕 |
| `0x00080000` | 设备类型：高 16 位 CpuType、低 16 位 GpuType | LZ 前端 JS |
| `0x00090000` | LegionZoneSupportVersion（≥3 时前端才显示超能开关） | 〔开源〕/LZ 前端 |
| `0x000E0000` | AIChip | 〔开源〕 |
| `0x000F0000` | IGPUModeChangeStatus | 〔开源〕 |
| `0x00100000` | GodModeFnQSwitchable：超能能否经 Fn+Q 切换 | 〔开源〕；〔日志〕LZ 对其 True/False 反复切换 |
| `0x001A0000` | OverDrive（本机 cap=0） | 〔开源〕 |
| `0x002B0000` | GsyncModeOptions（读回 0/1/2） | LZ 前端 JS；〔日志〕 |
| `0x02070000` / `0x02090000` | GPUStatus / GPUDidVid | 〔开源〕 |
| `0x020BFF00` | GPUToCPUDynamicBoost | 〔开源〕 |

本机能力表中其余 67 个 ID（`0x000A0000`、`0x000C0000`、`0x0013xxxx`–`0x001Fxxxx`、`0x0020xxxx`–`0x0034xxxx`、`0x020A0000`、`0x020C0000`、`0x05xxxxxx`–`0x0Dxxxxxx`）在 Legion Zone 与 LLT 中都没有名称，完整数值见附录 B.1。

## 2.8 Capability 值的含义

综合〔缓存〕数值、LZ 前端 JS 的判断逻辑与〔开源〕实现：

| 位/值 | 含义 | 证据 |
| --- | --- | --- |
| bit0（1） | 可读/支持 | 〔缓存〕所有可用项均置位；cap=0 的项（AMD STT、OverDrive 等）不可用 |
| bit1（2）、bit2（4） | 可写。`cap=7` 出现在 iGPU Mode、Fn+R、Flip boot、Charging Mode、Fan Table、Fan Full Speed、风扇转速、`0x00100000` 等读写项 | 〔缓存〕+〔日志〕LZ 对这些 ID 做 `SetFeatureValue` |
| `cap=3` | 只读状态类（AC and PD Status、CPU/GPU DTS 温度） | 〔缓存〕 |
| `cap=1` | 只读（预设模式下的固定功耗值） | 〔缓存〕 |
| `cap=5` | 只读/特殊（`0x000A0000`、`0x000C0000`、`0x001C0001/2`） | 〔缓存〕〔推断〕 |
| bits 3–5 | 仅 CPU/GPU 超频状态项：必须 == 2 才可用 | LZ 前端 JS；本机 329/87/353/73/151/97 均满足 |
| bits 6–9 | 仅超频状态项：OCType（本机见 1、2、5；`Get_Static_Dev_Info` 报 `IsSupGpuOC: 5`） | LZ 前端 JS；〔缓存〕 |
| bit10（0x400） | 仅 Tau、PPAB、cTGP、GPU→CPU 项：档位来自 `LENOVO_DISCRETE_DATA`，`Step=0` 不可按步长展开 | LZ 前端 JS；〔缓存〕`cap=1025/1031`；〔开源〕LLT `Step == 0 && steps.Length < 1` 即跳过 |

## 2.9 本机能力摘要

`LENOVO_CAPABILITY_DATA_01` 各模式默认值（〔缓存〕2026-12-25）：

| 项目 | 范围 | 安静 | 均衡 | 野兽 | 超能 224 | 自定义 255 |
| --- | --- | --- | --- | --- | --- | --- |
| CPU PL2 (W) | 60–125 | 65 | 80 | 100 | **120** | 80 |
| CPU PL1 (W) | 40–105 | 45 | 65 | 90 | **100** | 65 |
| CPU Peak (W) | 60–271 | 266 | 266 | 266 | 266 | 266 |
| CPU 温度墙 (°C) | 85–103 | 103 | 103 | 103 | 103 | 103 |
| CPU PL1 Tau (s) | 20–160 | 56 | 56 | 56 | 56 | 56 |
| GPU PPAB (W) | 0–15，离散 | 10 | 15 | 15 | 15 | 15 |
| GPU cTGP/TGP (W) | 45–115，离散 | 50 | 60 | 100 | 100 | 60 |
| GPU 温度墙 (°C) | 75–87 | 87 | 87 | 87 | 87 | 87 |
| PPAB 触发点 (W) | 10–70 | 25 | 45 | 50 | 70 | 45 |
| GPU→CPU Boost (W) | 0–15，离散 | 10 | 10 | 10 | 0 | 10 |

`LENOVO_DISCRETE_DATA` 没有缓存文件；按本项目此前实机自检记录（AGENTS.md），TGP 实际档位为 45/50/60/70/100 W。

`LENOVO_CAPABILITY_DATA_00` 中与替代品直接相关的行（完整表见附录 B.1）：

| ID | 名称 | Cap | Def |
| --- | --- | --- | --- |
| `0x00010000` | iGPU Mode | 7 | 0 |
| `0x00020000` | Fn+R | 7 | 1 |
| `0x00030000` | Flip boot | 7 | 1 |
| `0x00040000` | Nvidia GPU DDS | 7 | 1 |
| `0x00070000` | SupportedPowerModes | 5 | 1 |
| `0x000A0000` | （无名称） | 5 | 1 |
| `0x00100000` | GodModeFnQSwitchable | 7 | 0 |
| `0x001A0000` | OverDrive | 0 | 0 |
| `0x002B0000` | GsyncModeOptions | 63 | 1 |
| `0x03010001` / `0x03010002` | AC / PD Instant boot | 7 / 7 | 1 / 1 |
| `0x03020000` | Charging Mode | 7 | 1 |
| `0x03030000` | AC and PD Status | 3 | 1 |
| `0x04010000` | Fan Table | 7 | 1 |
| `0x04020000` | Fan Full Speed | 7 | 0 |
| `0x04030001` / `0x04030002` | CPU / GPU 风扇转速 | 7 / 7 | 1 / 1 |
| `0x05010000` | Thermistor CPU Sensor Temperature | 7 | 1 |
| `0x05040000` / `0x05050000` | CPU / GPU DTS 温度 | 3 / 3 | 1 / 1 |

## 2.10 风扇表 `LENOVO_FAN_TABLE_DATA`

字段：`Mode`、`Fan_Id`、`Sensor_ID`、`FanTable_Len`、`FanTable_Data[]`、`SensorTable_Len`、`SensorTable_Data[]`、`CurrentFanMinSpeed`、`CurrentFanMaxSpeed`、`FanSpeedStep`、`StartOnlyUpwardAdjustNumber`、`EndOnlyUpwardAdjustNumber`、`DesignMaxFanSpeedNumber`、`Reserved`、`Max/MinSensorTemperature`、`SensorTemperatureStep`。

本机：5 个模式（1/2/3/224/255）× 3 组（Fan 1/Sensor 4 = CPU DTS，Fan 2/Sensor 5 = GPU DTS，Fan 1/Sensor 1 = CPU 热敏电阻），均为 10 节点、步长 100 RPM、CPU 风扇上限 4600、GPU 风扇上限 4800、仅可上调区间 4–10。完整节点见附录 B.4。示例（自定义 255，Fan 1 / Sensor 4）：温度 55/61/66/68/70/72/74/74/74/101 °C → 1300/1700/1900/2100/2500/2800/3100/3400/3800/4600 RPM。

`LENOVO_FAN_METHOD`：

| 方法 | 参数 |
| --- | --- |
| `Fan_Get_Table` | in `FanID: UInt8`、`SensorID: UInt8`；out `FanTableSize`、`FanTable: UInt32[]`、`SensorTableSize`、`SensorTable: UInt32[]` |
| `Fan_Set_Table` | in `FanTable: UInt8[64]`（Max=64） |

写入缓冲布局（〔开源〕LLT `Structs.cs`）：`byte FSTM`（=1）、`byte FSID`（=0）、`uint FSTL`（=0）、`ushort FSS0…FSS9`（10 个转速），其余补零到 64 字节。

**写入风险**：legion-linux 源码注释记录，部分 BIOS（前缀 LPCN/N0CN/SUCN）的 `Fan_Set_Table` 把字节当作“档位 0–10”而非百分比，一台 Legion Pro 5 16ARX8（LPCN59WW）因此**写入百分比后直接断电**；其内核驱动还限制各节点最低档位 `[1,1,1,1,1,1,1,1,3,5]`。本机 BIOS 前缀 UFCN，语义未知，在取得可靠依据前不应尝试写入。

## 2.11 其他接口类

- **`LENOVO_UTILITY_DATA`**：`GetIfSupportOrVersion(datatype) → Data`（0 = 不支持，>0 = 版本），`SetFeature(featuretype) → Data`（0 成功）。SmartEngine `SYSCore` 以 `datatype = 8` 调用它。〔静态〕
- **`LENOVO_INTERNAL_PANEL_REFRESH_RATE_DATA`**：`Mode`、`DefaultRefreshRate`、`MinimumRefreshRate`、`MaximumRefreshRate`、`InternalPanelHwID`。Legion Zone 用于“自动刷新率”能力（`LZWmiX80::Query_CAPABILITY_Refresh_Rate`）。〔静态〕
- **`LENOVO_GAMEZONE_GPU_OC_DATA` / `LENOVO_GAMEZONE_CPU_OC_DATA` / `LENOVO_CPU_OVERCLOCKING_DATA` / `LENOVO_GPU_OVERCLOCKING_DATA`**：超频参数表（`PStateID`、`ClockID`、`OCMinOffset`、`OCMaxOffset`、`OCOffsetFreq`、`OCOffsetScale`、`Interval`、`OCOrderid`、`NOCOrderid`、`Capability`）。LZ 对 2020 年后（“After80”）与之前的 BIOS 分别读 `LENOVO_CPU_OVERCLOCKING_DATA` 和 `LENOVO_GAMEZONE_CPU_OC_DATA`。〔静态〕
- **`LENOVO_MEMORY_METHOD`**：`MEM_Get_OC_Status`、`MEM_Set_OC_Status`、`MEM_Set_OC_Data(MEM_OCData[40])`。
- **`LENOVO_LIGHTING_METHOD`**：`Get_Lighting_Current_Status(Lighting_ID) → Current_State_Type, Current_Brightness_Level`、`Set_Lighting_Current_Status(...)`。
- **`LENOVO_PANEL_METHOD`**（22 个方法，本机不支持）：`Panel_Get/Set_Support_Status`、`Panel_Get/Set_Status`、`Panel_Get/Set_Low_Latency_Mode`、`Panel_Get/Set_PIP_Info`、`Panel_Get/Set_Game_Aid_*`、`Panel_Get/Set_Display_Mode`、`Panel_Get/Set_Gamut_Switch`、`Panel_Get/Set_MPRT`。
- **`LENOVO_SR_DATA`**：`GetDataValue`、`StartECMonitor`、`StopECMonitor`、`GetCapability`、`Reserved1/2`。
- **`LENOVO_MACHINE_LEARNING_LIST`**：`IDs`、`Capability`、`ProfileCount`、`ListSize`、`processname[]`、`mode[]`（AI 场景白名单）。

## 2.12 调用方式与实测特性

**Legion Zone 的调用 JSON**（〔日志〕`PWMI Call BEG/END`，可直接作为替代品的设计参考）：

```
请求  {"class":"LENOVO_GAMEZONE_DATA","method":"SetSmartFanMode",
       "paramsIn":[{"t":"dw","l":4,"v":2,"d":"Data"}],
       "paramsOut":[{"t":"dw","l":4,"d":"Data"}]}
响应  {"SetSmartFanMode":[{"d":"Data","v":2}]}      // nRet=0 表示 WMI 方法返回 True

请求  {"class":"LENOVO_OTHER_METHOD","method":"GetFeatureValue",
       "paramsIn":[{"t":"dw","l":4,"v":2818048,"d":"IDs"}],
       "paramsOut":[{"t":"dw","l":4,"d":"value"}]}
响应  {"GetFeatureValue":[{"d":"value","v":1}]}
```

- 参数类型 `dw`=4 字节、`w`=2、`byte`=1；`GetWMIClassData` 的返回是 `[{d,v},…]` 数组。〔日志〕〔静态〕`PWMI.dll`
- 耗时：〔日志〕单次 10–20 ms（`GetSmartFanMode` 12 ms、`GetFeatureValue` 20 ms）；本项目曾记录回读偶尔慢到约 3.1 s，UI 线程不得同步等待。
- Legion Zone 用命名互斥体 `Mutext_WmiRunner_CallMethod` 把 WMI 调用串行化（〔静态〕`WmiRunner.cpp`）；同一台机器上 LZ 与替代品并存时会有两个调用方竞争同一 EC 通道。
- 模式切换的回读序列（〔日志〕托盘 `HWStatusAssistant.cpp`）：`GetThermalMode` → `GetSmartFanMode` → `GetPowerChargeMode`，三者各约 7–16 ms。
- `PWMI.dll` 有白名单：`CallWMIMethod Disallowed, %s` / `GetWMIClassData Disallowed`，前端只能调用被允许的类/方法。〔静态〕

## 2.13 已知坑与注意事项

1. **224 与 255 是两个不同模式**：超能是 `SetSmartFanMode(224)`，自定义是 255；Legion Zone 把超能实现为“自定义配置 #2”（托盘字符串 `CurCustomModeConfigID = 2. SetSmartFanMode(0xE0)`），关闭超能回均衡（前端 `SetSmartFanMode(2)`）。〔静态〕
2. **野兽/超能需接电**：前端在开启超能前检查 `GetPowerChargeMode()==2` 则提示“请连接原装电源适配器后重试”；LLT 对野兽/自定义也要求接通电源。该返回值 2 在 LLT 语义里是养护模式，此处含义未完全确认。〔静态〕〔开源〕〔推断〕
3. **模式切换顺序缺陷**（〔开源〕LLT 针对特定 BIOS 的规避）：安静→野兽要先经过均衡；超能→其他模式需按特定顺序切换并各等 500 ms。本机 BIOS 是否受影响未验证。
4. **`IsSupportSmartFan` 不是布尔值**，返回接口版本（本机 6）；LLT 以 `IsSupportSmartFan > 0` 判支持。
5. **同名事件会连发**：`THERMAL_MODE_EVENT` 与 `SMART_FAN_MODE_EVENT` 通常描述同一次 Fn+Q，应合并后再回读。
6. **GPU 超频状态项一个 ID 多行**（`0x0205xx00` 各 3 行、能力位不同），按键值对读取时不能假设唯一。
7. 方法/类的存在性因 BIOS 而异；调用前应先检查 `Get-CimClass` 结果或捕获 `WBEM_E_INVALID_METHOD`，不能假设成功。
8. 查询类数据用 WQL 过滤可减少耗时：LLT 用 `SELECT * FROM LENOVO_FAN_TABLE_DATA WHERE Sensor_ID = N AND Fan_Id = M`、`SELECT * FROM LENOVO_CAPABILITY_DATA_00 WHERE ids = N`。
