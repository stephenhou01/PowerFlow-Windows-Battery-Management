# 编译、验证与扩展

## 本地构建

在 64 位 Windows 10 或 11、.NET Framework 4.8 环境解压源码，进入源码目录。脚本可在 Windows PowerShell 5.1 运行，不需要下载 NuGet 包。若设备有脚本执行限制，应按本机管理策略使用可信脚本。

```powershell
.\build.ps1
.\tests\Run.ps1
.\package.ps1
```

默认生成 bin\PowerFlow.exe，打包生成 dist\PowerFlow.exe 和 dist\PowerFlow-Portable.zip。构建脚本接受 -Platform x86、x64 或 anycpu。x86 是当前发行目标。换平台前应重新测试电池驱动、SQLite 和 DPI。重编译会引入 PE 时间等差异，发布哈希只对应本次提供的二进制文件。tools\MakeIcon.cs 从同一矢量绘图代码输出多尺寸应用图标。

## 1.8 应用耗电实测

构建使用系统自带的 PDH 和 SQLite。build.ps1 会将仓库根目录的 PowerTasks.xml 作为资源嵌入应用，并同时构建每用户安装程序。package.ps1 生成独立 EXE、安装包、便携版和 SHA256SUMS.txt。发布前另运行 tests\Sleep.ps1、tests\Tasks.ps1、tests\Lab.ps1。后两组的界面测试使用示例数据目录。不要打包测试输出或实际用户目录。

LabSampler.cs 用 PID、创建时间和会话对齐进程，按适配器与物理引擎合并 GPU Engine Running Time。LabWindow.cs 与 LabDrawing.cs 负责独立窗口，EnergyTrial.cs 负责对照状态、积分、汇总和 SQLite 表。采集复用原有后台轮询。新表只保存完整配对。详情见[计算与使用说明](app-tests.zh-CN.md)。

## 1.5 的五种显示语言

Language.cs 通过 GetUserDefaultUILanguage 读取用户界面语言。settings.ini 里的 language 保存 auto、zh、en、fr、es 或 ja。自动模式按语言匹配地区变体，不支持的语言使用英语。Strings.cs 每项依次为简体中文、英语、法语、西班牙语和日语，带参数的句子按语言排列占位符。切换只更新界面线程、托盘和控件，SQLite 数值与程序分类键保持稳定。新增语言后请同步更新语言列表、选择区和 tests/LanguageChecks.cs。

## 1.4 的本地记录

- Trends.cs 与 History.cs 共享 Windows SQLite 连接和现有约 45 秒写入事务。capacity 以电池摘要、规格和本地日期为键。usage_day 以本地日期和 UTF-8 文件名的十六进制编码为键。编码用于无损读写，不能提供加密保护。升级只新建表，不改旧 points 表的定义。旧数据没有满充容量和程序信息，不据此推算衰减。
- Activity.cs 复用采样线程，接电时不枚举进程。每分钟用 Toolhelp、GetProcessTimes 和 GetSystemTimes 对比同一 PID 和创建时刻的进程，剔除空闲时间，以进程名汇总并单列差额。前台按 GetForegroundWindow 和最近输入识别。两种视图使用不同的分母。Insights.cs 负责显示，F6 为趋势，F7 为程序统计。
- tests/TrendChecks.cs 只参与测试。编译使用 History.cs 的独立工具时，同时传入 Trends.cs 和 Activity.cs。

## 模块

