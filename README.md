# Escape From Duckov — análisis de ejecución de código mediante mods

## Introducción

Hace unos días, mientras buscaba juegos en Steam, volví a fijarme en *Escape From Duckov*. Al revisar algunos comentarios de la comunidad encontré usuarios preocupados por el comportamiento de determinados mods. Eso me llevó a comprobar hasta dónde llega realmente el código que se carga mediante el sistema de mods del juego.

La idea fue sencilla: crear un mod mínimo en C#, entender cómo lo inicializa el juego y comprobar qué capacidades conserva el código una vez cargado. La prueba terminó demostrando que un mod puede iniciar procesos externos y, en el escenario documentado, establecer una conexión TCP inversa desde el equipo donde se ejecuta el juego.

Es importante precisar el alcance: **esto no demuestra por sí solo una vulnerabilidad RCE explotable de forma remota contra una instalación limpia del juego**. La ejecución comienza cuando el usuario instala y activa un mod. El riesgo que se estudia es el de ejecutar código no confiable dentro del proceso del juego y con los permisos de la cuenta que lo ha iniciado.

## Entorno y herramientas

- *Escape From Duckov* para Windows.
- Microsoft Visual Studio para crear y compilar una biblioteca de clases C#.
- .NET Standard 2.1 como framework objetivo.
- `TeamSoda.Duckov.Core.dll` y `UnityEngine.CoreModule.dll`, tomadas de la instalación del juego.
- ILSpy para inspeccionar el ensamblado `TeamSoda.Duckov.Core.dll` y seguir el ciclo de inicialización de los mods.
- Un equipo Linux para recibir la conexión de red durante la prueba.


## 1. Cómo carga el juego un mod

La guía comunitaria de modding describe una estructura basada en una carpeta por mod dentro de `Duckov_Data/Mods`. Para que el juego pueda identificarlo se utilizan, como mínimo, el ensamblado `.dll`, `info.ini` y `preview.png`.

En este caso la estructura utilizada como referencia es:

```text
Duckov_Data/
└── Mods/
    └── DuckovSecurityPoC/
        ├── DuckovSecurityPoC.dll
        ├── info.ini
        └── preview.png
```

El archivo `info.ini` contiene tres campos relevantes:

- `name`: identifica el mod y se utiliza para localizar el espacio de nombres y el ensamblado.
- `displayName`: nombre que aparece en la interfaz del juego.
- `description`: descripción visible en la lista de mods.

La guía de modding explica que el juego crea un `GameObject` para el mod y añade un componente del tipo `ModBehaviour`. Esta clase debe heredar de `Duckov.Modding.ModBehaviour`, que a su vez deriva de `MonoBehaviour` de Unity. Por tanto, el código del mod se ejecuta como parte del entorno administrado del propio juego, no dentro de un proceso aislado creado específicamente para cada mod.

## 2. Inspección de `TeamSoda.Duckov.Core.dll` con ILSpy

Antes de escribir la lógica de prueba, abrí `TeamSoda.Duckov.Core.dll` con ILSpy y localicé la clase `Duckov.Modding.ModBehaviour`.

La inspección permitió seguir el punto de entrada que necesitaba para inicializar el código:

1. `ModBehaviour` hereda de `MonoBehaviour`.
2. El método `Setup(...)` recibe las referencias del gestor del mod y sus metadatos (`master` e `info`).
3. Una vez completada esa inicialización, `Setup(...)` invoca `OnAfterSetup()`.
4. Por eso, sobrescribir `OnAfterSetup()` permite ejecutar la lógica de la prueba cuando el mod ya ha sido configurado por el juego.

Elegí ese método como punto de entrada en lugar de lanzar la prueba desde un constructor propio. La decisión sigue el ciclo de vida que utiliza el propio sistema de mods.

ILSpy es un explorador y descompilador de ensamblados .NET. El código C# que presenta es una reconstrucción a partir del ensamblado compilado; no debe confundirse con el código fuente original del desarrollador. En este análisis lo utilicé para comprender la estructura y el flujo de inicialización, no para modificar el ensamblado del juego.

Para repetir esa inspección, basta con abrir `Duckov_Data/Managed/TeamSoda.Duckov.Core.dll`, buscar `Duckov.Modding.ModBehaviour` y revisar `Setup`, `OnAfterSetup` y la relación de herencia con `MonoBehaviour`.

## 3. Creación del proyecto

