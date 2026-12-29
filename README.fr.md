<p align="center"><img src="assets/powerflow.png" width="72" alt="PowerFlow"></p>

<h1 align="center">PowerFlow for Windows 1.8</h1>

Appuyez sur **F10** pour consulter le temps CPU, les moteurs GPU et la décharge. Comparez deux périodes égales avec et sans l’application. Vous contrôlez son ouverture et sa fermeture. Répétez dans l’ordre inverse. Les résultats restent sur ce PC. F8 ouvre le journal de veille et F9 les tâches avec des exemples en chinois.

[PowerFlow 1.8.0 · Setup](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Setup.exe) · [SHA-256](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/SHA256SUMS.txt)

<p align="center"><strong>Gestion de la batterie sous Windows 10 et 11</strong></p>
<p align="center">
<a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow.exe"><strong>Télécharger le programme</strong></a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Portable.zip">Version portable</a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/releases/latest">SHA-256</a>
</p>
<p align="center">
<a href="README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <a href="README.ja.md">日本語</a>
</p>

PowerFlow affiche la puissance de charge en watts (W) dans la zone de notification de votre PC portable. Consultez l’autonomie estimée, le temps de charge restant et le nombre de cycles de la batterie. Ce moniteur de batterie fonctionne hors ligne. Les illustrations utilisent des données de démonstration.

<p align="center">
<img src="assets/fr.png" width="43%" alt="Puissance de charge en watts et temps restant sous Windows">
<img src="assets/fr-dark.png" width="43%" alt="Estimation du gain de charge en mode sombre">
</p>

## Premiers pas

1. Lancez PowerFlow.exe ou décompressez le ZIP en conservant portable.txt. Cliquez sur l’icône près de l’horloge. La version nécessite .NET Framework 4.8. Elle est distribuée sans signature numérique.
2. Appuyez sur **F4** ou faites un clic droit sur l’icône pour choisir **Langue**. PowerFlow suit la langue de Windows par défaut et utilise l’anglais si elle n’est pas prise en charge. Votre choix s’applique immédiatement et reste enregistré.
3. Sous **Recharge**, choisissez **Gain** ou **Durée**. Utilisez le curseur pour estimer le temps nécessaire pour gagner 30 points ou la charge obtenue en 10 minutes.
4. Appuyez sur **F5** pour afficher le flux de puissance.

## Comment vérifier la puissance de charge sous Windows ?

Le panneau principal indique la puissance nette reçue ou fournie par la batterie. Pour estimer la consommation du PC et les pertes, utilisez une mesure réelle de la puissance d’entrée. La puissance nominale du chargeur peut être différente.

## État de la batterie et données locales

**F6** affiche les capacités, les cycles et leur évolution. **F7** regroupe la décharge du PC selon l’application au premier plan. Le temps CPU figure dans un classement distinct. Ces indicateurs ne permettent pas de mesurer précisément la consommation d’une seule application.

Sur batterie, le suivi des applications est activé par défaut. Vous pouvez l’arrêter ou effacer les données avec F7. Les totaux par application sont conservés 30 jours, les courbes de puissance 90 jours et les capacités quotidiennes à long terme. La base locale n’est pas chiffrée. Le dossier de données est `%LOCALAPPDATA%\PowerFlow` ou `Data` en mode portable.
