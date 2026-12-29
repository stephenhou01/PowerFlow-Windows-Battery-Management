<p align="center"><img src="assets/powerflow.png" width="72" alt="PowerFlow"></p>

<h1 align="center">PowerFlow for Windows 1.8</h1>

Pulsa **F10** para ver el tiempo de CPU, los motores de GPU y la descarga. Compara dos periodos iguales con la aplicación abierta y cerrada. Tú controlas el inicio y el cierre. Repite en orden inverso. Los resultados se guardan en este equipo. F8 abre los registros de suspensión y F9 las tareas con ejemplos en chino.

[PowerFlow 1.8.0 · Setup](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Setup.exe) · [SHA-256](https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/SHA256SUMS.txt)

<p align="center"><strong>Gestión de la batería en Windows 10 y 11</strong></p>
<p align="center">
<a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow.exe"><strong>Descargar EXE</strong></a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/raw/refs/heads/builds/v1.8.0/dist/PowerFlow-Portable.zip">Versión portátil</a> · <a href="https://github.com/stephenhou01/PowerFlow-Windows-Battery-Management/releases/latest">SHA-256</a>
</p>
<p align="center">
<a href="README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <a href="README.ja.md">日本語</a>
</p>

PowerFlow muestra la potencia de carga en vatios (W) en la bandeja del sistema. Consulta la autonomía estimada, el tiempo que falta para completar la carga y el número de ciclos. Este monitor de batería para portátiles funciona sin conexión. Las capturas usan datos de demostración.

<p align="center">
<img src="assets/es.png" width="43%" alt="Potencia de carga en vatios y tiempo restante en Windows">
<img src="assets/es-dark.png" width="43%" alt="Estimación del porcentaje de carga en modo oscuro">
</p>

## Primeros pasos

1. Abre PowerFlow.exe o extrae el ZIP completo y conserva portable.txt. Pulsa el icono junto al reloj. Se requiere .NET Framework 4.8. El programa se distribuye sin firma digital.
2. Pulsa **F4** o haz clic derecho en el icono y elige **Idioma**. PowerFlow sigue el idioma de Windows y usa el inglés si el idioma no está disponible. La selección manual se aplica al instante y se recuerda al reiniciar.
3. En **Carga**, elige **Carga** o **Tiempo** y arrastra el control para calcular cuánto tardarías en ganar 30 puntos de batería o cuánto puedes cargar en 10 minutos.
4. Pulsa **F5** para ver el flujo de energía.

## ¿Cómo ver la potencia de carga en Windows?

El panel principal indica la potencia neta que recibe o entrega la batería. Para estimar el consumo del equipo y las pérdidas hace falta medir la potencia de entrada. La potencia nominal del cargador puede ser distinta.

## Salud de la batería y datos locales

**F6** muestra la capacidad, los ciclos y la evolución de la batería. **F7** agrupa la descarga del equipo según la aplicación en primer plano y muestra por separado el tiempo de CPU. Estos datos no permiten medir con precisión el consumo exclusivo de cada aplicación.

El seguimiento por aplicación se activa de forma predeterminada al usar la batería. Puedes pausarlo o borrar los datos en F7. Los totales diarios por aplicación se conservan 30 días, las curvas de potencia 90 días y las capacidades diarias a largo plazo. Los datos locales no están cifrados. Se guardan en `%LOCALAPPDATA%\PowerFlow` o en `Data` en modo portátil.
