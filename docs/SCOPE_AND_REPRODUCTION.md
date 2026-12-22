# Alcance y reproducibilidad

El documento principal describe el canal TCP inverso que se observó en la prueba original, apoyándose en la captura aportada. Por seguridad, este paquete no redistribuye el bloque de PowerShell que ejecutaba instrucciones recibidas por red ni un cargador que lo lance.

En su lugar, `src/ModBehaviour.cs` conserva la parte necesaria para comprobar el mecanismo de carga del mod y la creación de un proceso hijo, utilizando un comando fijo, visible y no interactivo con la red. Así se puede reproducir la cadena `cargador del juego → ModBehaviour → OnAfterSetup → Process.Start` sin incluir una consola remota.

La ausencia del payload original no significa que la captura se haya descartado: permanece en `evidence/02-listener-connection.png` y se explica en el README.
