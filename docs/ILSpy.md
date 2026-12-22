# Inspección del ensamblado con ILSpy

Este documento recoge los pasos de análisis utilizados para entender el punto de entrada del mod.

1. Localizar `TeamSoda.Duckov.Core.dll` en `Duckov_Data/Managed` dentro de la instalación del juego.
2. Abrir el archivo con ILSpy.
3. Buscar el tipo `Duckov.Modding.ModBehaviour`.
4. Revisar la clase base y confirmar su relación con `UnityEngine.MonoBehaviour`.
5. Abrir `Setup(...)` y observar cómo inicializa las referencias del gestor y los metadatos del mod.
6. Seguir la llamada a `OnAfterSetup()` y comprobar que el método es virtual/sobrescribible.

La documentación de la API también describe `Setup(ModManager, ModInfo)` como el método de inicialización que llama a `OnAfterSetup`. En el proyecto, `OnAfterSetup()` es el punto donde se ejecuta la demostración.

ILSpy reconstruye una representación legible del código administrado a partir del ensamblado .NET. La salida puede diferir del código fuente original —por ejemplo, en nombres locales o estructura—, por lo que conviene contrastar la interpretación con metadatos, firmas y flujo de llamadas.

No se adjunta una captura de ILSpy porque no venía en el ZIP original. La explicación recoge el recorrido que se siguió durante el análisis, pero no inventa una evidencia visual.

Referencia: [ILSpy — proyecto oficial](https://github.com/icsharpcode/ILSpy)
