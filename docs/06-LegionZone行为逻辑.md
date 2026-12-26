# 06 · Legion Zone 的行为逻辑

> 记录 Legion Zone 在各功能上“实际怎么做的”。证据以〔日志〕（2026-06，LZ 2.0.x）与〔静态〕（3.0.1 二进制字符串、前端 JS）为主，两者版本不同之处会标注。证据标记同 02 篇。

## 6.1 散热模式

**取值**（〔前端〕`main.*.js`）：`{1: QuietMode 安静, 2: BalanceMode 均衡, 3: PerformanceMode 野兽, 224: ExtremeMode 超能, 255: CustomMode 自定义}`。本机支持的模式由 `GetFeatureValue(0x00070000)` 的位掩码给出：bit0 安静、bit1 均衡、bit2 野兽、bit16 自定义；〔日志〕读回 `0x10007`，四者皆支持。

**界面切换**（〔日志〕主窗口 `PWMI`，2026-06-13）：

```
14:44:23:231  LENOVO_GAMEZONE_DATA::SetSmartFanMode (Data=2)            rc=0
14:44:23:445  GetPowerChargeMode -> 1                                   ┐ 切换后约 200 ms
14:44:23:454  GetSmartFanMode   -> 2                                    │ 统一回读三项
14:44:23:461  GetFeatureValue(0x0203FF00) -> 16                          ┘
14:44:25:399  SetSmartFanMode (Data=3) …（同样回读）
14:44:30:838  SetSmartFanMode (Data=255) → GetPowerChargeMode -> 1, GetSmartFanMode -> 255
14:44:34:317  SetSmartFanMode (Data=1)  → GetPowerChargeMode -> 1, GetSmartFanMode -> 1
```

每次 `SetSmartFanMode` 之后 Legion Zone 只回读、不重试；WMI 方法返回 `True` 即视为成功。6 月的日志里 `0x0203FF00` 读回 16/18，与当前 BIOS 能力表里的“GPU 温度墙 = 87”不符，说明 **ID 语义会随 BIOS 版本变化**，一切以当前能力表为准。〔推断〕

**Fn+Q**（硬件按键，由 EC/BIOS 自行切换并发出事件）：托盘收到 `LENOVO_GAMEZONE_THERMAL_MODE_EVENT` 后（〔日志〕`HWStatusAssistant.cpp`）：

```
GetThermalMode -> 2 ; GetSmartFanMode -> 2 ; GetPowerChargeMode -> 1      （各 7–16 ms）
ThermalModeChangedCallBack,bret=1, powermode=1, thermalmode=2, smartfan=2, logic=2
IsSupportPowerPlan m_isX90 = 1, m_isSupportMS = 1
SetPowerModeByCap … reg is null, so retun                                 （开关未设置，不联动）
ThermalModeChangedCallBack LZ_FN_REPORT  Notify:{"action":"LZ_Fn+QClick", …}   （遥测）
```

- Legion Zone 区分三个“模式”：`theralmode`（`GetThermalMode`，真实模式）、`smartfan`（`GetSmartFanMode`，设定值）和自己的 `logic` 模式；界面以 logic 为准。
- 以回调间隔区分来源：`ThermalModeChangedCallBack, large %d ms, changed by user` vs `less %d ms, changed by Game`。
- **超能否出现在 Fn+Q 循环里由 `0x00100000`（GodModeFnQSwitchable）控制**：〔日志〕主窗口对该 ID 反复 `SetFeatureValue(True/False)`。

**超能（224）**：
- 〔前端〕开启：`SetSmartFanMode(224)`，随后 `SetSQLStore("CurCustomModeConfigID", 2)`；关闭：`SetSmartFanMode(2)`（回均衡）。开启前若 `GetPowerChargeMode() == 2` 提示“请连接原装电源适配器后重试。”
- 〔静态〕托盘 `HWStatusAssistant.cpp`：`CurCustomModeConfigID = 2. SetSmartFanMode(0xE0)`——超能被实现为“自定义配置 #2”，所以它与自定义同色（紫），但固件模式值不同。
- 前端仅当 `GetFeatureValue(0x00090000) >= 3`（LegionZone 接口版本）时才显示超能开关（`legion-zone-plugin` `/extreme` 页）。

