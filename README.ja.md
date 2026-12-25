<p align="center"><img src="assets/powerflow.png" width="72" alt="PowerFlow"></p>

<h1 align="center">PowerFlow for Windows 1.5</h1>

<p align="center"><strong>充電電力、残り時間、バッテリーの健全度をタスクトレイに表示</strong></p>
<p align="center">
<a href="https://github.com/stephenhou01/PowerFlow-Windows/releases/latest/download/PowerFlow.exe"><strong>EXE をダウンロード</strong></a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows/releases/latest/download/PowerFlow-Portable.zip">ポータブル版</a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows/releases/latest">SHA-256</a>
</p>
<p align="center">
<a href="README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <a href="README.ja.md">日本語</a>
</p>

PowerFlow は、Windows 10 / 11 のノート PC で使えるオフラインのバッテリーモニターです。電池の正味電力、充電完了までの推定時間、サイクル数を表示します。以下の画面はデモデータを使用しています。

<p align="center">
<img src="assets/ja.png" width="43%" alt="PowerFlow · 充電電力、残り時間、バッテリーの健全度をタスクトレイに表示">
<img src="assets/ja-dark.png" width="43%" alt="PowerFlow · ポータブル版 · 充電電力、残り時間、バッテリーの健全度をタスクトレイに表示">
</p>

## 使い方

1. PowerFlow.exe を起動し、時計の横のアイコンをクリックします。ポータブル版は portable.txt を残して展開してください。.NET Framework 4.8 が必要です。実行ファイルにはデジタル署名がありません。
2. **F4** で設定を開き、**言語** を選択します。トレイアイコンの右クリックでも変更できます。初期設定は Windows の表示言語に従い、未対応の言語では英語を表示します。変更はすぐに反映され、次回の起動時にも保持されます。
3. 「充電の目安」で「充電量」または「時間」を選択し、スライダーを動かします。30 ポイント充電するまでの時間や、10 分で増える電池残量を試算できます。
4. **F5** で電力の流れを確認できます。PC の消費電力と変換損失の推定には、入力電力の実測値が必要です。充電器の定格出力とは異なります。

## バッテリーの推移とデータの保存

**F6** で容量、サイクル数、健全度の推移を確認できます。**F7** では、前面のアプリ別に PC 全体の放電量を集計し、CPU 使用時間を別に表示します。アプリ単体の消費電力を正確に示すものではありません。

電池駆動中は、初期設定でアプリ名ごとの日別集計を行います。F7 で停止や削除ができます。アプリの集計は 30 日間、電力グラフは 90 日間、日別容量は長期保存します。保存先は `%LOCALAPPDATA%\PowerFlow`、ポータブル版では `Data` フォルダーです。データは暗号化されていません。
