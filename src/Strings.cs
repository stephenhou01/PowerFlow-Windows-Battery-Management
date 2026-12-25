// Column order: Simplified Chinese, English, French, Spanish, Japanese.
namespace PowerFlow {
internal static partial class L {
    internal static string Language {get{return Pick("语言","Language","Langue","Idioma","言語");}}
    internal static string AutoLanguage {get{return Pick("跟随 Windows","Windows (auto)","Windows (auto)","Windows (auto)","Windows に合わせる");}}
    internal static string Unavailable {get{return Pick("暂不可用","Unavailable","Indisponible","No disponible","取得できません");}}
    internal static string Charging {get{return Pick("正在充电","Charging","En charge","Cargando","充電中");}}
    internal static string Draining {get{return Pick("正在放电","Discharging","En décharge","Descargando","放電中");}}
    internal static string PlugDrain {get{return Pick("已插电，仍在放电","Plugged in, discharging","Sur secteur, en décharge","Enchufado, en descarga","電源接続中に放電");}}
    internal static string Full {get{return Pick("已充满","Full","Charge complète","Carga completa","満充電");}}
    internal static string LimitReached {get{return Pick("已达保护上限","Charge limit reached","Limite de charge atteinte","Límite de carga alcanzado","充電上限に到達");}}
    internal static string Paused {get{return Pick("已插电，充电暂停","Plugged in, charge paused","Sur secteur, charge en pause","Enchufado, carga en pausa","電源接続中・充電停止");}}
    internal static string Mobile {get{return Pick("使用电池","On battery","Sur batterie","Con batería","バッテリー駆動");}}
    internal static string NoReading {get{return Pick("读数暂不可用","No reading","Aucune mesure","Sin lectura","測定値なし");}}
    internal static string NoSensor {get{return Pick("传感器暂不可用","Sensor unavailable","Capteur indisponible","Sensor no disponible","センサー情報なし");}}
    internal static string SystemPower {get{return Pick("Win32 · 系统电源","Win32 · Power status","Win32 · Alimentation","Win32 · Alimentación","Win32 · 電源状態");}}
    internal static string Charged {get{return Pick("电池已充满","Battery full","Batterie chargée","Batería cargada","充電が完了しました");}}
    internal static string Reached {get{return Pick("已达目标","Target reached","Objectif atteint","Objetivo alcanzado","目標に到達");}}
    internal static string Protection {get{return Pick("已达到充电保护上限","Charge limit reached","Limite de charge atteinte","Límite de carga alcanzado","充電上限に達しました");}}
    internal static string AtGoal {get{return Pick("已达到预测目标","Target level reached","Niveau cible atteint","Nivel objetivo alcanzado","目標残量に達しました");}}
    internal static string NoEta {get{return Pick("预计时间暂不可用","No time estimate","Durée inconnue","Sin estimación","時間を推定できません");}}
    internal static string SystemEstimate {get{return Pick("系统续航","Windows estimate","Estimation Windows","Cálculo de Windows","Windows の推定");}}
    internal static string Weighted {get{return Pick("加权均值","Weighted average","Moyenne pondérée","Media ponderada","加重平均");}}
    internal static string Instant {get{return Pick("即时功率","Live power","Puissance actuelle","Potencia actual","現在の電力");}}
    internal static string Curve {get{return Pick("历史曲线","Charge history","Historique de charge","Historial de carga","充電履歴");}}
    internal static string TimeFull {get{return Pick("约 {0}充满   ·   {1}","Full in {0} · {1}","Charge en {0} · {1}","Carga en {0} · {1}","満充電まで約{0} · {1}");}}
    internal static string TimeTarget {get{return Pick("约 {0}到 {1}%   ·   {2}","{1}% in {0} · {2}","{1} % dans {0} · {2}","{1} % en {0} · {2}","{1}% まで約{0} · {2}");}}
    internal static string TimeLeft {get{return Pick("预计续航 {0}   ·   {1}","{0} left · {1}","Autonomie {0} · {1}","Autonomía {0} · {1}","残り約{0} · {1}");}}
    internal static string Slowing {get{return Pick("充电速度下降","Charging slower","Charge ralentie","Carga lenta","充電速度が低下");}}
    internal static string Voltage {get{return Pick("电压","Voltage","Tension","Voltaje","電圧");}}
    internal static string Current {get{return Pick("电流","Current","Courant","Corriente","電流");}}
    internal static string Discharged {get{return Pick("本次放出","Used","Débitée","Gastada","放電量");}}
    internal static string Added {get{return Pick("本次充入","Added","Reçue","Recibida","充電量");}}
    internal static string DrainRate {get{return Pick("放电速度","Drain rate","Décharge","Descarga","放電速度");}}
    internal static string ChargeRate {get{return Pick("充电速度","Charge rate","Charge","Carga","充電速度");}}
    internal static string PerMin {get{return Pick("%/分","%/min","%/min","%/min","%/分");}}
    internal static string Health {get{return Pick("健康度","Health","État","Salud","健全度");}}
    internal static string Cycles {get{return Pick("循环次数","Cycles","Cycles","Ciclos","サイクル");}}
    internal static string CycleUnit {get{return Pick(" 次","","",""," 回");}}
    internal static string Temp {get{return Pick("电池温度","Temperature","Température","Temperatura","電池温度");}}
    internal static string HourTiny {get{return Pick("时","h","h","h","時間");}}
    internal static string MinTiny {get{return Pick("分","m","min","min","分");}}
    internal static string SecTiny {get{return Pick("秒","s","s","s","秒");}}
    internal static string MinUnit {get{return Pick(" 分钟"," min"," min"," min"," 分");}}
    internal static string HourUnit {get{return Pick(" 小时"," h"," h"," h"," 時間");}}
    internal static string MinShort {get{return Pick(" 分"," min"," min"," min"," 分");}}
    internal static string SecUnit {get{return Pick(" 秒"," s"," s"," s"," 秒");}}
    internal static string ChargeCalc {get{return Pick("充电换算","Charge time","Recharge","Carga","充電の目安");}}
    internal static string MeanWindow {get{return Pick("近 {0} 均值","{0} avg.","Moy. sur {0}","Media de {0}","直近{0}の平均");}}
    internal static string AwaitCharge {get{return Pick("等待充电读数","Waiting for charge data","En attente de charge","Esperando datos de carga","充電データ待ち");}}
    internal static string NoChargePower {get{return Pick("暂无可换算的功率或容量","Power or capacity unavailable","Puissance ou capacité indisponible","Potencia o capacidad no disponible","電力または容量を取得できません");}}
    internal static string WhenCharging {get{return Pick("开始充电后显示增量和所需时间","Estimates appear when charging starts","Les estimations s’affichent pendant la charge","Las estimaciones aparecen al empezar a cargar","充電開始後に増加量と所要時間を表示します");}}
    internal static string Five {get{return Pick("5 分钟","5 min","5 min","5 min","5 分");}}
    internal static string Ten {get{return Pick("10 分钟","10 min","10 min","10 min","10 分");}}
    internal static string OnePct {get{return Pick("充 1%","+1%","+1 %","+1 %","+1%");}}
    internal static string FivePct {get{return Pick("充 5%","+5%","+5 %","+5 %","+5%");}}
    internal static string NavDetail {get{return Pick("详情","Info","Infos","Info","詳細");}}
    internal static string NavFlow {get{return Pick("流向","Flow","Flux","Flujo","電力");}}
    internal static string NavHistory {get{return Pick("历史","Log","Journal","Hist.","履歴");}}
    internal static string NavView {get{return Pick("观察","Stats","Suivi","Datos","分析");}}
    internal static string Power {get{return Pick("电池功率","Power","Puissance","Potencia","電池電力");}}
    internal static string Thirty {get{return Pick("30 分钟","30 min","30 min","30 min","30 分");}}
    internal static string OneHour {get{return Pick("1 小时","1 h","1 h","1 h","1 時間");}}
    internal static string Session {get{return Pick("本次","Session","Session","Sesión","今回");}}
    internal static string WaitPower {get{return Pick("等待有效功率读数","Waiting for a power reading","En attente d’une mesure de puissance","Esperando una lectura de potencia","電力の測定待ち");}}
    internal static string Now {get{return Pick("现在","Now","Actuel","Ahora","現在");}}
    internal static string ByCharge {get{return Pick("按电量","Gain","Gain","Carga","充電量");}}
    internal static string ByTime {get{return Pick("按时长","Time","Durée","Tiempo","時間");}}
    internal static string ToGain {get{return Pick("充 {0}%","+{0}%","+{0} %","+{0} %","+{0}%");}}
    internal static string Prior {get{return Pick("{0} 历史模拟","From {0}","Relevé de {0}","Dato de {0}","{0} の記録");}}
    internal static string Steady {get{return Pick("等速模拟","Steady rate","Débit constant","Ritmo fijo","等速換算");}}
    internal static string NeedRate {get{return Pick("等待有效的充电功率和满充容量","Waiting for charge rate and capacity","En attente de la puissance et de la capacité","Esperando la potencia y la capacidad","充電電力と満充電容量の取得待ち");}}
    internal static string TooLong {get{return Pick("按最近充电速度换算，时长超出可估算范围","Time exceeds the estimate range at this rate","Durée hors plage à cette vitesse de charge","La duración excede el límite a este ritmo","現在の充電速度では推定範囲を超えます");}}
    internal static string MaxGain {get{return Pick("{0}  ·  到 {1}% 最多还能充 {2}","{0} · Up to +{2} to reach {1}%","{0} · +{2} max. pour {1} %","{0} · Hasta +{2} para el {1} %","{0} · {1}% まで最大 +{2}");}}
    internal static string Predicted {get{return Pick("{0}  ·  预计电量 {1} → {2}","{0} · Estimate {1} → {2}","{0} · Prévision {1} → {2}","{0} · Previsión {1} → {2}","{0} · 予測 {1} → {2}");}}
    internal static string Drag {get{return Pick("{0}  ·  拖动滑块可换算充电量和时长","{0} · Drag to estimate time or charge","{0} · Faites glisser pour estimer","{0} · Arrastra para calcular","{0} · スライダーで時間と充電量を換算");}}
    internal static string MiniFull {get{return Pick("已满","Full","Pleine","Llena","満充電");}}
    internal static string Details {get{return Pick("详细信息","Details","Détails","Detalles","詳細情報");}}
    internal static string History {get{return Pick("充电历史","Charge history","Historique de charge","Historial de carga","充電履歴");}}
    internal static string Settings {get{return Pick("设置","Settings","Paramètres","Ajustes","設定");}}
    internal static string Flow {get{return Pick("功率流向","Power flow","Flux de puissance","Flujo de energía","電力の流れ");}}
    internal static string Insights {get{return Pick("电池观察","Battery insights","Suivi de la batterie","Datos de batería","バッテリー分析");}}
    internal static string MeterAccess {get{return Pick("外接功率计的实测输入瓦数","Measured power input in watts","Puissance d’entrée mesurée en watts","Potencia de entrada medida en vatios","外部電力計で測定した入力電力（W）");}}
    internal static string EnterPower {get{return Pick("请输入外部功率计的实际读数，单位 W。","Enter the meter reading in watts.","Entrez la mesure du wattmètre en watts.","Introduce la lectura del medidor en vatios.","外部電力計の測定値を W で入力してください。");}}
    internal static string PlugIn {get{return Pick("请连接电源并等待有效的电池功率。","Plug in and wait for a battery power reading.","Branchez le PC et attendez une mesure.","Conecta el equipo y espera una medición.","電源を接続し、電池電力の測定をお待ちください。");}}
    internal static string PowerResult {get{return Pick("{0}  ·  使用及损耗约 {1} W  ·  电池 {2} W","{0} · PC + loss ≈ {1} W · Battery {2} W","{0} · PC + pertes ≈ {1} W · Batterie {2} W","{0} · PC + pérdidas ≈ {1} W · Batería {2} W","{0} · PC＋損失 約 {1} W · 電池 {2} W");}}
    internal static string TooLow {get{return Pick("输入低于充入功率，请核对采样时刻。","Input below charge power. Check timing.","Entrée inférieure à la charge. Vérifiez l’heure.","Entrada inferior a la carga. Comprueba la hora.","入力が充電電力未満です。測定時刻を確認してください。");}}
    internal static string PowerIn {get{return Pick("电源输入","Power input","Entrée","Entrada","入力電力");}}
    internal static string ConnectedAC {get{return Pick("已连接外部电源","Plugged in","Sur secteur","Enchufado","外部電源に接続");}}
    internal static string DisconnectedAC {get{return Pick("外部电源未连接","Unplugged","Sur batterie","Sin enchufar","外部電源なし");}}
    internal static string UnknownAC {get{return Pick("供电状态暂不可用","Power status unknown","Source inconnue","Fuente desconocida","電源状態不明");}}
    internal static string Unplugged {get{return Pick("未接电","Unplugged","Débranché","Sin conectar","未接続");}}
    internal static string Computer {get{return Pick("电脑使用","PC use","Usage du PC","Uso del PC","PC の消費電力");}}
    internal static string EstLoss {get{return Pick("估算，含转换损耗","Estimate incl. losses","Estimation avec pertes","Estimación con pérdidas","推定値・変換損失込み");}}
    internal static string NoMeter {get{return Pick("缺少独立功耗读数","No separate meter","Pas de mesure séparée","Sin medición adicional","個別の測定値なし");}}
    internal static string BatteryOut {get{return Pick("电池放出","From battery","Sur batterie","De la batería","電池から放電");}}
    internal static string BatteryIn {get{return Pick("充入电池","To battery","Vers la batterie","A la batería","電池へ充電");}}
    internal static string NetPower {get{return Pick("电池端净功率","Net battery power","Puissance nette","Potencia neta","電池の正味電力");}}
    internal static string MeterCache {get{return Pick("输入采用系统级功率计读数，最多缓存 10 秒。","System meter reading cached for up to 10 s.","Mesure du système conservée au plus 10 s.","Lectura del sistema en caché hasta 10 s.","システム電力計の値を最大 10 秒間保持します。");}}
    internal static string NoSplit {get{return Pick("本机未提供有效的输入功率，无法自动拆分。","No input reading for an automatic breakdown.","Sans mesure d’entrée, pas de répartition auto.","Sin lectura de entrada no hay desglose automático.","入力電力が不明なため自動で内訳を表示できません。");}}
    internal static string ExtMeter {get{return Pick("外接功率计换算","External meter","Wattmètre externe","Medidor externo","外部電力計で計算");}}
    internal static string Once {get{return Pick("单次计算","One reading","Calcul ponctuel","Cálculo puntual","今回のみ");}}
    internal static string Calculate {get{return Pick("计算使用功率","Calculate PC use","Calculer l’usage","Calcular uso","消費電力を計算");}}
    internal static string RealInput {get{return Pick("填入此刻实测输入瓦数，请勿填充电器额定值。","Use the current reading from your meter.","Indiquez la puissance mesurée en ce moment.","Introduce la potencia medida en este momento.","現在の入力電力の実測値を W で入力してください。");}}
    internal static string TempFrom {get{return Pick("温度来自电池传感器。","Reading from the battery sensor.","Mesure du capteur de la batterie.","Lectura del sensor de la batería.","電池センサーの測定値です。");}}
    internal static string NoTemp {get{return Pick("系统未返回独立的电池温度读数。","No battery temperature reading from Windows.","Windows ne fournit pas la température de la batterie.","Windows no indica la temperatura de la batería.","電池の温度を Windows から取得できません。");}}
    internal static string SeeTemp {get{return Pick("可在主面板查看实时温度。","See the live temperature on the main panel.","La température est visible sur le panneau principal.","Consulta la temperatura en el panel principal.","メイン画面で現在の温度を確認できます。");}}
    internal static string NotCpu {get{return Pick("主板热区和 CPU 的温度不能代替电池温度。","CPU and board temperatures are separate.","Le processeur et la carte ont leurs propres sondes.","La CPU y la placa tienen sensores diferentes.","CPU や基板の温度とは異なります。");}}
    internal static string Device {get{return Pick("本机电池","Device battery","Batterie du PC","Batería del equipo","この PC の電池");}}
    internal static string Data {get{return Pick("数据来源","Source","Source","Fuente","データ元");}}
    internal static string Packs {get{return Pick("电池组","Battery packs","Batteries","Baterías","電池パック");}}
    internal static string PackCount {get{return Pick("{0} 组","{0}","{0}","{0}","{0} 個");}}
    internal static string Aggregate {get{return Pick("系统汇总","System total","Total système","Total del sistema","システム合計");}}
    internal static string Supply {get{return Pick("外部供电","External power","Alimentation","Alimentación","外部電源");}}
    internal static string Connected {get{return Pick("已连接","Connected","Branché","Conectada","接続中");}}
    internal static string Disconnected {get{return Pick("未连接","Disconnected","Débranché","Desconectada","未接続");}}
    internal static string Basis {get{return Pick("预测依据","Estimate based on","Estimation","Cálculo basado en","予測の根拠");}}
    internal static string DesignCapacity {get{return Pick("设计容量","Design capacity","Capacité nominale","Capacidad de diseño","設計容量");}}
    internal static string Capacity {get{return Pick("当前最大容量","Full capacity","Capacité à pleine charge","Capacidad máxima","満充電容量");}}
    internal static string Remaining {get{return Pick("剩余容量","Remaining","Capacité restante","Capacidad restante","残容量");}}
    internal static string Limit {get{return Pick("充电保护上限","Charge limit","Limite de charge","Límite de carga","充電上限");}}
    internal static string Target {get{return Pick("预测目标","Target","Objectif","Objetivo","予測目標");}}
    internal static string Manual {get{return Pick("手动","Manual","Manuel","Manual","手動");}}
    internal static string Automatic {get{return Pick("自动","Auto","Auto","Auto","自動");}}
    internal static string Rated {get{return Pick("充电器额定功率","Charger rating","Puissance nominale","Potencia nominal","充電器の定格出力");}}
    internal static string Measured {get{return Pick("实际输入功率","Measured input","Entrée mesurée","Entrada medida","実測入力");}}
    internal static string Load {get{return Pick("使用及转换损耗","PC use + losses","PC et pertes","PC y pérdidas","消費＋変換損失");}}
    internal static string AmpsCalc {get{return Pick("功率为电池端净值，电流由功率和电压换算。","Net battery power. Current = power / voltage.","Puissance nette. Courant = puissance / tension.","Potencia neta. Corriente = potencia / voltaje.","電池の正味電力と電圧から電流を求めます。");}}
    internal static string Relative {get{return Pick("设备只报告相对单位，无法换算为瓦。","Relative units cannot be converted to watts.","Les valeurs relatives ne donnent pas de watts.","No se pueden convertir valores relativos a vatios.","相対値のみのため W に換算できません。");}}
    internal static string HealthFormula {get{return Pick("健康度为满充容量与设计容量之比。","Health = full capacity / design capacity.","État = capacité actuelle / capacité nominale.","Salud = capacidad máxima / capacidad de diseño.","健全度は設計容量に対する満充電容量の割合です。");}}
    internal static string Status {get{return Pick("当前状态","Current status","État actuel","Estado actual","現在の状態");}}
    internal static string SessionTime {get{return Pick("从 {0} 开始记录   ·   {1}有效数据","Since {0} · {1} recorded","Depuis {0} · {1} de données","Desde las {0} · {1} registrados","{0} 開始 · 有効な記録 {1}");}}
    internal static string OnCharge {get{return Pick("下次开始充电时将自动记录","Recording starts with your next charge","Enregistrement à la prochaine charge","El registro se inicia con la próxima carga","次の充電開始時に自動で記録します");}}
    internal static string Last90 {get{return Pick("过去 90 天","Last 90 days","90 derniers jours","Últimos 90 días","過去 90 日間");}}
    internal static string Range {get{return Pick("电量区间  /  充入量","Level / Energy added","Niveau / Énergie reçue","Nivel / Energía cargada","残量の変化 / 充電量");}}
    internal static string NoHistory {get{return Pick("暂无已结束的充电记录","No completed charges yet","Aucune charge terminée","Sin cargas finalizadas","完了した充電記録はありません");}}
    internal static string NoDatabase {get{return Pick("本地历史库暂不可用","Local history unavailable","Historique indisponible","Historial local no disponible","ローカル履歴を利用できません");}}
    internal static string AfterCharge {get{return Pick("正在充电的记录会在结束后出现","An active charge appears here when it ends","La charge en cours apparaîtra à la fin","La carga actual aparecerá cuando termine","充電が終わるとここに表示されます");}}
    internal static string CanMonitor {get{return Pick("实时监控仍可使用","Live readings are still available","Les mesures en direct restent disponibles","Las lecturas en vivo siguen disponibles","リアルタイム表示は利用できます");}}
    internal static string MeanPower {get{return Pick("均值 ","Avg. ","Moy. ","Media ","平均 ");}}
    internal static string TooBrief {get{return Pick("观测时间较短","Short sample","Mesure brève","Muestra breve","短時間の記録");}}
    internal static string WriteFailed {get{return Pick("历史写入暂不可用","Cannot save history","Écriture impossible","No se puede guardar el historial","履歴を保存できません");}}
    internal static string SaveEvery {get{return Pick("第 {0} 页   ·   每 45 秒保存至本机","Page {0} · Saved locally every 45 s","Page {0} · Sauvegarde locale toutes les 45 s","Pág. {0} · Guardado local cada 45 s","{0} ページ · 45 秒ごとに端末に保存");}}
    internal static string Theme {get{return Pick("外观","Theme","Thème","Tema","外観");}}
    internal static string System {get{return Pick("跟随系统","System","Système","Sistema","システム");}}
    internal static string Light {get{return Pick("浅色","Light","Clair","Claro","ライト");}}
    internal static string Dark {get{return Pick("深色","Dark","Sombre","Oscuro","ダーク");}}
    internal static string Startup {get{return Pick("登录 Windows 时启动","Start at Windows sign-in","Lancer à la connexion Windows","Iniciar al entrar en Windows","Windows ログイン時に起動");}}
    internal static string Floating {get{return Pick("显示迷你悬浮窗","Show mini window","Afficher la mini-fenêtre","Mostrar miniventana","ミニウィンドウを表示");}}
    internal static string OnTop {get{return Pick("始终置顶","Always on top","Toujours au premier plan","Siempre visible","常に手前に表示");}}
    internal static string PassThrough {get{return Pick("鼠标穿透","Click through","Ignorer les clics","Ignorar clics","クリックを透過");}}
    internal static string Hide {get{return Pick("鼠标移开后自动隐藏","Hide when pointer leaves","Masquer quand le pointeur s’éloigne","Ocultar al retirar el cursor","マウスが離れたら隠す");}}
    internal static string Opacity {get{return Pick("不透明度","Opacity","Opacité","Opacidad","不透明度");}}
    internal static string FullAlert {get{return Pick("充满或达到目标时通知","Notify at full charge or target","Alerte à pleine charge ou à l’objectif","Avisar al completar la carga o la meta","満充電または目標到達時に通知");}}
    internal static string SlowAlert {get{return Pick("插电仍放电或充电变慢时通知","Alert for slow charge or drain on AC","Charge lente ou décharge sur secteur","Avisar de carga lenta o descarga con red","接続中の放電や充電速度低下を通知");}}
    internal static string TargetNote {get{return Pick("预测目标只用于估算时间，不改变硬件充电设置。","The target only affects time estimates.","L’objectif sert uniquement à estimer la durée.","El objetivo solo cambia la estimación de tiempo.","目標は予測専用です。充電制御は変更しません。");}}
    internal static string LocalOnly {get{return Pick("所有数据仅保存在本机","All data stays on this PC","Données sur ce PC uniquement","Datos solo en este equipo","すべてのデータを端末内に保存");}}
    internal static string SettingsFailed {get{return Pick("设置未能保存，请检查目录权限","Cannot save settings. Check folder access.","Vérifiez les droits d’écriture du dossier.","Comprueba los permisos de la carpeta.","設定を保存できません。権限を確認してください。");}}
    internal static string StartFail {get{return Pick("启动失败：","Could not start. ","Échec du démarrage. ","Error al iniciar. ","起動できませんでした。");}}
    internal static string Reading {get{return Pick("正在读取电池","Reading battery","Lecture de la batterie","Leyendo la batería","バッテリーを確認中");}}
    internal static string ReachedPct {get{return Pick("电量已达到 {0}%","Battery reached {0}%","Batterie à {0} %","La batería ha llegado al {0} %","残量が {0}% に達しました");}}
    internal static string SlowNotice {get{return Pick("充电速度持续下降，请检查供电和负载。","Charging is slowing down. Check the power supply and workload.","La charge ralentit. Vérifiez l’alimentation et la charge du PC.","La carga se ralentiza. Revisa la alimentación y la actividad del equipo.","充電速度が低下しています。電源と負荷を確認してください。");}}
    internal static string PlugNotice {get{return Pick("已插电，电池仍在放电。","The battery is draining while plugged in.","La batterie se décharge sur secteur.","La batería se descarga aunque está enchufada.","電源接続中も放電しています。");}}
    internal static string Slow {get{return Pick("充电变慢","Slow charge","Charge lente","Carga lenta","低速充電");}}
    internal static string ShowDetails {get{return Pick("查看详细信息","Show details","Afficher les détails","Ver detalles","詳細を表示");}}
    internal static string ShowHistory {get{return Pick("打开充电历史","Charge history","Historique de charge","Historial de carga","充電履歴を開く");}}
    internal static string ShowWear {get{return Pick("电池衰减趋势","Battery health trends","Évolution de la batterie","Evolución de la batería","バッテリー劣化の推移");}}
    internal static string StartAuto {get{return Pick("开机自动启动","Start at sign-in","Lancer à la connexion","Iniciar con Windows","ログイン時に起動");}}
    internal static string NotifySettings {get{return Pick("通知设置","Notifications","Notifications","Notificaciones","通知設定");}}
    internal static string Themes {get{return Pick("主题设置","Theme","Thème","Tema","テーマ");}}
    internal static string Exit {get{return Pick("退出 PowerFlow","Exit PowerFlow","Quitter PowerFlow","Salir de PowerFlow","PowerFlow を終了");}}
    internal static string RunFailed {get{return Pick("无法更新当前用户的登录启动项。","Cannot change startup for this user.","Impossible de modifier le démarrage automatique.","No se pudo cambiar el inicio automático.","自動起動の設定を変更できません。");}}
    internal static string Idle {get{return Pick("空闲或锁屏","Idle or locked","Inactif ou verrouillé","Inactivo o bloqueado","アイドル・ロック中");}}
    internal static string UnknownApp {get{return Pick("切换或未识别","Switched / unknown","Transition / inconnu","Cambio o sin identificar","切替中・不明");}}
    internal static string Rest {get{return Pick("系统及其余活动","System and other","Système et autres","Sistema y otros","システム・その他");}}
    internal static string Wear {get{return Pick("衰减趋势","Battery health","État de la batterie","Salud de la batería","劣化の推移");}}
    internal static string Usage {get{return Pick("用电分析","Energy use","Consommation","Consumo","電力使用状況");}}
    internal static string CheckDisk {get{return Pick("请检查数据目录的写入权限和磁盘空间","Check folder permissions and disk space","Vérifiez les droits et l’espace disque","Revisa los permisos y el espacio en disco","保存先の権限と空き容量を確認してください");}}
    internal static string NotSaved {get{return Pick("数据未完整保存，请检查本地存储","Some data could not be saved. Check storage.","Sauvegarde incomplète. Vérifiez le disque.","Guardado incompleto. Revisa el disco.","一部のデータを保存できませんでした");}}
    internal static string WaitCap {get{return Pick("等待有效容量","Waiting for capacity data","En attente des capacités","Esperando datos de capacidad","容量データの取得待ち");}}
    internal static string DriverCap {get{return Pick("需要电池驱动提供满充容量和设计容量","The driver must report full and design capacity","Le pilote doit fournir les deux capacités","El controlador debe indicar ambas capacidades","設計容量と満充電容量の両方が必要です");}}
    internal static string BatteryHealth {get{return Pick("电池健康度","Battery health","État de la batterie","Salud de la batería","バッテリー健全度");}}
    internal static string FullWh {get{return Pick("满充 {0} Wh","Full {0} Wh","À pleine charge {0} Wh","Máxima {0} Wh","満充電 {0} Wh");}}
    internal static string DesignWh {get{return Pick("设计 {0} Wh","Design {0} Wh","Nominale {0} Wh","Diseño {0} Wh","設計 {0} Wh");}}
    internal static string HealthTrend {get{return Pick("健康度变化","Health trend","Évolution","Evolución","健全度の推移");}}
    internal static string Seven {get{return Pick("7 天","7 d","7 j","7 d","7 日");}}
    internal static string Month {get{return Pick("30 天","30 d","30 j","30 d","30 日");}}
    internal static string Quarter {get{return Pick("90 天","90 d","90 j","90 d","90 日");}}
    internal static string All {get{return Pick("全部","All","Tout","Todo","全期間");}}
    internal static string Delta {get{return Pick("区间变化  {0} 个百分点","Change  {0} pp","Variation  {0} pt","Cambio  {0} pp","期間変化  {0} ポイント");}}
    internal static string FromDate {get{return Pick("{0} 起   ·   {1} 天有记录","Since {0} · {1} d logged","Depuis le {0} · {1} j","Desde {0} · {1} d","{0} から · 記録 {1} 日");}}
    internal static string DeltaCycles {get{return Pick("循环 {0} 次","Cycles {0}","Cycles {0}","Ciclos {0}","サイクル {0} 回");}}
    internal static string NoCycles {get{return Pick("循环未知","No cycle data","Cycles inconnus","Sin ciclos","回数不明");}}
    internal static string Observed {get{return Pick("累计观测","Time logged","Durée suivie","Tiempo total","累計記録時間");}}
    internal static string OnBattery {get{return Pick("电池供电","On battery","Sur batterie","Con batería","電池駆動");}}
    internal static string Longer {get{return Pick("切换至 30 天或更长区间查看衰减速度","Select 30 days or more to see the rate","Choisissez au moins 30 j pour voir le rythme","Elige 30 días o más para ver la tendencia","劣化速度は 30 日以上の期間で表示されます");}}
    internal static string Monthly {get{return Pick("每 30 天约 {0} 个百分点","About {0} pp per 30 days","Environ {0} pt sur 30 jours","Aprox. {0} pp cada 30 días","30 日ごとに約 {0} ポイント");}}
    internal static string Learning {get{return Pick("正在积累数据，暂不判断衰减速度","Gathering data to estimate wear","Collecte de données sur l’usure","Recopilando datos de desgaste","劣化速度を推定するためデータを収集中");}}
    internal static string PointRate {get{return Pick("按区间趋势，每下降 1 个百分点约 {0} 天","About {0} days per percentage point lost","Environ {0} jours pour perdre un point","Un punto porcentual menos cada {0} días aprox.","1 ポイントの低下に約 {0} 日");}}
    internal static string MedianNote {get{return Pick("按首尾各 7 天的中位数估算，容量可能回升。","First and last 7-day medians. Capacity can rise.","Médianes sur 7 j aux deux extrémités. Hausse possible.","Medianas de 7 días al inicio y al final. Puede subir.","最初と最後の 7 日の中央値で推定。回復もあり得ます。");}}
    internal static string WaitDays {get{return Pick("需跨满 14 天，首尾各 7 天至少有 3 天记录。","14+ days. Log 3 days in both first and last weeks.","14 j min. Suivre 3 j la première et la dernière semaine.","14 días y 3 días de uso en la primera y última semana.","14 日以上、最初と最後の週に各 3 日以上の記録が必要");}}
    internal static string RecentValue {get{return Pick("本次容量不可用，显示最近的有效记录","Showing the last valid capacity","Dernière capacité connue","Última capacidad válida","直近の有効な容量を表示中");}}
    internal static string Daily {get{return Pick("每日保留容量和循环次数  ·  仅存本机","Daily capacity and cycles · Stored locally","Capacité et cycles par jour · Stockage local","Capacidad y ciclos diarios · Datos locales","容量とサイクル数を毎日端末内に保存");}}
    internal static string Baseline {get{return Pick("首日基线","Baseline","Référence","Valor inicial","初日基準");}}
    internal static string Tomorrow {get{return Pick("明天开始绘制趋势","Trend starts tomorrow","Courbe dès demain","Gráfica desde mañana","翌日からグラフを表示");}}
    internal static string Today {get{return Pick("今天","Today","Aujourd’hui","Hoy","今日");}}
    internal static string LastWeek {get{return Pick("近 7 天","Last 7 days","7 derniers jours","Últimos 7 días","過去 7 日");}}
    internal static string LastMonth {get{return Pick("近 30 天","Last 30 days","30 derniers jours","Últimos 30 días","過去 30 日");}}
    internal static string Stopped {get{return Pick("已暂停","Paused","En pause","En pausa","一時停止");}}
    internal static string Recording {get{return Pick("记录中","Recording","En cours","Grabando","記録中");}}
    internal static string OnAC {get{return Pick("已插电","Plugged in","Secteur","Conectado","電源接続");}}
    internal static string Waiting {get{return Pick("等待放电","Waiting","En attente","En espera","待機中");}}
    internal static string UseStatus {get{return Pick("电池放出  ·  {0}","Used · {0}","Décharge · {0}","Consumo · {0}","放電量 · {0}");}}
    internal static string Logged {get{return Pick("记录时长","Time logged","Durée suivie","Tiempo medido","記録時間");}}
    internal static string Foreground {get{return Pick("前台期间","Foreground","Premier plan","Primer plano","前面アプリ");}}
    internal static string Cpu {get{return Pick("CPU 活动","CPU activity","Activité CPU","Actividad CPU","CPU 使用時間");}}
    internal static string AppPaused {get{return Pick("程序统计已暂停","App tracking paused","Suivi des applis en pause","Registro de apps en pausa","アプリの集計を一時停止中");}}
    internal static string FirstSample {get{return Pick("等待首个完整采样周期","Collecting the first sample","Première mesure en cours","Tomando la primera muestra","初回の測定中");}}
    internal static string NoUsage {get{return Pick("暂无这段时间的用电数据","No usage data for this period","Aucune donnée sur cette période","Sin datos en este período","この期間の電力データはありません");}}
    internal static string ResumeHint {get{return Pick("打开下方开关即可继续记录","Use the switch below to resume","Réactivez le suivi ci-dessous","Activa el registro abajo para continuar","下のスイッチで記録を再開できます");}}
    internal static string OneMinute {get{return Pick("连续使用电池约 1 分钟后更新","Updates after about a minute on battery","Après environ une minute sur batterie","Se actualiza tras un minuto con batería","電池駆動が約 1 分続くと更新します");}}
    internal static string UnplugHint {get{return Pick("拔电并开始放电后自动记录","Records automatically when on battery","Suivi automatique sur batterie","Registro automático al usar la batería","電源を外して放電すると自動で記録します");}}
    internal static string CpuExplain {get{return Pick("占比按 CPU 活动时间计算，包含前台和后台。","Share of CPU time, including background activity.","Part du temps CPU actif, y compris en arrière-plan.","Porcentaje de tiempo de CPU, incluido el segundo plano.","前面と背面のアプリを含む CPU 稼働時間の割合です。");}}
    internal static string FrontExplain {get{return Pick("占比按前台期间整机放电量计算，含屏幕与后台。","Battery used while each app was in front.","Décharge pendant l’utilisation de chaque appli.","Descarga al usar cada app en primer plano.","前面アプリ別の総放電量です。画面や背面処理も含みます。");}}
    internal static string CpuCaveat {get{return Pick("不代表耗电占比，可能漏掉短时进程和 GPU 负载。","CPU time alone cannot measure app energy use.","Le temps CPU seul ne mesure pas l’énergie utilisée.","El tiempo de CPU no mide la energía de cada app.","電力比ではありません。GPU や短い処理は対象外の場合あり。");}}
    internal static string FrontCaveat {get{return Pick("瓦数为该时段整机均值，不能归为单个程序独耗。","Average watts include display and background use.","Moyenne du PC, écran et tâches de fond inclus.","Media del equipo, con pantalla y segundo plano.","W は各アプリが前面にある間の PC 全体の平均です。");}}
    internal static string TrackApps {get{return Pick("仅在电池放电时统计程序","Track apps on battery only","Suivre les applis sur batterie uniquement","Registrar apps solo al usar la batería","電池駆動中のみアプリを集計");}}
    internal static string SaveError {get{return Pick("设置保存失败","Settings not saved","Réglages non enregistrés","Error al guardar ajustes","設定の保存に失敗");}}
    internal static string ClearError {get{return Pick("清除失败，请检查存储","Could not clear data","Échec de la suppression","No se pudo borrar","削除できませんでした");}}
    internal static string Retention {get{return Pick("本地按日汇总  ·  保留 30 天","Daily totals · Local · 30 days","Totaux locaux · 30 jours","Totales locales · 30 días","端末内で日別集計 · 30 日間");}}
    internal static string ConfirmClear {get{return Pick("再次点击确认清除","Click again to clear","Confirmer l’effacement","Confirmar borrado","再度押すと削除");}}
    internal static string ClearApps {get{return Pick("清除程序记录","Clear app data","Effacer le suivi","Borrar datos de apps","アプリ記録を削除");}}
}
}