## 6.2 自定义模式（255）

1. **只在 255 模式下下发**：〔静态〕`phwcap.dll` `SetCustomizedModeData Direct Return, As not in Mode 0XFF`。
2. **保存与应用分离**：〔前端〕编辑页把整份配置写入 KV 存储（`CustomizedModeConfig`、`DefaultCustomizedModeConfig`、`CurCustomModeConfigID`），然后调用无参的 `SetCustomizedModeData()`；〔静态〕`SetCustomizedModeData Begin: callBySave:%d`——保存和应用走同一入口，以 `callBySave` 区分。
3. **配置结构**（〔静态〕`CustomModeSettings.cpp` 字段名 + 〔前端〕）：
   ```
   Target: "DT"|"NB"
   CPU:  CPU_OC_STATUS ("10"/"12"), Tune[{Tuneid, DefaultValue}],
         power[{Item, CurrentValue}]   // Item = PL2 / PL1 / Peak / ThermCtrl / Cross / PL1Tau
   GPU:  GPU_OC_SWITCH, GPU_OC_STATUS, AutoClockOffSet[{ClockID, defaultvalue}], ClockOffSet[...]
   FAN_TABLE: [{FanID, SensorID, SensorTemperature[10], FanSpeed[10]}]
   ```
   另有 `DefaultAPUsPPTPowerLimit`、`DefaultCpuCrossLoading`、`DefaultLongTermPowerlimit`、`DefaultShortTermPowerlimit`、`DefaultPeakPowerLimit`、`DefaultTemperatueControl`、`DefaultTemperatueLimit`、`Default_PPAB_Powerlimit`、`Default_cTGP_Powerlimit`、`DesignMaxFanSpeedNumber`、`FanTable`、`FanTableSize`、`FanID`。
4. **上限受野兽模式约束**：〔静态〕`[GetCustomizedModeData_ByPerf]curMax:%d > perfMax:%d, using perf default limit`——自定义某项的当前上限若超过野兽模式的值，就改用野兽默认值作为上限。
5. **数据库为空时按能力重置**：`ResetCustomizedModeDataByAbility_NB`（笔记本）/`_DT`（台式机），日志 `ReadSupAbility Support FanTable: %d, FanFull:%d, CPU(PL2, PL1, ThermCtrl, Cross, PL1Tau, Peak, ApuPPT), GPU_(PPAB, TGP, ThermCtrl, PPAB_Triger)`。
6. **逐项写入**（〔静态〕`LZWmiMethod.cpp`）：新 BIOS 用 `SetFeatureValue.IDs:0x%x, val:0x%x`；旧 BIOS 用 `CPU_Set_LongTerm_PowerLimit`、`GPU_Set_cTGP_PowerLimit` 等具名方法。
7. **风扇曲线**：`FAN_TABLE` → `Fan_Set_Table_NB` → WMI `LENOVO_FAN_METHOD.Fan_Set_Table`（64 字节，布局见 02 篇 2.10）。Legion Zone 会把用户曲线下发到固件；具体如何把 10 节点编码进缓冲区未确认。
8. **超频状态恢复**：`RestorPreModeOCStatus`（离开某模式时恢复之前的 CPU/GPU OC 状态：`GetThermalMode` → `GetPowerChargeMode` → `SmartFanMode`，按机型 `MTYPE`/`BIOS_VERSION` 决定）；`RefreshOcParameter_Tray`（`CPU_Get_OC_Status`、`GPU_Get_OC_Status`）。Intel 平台走 XTU（`IsXtuRunSucceed`），NVIDIA 走 `SetAdvancedGpuOC`（`NvAPI_GPU_SetPstates20`），AMD 走 Ryzen SDK。

## 6.3 电源计划 / Windows 电源模式联动

