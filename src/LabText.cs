using System;
using System.Collections.Generic;
namespace PowerFlow {
internal static class LabText {
    static readonly Dictionary<string,string[]> table=new Dictionary<string,string[]>();
    static LabText(){
        foreach(string row in Labels.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries)){
            var cells=row.Split('|');if(cells.Length!=6)throw new FormatException(cells[0]);
            table.Add(cells[0],cells);
        }
    }
    internal static string S(string key){
        var v=table[key];
        return v[L.Code=="zh"?1:L.Code=="fr"?3:L.Code=="es"?4:L.Code=="ja"?5:2];
    }
    const string Labels=@"
title|应用耗电实测|App power tests|Tests de consommation|Pruebas de consumo|アプリの消費電力
short|应用实测|Test apps|Mesurer|Medir|アプリ測定
live|实时负载|Live activity|Activité|Actividad|使用状況
testPause|对照期间暂停排名|Ranking paused during tests|Classement suspendu|Clasificación en pausa|テスト中は更新を停止
compare|对照测试|Compare|Comparer|Comparar|比較テスト
minimize|测量时最小化|Minimize while measuring|Réduire pendant la mesure|Minimizar durante la medición|測定中は最小化
switch|第一段结束，请回到 PowerFlow 切换应用状态。|First phase done. Return to PowerFlow to switch app state.|Première mesure terminée. Revenez dans PowerFlow.|Primera fase lista. Vuelve a PowerFlow.|前半の測定が終了しました。PowerFlow に戻ってください。
finished|本轮对照结束，请回到 PowerFlow 查看结果。|Round complete. Return to PowerFlow to see the result.|Test terminé. Consultez le résultat dans PowerFlow.|Prueba terminada. Consulta el resultado en PowerFlow.|測定が終了しました。PowerFlow で結果を確認してください。
library|实测档案|Results|Résultats|Resultados|測定履歴
watts|整机放电功率|Battery draw|Décharge|Descarga|全体の放電電力
energy|本次连续放电|Session energy|Énergie de la session|Energía de la sesión|今回の放電量
load|整机 CPU 使用率|Total CPU use|Utilisation CPU|Uso total de CPU|全体の CPU 使用率
share|CPU 忙碌时间分布|CPU busy time|Temps CPU actif|Tiempo de CPU activo|CPU 稼働時間の内訳
sec|CPU 秒|CPU s|CPU s|CPU s|CPU 秒
part|忙碌占比|CPU share|Part CPU|Cuota CPU|稼働比率
app|应用程序|Application|Application|Aplicación|アプリ
engine|最忙引擎|Busiest engine|Moteur actif|Motor activo|最大負荷エンジン
other|其余进程|Other processes|Autres processus|Otros procesos|他のプロセス
scope|CPU 占比按忙碌秒数计算。GPU 显示各应用最忙引擎的平均占用率。两者都不代表电量占比。|CPU shares use busy time. GPU shows each app’s busiest engine. Neither measures battery share.|CPU en temps actif. GPU par moteur le plus actif. Ces parts ne mesurent pas l’énergie.|CPU por tiempo activo. GPU por motor más activo. No miden el porcentaje de energía.|CPU は稼働時間の比率、GPU は最大負荷のエンジンの平均値。消費電力の比率とは異なります。
warming|正在采样…|Sampling…|Mesure…|Midiendo…|計測中…
gpuNA|GPU 计数器不可用|No GPU counters|GPU indisponible|GPU no disponible|GPU 計測不可
pause|请先在 F7 开启应用记录|Enable app tracking in F7|Activez le suivi avec F7|Activa el registro en F7|F7 で記録を有効にしてください
pick|选择运行中的程序|Choose a running app|Choisir une application|Elige una aplicación|実行中のアプリを選択
test|对照此应用|Test selected app|Tester la sélection|Probar selección|選択して比較
time|每段时长|Per phase|Par phase|Por fase|各区間
mins|分钟|min|min|min|分
start|开始第一段|Start first phase|Démarrer|Empezar|最初の測定
next|开始第二段|Start second phase|Deuxième mesure|Segunda fase|次の測定
end|取消本轮|Cancel round|Annuler le test|Cancelar prueba|中止
on|运行时|Running|En marche|En uso|起動中
off|退出后|Closed|Fermée|Cerrada|終了時
avg|平均功率|Mean draw|Puissance|Potencia media|平均電力
used|放电量|Discharged|Décharge|Descarga|放電量
ready|准备就绪|Ready|Prêt|Listo|準備完了
dc|需要电池供电及有效放电读数|Unplug and wait for valid discharge readings|Débranchez et attendez une mesure valide|Desenchufa y espera una lectura válida|バッテリー駆動で放電を確認してください
changed|应用运行状态在测量中改变|App state changed during measurement|État de l’application modifié|Cambió el estado de la aplicación|測定中に状態が変化しました
gap|采样中断、锁屏或电池变化|Gap, screen lock or battery change|Interruption, verrouillage ou batterie modifiée|Interrupción, bloqueo o cambio de batería|計測中断、画面ロック、電池交換
timeout|两段间隔超过 10 分钟|More than 10 min between phases|Pause supérieure à 10 min|Pausa superior a 10 min|間隔が 10 分を超えました
settle|稳定等待|Settling|Stabilisation|Estabilización|安定待ち
measure|测量中|Measuring|En cours|En curso|測定中
open|请手动启动目标应用|Open the selected app manually|Ouvrez l’application|Inicia la aplicación|アプリを起動してください
close|保存工作并手动退出目标应用|Save your work and quit the app manually|Enregistrez puis quittez l’application|Guarda tu trabajo y cierra la aplicación|作業を保存してアプリを終了してください
second|状态已切换，请开始第二段|State confirmed. Start the second phase.|État confirmé. Lancez la seconde mesure.|Estado confirmado. Inicia la segunda fase.|状態を確認しました。次の測定へ
cancelled|已取消|Cancelled|Annulé|Cancelada|中止しました
discard|本轮未计入档案|Round excluded|Test exclu|Prueba excluida|結果は保存されません
caution|保持亮度、网络和其他负载一致。每段先稳定 20 秒，切换后 10 分钟内继续。仅监测同名进程，请自行启停。|Keep brightness, network and load fixed. Allow 20 s to settle. Switch within 10 min. You control all matching processes.|Luminosité, réseau et charge constants. Attente de 20 s. Changez d’état en 10 min. Vous gérez les processus de même nom.|Fija brillo, red y carga. Espera 20 s. Cambia en 10 min. Controlas todos los procesos del mismo nombre.|明るさ、ネット、他の負荷を固定。20 秒待機後に計測。10 分以内に切替。同名プロセスは手動で操作します。
saved|已存入实测档案|Saved to results|Résultat enregistré|Resultado guardado|履歴に保存しました
retry|重试保存|Retry save|Réessayer|Reintentar|再保存
impact|退出后节省|Saving on exit|Gain à l’arrêt|Ahorro al cerrar|終了時の節約
runtime|预计续航变化|Runtime change|Autonomie|Autonomía|駆動時間の差
note|正值表示退出后省电。续航按满充至剩余 5% 估算。对照差值包含其他负载的波动。|Positive means lower draw after exit. Runtime assumes 100% to 5%. Background changes can affect results.|Gain positif si la fermeture réduit la décharge. Autonomie de 100 à 5 %. Les autres tâches influent sur la mesure.|Un valor positivo indica ahorro. Autonomía del 100 al 5 %. Las demás tareas influyen en el resultado.|正の値は終了後の節電。残量 100% から 5% までの推定値です。他の負荷にも影響されます。
empty|还没有实测档案。完成两段测量后，结果会自动保存在本机。|Complete both phases to save a result locally.|Terminez les deux mesures pour enregistrer le résultat localement.|Completa las dos fases para guardar un resultado local.|両方の測定が終わると結果がこの端末に保存されます。
rounds|轮次|Rounds|Tests|Pruebas|回数
median|节省中位数|Median saving|Gain médian|Ahorro mediano|節約の中央値
range|差值范围|Range|Étendue|Rango|範囲
quality|重复性|Repeatability|Répétabilité|Repetibilidad|再現性
few|不足 3 轮|Under 3 rounds|Moins de 3|Menos de 3|3 回未満
variable|差异小或波动大|Small or variable|Faible ou variable|Bajo o variable|微差・変動大
reverse|建议反向复测|Reverse order next|Inverser l’ordre|Invertir orden|逆順で再測定
consistent|双向结果一致|Both orders agree|Ordres cohérents|Órdenes coherentes|両順序で一致
date|本地时间|Local time|Heure locale|Hora local|現地時刻
order|先测|First|Début|Primera|最初
detail|本轮明细|Round details|Détails|Detalles|測定の詳細
delete|删除本轮|Delete round|Supprimer|Eliminar|この回を削除
confirm|仅删除选中的这一轮实测记录？|Delete this selected round only?|Supprimer ce test uniquement ?|¿Eliminar solo esta prueba?|選択した測定だけ削除しますか？
again|重复此测试|Repeat test|Recommencer|Repetir|再計測
leave|关闭会丢弃本轮未保存的数据。确定关闭？|Close and discard this unsaved round?|Fermer et perdre ce test non enregistré ?|¿Cerrar y descartar esta prueba sin guardar?|未保存の結果を破棄して閉じますか？
";
}
}
