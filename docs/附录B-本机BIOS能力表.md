# 附录 B：本机 BIOS 能力表（83VK / UFCN29WW）

> 生成方式：2026-12-26 由脚本解析 Legion Zone 自己缓存的 WMI 查询结果 `%ProgramData%\Lenovo\LENOVO_ZONE\Data\LZKVFile\`，未做任何转写。
> 缓存时间：`LENOVO_CAPABILITY_DATA_00/01` 为 2026-12-25，`LENOVO_FAN_TABLE_DATA` 为 2026-10-28。Legion Zone 在检测到 BIOS 版本变化时会删除该缓存并重建（`phwcap`/`PWMI` 字符串 `Bios Update, so delete Bios Cache`）。
> 名称来源：〔LZ〕= `phwcap.dll` 内 `LZWmiX80.cpp` 的官方 ID→名称表；〔LLT〕= 开源 LenovoLegionToolkit 的 `CapabilityID` 枚举；〔LZ 前端〕= `localhtml\js` 中的用法。未标注来源的名称为 LZ 官方表。
> 非管理员无法直接读取这些实例（实测全部“拒绝访问”），需要管理员后可用 `SELECT * FROM LENOVO_CAPABILITY_DATA_00` 等语句复核。

本机机型：Legion Y7000X IAX11，MTM 83VK，BIOS UFCN29WW（2026-07-31）。

## B.1 LENOVO_CAPABILITY_DATA_00（开关/状态类能力）

`Capability` 为能力位，`DefaultValue` 为默认值。能力位含义见正文 2.8。

| IDs | 名称 | Capability | DefaultValue |
| --- | --- | --- | --- |
| `0x00010000` | iGPU Mode（显卡模式：混合/独显） | 7 | 0 |
| `0x00020000` | Fn+R | 7 | 1 |
| `0x00030000` | Flip boot（翻盖开机） | 7 | 1 |
| `0x00040000` | Nvidia GPU DDS（动态显示切换） | 7 | 1 |
| `0x00050001` | AMD A+A Smart Shift Mode | 0 | 0 |
| `0x00050002` | AMD STT | 0 | 0 |
| `0x00060000` | Bluetooth Keyboard | 0 | 0 |
| `0x000A0000` | （LZ/LLT 中均无名称） | 5 | 1 |
| `0x000B0000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x000E0100` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x000E0200` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x000E0300` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x000EFF00` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x000EE000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00100000` | GodModeFnQSwitchable（超能可否经 Fn+Q 切换）〔LLT〕 | 7 | 0 |
| `0x00120000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00130000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x00140000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x00150000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x00150001` | （LZ/LLT 中均无名称） | 9 | 1 |
| `0x00160000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00170000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x00180000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x00190000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x001A0000` | OverDrive〔LLT〕 | 0 | 0 |
| `0x001B0000` | （LZ/LLT 中均无名称） | 0 | 1 |
| `0x001C0001` | （LZ/LLT 中均无名称） | 5 | 0 |
| `0x001C0002` | （LZ/LLT 中均无名称） | 5 | 0 |
| `0x001D0000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x001E0000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x001F0000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00200000` | （LZ/LLT 中均无名称） | 7 | 0 |
| `0x00210000` | （LZ/LLT 中均无名称） | 7 | 0 |
| `0x00220000` | （LZ/LLT 中均无名称） | 73 | 0 |
| `0x00230000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x00240000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00250000` | （LZ/LLT 中均无名称） | 7 | 0 |
| `0x00260000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x00270000` | （LZ/LLT 中均无名称） | 3 | 1 |
| `0x00280000` | （LZ/LLT 中均无名称） | 7 | 0 |
| `0x00290000` | （LZ/LLT 中均无名称） | 249 | 1 |
| `0x002A0000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x002B0000` | GsyncModeOptions〔LZ 前端〕 | 63 | 1 |
| `0x002C0000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x002D0000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x002E0000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00300000` | （LZ/LLT 中均无名称） | 8335879 | 1 |
| `0x00310000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00320000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x00340000` | （LZ/LLT 中均无名称） | 1793 | 0 |
| `0x020C0000` | （LZ/LLT 中均无名称） | 9 | 0 |
| `0x03010001` | AC Instant boot | 7 | 1 |
| `0x03010002` | PD Instant boot | 7 | 1 |
| `0x03020000` | Charging Mode | 7 | 1 |
| `0x03030000` | AC and PD Status | 3 | 1 |
| `0x03040000` | （LZ/LLT 中均无名称） | 3 | 1 |
| `0x04010000` | Fan Table | 7 | 1 |
| `0x04020000` | Fan Full Speed | 7 | 0 |
| `0x04020001` | （LZ/LLT 中均无名称） | 7 | 0 |
| `0x04030001` | Current Fan Speed - CPU Fan | 7 | 1 |
| `0x04030002` | Current Fan Speed - GPU Fan ID | 7 | 1 |
| `0x04040000` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x04050000` | （LZ/LLT 中均无名称） | 7 | 0 |
| `0x04060000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x05000001` | （LZ/LLT 中均无名称） | 7 | 85 |
| `0x05010000` | Thermistor CPU Sensor Temperature | 7 | 1 |
| `0x05040000` | CPU DTS Sensor Temperature | 3 | 1 |
| `0x05050000` | GPU DTS Sensor Temperature | 3 | 1 |
| `0x050C0000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x050D0000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x050E0000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x06010000` | （LZ/LLT 中均无名称） | 7 | 1 |
| `0x06020000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x06030000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x06040000` | （LZ/LLT 中均无名称） | 3 | 0 |
| `0x08010000` | （LZ/LLT 中均无名称） | 9 | 1 |
| `0x09010000` | （LZ/LLT 中均无名称） | 3 | 1 |
| `0x0A010000` | （LZ/LLT 中均无名称） | 7 | 1 |
| `0x0A020000` | （LZ/LLT 中均无名称） | 3 | 1 |
| `0x0A030001` | （LZ/LLT 中均无名称） | 1 | 0 |
| `0x0A030002` | （LZ/LLT 中均无名称） | 1 | 0 |
| `0x0A030003` | （LZ/LLT 中均无名称） | 1 | 0 |
| `0x0A030004` | （LZ/LLT 中均无名称） | 1 | 0 |
| `0x0B010004` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x0B010005` | （LZ/LLT 中均无名称） | 0 | 0 |
| `0x0C010000` | （LZ/LLT 中均无名称） | 262145 | 1 |
| `0x0D010000` | （LZ/LLT 中均无名称） | 1 | 1 |
| `0x0D020000` | （LZ/LLT 中均无名称） | 1 | 1 |

## B.2 LENOVO_CAPABILITY_DATA_01（功耗/温度可调项）

注意 `0x0205xx00`（GPU 超频状态）在 BIOS 中每个模式返回多行，能力位不同（对应不同超频子项）。

| IDs | 名称 | Cap | Def | Min | Max | Step |
| --- | --- | --- | --- | --- | --- | --- |
| `0x01010100` | CPU ShortTerm(PL2) -- Quiet Mode | 1 | 65 | 60 | 125 | 1 |
| `0x01010200` | CPU ShortTerm(PL2) -- Balance Mode | 1 | 80 | 60 | 125 | 1 |
| `0x01010300` | CPU ShortTerm(PL2) -- Performance Mode | 1 | 100 | 60 | 125 | 1 |
| `0x0101FF00` | CPU ShortTerm(PL2) -- Custom Mode | 7 | 80 | 60 | 125 | 1 |
| `0x0101E000` | CPU ShortTerm(PL2) -- Extreme(224) Mode | 1 | 120 | 60 | 125 | 1 |
| `0x01010101` | CPU ShortTerm(PL2) -- Quiet Mode sub01 | 1 | 35 | 30 | 65 | 1 |
| `0x01010201` | CPU ShortTerm(PL2) -- Balance Mode sub01 | 1 | 55 | 30 | 65 | 1 |
| `0x01010301` | CPU ShortTerm(PL2) -- Performance Mode sub01 | 1 | 60 | 30 | 65 | 1 |
| `0x0101FF01` | CPU ShortTerm(PL2) -- Custom Mode sub01 | 7 | 55 | 30 | 65 | 1 |
| `0x0101E001` | CPU ShortTerm(PL2) -- Extreme(224) Mode sub01 | 1 | 55 | 30 | 65 | 1 |
| `0x01020100` | CPU LongTerm(PL1) -- Quiet Mode | 1 | 45 | 40 | 105 | 1 |
| `0x01020200` | CPU LongTerm(PL1) -- Balance Mode | 1 | 65 | 40 | 105 | 1 |
| `0x01020300` | CPU LongTerm(PL1) -- Performance Mode | 1 | 90 | 40 | 105 | 1 |
| `0x0102FF00` | CPU LongTerm(PL1) -- Custom Mode | 7 | 65 | 40 | 105 | 1 |
| `0x0102E000` | CPU LongTerm(PL1) -- Extreme(224) Mode | 1 | 100 | 40 | 105 | 1 |
| `0x01030100` | CPU Peak -- Quiet Mode | 1 | 266 | 60 | 271 | 1 |
| `0x01030200` | CPU Peak -- Balance Mode | 1 | 266 | 60 | 271 | 1 |
| `0x01030300` | CPU Peak -- Performance Mode | 1 | 266 | 60 | 271 | 1 |
| `0x0103FF00` | CPU Peak -- Custom Mode | 7 | 266 | 60 | 271 | 1 |
| `0x0103E000` | CPU Peak -- Extreme(224) Mode | 1 | 266 | 60 | 271 | 1 |
| `0x01030101` | CPU Peak -- Quiet Mode sub01 | 1 | 266 | 60 | 271 | 1 |
| `0x01030201` | CPU Peak -- Balance Mode sub01 | 1 | 266 | 60 | 271 | 1 |
| `0x01030301` | CPU Peak -- Performance Mode sub01 | 1 | 266 | 60 | 271 | 1 |
| `0x0103FF01` | CPU Peak -- Custom Mode sub01 | 7 | 266 | 60 | 271 | 1 |
| `0x0103E001` | CPU Peak -- Extreme(224) Mode sub01 | 1 | 266 | 60 | 271 | 1 |
| `0x01040100` | CPU ThermalCtrl -- Quiet Mode | 1 | 103 | 85 | 103 | 1 |
| `0x01040200` | CPU ThermalCtrl -- Balance Mode | 1 | 103 | 85 | 103 | 1 |
| `0x01040300` | CPU ThermalCtrl -- Performance Mode | 1 | 103 | 85 | 103 | 1 |
| `0x0104FF00` | CPU ThermalCtrl -- Custom Mode | 7 | 103 | 85 | 103 | 1 |
| `0x0104E000` | CPU ThermalCtrl -- Extreme(224) Mode | 1 | 103 | 85 | 103 | 1 |
| `0x01060100` | CPU CrossLoading -- Quiet Mode | 1 | 35 | 30 | 65 | 1 |
| `0x01060200` | CPU CrossLoading -- Balance Mode | 1 | 55 | 30 | 65 | 1 |
| `0x01060300` | CPU CrossLoading -- Performance Mode | 1 | 60 | 30 | 65 | 1 |
| `0x0106FF00` | CPU CrossLoading -- Custom Mode | 7 | 55 | 30 | 65 | 1 |
| `0x0106E000` | CPU CrossLoading -- Extreme(224) Mode | 1 | 55 | 30 | 65 | 1 |
| `0x01070100` | CPU PL1 Tau -- Quiet Mode | 1025 | 56 | 20 | 160 | 0 |
| `0x01070200` | CPU PL1 Tau -- Balance Mode | 1025 | 56 | 20 | 160 | 0 |
| `0x01070300` | CPU PL1 Tau -- Performance Mode | 1025 | 56 | 20 | 160 | 0 |
| `0x0107FF00` | CPU PL1 Tau -- Custom Mode | 1031 | 56 | 20 | 160 | 0 |
| `0x0107E000` | CPU PL1 Tau -- Extreme(224) Mode | 1025 | 56 | 20 | 160 | 0 |
| `0x02010100` | GPU PPAB(DynamicBoost) -- Quiet Mode | 1025 | 10 | 0 | 15 | 0 |
| `0x02010200` | GPU PPAB(DynamicBoost) -- Balance Mode | 1025 | 15 | 0 | 15 | 0 |
| `0x02010300` | GPU PPAB(DynamicBoost) -- Performance Mode | 1025 | 15 | 0 | 15 | 0 |
| `0x0201FF00` | GPU PPAB(DynamicBoost) -- Custom Mode | 1031 | 15 | 0 | 15 | 0 |
| `0x0201E000` | GPU PPAB(DynamicBoost) -- Extreme(224) Mode | 1025 | 15 | 0 | 15 | 0 |
| `0x02020100` | GPU cTGP -- Quiet Mode | 1025 | 50 | 45 | 115 | 0 |
| `0x02020200` | GPU cTGP -- Balance Mode | 1025 | 60 | 45 | 115 | 0 |
| `0x02020300` | GPU cTGP -- Performance Mode | 1025 | 100 | 45 | 115 | 0 |
| `0x0202FF00` | GPU cTGP -- Custom Mode | 1031 | 60 | 45 | 115 | 0 |
| `0x0202E000` | GPU cTGP -- Extreme(224) Mode | 1025 | 100 | 45 | 115 | 0 |
| `0x02030100` | GPU ThermalLimit -- Quiet Mode | 1 | 87 | 75 | 87 | 1 |
| `0x02030200` | GPU ThermalLimit -- Balance Mode | 1 | 87 | 75 | 87 | 1 |
| `0x02030300` | GPU ThermalLimit -- Performance Mode | 1 | 87 | 75 | 87 | 1 |
| `0x0203FF00` | GPU ThermalLimit -- Custom Mode | 7 | 87 | 75 | 87 | 1 |
| `0x0203E000` | GPU ThermalLimit -- Extreme(224) Mode | 1 | 87 | 75 | 87 | 1 |
| `0x02040100` | GPU PPAB trigger -- Quiet Mode | 1 | 25 | 10 | 70 | 1 |
| `0x02040200` | GPU PPAB trigger -- Balance Mode | 1 | 45 | 10 | 70 | 1 |
| `0x02040300` | GPU PPAB trigger -- Performance Mode | 1 | 50 | 10 | 70 | 1 |
| `0x0204FF00` | GPU PPAB trigger -- Custom Mode | 7 | 45 | 10 | 70 | 1 |
| `0x0204E000` | GPU PPAB trigger -- Extreme(224) Mode | 1 | 70 | 10 | 70 | 1 |
| `0x02050100` | GPU GPU OC status -- Quiet Mode | 0 | 0 | 0 | 0 | 0 |
| `0x02050200` | GPU GPU OC status -- Balance Mode | 329 | 0 | 0 | 200 | 150 |
| `0x02050300` | GPU GPU OC status -- Performance Mode | 329 | 1 | 0 | 200 | 150 |
| `0x0205FF00` | GPU GPU OC status -- Custom Mode | 73 | 0 | 0 | 200 | 150 |
| `0x0205E000` | GPU GPU OC status -- Extreme(224) Mode | 329 | 1 | 0 | 200 | 150 |
| `0x02050100` | GPU GPU OC status -- Quiet Mode | 0 | 0 | 0 | 0 | 0 |
| `0x02050200` | GPU GPU OC status -- Balance Mode | 87 | 0 | 0 | 200 | 150 |
| `0x02050300` | GPU GPU OC status -- Performance Mode | 87 | 1 | 0 | 200 | 150 |
| `0x0205FF00` | GPU GPU OC status -- Custom Mode | 151 | 0 | 0 | 200 | 150 |
| `0x0205E000` | GPU GPU OC status -- Extreme(224) Mode | 87 | 1 | 0 | 200 | 150 |
| `0x02050100` | GPU GPU OC status -- Quiet Mode | 0 | 0 | 0 | 0 | 0 |
| `0x02050200` | GPU GPU OC status -- Balance Mode | 353 | 0 | 0 | 200 | 150 |
| `0x02050300` | GPU GPU OC status -- Performance Mode | 353 | 1 | 0 | 200 | 150 |
| `0x0205FF00` | GPU GPU OC status -- Custom Mode | 97 | 0 | 0 | 200 | 150 |
| `0x0205E000` | GPU GPU OC status -- Extreme(224) Mode | 353 | 1 | 0 | 200 | 150 |
| `0x020B0100` | GPU GPU→CPU -- Quiet Mode | 1025 | 10 | 0 | 15 | 0 |
| `0x020B0200` | GPU GPU→CPU -- Balance Mode | 1025 | 10 | 0 | 15 | 0 |
| `0x020B0300` | GPU GPU→CPU -- Performance Mode | 1025 | 10 | 0 | 15 | 0 |
| `0x020BFF00` | GPU → CPU Dynamic Boost〔LLT〕 | 1031 | 10 | 0 | 15 | 0 |
| `0x020BE000` | GPU GPU→CPU -- Extreme(224) Mode | 1025 | 0 | 0 | 15 | 0 |

## B.3 LENOVO_CAPABILITY_DATA_01 速查（各模式默认值）

| 项目 | 范围 | 安静 | 均衡 | 野兽 | 超能 224 | 自定义 255 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| CPU ShortTerm PL2 (W) | 60–125 | 65 | 80 | 100 | 120 | 80 |
| CPU ShortTerm · 混合负载 sub01 (W) | 30–65 | 35 | 55 | 60 | 55 | 55 |
| CPU LongTerm PL1 (W) | 40–105 | 45 | 65 | 90 | 100 | 65 |
| CPU Peak (W) | 60–271 | 266 | 266 | 266 | 266 | 266 |
| CPU Peak · 混合负载 sub01 (W) | 60–271 | 266 | 266 | 266 | 266 | 266 |
| CPU Thermal Control (°C) | 85–103 | 103 | 103 | 103 | 103 | 103 |
| CPU CrossLoading (W) | 30–65 | 35 | 55 | 60 | 55 | 55 |
| CPU PL1 Tau (s) | 20–160 | 56 | 56 | 56 | 56 | 56 |
| GPU PPAB / Dynamic Boost (W) | 0–15（离散） | 10 | 15 | 15 | 15 | 15 |
| GPU cTGP / TGP (W) | 45–115（离散） | 50 | 60 | 100 | 100 | 60 |
| GPU Thermal Limit (°C) | 75–87 | 87 | 87 | 87 | 87 | 87 |
| GPU PPAB 触发点 (W) | 10–70 | 25 | 45 | 50 | 70 | 45 |
| GPU OC 状态（首行） | 0–200，step 150 | 0/0/0 | 0/0/0 | 1/1/1 | 1/1/1 | 0/0/0 |
| GPU→CPU Dynamic Boost (W) | 0–15（离散） | 10 | 10 | 10 | 0 | 10 |

## B.4 LENOVO_FAN_TABLE_DATA（固件风扇表）

每个模式 3 组：`Fan_Id 1 / Sensor_ID 4`（CPU DTS）、`Fan_Id 2 / Sensor_ID 5`（GPU DTS）、`Fan_Id 1 / Sensor_ID 1`（CPU 热敏电阻）。均为 10 节点，步长 100 RPM。

| Mode | Fan | Sensor | Min | Max | Step | 仅可上调区间 | DesignMax | 温度节点 (°C) | 转速节点 (RPM) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 3 野兽 | 1 | 4 | 0 | 4600 | 100 | 4–10 | 9 | 52 56 58 60 62 64 66 68 85 101 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 3 野兽 | 2 | 5 | 0 | 4800 | 100 | 4–10 | 9 | 51 57 60 63 66 70 73 76 79 100 | 1600 2000 2200 2400 2800 3100 3300 3700 4300 4800 |
| 3 野兽 | 1 | 1 | 0 | 4600 | 100 | 4–10 | 9 | 51 55 57 59 61 64 68 71 74 120 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 2 均衡 | 1 | 4 | 0 | 4600 | 100 | 4–10 | 7 | 55 61 66 68 70 72 74 74 74 101 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 2 均衡 | 2 | 5 | 0 | 4800 | 100 | 4–10 | 7 | 49 53 55 57 59 61 70 70 70 100 | 1600 2000 2200 2400 2800 3100 3300 3700 4300 4800 |
| 2 均衡 | 1 | 1 | 0 | 4600 | 100 | 4–10 | 7 | 50 54 56 58 60 59 62 62 62 120 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 1 安静 | 1 | 4 | 0 | 4600 | 100 | 4–10 | 5 | 52 56 58 60 65 65 65 65 65 101 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 1 安静 | 2 | 5 | 0 | 4800 | 100 | 4–10 | 5 | 51 57 60 63 67 67 67 67 67 100 | 1600 2000 2200 2400 2800 3100 3300 3700 4300 4800 |
| 1 安静 | 1 | 1 | 0 | 4600 | 100 | 4–10 | 5 | 50 54 56 58 58 58 58 58 58 120 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 255 自定义 | 1 | 4 | 0 | 4600 | 100 | 4–10 | 10 | 55 61 66 68 70 72 74 74 74 101 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 255 自定义 | 2 | 5 | 0 | 4800 | 100 | 4–10 | 10 | 49 53 55 57 59 61 70 70 70 100 | 1600 2000 2200 2400 2800 3100 3300 3700 4300 4800 |
| 255 自定义 | 1 | 1 | 0 | 4600 | 100 | 4–10 | 10 | 50 54 56 58 60 59 62 62 62 120 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 224 超能 | 1 | 4 | 0 | 4600 | 100 | 4–10 | 10 | 52 56 58 60 62 64 66 68 70 101 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |
| 224 超能 | 2 | 5 | 0 | 4800 | 100 | 4–10 | 10 | 51 57 60 63 66 70 73 76 78 100 | 1600 2000 2200 2400 2800 3100 3300 3700 4300 4800 |
| 224 超能 | 1 | 1 | 0 | 4600 | 100 | 4–10 | 10 | 51 55 57 59 61 64 68 71 74 120 | 1300 1700 1900 2100 2500 2800 3100 3400 3800 4600 |

## B.5 其他缓存

**LENOVO_LIGHTING_DATA**（2026-10-28）：

```json
[[{"d": "Lighting_ID", "v": 0}, {"d": "Control_interface", "v": 0}, {"d": "Lighting_Type", "v": 9}, {"d": "State_Type_Num", "v": 3}, {"d": "Default_State", "v": 0}, {"d": "Brightness_Level", "v": 3}, {"d": "Default_Brightness_Level", "v": 1}]]
```

**phwcap_Get_Static_Dev_Info**：`{"AppVersion":"2.0.29.9292","CpuType":0,"GpuType":1,"IsNB":1,"IsSupCpuOC":0,"IsSupGpuOC":5,"LZVersion":6,"n_d_version":0}`（CpuType 0 = Intel，GpuType 1 = NVIDIA，本机不支持 CPU 超频，GPU 超频类型 5，LegionZone 接口版本 6）。