- 〔静态〕`SetPowerPlanByFanMode`：模式变化时 `powercfg -list` + `powercfg -setactive <GUID>`，三套方案见 03 篇；`SetPowerPlanByFanMode isx80 no set powerplan when mode change to custom.`。本机方案未导入，实际不生效。
- 〔静态〕`SetPowerModeByCap`：按模式调用 `PowerSetActiveOverlayScheme`，受 `HKLM\…\LegionZone\config\PowerModeSwitch` 控制；〔日志〕本机该值不存在 → `reg is null, so retun`，**即本机 Legion Zone 并未联动 Windows 电源模式**。
- 〔静态〕`PM: RegisterEffectivePowerModeNotification`：监听用户手动改电源模式，`PowerModeChangedCallBack` 同样按间隔区分“用户改”与“游戏改”。
- 〔前端〕开关：`Get/SetPowerModeSwitchState`（`Phwcap.dll`）。

## 6.4 充电

- 读：`LENOVO_GAMEZONE_DATA.GetPowerChargeMode`（0 普通 / 1 快充 / 2 养护）。〔日志〕本机 6 月始终读回 1。
- 写快充：`Phwcap.dll.SET_QUICK_CHARGE_STATE` → `PCMBatterySettingsPlugin.dll` → `\\.\EnergyDrv` IOCTL `0x831020F8`。〔静态〕
- 写养护：3.0.1 前端 JS 中没有对应写入（`SetPowerChargeMode` 0 次），推测在 `plugins\oled`（“hwsettings”）子插件或电脑管家 PCM 插件里完成，未确认。〔推断〕
- 事件：`LENOVO_GAMEZONE_POWER_CHARGE_MODE_EVENT`、`LENOVO_AC_PD_EVENT`（`mode:(0:AC,1:PD)`）；托盘 `PowerChargeModeChange_CallBack`、`AC_PD_Change_CallBack`。

## 6.5 显卡模式（混合 / 独显直连 / G-Sync）

- 能力：`IsSupportGSync`（〔日志〕本机读回 2）、`IsSupportIGPUMode`；选项 `GetFeatureValue(0x002B0000)`（GsyncModeOptions，读回 0/1/2）。〔日志〕〔前端〕
- 切换：`SetGSyncStatus(Data)`、`SetIGPUModeStatus(mode)` 或 `SetFeatureValue(0x00010000, 1)`；〔前端〕设为独显后检查 `GetFeatureValue(0x000F0000)`，否则报 `DGPU not plugout`。切换 MUX 需重启。
- 〔静态〕SmartEngine `SEGSync`：`get/set_gsync_status`、`get/set_igpumode_status`、`set_gpu_hybrid_mode`、`set_gpu_graphic_mode`、`close_all_apps_gpu`；用 WinRT `DisplayMuxDevice` 处理支持 MDM 的新机型（`Handle_Ability: CapbilityHybridMode / CapbilitydGPUHotPlug / CapbilityUmaMode / CapbilityMDM / CapbilityReportDBDC`），Gen11 与其他代际走不同代码路径。
- 独显在位通报：`LoopNotifyDgpuStatus` 循环调用 `NotifyDGPUStatus`（最多 10 次，G-Sync=1 时退出），告知 EC 独显是否在用，供动态功耗调度使用。〔静态〕
- 控制权：`SetDDSControlOwner`、`SetLightControlOwner`（把显示切换/灯光控制权交给 Legion Zone）。

## 6.6 显示

- **OverDrive**：`IsSupportOD`（〔日志〕本机 0 = 不支持）、`Get/SetODStatus`；SmartEngine `SEBiosODPlugin` 走 `LENOVO_OTHER_METHOD`，注册表 `SEBiosODPlugin\Last2D3DStatus`。
- **Fn+R**：feature `0x00020000`（本机 cap=7）。
- **自动刷新率**：注册表 `IsAutoRefreshRate`；能力来自 `LENOVO_INTERNAL_PANEL_REFRESH_RATE_DATA`；〔静态〕`ChangeRefresh_Rate m_dwPowerMode`（按供电状态切换）、`LZWmiX80::Query_CAPABILITY_Refresh_Rate not support`；Fn 热键驱动声明 `BiosACDCPanelRefreshRateMin/Max = 60/165`。SmartEngine `SESmartFps`：`get/set_auto_status`、`get/set_syncpowermode`、`get/set_fps_status`、`set_ultra_power_saving`。
- **面板 TCON**（`SETconPlugin`：DisplayMode、GamutType、ShadowBoost、BeyondVision、DynamicOD）本机不支持。

