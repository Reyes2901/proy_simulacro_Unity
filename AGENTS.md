# AGENTS.md

Guía de contexto y convenciones para trabajar en el repositorio **EvacuacionesClase**.

## Resumen del proyecto

- **Tipo:** Simulación 3D en primera persona de una emergencia/incendio y evacuación de un edificio en Unity.
- **Versión de Unity:** `6000.4.9f1` (`ProjectSettings/ProjectVersion.txt`).
- **Pipeline de renderizado:** Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.4.0`), configurado en `Assets/Settings/`.
- **Sistema de entrada:** Unity Input System (`com.unity.inputsystem` `1.19.0`, `activeInputHandler: 1`) usando `Assets/InputSystem_Actions.inputactions` (mapas `Player` y `UI`).
- **Navegación IA:** `com.unity.ai.navigation` (`2.0.16`) con `NavMeshAgent` y NavMesh precalculado en `Assets/Scenes/Escenario/NavMesh-Navegacion.asset`.
- **Otros paquetes clave:** ProBuilder (`6.0.9`), uGUI (`2.0.0`), TextMesh Pro (`Assets/TextMesh Pro/`), Unity Test Framework (`1.6.0`).
- **Escena principal (y única en Build Settings):** `Assets/Scenes/Escenario.unity`.

## Estructura del repositorio

```text
Assets/
├── Audio/                  # Clips de audio (Alarma.wav, Fuego.wav)
├── Materiales/             # Materiales (Mat_Alarma, Mat_Fuego, Mat_Humo, Mat_Pared, Mat_Persona, Mat_Piso, Mat_Salida)
├── Prefabs/                # Prefabs del escenario y actores (Fuego, Persona, Marcador_Alarma, Marcador_Salida, Pared_*, Piso_6x6)
├── Scenes/
│   ├── Escenario.unity     # Escena principal de la simulación
│   └── Escenario/          # Assets generados de la escena (NavMesh-Navegacion.asset)
├── Scripts/
│   ├── ControladorPrimeraPersona.cs  # Movimiento y cámara en primera persona (CharacterController + InputActionReference)
│   ├── LimiteEscenario.cs            # Red de seguridad por Bounds; teletransporta al jugador al inicio si sale del área
│   └── Emergencia/
│       ├── GestorEmergencia.cs       # Dispara el UnityEvent alIniciarEmergencia tras segundosAntesDeEmpezar (5s por defecto)
│       ├── Fuego.cs                  # Foco de fuego: partículas, luz parpadeante (PerlinNoise), audio y trigger de daño
│       ├── HumoAmbiente.cs           # Activa niebla exponencial (RenderSettings.fog) y aumenta su densidad progresivamente
│       ├── LucesAlarma.cs            # Atenúa sol/ambiente, actualiza DynamicGI y pulsa luces de alarma con PingPong
│       ├── PersonaEvacuando.cs       # NPC con NavMeshAgent que evacua hacia puntoEncuentro y anima rebote al caminar
│       └── SaludJugador.cs           # Salud del jugador, quemadura progresiva, feedback HUD/partículas/audio, derrota y reinicio con R
├── Settings/               # Perfiles URP (PC/Mobile RPAsset, Renderer, VolumeProfile)
├── TextMesh Pro/           # Recursos y shaders de TMP
├── TutorialInfo/           # Plantilla inicial URP de Unity (no forma parte de la lógica de la simulación)
└── InputSystem_Actions.inputactions
```

Carpetas y archivos generados o locales (ignorados en `.gitignore`, **no editar ni versionar**): `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Assets/_Recovery/`, `*.csproj`, `*.slnx`.

## Arquitectura y flujo de la simulación

1. **Inicio de emergencia:** `GestorEmergencia` invoca `alIniciarEmergencia` (`UnityEvent`) después de `segundosAntesDeEmpezar`.
2. **Acoplamiento por escena (`UnityEvent`):** Los métodos públicos `Fuego.Encender()`, `HumoAmbiente.Activar()`, `LucesAlarma.Activar()` y `PersonaEvacuando.Evacuar()` están pensados para conectarse desde el Inspector en `Escenario.unity`.
3. **Jugador y peligro:**
   - `ControladorPrimeraPersona` requiere `CharacterController`, habilita `accionMover`, `accionMirar` y `accionCorrer` en `OnEnable`, bloquea el cursor y lo libera en `OnDisable`.
   - `Fuego` detecta al jugador mediante `OnTriggerEnter`/`OnTriggerExit` buscando `SaludJugador` y llama a `Prender()` cada frame mientras permanezca dentro.
   - `SaludJugador` reduce `vida` según `danoPorSegundo`, actualiza `barraVida`, `pantallaRoja`, `llamasEnVista` y `sonidoQuemadura`. Al llegar a `0`, deshabilita `ControladorPrimeraPersona`, muestra `mensajeFinal` y permite reiniciar la escena pulsando `R` (`Keyboard.current.rKey`).
4. **Capas configuradas (`ProjectSettings/TagManager.asset`):**
   - `6: Escenario`, `7: Jugador`, `8: Interactuable` (no hay tags personalizados definidos).

## Convenciones de código y Unity

- **Idioma:** Nombres de clases, métodos, campos serializados, variables locales y comentarios en **español** (sin tildes ni caracteres especiales en identificadores, ej. `danoPorSegundo`, `LucesAlarma`).
- **Estilo C# (LangVersion 9.0 / .NET Standard 2.1):**
  - Sin `namespace` en los scripts actuales de `Assets/Scripts/`.
  - `PascalCase` para clases y métodos; `camelCase` para campos y variables.
  - Los campos configurables en el Inspector usan `[SerializeField]` (sin modificador `private` explícito) y se agrupan con `[Header("...")]` cuando hay varias secciones.
  - Usar `public` únicamente en miembros que deban ser llamados por otros scripts o expuestos a `UnityEvent`.
  - Mantener comentarios breves (`//`) explicando el propósito del script o comportamiento no obvio.
- **Integridad de escenas y prefabs:**
  - **No renombrar ni eliminar** campos `[SerializeField]` ni métodos públicos conectados a `UnityEvent` sin actualizar las referencias en `Assets/Scenes/Escenario.unity` y `Assets/Prefabs/*.prefab`.
  - **Archivos `.meta`:** Cada script y asset en `Assets/` tiene su archivo `.meta` con su GUID. No borrar ni modificar manualmente GUIDs de `.meta` existentes; si se crea o mueve un archivo fuera del Editor de Unity, abrir Unity para que genere/actualice los `.meta` correspondientes antes de hacer commit.
  - Al teletransportar un objeto con `CharacterController`, usar `ControladorPrimeraPersona.Teletransportar(Vector3)` (desactiva temporalmente el `CharacterController`).

## Compilación y verificación

- La compilación de scripts C# (`Assembly-CSharp.csproj`) y las pruebas de ejecución se realizan abriendo el proyecto en **Unity Editor `6000.4.9f1`** y ejecutando **Play Mode** sobre `Assets/Scenes/Escenario.unity`.
- Actualmente no existen tests automatizados (EditMode/PlayMode) en `Assets/`, aunque `com.unity.test-framework` está instalado en `Packages/manifest.json`.
- Si modificas scripts `.cs` desde fuera de Unity, verifica cuidadosamente la compatibilidad con la API de Unity 6 (`6000.4`) y revisa la consola del Editor de Unity (o `Logs/`) para confirmar cero errores de compilación y que ninguna referencia `[SerializeField]` en `Escenario.unity` quede en `None`.
