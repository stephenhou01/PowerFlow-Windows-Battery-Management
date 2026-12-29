namespace PowerFlow {
internal static partial class L {
    internal static string SleepReplay {get{return Pick("导入","Import","Import","Importado","取込");}}
    internal static string SleepTab { get{return Pick("睡眠","Sleep","Veille","Suspensión","スリープ");}}
    internal static string SleepLog { get{return Pick("睡眠阻止记录","Sleep requests","Demandes de veille","Solicitudes de energía","スリープ抑止の記録");}}
    internal static string[] SleepSections {get{return new[]{Pick("当前请求","Live","En cours","Actual","現在"),Pick("历史请求","History","Historique","Historial","履歴"),Pick("待机分析","Standby","Veille","Repos","待機分析")};}}
    internal static string SleepToggle {get{return Pick("自动记录睡眠请求","Log power requests","Enregistrer les demandes","Registrar solicitudes","電源要求を記録");}}
    internal static string SleepData {get{return Pick("本机 30 天 · 约 30–60 秒采样","30 days · 30–60 s samples","30 jours · toutes les 30–60 s","30 días · cada 30–60 s","30日間 · 30～60秒ごと");}}
    internal static string SleepRead {get{return Pick("正在读取电源请求…","Reading power requests…","Lecture en cours…","Leyendo solicitudes…","読み込み中…");}}
    internal static string SleepDenied {get{return Pick("读取名称需要管理员权限","Admin needed for names","Droits admin requis","Se requiere administrador","管理者権限が必要です");}}
    internal static string SleepHelp {get{return Pick("退出 PowerFlow，再以管理员身份运行","Quit PowerFlow and run as administrator","Quittez et relancez en administrateur","Cierra y ejecuta como administrador","終了後、管理者として実行してください");}}
    internal static string SleepNone {get{return Pick("未发现保持运行请求","No active keep-awake requests","Aucun blocage demandé","Sin solicitudes de actividad","スリープ抑止要求なし");}}
    internal static string SleepMore {get{return Pick("其他电源请求","Other requests","Autres demandes","Otras solicitudes","その他の電源要求");}}
    internal static string SleepFailed {get{return Pick("电源请求读取失败","Request query failed","Échec de la lecture","Error al consultar","要求を取得できませんでした");}}
    internal static string SleepPause {get{return Pick("记录已暂停","Logging paused","Suivi en pause","Registro en pausa","記録を一時停止");}}
    internal static string SleepIdle {get{return Pick("空闲","Idle","Inactif","Inactivo","無操作");}}
    internal static string SleepCheck {get{return Pick("立即刷新","Refresh","Actualiser","Actualizar","更新");}}
    internal static string SleepRequests {get{return Pick("项保活请求","keep-awake","en cours","activas","件の抑止要求");}}
    internal static string SleepEmpty {get{return Pick("暂无可显示的记录","No records yet","Aucun relevé","Sin registros","記録はありません");}}
    internal static string SleepEventsFailed {get{return Pick("无法访问 Windows 系统日志","Windows events unavailable","Journal Windows indisponible","Eventos no disponibles","システムログにアクセスできません");}}
    internal static string SleepEvidence {get{return Pick("请求是排查线索，实际睡眠以系统日志为准","Check actual sleep in Standby","Vérifiez la veille réelle dans Veille","Confirma el estado real en Reposo","実際の状態は待機分析で確認");}}
    internal static string SleepInterval {get{return Pick("时间范围为首次至末次观测，可能漏掉短请求","First to last sample · brief requests may be missed","Première à dernière détection · suivi périodique","Primera y última muestra · el registro es periódico","初回～最終検出。短い要求は未検出の場合あり");}}
    internal static string SleepSessionHint {get{return Pick("点选时段查看电量和同期请求 · Windows 事件 507","Select a session for details · Windows event 507","Sélectionnez une période · événement 507","Elige una sesión · evento 507","選択して詳細を表示 · イベント 507");}}
    internal static string SleepMatch {get{return Pick("等待期间的请求","During transition","Pendant la transition","Durante la transición","移行中の要求");}}
    internal static string SleepNoMatch {get{return Pick("此段没有可匹配的保活记录","No matching keep-awake samples","Aucune correspondance","Sin muestras coincidentes","該当する記録なし");}}
    internal static string SleepWait {get{return Pick("熄屏等待","Screen off","Écran éteint","Pantalla apagada","画面オフ");}}
    internal static string SleepDeep {get{return Pick("深度节能 / 整段熄屏","DRIPS / screen-off time","DRIPS / écran éteint","DRIPS / pantalla apagada","DRIPS / 画面オフ全体");}}
    internal static string SleepYes {get{return Pick("睡眠阶段","Sleep","Veille","Suspensión","スリープ");}}
    internal static string SleepNo {get{return Pick("未进入睡眠","No sleep","Pas de veille","Sin suspensión","スリープなし");}}
    internal static string SleepSystem {get{return Pick("保持运行","System","Système","Sistema","システム");}}
    internal static string SleepDisplay {get{return Pick("保持亮屏","Display","Affichage","Pantalla","画面");}}
    internal static string SleepLock {get{return Pick("锁屏","Locked","Verrouillé","Bloqueado","ロック");}}
    internal static string SleepOne {get{return Pick("单次采样","One sample","Un relevé","Una muestra","1回");}}
    internal static string SleepMissing {get{return Pick("部分时段未取得程序名","Names missing for some intervals","Noms parfois indisponibles","Faltan nombres en algunos tramos","一部の名前を取得できません");}}
    internal static string SleepWritten {get{return Pick("已保存","Saved","Enregistré","Guardado","保存済み");}}
    internal static string SleepExport {get{return Pick("导出 CSV","Export CSV","Exporter CSV","Exportar CSV","CSV 出力");}}
    internal static string SleepFolder {get{return Pick("所在文件夹","Open folder","Ouvrir","Abrir carpeta","フォルダー");}}
    internal static string SleepSpanHint {get{return Pick("观测次数","Samples","Relevés","Muestras","検出回数");}}
    internal static string SleepAbsence {get{return Pick("空闲或锁屏时","Idle / locked","Inactif / verrouillé","Inactivo / bloqueado","無操作またはロック");}}
    internal static string SleepSpanStart {get{return Pick("首次观测","First seen","Premier relevé","Primera muestra","初回");}}
    internal static string SleepSpanEnd {get{return Pick("末次观测","Last seen","Dernier relevé","Última muestra","最終");}}
    internal static string SleepBack {get{return Pick("返回","Back","Retour","Volver","戻る");}}
    internal static string SleepDescription {get{return Pick("整机读数，不能归为单个程序的用电量","Power is for the whole PC","Énergie du PC entier","Energía del equipo completo","消費電力は PC 全体の値です");}}
}
}
