# 附录 A · 证据索引与原始清单

> 记录每项结论的出处，便于复核。所有二进制分析均为只读静态分析（字符串、导出表、反汇编），未运行任何 Legion Zone 程序。

## A.1 调查方法与范围

| 项目 | 内容 |
| --- | --- |
| 日期 | 2026-12-26 |
| 权限 | 非管理员 shell；仅执行只读查询（`Get-CimClass`、`Get-CimInstance` 尝试、注册表读取、`powercfg /list`、零权限 `CreateFile` 探测、`Win32_Service` / `Win32_SystemDriver` / 进程会话号查询） |
| 静态分析 | `strings`（ASCII / UTF-16LE）、`objdump -d/-p`、Python 解析 PE（节表、导入/导出表、数据目录、字符串指针反查、`lea`/`mov imm` 模式匹配、RTTI 类名、`.rsrc` 资源目录） |
| 未做 | 未调用任何 `Set*` WMI 方法，未启停服务，未改注册表/文件，未解密 `LegionzoneData.db`，未反编译 .NET 程序集（`LZTray.exe`、`plugin\xtu\`），未解包 `installer\LZInstall.exe` 的 7z 负载，未提取 `MyAppsHidBus.sys` / `MyAppsUsbController.sys` 的 IOCTL 码 |

## A.2 组件来源（按二进制内的构建路径归类）

| 构建路径（PDB/日志字符串） | 组件 | 产品线 |
| --- | --- | --- |
| `E:\Jenkins\jobs\LegionZone.AutoBuild_OTA_Lite\workspace\…` | `LegionZone.exe`、`LZAgent.exe`、`plugin\phwcap.dll`（`LZPlugins\LZHWCapPlugin`）、`plugin\PWMI.dll`（`LZPlugins\PWMI\LZWmiPlugin`）、`LZTrayPlugin.dll`、`plugin\Pbase.dll`、`plugin\LZSpeeding.dll`、`LZ2SE.dll`、`SystemThermalInvoker.dll`、`LZTools.dll` | Legion Zone 自研（含 `LZBase\wmi`、`LZBase\sqlite` 基础库） |
| `E:\Jenkins\jobs\LegionZone.preload\workspace\LZService\Release\LZService.pdb` | `LZService.exe` | 预装服务 |
| `E:\Jenkins\jobs\pcmanager_build_dev_1\workspace\libsrc\Commonnew\hardware\…` | `HardwarePlugin.dll`（`DisplayMonitorHelper.hpp`）、`WrapPlugin.dll`、`WS*Plugin.dll`、`WSPluginHost.exe`、`SystemThermalPlugin.dll`（`pcmanager_build_dev_2\plugin\SystemThermalPlugin`） | 联想电脑管家 PCM 体系 |
| `C:\ProgramData\Jenkins\.jenkins\workspace\2604_Hardware\Gaming\gaming_plugins\src\…` | `SESDK\plugins\*\*64.dll`（`SEPlugin\SYSCore` 等）、`hwkit\wmi\*` | SmartEngine（Gaming 插件） |
| `C:\home\jenkins\agent\workspace\GAMING_Driver-EM_release-jenkins\release\bin\x64\release\AcpiVpc.pdb` | `AcpiVpc.sys`（`EnergyVpc.sys`） | 联想游戏本电源驱动 |
| `D:\1_Lpcm\LpcmDEV\Modules\LnCoolit\COOLit\x64\Release\LnCoolit.pdb` | `LnCoolit.sys`（COOLit） | WinRing0 系 |
| `D:\1_Lpcm\02 Defense\LDF\LDF\x64\Release\LnvDrvFdn.pdb` | `LnvDrvFdn.sys` | 电脑管家防御 |
| `C:\devel\works\oem\lnvscenter\bin\lnvscenter-x64.pdb` | `lnvscenter.sys` | 火绒 OEM |
| `E:\Jenkins\jobs\LegionZone_Stuff\workspace\LZVirtualDevice\Source\Main\x64\Release\LZVirtualDevice.pdb` | `LZVirtualDevice.sys` | 迅游语音虚拟声卡 |
| `C:\ProgramData\Jenkins\.jenkins\workspace\GamingAI\output\bin\x64\LZ\SEGamingAI\libs\GAAgent.pdb` | `SEGamingAI\libs\GAAgent.dll` | GamingAI |
| `E:\Jenkins\jobs\LegionZone.AutoBuild_OTA_Lite\workspace\build64\x64\Release\lz_mcp_server.pdb` | `lz_mcp_server.exe`（通用 MCP 框架 `mcp-server v0.7.0` + `Plugin_LZ\*`） | Legion Zone 自研 |
| `C:\ProgramData\Jenkins\.jenkins\workspace\ccsdk_build\…\Modules\EMDriverExtension\CollectDataLib\*` | `EMDriverAssist.exe` | 联想驱动助手 / 硬件软件信息采集 |
| `E:\git\Borderless\CyberRemote\…` | `EasyControl\*`（`easy_control_sdk.dll`、`BorderlessSpace.exe`、`MyAppsHidBus.sys`、`MyAppsUsbController.sys`） | 腾讯应用宝跨设备遥控（签名方 Tencent） |
| 源文件名 `H5HotFix.cpp`、`SLBStrategy.cpp` / `SLBSetDefault\Injector.cpp` / `LZMain.cpp` / `LZCefApp.cpp` | `LZStrategy.exe` / `LenovoUtil.exe` / `LZMain.exe` / `LZAgent.exe` | Legion Zone 自研 |

## A.3 关键导出表

**`plugin\phwcap.dll`（118 个导出）**：`Fan_Set_Table_DT`、`Fan_Set_Table_NB`、`GetCustomizedModeData_ByPerf`、`GetHWWinCurInfoForDeviceConnect`、`GetHWWinCurInfo_MCP`、`GetHWWinCurInfo_Tray`、`IsSupportModernStandby`、`LZPluginInit`、`LZPluginMethodCall`、`LZPluginUnInit`、`RefreshOcParameter_Tray`、`SetPowerMode`、`WriteGameMonitorData`、`init_Tray`，Intel `ctl*` 控制库全套（`ctlInit`、`ctlClose`、`ctlSetRuntimePath`、`ctlEnumerateDevices`、`ctlGetDeviceProperties`、`ctlEnumTemperatureSensors`、`ctlEnumFans`、`ctlEnumPowerDomains`、`ctlEnumFrequencyDomains`、`ctlEnumMemoryModules`、`ctlFanGetConfig/GetProperties/GetState/SetDefaultMode/SetFixedSpeedMode/SetSpeedTableMode`、`ctlFrequencyGetAvailableClocks/GetProperties/GetRange/GetState/GetThrottleTime/SetRange`、`ctlOverclockGpuFrequencyOffsetGet/Set`、`ctlOverclockGpuVoltageOffsetGet/Set`、`ctlOverclockPowerLimitGet/Set`、`ctlOverclockTemperatureLimitGet/Set`、`ctlOverclockVramFrequencyOffsetGet/Set`、`ctlOverclockVramVoltageOffsetGet/Set`、`ctlOverclockGpuLockGet/Set`、`ctlOverclockWaiverSet`、`ctlPowerGetEnergyCounter/GetLimits/GetProperties/SetLimits/TelemetryGet`、`ctlMemoryGetBandwidth/GetProperties/GetState`、`ctlPciGetProperties/GetState`、`ctlTemperatureGetProperties/GetState`、`ctlGetMuxProperties`、`ctlSwitchMux`、`ctlEnumMuxDevices`、`ctlSetRuntimePath`…），以及 `pcm_plugin_action`、`pcm_plugin_buffer_allocate/free`、`pcm_plugin_deininitialize/ininitialize`。

**其他**

| 文件 | 导出 |
| --- | --- |
| `LZTrayPlugin.dll` | `ClearMemory`、`CustomTrackRecord`、`GetLidLoginStatus`、`HandleCustomDataRequest`、`InitializeTrack`、`InvokePlugin`、`IsFullScreen`、`IsProcessRunning`、`SetNotifyFunc`、`TrackRecord`、`UnInit` |
| `plugin\Pbase.dll` | `LUDP_Finish`、`LUDP_GetUniqeDeviceID`、`LUDP_Initialize2`、`LUDP_TraceEvent2`、`LZPluginInit/MethodCall/NotifyLidStatus/UnInit`、`pcm_plugin_*` |
| `plugin\LZProxy.dll` | `LZPluginInit/MethodCall/UnInit`、`MCP_CallTool`、`MCP_Init`、`MCP_ToolList`、`pcm_plugin_*` |
| `plugin\LZSpeeding.dll` | `CallMethod`、`CoreApps_Request`、`GetCustomeModeConfigByID`、`GetPreGameListFromSever`、`GetServerInterfaceData`、`GetUserGameInfoByName`、`HitPreDefineGameByProcess`、`Init`、`IsExistStrategyList`、`LZPlugin*`、`MCP_Request`、`ServerConfigSwitchIsOpen`、`SetCallBackForTrayPlugin`、`SetNotifyFunc`、`TestLZSpeeding`、`UnInit`、`UpdateAutoDlStatus` |
| `plugin\PWMI.dll` | `LZPluginInit`、`LZPluginInitByDefine`、`LZPluginMethodCall`、`LZPluginUnInit`、`pcm_plugin_*` |
| `LZ2SE.dll` / `helperCtrlCenter.dll` / `GameFinder.dll` | `LZPluginInit`、`LZPluginMethodCall`、`LZPluginUnInit`（`GameFinder.dll` 另有游戏发现相关导出） |
| `SystemThermalInvoker.dll` | OpenLibSys 风格 58 个：`InitializeOls`、`DeinitializeOls`、`GetDriverType/Version`、`IsCpuid/IsMsr/IsTsc`、`Rdmsr*/Wrmsr*`、`Rdpmc*`、`Rdtsc*`、`ReadIoPort*/WriteIoPort*`、`ReadPciConfig*/WritePciConfig*`、`FindPciDeviceById/ByClass`、`Hlt*`、`GetAMDTemperature1` |
| `WrapPlugin.dll` | 305 个扁平导出（联想通用 Settings），Legion 相关：`GetCurrentMode`、`SetDYTCMode`、`SetBalanceMode`、`SetNormalMode`、`SetForceHighPerformanceMode`、`SetBatterySavingMode`、`SetBatteryStretch`、`SetChargeThreshold`、`QueryChargeThreshold`、`QueryBatteryInfo`、`SendNotifyOfTSModeChanged`、`Get/SetThermalFeatureAbility/Setting`、`GetITSAbility/Version`、`ContrlTopSpeedMode`、`Get/SetDualFanCommand`、`QueryDualFanCapability`、`SetFnLock`、`SetFnKeyLocation`、`Get/SetKeyboardLightStatus`、`LoadPowerPlugin/UnloadPowerPlugin`、`Get/SetFlipOpenStatus`、`SetSmartHibernationCommand` |
| `AuroraDll64.dll` | hidapi 全套（`hid_init`、`hid_enumerate`、`hid_open`、`hid_write`、`hid_read`、`hid_send_feature_report`…）+ `IsSupportPGTB`、`GetPGTBStatus`、`SetPGTBStatus`（USB HID，VID `0x048D`，PID `0xC968`/`0xC978`/`0xC977`/`0xC988`/`0xC987`/`0xC998`/`0xC997`；台式机前面板灯效板） |
| `LegionZoneExt64.dll` | `DllGetActivationFactory`、`DllGetClassObject`（C++/WinRT 资源管理器右键菜单扩展，稀疏 MSIX 包，COM 类 `Lenovo ContextMenu Handler`） |
| `plugin\xtu\SdkWrapperForNativeCode.dll` | `ExportXtuWrapper`、`ReleaseXtuWrapper`（混合模式 C++/CLI） |
| `plugin\PCCleanFixMasterPlugin.dll` | `CleanFixInitialize`、`CleanFixInvoke`、`CleanFixGetIssueSummary`、`CleanFixGetVolumeUsage`、`CleanFixUninstall` |
| `GameFinder.dll` | `LZPlugin*` + `GetLocalGames`、`ReadSteamAppManifest`、`LaunchGameUninstaller` |
| `StoreConn.dll` | `isStoreExist`、`showDetail`、`inform`（联想应用商店） |
| `ShortcutUtil.dll` | `CreatShortCut`、`DeletLnk`、`SetLnkArgs` |
| `qone.dll` | `a`、`a1`–`a3`、`b`、`c`、`d`、`e`、`z`（腾讯设备指纹 SDK `5.1.3.18-qone`，全目录无静态引用者） |

## A.4 `phwcap.dll` 处理的插件方法名（`LZPluginMethodCall`）

〔静态〕字符串中出现的方法名：

`GetHWWinCurInfo`、`GetHWWinCurInfo_Tray`、`GetHWWinCurInfo_MCP`、`GetHWWinCurInfoForDeviceConnect`、`GetMonitorData`、`GetMonitorData2`、`GetMonitorData3`、`GetPowerStatus`、`GetMTMInfo`、`GetMTMInfo2`、`Get_Static_Dev_Info`、`GetDeviceType`、`GetIntelCpuVersion`、`GetFanSpeed`、`IsSupportModernStandby`、`CheckMLSupport`、`CheckNetworkStatus`、`CheckMSSupport`、`GetHardwareInfoByPcm`、`DriverManagerByPcm`、`GetOcSdkStatus`、`GetNvDefaultClock`、`SetCPUOCStatus`、`SetGPUOCStatus`、`SetCustomizedModeData`、`GetCustomizedModeData_ByPerf`、`NVAOC_IsSupport`、`NVAOC_GetOCData`、`NVAOC_SetOCData`、`NVAOC_OCbySavedOCData`、`NVAOC_StartAutoScan`、`NVAOC_StopAutoScan`、`GetCurrentGpuInfo_Amd`、`GET_BATTERY_SUPPORT_QUICK_CHARGE`、`GET_QUICK_CHARGE_STATE`、`SET_QUICK_CHARGE_STATE`、`GET_REFRESH_RATE_STATE`、`SET_REFRESH_RATE_STATE`、`GetPowerModeSwitchState`、`SetPowerModeSwitchState`、`GetTPStatus`、`SetTPStatus`、`GetWinKeyStatus`、`SetWinKeyStatus`、`GetStickyKeysStatus`、`SetStickyKeysStatus`、`GetCtrlAddShiftStatus`、`SetCtrlAddShiftStatus`、`GetAutoAimInService`、`GetAutoAimByUser`、`SetAutoAimByUser`、`IsSupportAutoAim`、`GetJPQInService`、`GetJPQByUser`、`SetJPQByUser`、`IsSupportJPQ`、`GetPinIconStatus`、`StratPinIcon`、`Open_OS_DynamicLighting_Page`、`GetGameMonDataList`、`GetGameMonDataDetail`、`DelGameMonDataBySessionID`、`DelGameMonDataByGameID`、`ReBoot`、`GameOpt_SetCustomPerfMode`、`GameOpt_GetGraphicsRuningPids`、`RefreshOcParameter_Tray`、`init_Tray`、`lz_get_power_status`、`lz_get_cpu_infos`、`lz_get_gpu_infos`、`lz_get_memory_status`、`lz_get_hardware_infos`。

## A.5 Legion Zone 保留的旧 BIOS WMI 方法名（本机不存在）

〔静态〕`phwcap.dll` `LZWmiMethod.cpp`：

- `LENOVO_CPU_METHOD`：`CPU_Get_OC_Data(mode, TuneID)`、`CPU_Set_OC_Data(mode, TuneID, value)`
- `LENOVO_GPU_METHOD`：`GPU_Set_PPAB_PowerLimit`、`GPU_Get_PPAB_PowerLimit`、`GPU_Set_cTGP_PowerLimit`、`GPU_Get_cTGP_PowerLimit`、`GPU_Set_Temperature_Limit`、`GPU_Get_Temperature_Limit`、`GPU_Get_OC_Status`、`GPU_Set_OC_Status`、`Set_APU_sPPT_PowerLimit`、`Get_APU_sPPT_PowerLimit`
- `LENOVO_FAN_METHOD`：`Fan_GetCurrentFanSpeed`、`Fan_GetCurrentSensorTemperature`、`Fan_Set_FullSpeed`、`Fan_Get_FullSpeed`
- `LENOVO_GAMEZONE_DATA`：`CPU_Set/Get_ShortTerm_PowerLimit`、`CPU_Set/Get_LongTerm_PowerLimit`、`CPU_Set/Get_Peak_PowerLimit`、`CPU_Set/Get_Temperature_Control`、`CPU_Set/Get_Cross_Loading_PowerLimit`、`CPU_Get_OC_Status`、`CPU_Set_OC_Status`、`CPU_Get_Support_OC_Status`、`GetCPUPowerData`、`SetCPUPowerData`、`GetCustomModeAbility`、`GetSupportPowerItemList`、`GetSupportThermalMode`、`SetIntelligentSubMode`、`NotifyDGPUStatus`
- `LENOVO_OTHER_METHOD`：`Get_DGPU_Device_DIDVID`、`GetDeviceType`、`GetSupportThermalMode`、`Get_Support_LegionZone_Version`、`Set_Device_Current_Support_Feature`
- 其他类：`LENOVO_DEFAULT_VALUE_IN_DIFFERENT_MODE_DATA`、`LENOVO_INTELLIGENT_OP_LIST`、`LENOVO_TCON_DATA`

## A.6 `LnCoolit.sys` 分发例程中的 IOCTL 比较（反汇编片段）

```
cmp $0x9c402000,%eax     ; func 0x800  refcount
cmp $0x9c402004,%eax     ; func 0x801  version
cmp $0x9c402040,%eax     ; func 0x810  read io port byte
cmp $0x9c402084,%eax     ; func 0x821  write io port byte
cmp $0x9c402184,%eax     ; func 0x861  find pci device by id
cmp $0x9c402188,%eax     ; func 0x862  read pci config
mov $0x9c40218c,%ecx     ; func 0x863  write pci config（实际是 mov 到 ecx 再 cmp %ecx,%eax，见下）
cmp $0x9c402190,%eax     ; func 0x864
cmp $0x9c402194,%eax     ; func 0x865
cmp $0x9c402198,%eax     ; func 0x866
cmp $0x9c406144,%eax     ; func 0x851 (read access)  CPU temperature
cmp $0x9c40a148,%eax     ; func 0x852 (write access)
```

调试串：`dbg coolit IOCTL_COOLIT_GET_AMDCPU_TEMPERATURE code!`、`dbg coolit IOCTL_COOLIT_SYS_READ_PCI_CONFIG code!`。

以上 12 个码在驱动文件中各恰好出现 1 次〔静态〕。分发例程分两组：先把请求码与 `0x9C40218C` 比较（大于它则跳到第二组），第一组为 `0x9C402000`–`0x9C40218C`，第二组为 `0x9C402190` / `0x9C402194` / `0x9C402198` / `0x9C406144` / `0x9C40A148`。只按 `cmp eax, imm32` 模式搜索会漏掉 `0x9C40218C`，因为它是先 `mov` 到 `ecx` 再比较。

## A.7 日志解码与样例

`.logdat`：`uint32 长度` + 正文逐字节 `XOR 0xFF`。解码后样例（〔日志〕，已去除 PID）：

```
06-15 22:23:04:077  WmiRunner.cpp(828) -- PWMI Call END:: IsSupportOD, nRet:0, ret: {"IsSupportOD":[{"d":"Data","v":0}]}
06-15 22:23:04:078  LZWmiPlugin.cpp(127) -- PWMI Call BEG::{"class":"LENOVO_GAMEZONE_DATA","method":"GetSmartFanMode","paramsIn":[],"paramsOut":[{"t":"dw","l":4,"d":"Data"}]}
06-15 22:23:04:101  WmiRunner.cpp(828) -- PWMI Call END:: GetSmartFanMode, nRet:0, ret: {"GetSmartFanMode":[{"d":"Data","v":2}]}
06-15 22:23:04:103  LZWmiPlugin.cpp(127) -- PWMI Call BEG::{"class":"LENOVO_OTHER_METHOD","method":"GetFeatureValue","paramsIn":[{"t":"dw","l":4,"v":2818048,"d":"IDs"}],"paramsOut":[{"t":"dw","l":4,"d":"value"}]}
06-15 22:23:04:123  WmiRunner.cpp(828) -- PWMI Call END:: GetFeatureValue, nRet:0, ret: {"GetFeatureValue":[{"d":"value","v":1}]}
```

主窗口 WMI 调用统计（`LegionZone.exe.PWMI.txt.logdat`，2026-06-13 → 06-15）：`GetFeatureValue` 175 次、`GetPowerChargeMode` 100、`GetSmartFanMode` 99、`SetFeatureValue` 29、`IsSupportFanStopFunction` 29（全部失败）、`SetSmartFanMode` 27、类数据查询各 26 次、`IsSupportGSync`/`IsSupportOD`/`IsSupportDisableTP` 各 23 次。

主窗口实际用到的 feature ID：读 `0x00010000`（→0）、`0x00070000`（→65567）、`0x00100000`、`0x002B0000`（→1/0/2）、`0x02050200`（→16）、`0x02050300`（→16/18）、`0x020A0000`（→45）；写 `0x00100000`、`0x002B0000`、`0x02050300`。

## A.8 开源参考（交叉印证）

| 来源 | 用到的文件 | 许可 |
| --- | --- | --- |
| [LenovoLegionToolkit](https://github.com/BartoszCichecki/LenovoLegionToolkit)（master，2025-07） | `LenovoLegionToolkit.Lib/Enums.cs`（`CapabilityID`、`PowerModeState`、`BatteryState`…）、`System/Drivers.cs`（EnergyDrv IOCTL）、`System/Management/WMI.Lenovo*.cs`、`Features/AbstractCapabilityFeature.cs`、`Features/AbstractWmiFeature.cs`、`Features/PowerModeFeature.cs`、`Features/BatteryFeature.cs`、`Features/FnLockFeature.cs`、`Features/Hybrid/IGPUModeFeatureFlagsFeature.cs`、`Features/InstantBoot/*`、`Features/OverDrive/OverDriveCapabilityFeature.cs`、`Listeners/PowerModeListener.cs`、`Controllers/GodMode/GodModeControllerV2.cs`、`Structs.cs`、`Utils/Compatibility.cs` | MIT |
| [legion-linux](https://github.com/johnfanv2/LenovoLegionLinux)（main） | `python/legion_linux/legion_linux/legion.py`（风扇曲线档位与断电案例注释） | GPL |

## A.9 本机环境基线

| 项 | 值 |
| --- | --- |
| 机型 | Legion Y7000X IAX11，MTM 83VK，主板 LNVNB161216 |
| BIOS | UFCN29WW（2026-07-31） |
| CPU / GPU | Intel Core 7 245HX / NVIDIA GeForce RTX 5060 Laptop GPU（驱动 32.0.16.2101）；当前独显直连模式 |
| 面板 | 60 / 165 Hz（Fn 热键驱动声明支持 AC/DC 自动切换） |
| 系统 | Windows 11 家庭版 26200 |
| Legion Zone | 3.0.1.12093（2026-12-16） |
| 其他联想组件 | Lenovo Vantage Service 5.1.2611.12、联想电脑管家 5.1.190.5202、Lenovo Fn and function keys 2.1.2602.8、AcpiVpc.sys 15.11.30.11、LnCoolit.sys 1.0.5.0、LZVirtualDevice.sys 4.0.0.6051 |
| 电源方案 | 仅系统“平衡”活动 |

## A.10 MCP tool 清单（〔静态〕`LZTrayPlugin.dll` 的 `MCP_Agent.cpp` 段，文件偏移约 `0x34b570`–`0x34bec8`）

| tool 名 | 参数 / 返回字段（字符串证据） | 实际动作 |
| --- | --- | --- |
| `lz_mcp_tools` | 返回字段含 `MCPDllPath`、`PkgName` | 列表请求名，不是功能 tool |
| `lz_set_smartfan_mode` | `params` / `arguments` / `mode` | **切换散热模式** |
| `lz_set_gpu_mode` | `params`、`arguments`；结果串 `faild to set gpu mode to` | **切换显卡模式** |
| `lz_get_hardware_infos` | — | 调 `GetHWWinCurInfo_MCP` |
| `lz_get_cpu_infos` | `cpu_usage`、`cpu_freq`、`cpu_fanspeed`、`cpu_thermal`、`cpu_mem_freq`、`cpu_mem_usage` | 只读 |
| `lz_get_gpu_infos` | `gpu_usage`、`gpu_freq`、`gpu_fanspeed`、`gpu_thermal`、`gpu_mem_usage`、`gsync_status`（文案 `currently using a discrete graphics card.` / `…an integrated graphics card.`） | 只读 |
| `lz_get_memory_status` | 无字段字符串 | 只读 |
| `lz_get_power_status` | `power_status`：`the current power status is plugged in.` / `The current power status is unplugged.` | 只读 |
| `lz_set_lighting_theme` | 调 `SESDK_F2015_Set-LightingProfileDetails` / `SESDK_F2015_Set-LightingProfileIndex`；`success to set lighting theme to` / `faild to set lighting theme to` | 灯效 |
| `lz_start_game` | `gamename`；`has been successfully launched.`、`Account not logged in.`、`Local game not found` | 游戏库 |
| `lz_get_game_list` | `Game list successfully obtained and the dataset is` | 游戏库 |

方法名在 IPC 中拼成 `MCP_<名称>`（如 `MCP_lz_mcp_tools`）；未知方法返回 `invliad method`。各 tool 的 description 与 `inputSchema` 来自 `mcptools.cfg` / `lz_mcp_toos_desc.txt`，本机不存在。

## A.11 次要程序一览（均〔静态〕，与硬件控制无关）

| 文件 | 用途 | 备注 |
| --- | --- | --- |
| `LZTray.exe` | .NET Framework 4.6.2 WPF 托盘宿主（`Hardcodet.NotifyIcon.Wpf`，EntityFramework 6）。参数 `--onlytray`、`--lzmain`、`--from=<来源>`、`--url=`、`--gamecenter`、`--homepage`、`--mygame`、`--repair`、`--service`、`--ccsdk`、`--DesktopRightClick`。自身仅 3 条 WQL：注册表值 `IsLOEnable` 变化、`Win32_Process` 的父进程与进程列表 | 硬件逻辑都在 `LZTrayPlugin.dll` |
| `LZTrayPlugin.dll` | 11 个导出（见 A.3）。除 WMI 外还有：HID 枚举（`SetupDiGetClassDevsW(HidGuid)` + `HidD_SetFeature`）、`RegisterPowerSettingNotification`（AC/DC 变化 `{31F9F286-5084-42FE-B720-2B0264993763}`）、热键 ID `0x65`–`0x68`（`0x68` = Alt+H）、`WH_KEYBOARD_LL` 全局键盘钩子、共享内存 `FileMap.LZToolKitHost.ShareFps`；内嵌 OpenVINO 人物检测模型 | 导入 `HID.DLL`、`SETUPAPI.dll`、`pdh.dll`、`dxgi.dll`、`d3d11.dll`、`POWRPROF.dll`、`tdh.dll` |
| `LZAgent.exe` | CEF 进程，AI 助手 / 语音球；窗口类 `LZAgentWin`、`LZAgentOSR`；截屏转 base64（`ScreenCaptureHelper.cpp`） | 加载远程页面 |
| `LZStrategy.exe` | 前端热更新、每日检查快捷方式、运行 `EMDriverAssist.exe`；参数 `--lzclose`、`--ccsdk`；互斥体 `LZStrategy_20220125` | — |
| `LenovoUtil.exe` | 把 `SetFileDefault.dll` / `ResetFileDefault.dll` 用 `RtlCreateUserThread` + `LoadLibraryA` 注入 `explorer.exe`，改默认浏览器与 `.pdf` 关联到 `SLBrowserHTML` / `SLBrowserPDF`；管理服务 `SLBDriver`；创建 `Legion Zone.lnk` | 有侵入性，替代品不要照搬 |
| `HardwareInfoHelp.exe` | 经 `WrapPlugin.dll` → `PCMBatterySettingsPlugin.dll` 读取序列号、LUDP MAC、机型与快充支持，写入注册表 `…\LegionZone\hardwareinfo` | 写入设备标识（见 05 篇 5.2） |
| `lzolhelp64.exe` + `lzolhelp64.dll` | 把 DLL 注入 `explorer.exe`（先验签），hook `NtUserEnableIAMAccess`、调 `SetWindowBand`，把托盘的性能监控浮窗提到壳层之上 | 有侵入性 |
| `EMDriverAssist.exe` | 驱动更新 + 硬件/软件信息采集（源文件 `Hardware\WMIReader.cpp`、`Software\SoftInfoByRegistry.cpp`、`BrowseHistory.cpp`、`TaskbarPin\TaskBarPinnedInfo.cpp`），调用 `7zwrap.exe` 解包；联网 `ldc.lenovo.com.cn`、`privilege.lenovo.com.cn` | 隐私相关 |
| `env_detect.exe` | 建假窗口取 OpenGL 信息并解析 `dxdiag /t` 输出，结果写注册表 `…\GraphicInfo\` | — |
| `LAC_Setup.exe`、`AndrowsInstaller.exe` | Legion Accessory Central 安装包（Inno Setup）；应用宝安卓子系统安装器 | — |
| `cardCounter.exe` + `helperCtrlCenter.dll` | OpenCV 记牌器及其启停插件（`Start_JiPaiQi` / `Stop_JiPaiQi`） | `helperCtrlCenter.dll` 不参与任何 IPC |
| `LTools.dll`、`7zwrap.exe`、`ShortcutUtil.dll` | 快捷方式工具、改名的 7-Zip 独立版、快捷方式增删改查 | — |
| `LegionZoneExt64.dll`、`LegionZoneExtInstaller.exe`、`LegionZone.cat` | 资源管理器右键菜单扩展（稀疏包，`/install`、`/uninstall componentName`，点击后以 `--DesktopRightClick` 启动主程序）；`.cat` 为联想签名目录文件，覆盖对象未确认 | — |
| `qone.dll` | 腾讯设备指纹 SDK `5.1.3.18-qone`（依赖 `qimei.dll`；读磁盘、`GetSystemFirmwareTable`、WLAN 接口、`PnpInstanceID`、显示设备；内嵌 RSA 公钥上报） | 全目录无静态引用者，加载者未确认 |
| `ludp.dll` / `ludp_x64.dll`、`Sentry\` | 联想遥测 SDK（`trackEvent2`、`getUniqeDeviceID`）、崩溃上报 | 见 05 篇 5.9 |
| `GameFinder.dll`、`StoreConn.dll`、`LsfSdk.dll` | 本地游戏扫描/启动/卸载、联想应用商店联通、联想账号登录 SDK（WebView2，`com_lenovo_lsf_user.db`） | 账号功能，替代品不做 |
| `AuroraDll64.dll` | hidapi + 台式机前面板灯效板 PGTB 控制（`IsSupportPGTB` 等；USB HID） | 笔记本无关 |
| `Legion_Device\webdevlist` | 服务器下发的外设插件表（`pkgName`、`vid`、`pid`、`pkgUrl`、`pkgVersion`），按 `VID_PID.dll` 命名下载，内部用 SetupDi + `HidD_SetFeature/GetFeature` | HID 报告格式未提取 |
| `installer\LZInstall.exe` | 638 MB 自研安装器：`.rsrc` 内 `ZIPRES #141` 为 658 MB 的 7z 归档（头被改写，未解包），`#129` 为安装器皮肤，`DLL #142` 为 `7z.dll`，`MANIFEST #143` 与 `manifest.json` 同大小 | 动作见 01 篇 1.2 |
| `widget\OCSetUp.msi` | Intel XTU 驱动包（`XTU`、`Drivers`、`CommonDrivers`、`XtuExtensionDriverDir`…） | 见 03 篇 3.4 |
| `Legion_Device\`（版本目录内为空）、`LXSDK\`（仅 `Qt5Core.dll`）、`trayplugin\`（`LZGameSDK.dll`、`LZSpeeding.dll`） | — | — |

**第三方目录**：`DouDou\`（.NET AI 伙伴，WebView2）、`LeiGod\` 与 `leishenSdk\`（雷神加速器；后者自带多颗网络内核驱动 `nnndisfilter.sys`、`tap0901.sys`、`npcap.sys`、`nfwfp.sys`、`NNDivert64.sys` 等，本机未运行）、`XunYouSdk\`（迅游语音/配音）、`LeStore\`（应用商店传输）、`thirdparty\`（WebView2/桌面运行时安装器、OpenVINO/OpenCV、AI 模型）、`Sentry\`（崩溃上报）。