- Native.cs 只负责枚举和查询。电池句柄用 SafeFileHandle 包装。优先使用系统电池，跳过短时 UPS，区分未知值与零值。
- Readings.cs 定义 IBatteryProvider 和 IVendor。WindowsProvider 合并 Win32、电池驱动、WinRT 和低频 WMI，Lenovo 负责可选上限。Reading 以 W、V、Wh 和 UTC 毫秒为内部量纲，保留 null 与供电状态。迁移平台时可先把 Reading 与接口移到共享类库，再实现新 provider。
- PowerMeter.cs 只采纳类型为输入、单位倍率已知、有整机关联且唯一有效的计量项，排除 PNP0C0A 电池设备。缺失时 10 分钟后再探测。Flow.cs 的外接读数仅在用户提交时做本次差值换算，不进入自动数据源。
- 1.2 版的 Reading.ChargePercent 仅在充电且两项绝对容量可用时求比例。GaugeLabel 负责四位小数的统一格式，GaugePercent 供圆环和充电目标提醒使用，避免 Windows 整数取整过早触发。没有新采样时，不用功率积分外推电量。历史数据结构保持不变。
- 1.3 的 Simulator.cs 捕获拖动并转换 DPI 坐标。ChargeScenario 将输入限制在 1 至 100 个百分点或 1 至 180 分钟。Engine.Simulate 取同一加权速度，无实时充电时最多回看一小时内最近一个充电段并标记时间，计算结果与实测历史分离。拖动测试可运行 .\tests\WindowTest.ps1 -X 88 -Y 305 -DragTo 137 -Save .\trial.png，使用主面板逻辑坐标。
- Engine.Gain 与 SecondsFor 使用同一加权平均功率。若每分钟速度为 r = 100 × 平均瓦数 ÷ (60 × 满充 Wh)，则 t 分钟的电量换算为 t × r 个百分点，充 p 个百分点需 60 × p ÷ r 秒。正向换算不截断到当前电量上限，目标时间由独立算法计算。
- Engine.cs 维护会话、功率时间序列、均值、能量和预测。按最近 150 秒做指数加权，时间常数 70 秒，过滤方向不符、零值及无效点。每档历史至少 90 秒有效数据，累计 300 秒达到最高权重，当前档最高 25%，后续档最高 80%。数据不足时使用即时或加权功率。未在 80% 处硬编码一个未知的减速倍数。断点超过 15 秒、状态变化、唤醒等会重建观测段。
- History.cs 使用 Windows 自带 winsqlite3.dll，约 45 秒合并提交本机数值记录。32 位入口和回调均使用 StdCall。points 表含 UTC 毫秒 t、会话起点 s、状态 mode、有符号瓦数 w、系统电量 p、增量能量 energy、有效时长 sec。统计只取充电段。过期记录自动清理。若更换电池，建议先备份并移走旧库，避免两块电池共用学习曲线。
- Program.cs 负责单实例、原生 NotifyIcon、定时器、单飞采样和通知。采样放入工作线程，回到 UI 线程整合，防止多次轮询重叠。Options.cs 保存设置，只有用户切换启动项时才更新 HKCU 的 Run 项。
- Window.cs、Dashboard.cs、Pages.cs、Drawing.cs、Mini.cs 实现自绘界面。逻辑尺寸 372 × 662，按每屏 DPI 和工作区约束缩放。主面板隐藏时停动画并释放后备绘图缓冲。

## 测试入口

- tests\Run.ps1 在独立目录构建断言程序，临时数据库与产品隔离。测试用固定输入仅用于验证算法，不会链接到 PowerFlow.exe。
- 用 Windows PowerShell 5.1 运行 tests\probe.ps1 做约 66 秒 WinRT/WMI 对照，运行 tests\compare.ps1 自动编译 Inspect.cs 做 42 组 IOCTL/WMI/WinRT 对照。两脚本为单电池设备编写。Collect.cs 是独立的只读采样器，可用 Language.cs、Strings.cs、Native.cs、Readings.cs、PowerMeter.cs、Engine.cs、History.cs、Trends.cs、Activity.cs 及 System.Management.dll 单独编译。传入一个存在的测试目录，创建名为 stop 的文件结束。
- tests\Startup.ps1 -Exe .\bin\PowerFlow.exe 用于无运行实例时测量第一次消息空闲。tests\Measure.ps1 用于记录已运行进程的 CPU 和内存。tests\Observe.ps1 用本机网络端点快照与 WMI 辅助核验。以上采集工具与产品进程分离。
- 应用运行时可用 .\bin\PowerFlow.exe --panel 展开，再运行 .\tests\WindowTest.ps1 -Save .\panel.png。脚本只捕获指定应用窗口。若要检查多档布局，先退出应用，然后执行下面的命令。Layout 使用真实电池，独立测试目录，只做离屏绘制，不调整系统 DPI。

```powershell
$compiler="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
& $compiler /main:Layout /nologo /optimize+ /r:System.Management.dll /target:exe /platform:x86 /win32manifest:src\PowerFlow.manifest /resource:PowerTasks.xml,PowerTasks.xml /out:bin\Layout.exe src\*.cs tests\Layout.cs
.\bin\Layout.exe bin\layout-results
```

## 后续工作

支持更多厂商时先记录每个传感器的来源、时间、单位和未知值。把品牌扩展实现为独立 IVendor，验证固件状态和启用标记，避免使用未核验的注册表缓存。若增加自动 USB-C 功率表或适配器遥测，必须另设独立字段及时间戳，不得覆盖电池端功率。要量化预测误差，应按不同起始电量、不同负载完整采集多次充电过程，保留未参与学习的会话做盲测。