Creé una biblioteca de clases en Visual Studio y configuré el proyecto para compilar contra `netstandard2.1`, tal como recomienda la guía comunitaria de modding.

Añadí estas referencias desde `Duckov_Data/Managed`:

- `TeamSoda.Duckov.Core.dll`
- `UnityEngine.CoreModule.dll`

El código de ejemplo incluido en `src/ModBehaviour.cs` ejecuta una reverse shell de PowerShell en un one-liner.


## 4. Por qué llega a ejecutarse código externo

El resultado se entiende siguiendo la cadena completa:

1. El usuario coloca el mod en la carpeta que examina el cargador y lo activa desde el menú del juego.
2. El cargador identifica el mod mediante `info.ini`, localiza el ensamblado y crea el componente `ModBehaviour`.
3. El juego llama a `Setup(...)`; tras asignar los datos del mod, se ejecuta `OnAfterSetup()`.
4. El método sobrescrito ejecuta código C# dentro del proceso del juego.
5. Desde ese contexto, la API de .NET permite solicitar la creación de otro proceso mediante `System.Diagnostics.Process.Start()`.

La llamada a `Process.Start()` no eleva privilegios. El proceso hijo se inicia con el contexto de seguridad del proceso que lo crea, por lo que, en condiciones normales, hereda la identidad y los permisos de la cuenta que está ejecutando el juego. Esto explica por qué un mod puede iniciar PowerShell sin que el juego tenga que implementar una función específica para ello: es una capacidad disponible en el entorno .NET del proceso.


## 5. Establecimiento de la Reverse Shell

El mod permite iniciar una reverse shell mediante PowerShell. El proceso establece una conexión TCP saliente desde el equipo donde se ejecuta Escape From Duckov hacia el equipo receptor, proporcionando una consola remota interactiva.

La conexión se recibe en el listener de nc configurado en el puerto 4444. Una vez establecida, se obtiene un prompt de PowerShell que permite interactuar con el sistema bajo el contexto del usuario que ejecuta el juego.

![El mod aparece reconocido y activado en el menú](evidence/01-mod-enabled.png)

![El listener recibe la conexión y aparece el prompt de PowerShell](evidence/02-listener-connection.png)


## 6. Consideraciones sobre Windows Defender

Para realizar esta prueba, desactivé la protección en tiempo real de Windows Defender.

Con la protección activa sería necesario estudiar mecanismos de evasión de las detecciones del antivirus para conseguir el mismo comportamiento. Sin embargo, ese trabajo queda fuera del alcance de este PoC, cuyo objetivo es analizar las posibilidades de ejecución de código a través del sistema de mods, no desarrollar técnicas de evasión de seguridad.

## 7. Impacto y alcance real

El riesgo principal está en la confianza depositada en los mods. Si el usuario instala y activa un ensamblado no confiable, ese código puede ejecutarse con los permisos de su sesión y utilizar las capacidades que el sistema operativo permita a esa cuenta, por ejemplo:

- leer o modificar archivos accesibles para el usuario;
- iniciar procesos secundarios;
- realizar conexiones de red;
- acceder a información disponible en el contexto de ejecución.

Por ese motivo, un mod no debe tratarse como contenido pasivo. Un archivo DLL es código ejecutable administrado. Que se distribuya como parte de un mod no lo convierte en un entorno aislado.


## 8. Recomendaciones

- Instalar mods únicamente desde fuentes conocidas y revisar su reputación.
- Tratar las DLL de los mods como ejecutables, no como simples archivos de configuración.
- Evitar ejecutar el juego con una cuenta que disponga de privilegios innecesarios.
- Mantener activo el antivirus y revisar cualquier alerta antes de permitir la ejecución.
- Analizar mods desconocidos en una máquina virtual aislada, sin datos personales ni credenciales reales.
- Comprobar las conexiones de red que realiza el juego cuando se habilitan mods de terceros.

## Referencias

- [Duckov Modding Example — guía comunitaria en inglés](https://github.com/xvrsl/duckov_modding/blob/main/README_EN.md)
- [Documentación de `ModBehaviour` en duckovAPI](https://github.com/xiaomao-miao/duckovAPI/blob/master/docs/modules/core.md#modbehaviour)
- [ILSpy — repositorio oficial](https://github.com/icsharpcode/ILSpy)

---

Disclaimer: Investigación realizada en un entorno controlado y con fines educativos. No me hago responsable del uso indebido de la información
