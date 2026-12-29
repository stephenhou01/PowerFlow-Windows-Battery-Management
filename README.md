<p align="center"><img src="assets/powerflow.png" width="72" alt="PowerFlow"></p>

<h1 align="center">PowerFlow for Windows 1.8</h1>

在面板按 **F10** 可查看 CPU 时间饼图、GPU 引擎占用率和整机放电量。选中程序，手动切换运行与退出状态，比较相同时长的平均瓦数、节电比例和续航变化。每轮保存在本机，支持反向复测。F8 查看睡眠记录，F9 打开待办（中文示例）。[实测指南与计算方法](docs/app-tests.zh-CN.md)

[PowerFlow 1.8.0 · Setup](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Setup.exe) · [SHA-256](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/SHA256SUMS.txt)

<p align="center"><strong>在 Windows 系统托盘查看充电功率、电池健康度和预计充满时间</strong><br>
Windows battery monitor · Charging power in watts · Time to full</p>

<p align="center">
<a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow.exe"><strong>下载 EXE</strong></a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Portable.zip">便携版 ZIP</a> · <a href="docs/usage.zh-CN.md">中文使用说明</a>
</p>

<p align="center">
简体中文 · <a href="README.en.md">English</a> · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <a href="README.ja.md">日本語</a>
</p>

插上电源，电池实际在以多少瓦充电？出门前还有 10 分钟，能多充多少电？

PowerFlow 是一款适用于 Windows 10 和 11 笔记本的离线电池监控工具。托盘图标显示电池当前的充放电功率（W），单击可查看充电速度、剩余时间和循环次数。无需账号，支持中文、英语、法语、西班牙语和日语。

<p align="center">
<img src="assets/charging-power.png" width="43%" alt="Windows 笔记本充电功率监控，拖动滑块估算充入 30% 需要多久">　
<img src="assets/charging-time.png" width="43%" alt="Windows 电池管理深色模式，按充电时长换算预计增加的电量">
</p>
<p align="center"><sub>界面示例使用演示数据。运行时读取本机硬件，缺失的传感器会标记为暂不可用。</sub></p>

## 应用耗电实测

![在示例数据下对比两段平均功率和放电量](assets/app-power-test.png)

图中 12 W 和 9 W 为演示数据。实际结果使用同一台电脑的电池读数。测试者手动启停程序，其他负载也会影响功率差。请尽量使用相同的亮度、网络和工作内容，多次交替测试。

## 30 秒上手

1. 下载并双击 [PowerFlow.exe](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow.exe)。如果没看到图标，展开时钟旁的隐藏图标区域。
2. 悬停看瓦数和预计完成时间。单击展开面板，右键可以切换迷你窗、主题、通知或退出。
3. 在「充电换算」选择「按电量」或「按时长」，拖动绿色滑块。试算不会修改充电策略。

需要 .NET Framework 4.8 和 Windows 标准电池驱动。发行版为 x86，已在 Windows 10 x64 上验证。当前版本未做代码签名。请用上方 1.8.0 的 SHA-256 校验值核对下载文件。

## 语言切换与使用指南

默认跟随 Windows 显示语言，也可右键托盘图标选择「语言 / Language」，或打开面板按 **F4**。选择立即生效，下次启动保留。简体中文、English、Français、Español 和日本語共用一个 EXE，其他系统语言默认回退到英语。

| 语言 | 使用指南 |
| --- | --- |
| 简体中文 | [Windows 电池管理与充电功率监控](docs/usage.zh-CN.md) |
| English | [Windows battery management and charging power](README.en.md) |
| Français | [Gestion de la batterie et puissance de charge sous Windows](README.fr.md) |
| Español | [Gestión de la batería y potencia de carga en Windows](README.es.md) |
| 日本語 | [Windows のバッテリー管理と充電電力の確認](README.ja.md) |

## 电池衰减和程序用电

打开「观察」可显示长期满充容量、循环次数、健康度变化和每 30 天趋势。用电分析按前台时段汇总整机电池耗电，并提供独立的 CPU 活动排行。默认在电池放电时按程序名汇总，记录保留 30 天。按 F7 可暂停或清除。前台整机放电量和 CPU 时间都不能精确计量单个程序的独立能耗。请勿分享个人数据库。详见[使用说明](docs/usage.zh-CN.md)。

## Windows 电源管理与电池监控

| 想知道什么 | 在哪里看 |
| --- | --- |
| 正在充电、暂停，还是插电仍在放电？ | 托盘图标与面板顶部显示方向和电池端净功率 |
| 再充 30% 要多久？充 10 分钟能增加多少？ | 滑块支持 1–100 个百分点和 1–180 分钟，按最近充电速度换算 |
| 什么时候充满？ | 查看预计剩余时间和本地完成时刻。积累历史后，预测会参考不同电量区间的充电速度 |
| 换一根 USB-C 线，充电速度有变化吗？ | 保持相近的系统负载和电量，比较 5 分钟、30 分钟、1 小时或本次充电曲线 |
| 电池损耗有多少？ | 查看设计容量、满充容量、健康度、循环次数，以及驱动支持的电池温度 |

## Windows 充电器功率怎么看？

主面板显示的是**电池端净功率**。例如，充电器标称 65 W，系统负载、转换损耗、电量和温度都会影响实际充入电池的瓦数。单看电池读数无法判断充电器是否输出了 65 W。

打开「功率流向」可查看硬件支持的输入功率。若 Windows 没有提供独立输入计量，可以输入外接 USB-C 功率计的同一时刻实测值，估算电脑使用和转换损耗。请勿把铭牌功率或 USB-PD 协商上限填作实测值。

## 数据留在本机

- 单文件版保存在 `%LOCALAPPDATA%\PowerFlow`。便携版请先解压，保留 `portable.txt`，数据保存在程序旁的 `Data` 文件夹。
- 充电曲线保留 90 天，程序名与用电按日汇总保留 30 天，电池容量日记录长期保留。程序默认关闭开机启动和通知，不安装驱动。
- 电池容量可读时，充电电量显示四位小数。显示位数不代表硬件测量精度。预测目标不会更改硬件充电上限。

## 新版数据

睡眠记录保留 30 天。F9 待办和 F10 完整对照记录在本机分别保存，默认长期保留。任务模板为中文，实测窗口支持五种语言。所有实测由用户手动发起，应用不会自动退出其他程序或更改电源设置。

## 从源码构建

在 Windows PowerShell 5.1 中进入仓库根目录。构建使用 .NET Framework 的 C# 编译器和 Windows 自带的 SQLite，无需下载 NuGet 包。

```powershell
.\build.ps1
.\tests\Run.ps1
.\tests\Sleep.ps1
.\tests\Tasks.ps1
.\tests\Lab.ps1
.\package.ps1
```

生成文件位于 `bin\` 和 `dist\`。更多细节见 [使用说明](docs/usage.zh-CN.md) 和 [构建与开发文档](docs/development.zh-CN.md)。

遇到兼容性问题？请在 [Issues](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/issues) 说明 Windows 版本、机型系列、接电状态和缺失字段。请勿上传序列号、设备标识或个人电池历史。