## 6.7 监控

- 〔前端〕每 2000 ms 调 `GetMonitorData2({CPU|GPU: bitmask})`，显示项由 `MonitorSettings` 配置（频率、温度、占用、风扇、显存等）。
- 〔静态〕数据源：PDH（CPU/GPU 利用率、频率）、NVAPI/NVML（NVIDIA）、ADLX（AMD）、IGCL（Intel dGPU）、`\\.\LnCoolit`（CPU 温度）；GPU 型号识别 `GetDGPUHWId` / `Get_DGPU_Device_DIDVID`，失败时“only one gpu, use it”。
- 游戏内浮层：`ui\fps.html` 等 Sciter 页面；FPS 用 PresentMon/ETW（需要管理员或 “Performance Log Users” 组）；每局数据存 `GameMonitorData\GameID_*\*.mon`。
- 也读取 Windows 自带 `MSAcpi_ThermalZoneTemperature`、`Win32_VideoController` 等（`HardwarePlugin.dll`）。

## 6.8 游戏联动

- 〔静态〕进程创建事件 `SELECT * FROM __InstanceCreationEvent WITHIN 1 WHERE TargetInstance ISA 'Win32_Process'`；游戏识别由 SmartEngine `SEGameDetect` 与 `LZSpeeding.dll` 完成。
- 〔静态〕`GameInHandle`：`SetSmartFanMode`、`SetIntelligentSubMode`；若游戏配置了自定义方案，先备份 `CustomizedModeConfig` 与 `CurCustomModeConfigID`，再写入游戏方案并 `SetSmartFanMode(255)`；游戏退出时 `GameExitHandle` 恢复（若期间用户手动改过模式则不恢复）。可附带调亮度/音量、关进程、内存清理。
- AI 优化（`[GameAiOpt]`）需要云端配置：`https://legionzone.lenovo.com/legionzone-game-assistant/api/v1/device/report`、`AIPerformanceModeConfigQuery`，失败则 `shutdown AI`。

## 6.9 其他开关

| 功能 | 接口 |
| --- | --- |
| 触控板 / Win 键锁定 | `LENOVO_GAMEZONE_DATA.SetTPStatus/GetTPStatus`、`SetWinKeyStatus/GetWinKeyStatus`（1 = 禁用）；事件 `LENOVO_GAMEZONE_KEYLOCK_STATUS_EVENT`；SmartEngine `SEKeyLocker` |
| 粘滞键、Ctrl+Shift 辅助键 | `Phwcap.dll.Get/SetStickyKeysStatus`、`Get/SetCtrlAddShiftStatus`（注册表 `GlobleStickyKeysSwitch` 等） |
| 风扇全速 | `GetFeatureValue(0x04020000)`；旧 BIOS `Fan_Set_FullSpeed` |
| 翻盖开机 / 接电开机 / PD 开机 | `0x00030000`、`0x03010001`、`0x03010002` |
| 快捷键 | `ALT+G` 控制台、`ALT+SHIFT+C` 截图、`ALT+SHIFT+D` 工具栏、`ALT+Q`/`ALT+WAVE` 语音（注册表 `LZToolkitHotkey`、`GameSnapshotHotkey`） |
| “Legion 优化” | SmartEngine `SEGamingML`：读写 HVCI/VMP 状态（`get/update_hvci_state`、`get/update_vmp_state`） |
| 外部 AI 助手（MCP） | `lz_mcp_server.exe`（stdio MCP）→ 托盘 `MCP_Request`：`lz_set_smartfan_mode`、`lz_set_gpu_mode` 会改状态，`lz_get_*` 只读；见 04 篇 4.12 与附录 A.10 |
