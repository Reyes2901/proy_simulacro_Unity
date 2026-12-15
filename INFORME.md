# UNIVERSIDAD AUTÓNOMA GABRIEL RENÉ MORENO

## FACULTAD DE INGENIERÍA DE CIENCIAS COMPUTACIONALES Y TELECOMUNICACIONES
<div align="center">
  <img src="docs/img/logoFicct.png" alt="Logo FICCT" width="300" />
</div>


# SIMULACRO DE INCENDIO FICCT — SIMULACIÓN 3D EN PRIMERA PERSONA CON UNITY

| | |
|---|---|
| **Estudiante** | Ponce Yepez Andres Reyes — 220002223 |
| **Materia** | Programación Gráfica |
| **Docente** | Ing. Kenji Kawaida |
| **Semestre** | 2/2026 |
| **Repositorio** | https://github.com/Reyes2901/proy_simulacro_Unity |

**Santa Cruz de la Sierra — 2026**

---

## Contenido

1. [Introducción](#1-introducción)
2. [Diseño del escenario](#2-diseño-del-escenario)
   - 2.1 [Estructura del edificio](#21-estructura-del-edificio)
   - 2.2 [Distribución por piso](#22-distribución-por-piso)
   - 2.3 [Elementos del entorno](#23-elementos-del-entorno)
3. [Implementación técnica](#3-implementación-técnica)
   - 3.1 [Arquitectura del proyecto](#31-arquitectura-del-proyecto)
   - 3.2 [Bus de eventos](#32-bus-de-eventos)
   - 3.3 [Jugador en primera persona](#33-jugador-en-primera-persona)
   - 3.4 [NPCs con NavMesh](#34-npcs-con-navmesh)
   - 3.5 [Fuego, humo y propagación](#35-fuego-humo-y-propagación)
4. [Funciones implementadas](#4-funciones-implementadas)
   - 4.1 [Extintor con raycast y partículas](#41-extintor-con-raycast-y-partículas)
   - 4.2 [Misiones y rescate](#42-misiones-y-rescate)
   - 4.3 [Ruta bloqueada con NavMeshObstacle](#43-ruta-bloqueada-con-navmeshobstacle)
   - 4.4 [Señales y luces de emergencia](#44-señales-y-luces-de-emergencia)
   - 4.5 [HUD y pantalla de resultados](#45-hud-y-pantalla-de-resultados)
5. [Controles](#5-controles)
6. [Conclusiones](#6-conclusiones)

---

## 1. Introducción

El presente proyecto consiste en el desarrollo de una **simulación 3D en primera persona del simulacro de incendio de la FICCT** construida en **Unity 6**. El jugador debe evacuar el edificio, rescatar personas atrapadas y llegar al punto de encuentro en el patio, mientras el fuego se propaga, el humo reduce la visibilidad y las rutas de escape se bloquean.

El objetivo es aplicar los conceptos fundamentales de la programación gráfica y el desarrollo de videojuegos: generación procedural de geometría, navegación con NavMesh, física de personajes (CharacterController + NavMeshAgent), sistemas de partículas, propagación de estados mediante un bus de eventos, iluminación dinámica con URP y compilación de un ejecutable jugable.

### Alcance del trabajo

- Generación procedural de un edificio de **5 niveles** con aulas, laboratorios, oficinas, biblioteca, ascensor y escaleras.
- **26 NPCs** con NavMesh que caminan, entran y salen de aulas antes de la alarma y evacúan al sonar.
- **Jugador FPS** con agacharse, salud, interacción con tecla `E` y linterna.
- **Sistema de fuego**: propagación por nodos, humo con daño diferenciado por altura (de pie vs agachado).
- **Extintor** con raycast y partículas que apaga fuegos pequeños pero no los grandes.
- **Misiones**: rescatar 3 personas atrapadas, activar el pulsador de alarma, cerrar una puerta para frenar el humo.
- **Ruta bloqueada** con `NavMeshObstacle` (carve) a los 70 s de alarma que obliga a los NPCs a recalcular ruta.
- **Señales de salida** con 3 estados (normal / emergencia / bloqueada) controladas por Shader Graph.
- **Corte de luces normales** y luces de emergencia ámbar al activarse la alarma.
- **HUD** con vida, cronómetro, contadores, misiones, mensajes y barra del extintor.
- **Pantalla de resultados** con tiempo, salvados y misiones cumplidas, con reinicio.
- **Build para Windows** ejecutable sin Unity.

---

## 2. Diseño del escenario

### 2.1. Estructura del edificio

El edificio representa la FICCT y se construye **proceduralmente** mediante un script de Editor (`BuildingBuilder`) usando primitivas de Unity. Es **idempotente**: ejecutar el menú varias veces produce siempre el mismo resultado sin duplicados.

| Dato | Valor |
|---|---|
| Largo (eje X) | 65 m |
| Ancho (eje Z) | 20 m |
| Altura por piso | 3.6 m (losa 0.3 m) |
| Niveles | PB (y = 0), P1 (3.6), P2 (7.2), P3 (10.8), P4 (14.4), techo (18.0) |
| Pasillo central | Z 8.25 – 11.75 (3.5 m de ancho) |
| Aulas | 4 por lado (sur y norte) en X 24–56 |
| Núcleo | X 16–24: escalera principal (norte) + ascensor (sur) |
| Salidas | Principal (X = 0, Z 2.5–10.5) + Emergencia (X = 65) |
| Escalera de emergencia | Estructura roja industrial adosada al muro este (X 65–67.4), U-shape, puerta en cada piso P1–P4 |

![Vista exterior del edificio](docs/img/img1.jpg)

### 2.2. Distribución por piso

| Piso | Zona oeste (X 0–16) | Núcleo (X 16–24) | Aulas (X 24–56) | Este (X 56–65) |
|---|---|---|---|---|
| **PB** | Bancas · Biblioteca · 2 oficinas · Ventanilla | Escalera · Ascensor | — | Baños M/F |
| **P1** | Balcón abierto · 2 oficinas | Escalera · Ascensor | 8 aulas | Baños M/F |
| **P2** | 4 oficinas | Escalera · Ascensor | 8 aulas | Baños M/F |
| **P3** | 4 oficinas | Escalera · Ascensor | 8 aulas | Baños M/F |
| **P4** | Aula magna | Escalera · Ascensor | 8 laboratorios de cómputo | Baños M/F |

Los pisos 1–4 tienen **bancas** en el pasillo norte (X 48–56) en reemplazo del aula más al norte.

### 2.3. Elementos del entorno

- **Patio exterior** de 125 × 80 m con césped y piso de concreto.
- **Punto de encuentro** (`AssemblyPoint`) en X 15–50, Z −25 a −5, con cartel y trigger de 20 × 6 × 20 m.
- **Límites invisibles** alrededor del escenario para evitar que el jugador salga del mapa.
- **Columnas de la entrada principal** con dintel continuo.
- **Escalera industrial de emergencia** en acero rojo RAL 3000, con peldaños, barandas tubulares y puerta desde el pasillo en cada piso.
- **Ventanales** en las 4 fachadas con vidrio translúcido y collider sólido.

---

## 3. Implementación técnica

### 3.1. Arquitectura del proyecto

Assets/_FICCT/
├── Editor/ Generadores idempotentes (Tools > FICCT)
│ ├── BuildingBuilder*.cs Edificio: main, rooms, ground, patio, props, emergency
│ ├── FireBuilder.cs Fuego: Fire.prefab + nodos + FireSpreadManager
│ ├── SmokeBuilder.cs Humo: SmokeZone.prefab + SmokeManager + UI
│ ├── ExtinguisherBuilder.cs 4 extintores + componente en el Player
│ ├── NpcBuilder.cs Npc.prefab + NpcSpawner
│ ├── MissionsBuilder.cs Personas atrapadas + pulsador + CloseDoorMission
│ ├── ResultsBuilder.cs Pantalla de resultados
│ ├── BlockedRouteBuilder.cs Ruta bloqueada a los 70 s
│ ├── ExitSignBuilder.cs 7 señales con 3 estados
│ ├── EmergencyLightingBuilder.cs Luces normales y de emergencia
│ ├── HudBuilder.cs HUD final
│ ├── NavMeshSetup.cs Bake del NavMesh multi-piso
│ ├── NavMeshDoctor.cs Diagnóstico + fix de layers
│ └── FicctMasterMenu.cs ▶ Full Setup (todo en un click)
├── Scripts/
│ ├── Core/ GameManager, GameEvents, EvacResult, GameState, FireSize…
│ ├── Building/ Door, RoomMarker, StairCore, ExitPoint, AssemblyPoint
│ ├── Player/ FirstPersonController, PlayerHealth, PlayerInteractor, Extinguisher
│ ├── NPC/ NpcController, NpcRoutine, NpcSpawner, NpcProfile, NpcNavMeshPlacer,
│ │ NpcReplanner, DisorientedBehaviour, NavAgentUtil
│ ├── Fire/ FireSource, FireSpreadManager, SmokeZone, SmokeManager, BlockedRoute
│ ├── Missions/ MissionManager, TrappedPerson, AlarmPullStation, CloseDoorMission
│ ├── UI/ BriefingUI, ResultsScreen, HudController, InteractionPromptUI
│ └── Lighting/ ExitSign, EmergencyLightingManager, PlayerFlashlight
├── Prefabs/ Door, Npc, Fire, SmokeZone
├── Materials/ URP/Lit creados por código (FICCT_Slab, FICCT_Wall, FICCT_Glass…)
├── Scenes/Main.unity Escena única (única en Build Settings)
└── Resources/NpcProfiles 5 ScriptableObjects (Calmado, Apresurado, Indeciso, Estudiante, Desorientado)


### 3.2. Bus de eventos

Los sistemas **no se conocen entre sí**: se comunican mediante `FICCT.Core.GameEvents`, una clase estática con eventos `Action` y `Action<T>`.

| Evento | Firma | Emisores | Receptores |
|---|---|---|---|
| `OnAlarmStarted` | `Action` | GameManager | AlarmSystem, FireSpreadManager, SmokeManager, NpcController, ExitSign, EmergencyLightingManager, MissionManager, EvacuationTracker |
| `OnRouteBlocked` | `Action<Transform>` | BlockedRoute | NpcController, NpcReplanner, ExitSign |
| `OnPersonSaved` | `Action<GameObject>` | TrappedPerson | MissionManager, EvacuationTracker |
| `OnMissionCompleted` | `Action<string>` | AlarmPullStation, CloseDoorMission, MissionManager | GameManager, MissionManager |
| `OnPlayerDied` | `Action` | PlayerHealth | GameManager |
| `OnSimulationEnded` | `Action<EvacResult>` | GameManager | ResultsScreen, AlarmSystem |
| `OnEmergencyStateChanged` | `Action<EmergencyState>` | EmergencyLightingManager | ExitSign |

### 3.3. Jugador en primera persona

`FirstPersonController` usa `CharacterController` con las siguientes características:

| Parámetro | Valor |
|---|---|
| Altura de pie | 1.8 m |
| Altura agachado | 1.1 m |
| Cámara de pie | 1.7 m |
| Cámara agachado | 1.0 m |
| Velocidad caminar | 3.5 m/s |
| Velocidad correr (Shift) | 5.25 m/s |
| Velocidad agachado (C/Ctrl) | 1.8 m/s |

El jugador **no puede levantarse** si hay techo (SphereCast hacia arriba). Bloquea el cursor al entrar en `Play` y lo libera con `Esc`. La cámara tiene FOV 70 y el ratón controla la rotación con clamp vertical ±85°.

`PlayerInteractor` hace un raycast de 2.5 m desde el centro de la cámara sobre las layers `Environment`, `Interactable` y `NPC`. Detecta cualquier objeto que implemente `IInteractable` y muestra su `Prompt` en el HUD. Al pulsar `E`, ejecuta `Interact()`.

### 3.4. NPCs con NavMesh

| Script | Responsabilidad |
|---|---|
| `NpcController` | Máquina de estados: `Idle · Routine · Evacuating · Disoriented · Trapped · Following · Saved · Dead` |
| `NpcRoutine` | Comportamiento pre-alarma: **Walker** (entra/sale de aulas), **Pacer** (camina de un lado a otro), **Stationary** (quieto) |
| `NpcSpawner` | Instancia **26 NPCs** repartidos por piso: PB 2, P1 4, P2 5, P3 5, P4 10 |
| `NpcNavMeshPlacer` | [ExecutionOrder −500] Coloca el agente sobre el NavMesh antes de que arranquen los demás scripts |
| `NpcReplanner` | Al bloquearse una ruta, recalcula destino (vía `AssemblyPoint`) |
| `DisorientedBehaviour` | NPC desorientado: no evacúa solo, requiere guía con `E` |
| `NpcProfile` | 5 ScriptableObjects: Calmado, Apresurado, Indeciso, Estudiante, Desorientado |

**Distribución por piso:**

| Piso | NPCs | Zona |
|---|---|---|
| PB | 2 | Hall / biblioteca |
| P1 | 4 | Aulas + balcón |
| P2 | 5 | Aulas |
| P3 | 5 | Aulas |
| **P4** | **10** | **Laboratorios (foco del fuego)** |

Dos NPCs se marcan como **desorientados** automáticamente por `EnsureDisoriented(2)`: no evacúan solos, hay que llevarlos con `E`.

### 3.5. Fuego, humo y propagación

**`FireSource`** es un foco de fuego con las siguientes propiedades:

| Campo | Valor |
|---|---|
| Intensidad inicial | 0.12 – 0.25 |
| Crecimiento | +0.02 / s |
| Umbral `Large` (no extinguible) | ≥ 0.6 |
| Daño al jugador | 15 HP/s |
| Trigger | Esfera radio 0.6–1.6 m (según intensidad) |

**`FireSpreadManager`** tiene **14 nodos de propagación** (`FireSpreadNode`) colocados por el builder. El **foco inicial está en P4 (Lab_4_S2)**. Cada 12–20 s aparece un fuego nuevo en el nodo no alcanzado más cercano. Los nodos de pisos inferiores comienzan a partir de los 60 s de alarma. Máximo 8 fuegos simultáneos.

**`SmokeZone`** se crea automáticamente por cada `FireSource` al sonar la alarma:

| Daño | Valor |
|---|---|
| **De pie** | 8 HP/s × densidad |
| **Agachado** | 2.5 HP/s × densidad (**3.2× menos**) |
| Densidad inicial | 0.05 |
| Crecimiento | +0.04/s × intensidad del fuego |
| Volumen | 3×3 m → 16×14 m en 60 s |

Si el fuego se apaga con el extintor, el humo se disipa.

---

## 4. Funciones implementadas

### 4.1. Extintor con raycast y partículas

- **4 extintores** colgados en paredes (PB, P1, P2, P3).
- Recoger con `E` → queda equipado.
- **Clic izquierdo mantenido**: raycast 6 m + partículas blancas (rate 120/s).
- Apaga fuegos **Small** (intensidad < 0.6).
- Los **Large** muestran: *"¡Fuego demasiado grande, evacúa!"*.
- Carga de 100 puntos, se agota en ~8 s de uso continuo.

![Extintor apagando fuego](docs/img/img2.jpg)

### 4.2. Misiones y rescate

**`MissionManager`** lleva el estado de 3 misiones:

| ID | Título | Condición |
|---|---|---|
| `rescue` | Rescatar 3 personas atrapadas | 3 llamadas a `OnPersonSaved` |
| `alarm` | Activar el pulsador de alarma | `AlarmPullStation.Interact()` antes de la automática |
| `door` | Cerrar la puerta del aula en llamas | Puerta 2-S2 cerrada en primeros 60 s de alarma |

**`TrappedPerson`** se coloca en 4 puntos: P1 oficina, P2 aula con humo, P3 baño, P4 laboratorio. Están **acostados** con cartel amarillo `"¡AYUDA!"` + baliza de luz de 18 m. Al pulsar `E` se levantan y siguen al jugador a 1.8 m de distancia. Al entrar al `AssemblyPoint` cuentan como salvadas. **No evacúan solas** con la alarma.

### 4.3. Ruta bloqueada con NavMeshObstacle

- `BlockedRoute` con `NavMeshObstacle` + `carving = true`.
- Se activa **70 s después de la alarma**.
- **Ubicación**: pie de la escalera principal en PB (X 16–24, Z 11.3–15).
- Bloqueo físico (`BoxCollider`) + visual (escombros + 2 fuegos) + **NavMesh recortado**.
- Emite `GameEvents.RaiseOnRouteBlocked()`.
- Los NPCs en movimiento **recalculan**: si no hay ruta directa, van al `AssemblyPoint` → bajan por la **escalera de emergencia exterior**.
- Las señales del grupo `MainStair` cambian a **rojo parpadeante**.

![Ruta bloqueada con escombros](docs/img/img3.jpg)

### 4.4. Señales y luces de emergencia

**`ExitSign`** tiene 3 estados:

| Estado | Valor shader | Color | Parpadeo |
|---|---|---|---|
| Normal | 0 | Verde tenue | Fijo |
| Emergency | 1 | Verde brillante | Lento |
| Blocked | 2 | Rojo | Rápido |

7 señales: 5 sobre escalera principal (P0–P4) + 2 en salidas de PB. Funciona con Shader Graph o con material de respaldo.

**`EmergencyLightingManager`**:
- 20 luces normales (blancas, 4 por piso) creadas por código.
- 25 luces de emergencia (ámbar, 5 por piso) + 5 de escalera.
- Al sonar alarma: flicker 0.4 s → corte total de normales → subida gradual de ámbar (1.5 s).
- Ambiente baja a 12% y `Directional Light` a 30%.
- Efecto "respiración" suave en las luces de emergencia.

### 4.5. HUD y pantalla de resultados

**HUD** (Canvas overlay):
- Barra de vida (abajo izquierda).
- Cronómetro + estado (arriba centro).
- Contadores + misiones (arriba).
- Mensajes temporales (centro abajo).
- Barra del extintor (abajo derecha).
- Destello rojo al recibir daño.

**`ResultsScreen`**:
- Título verde (éxito) o rojo (fracaso).
- Tiempo de evacuación, salvados, evacuados, misiones.
- Lista de misiones con `[X]` / `[-]` / `[ ]`.
- Botón **REINICIAR** o tecla `R`.

![Pantalla de resultados](docs/img/img4.jpg)

---

## 5. Controles

| Tecla | Acción |
|---|---|
| **W A S D** | Moverse |
| **Mouse** | Mirar |
| **Shift** | Correr (×1.5 velocidad) |
| **C / Ctrl** | Agacharse (el humo daña 3.2× menos) |
| **E** | Interactuar (puertas, rescatar, pulsador, recoger extintor) |
| **Clic izquierdo** | Usar extintor (mantener) |
| **F** | Linterna |
| **Esc** | Liberar cursor |
| **ENTER** | Comenzar simulacro |
| **R** | Reiniciar (al terminar) |

---

## 6. Conclusiones

El proyecto cumple la totalidad de los **requerimientos obligatorios** de la actividad:

| # | Requerimiento | Estado |
|---|---|---|
| **R1** | Ambiente FICCT (5 niveles, aulas, laboratorio, escalera, patio, 2 salidas, colisiones) | ✅ |
| **R2** | ≥20 personas con NavMesh, rutinas previas, variedad, desorientado | ✅ |
| **R3** | Misiones: salvar ≥3 personas (E), misión extra, pantalla de resultados | ✅ |
| **R4.1** | Extintor con raycast y partículas; fuegos grandes no se apagan | ✅ |
| **R4.2** | Propagación de fuego y humo; daño mayor de pie que agachado | ✅ |
| **R4.3** | Ruta bloqueada con `NavMeshObstacle` + carve y recálculo | ✅ |
| **R4.4** | Señales con Shader Graph + corte de luces normales | ✅ |

Además se implementaron mejoras opcionales:
- **HUD completo** con 8 elementos de información.
- **Linterna** del jugador (tecla F).
- **Escalera de emergencia exterior** roja industrial con puerta en cada piso.
- **Sistema de misiones extra** (cerrar puerta frena el humo).
- **Boot automático** de NavMesh al crear el sistema NPC.

La **arquitectura por bus de eventos** permite que cada módulo evolucione sin romper a los demás. La **generación procedural** del edificio facilita iterar el diseño sin editar la escena manualmente. El menú **`Tools > FICCT > ▶ Full Setup (everything in order)`** permite regenerar el proyecto completo en un solo click, lo que resulta ideal para la defensa en vivo.

Como trabajo futuro se podrían implementar **modelos 3D detallados** (reemplazar primitivas por assets externos), **sonido ambiental completo** con mezcla dinámica, **múltiples personas heridas** con animaciones, **texturas PBR**, y **múltiples escenarios** de evacuación (simulacros nocturnos, con lluvia, etc.).

---

## Anexo: Cómo ejecutar

### Build para Windows

1. Abrir el proyecto en **Unity 6000.4.9f1**.
2. `File > Build Profiles` → plataforma **Windows**.
3. **Scene List**: solo `Assets/_FICCT/Scenes/Main.unity`.
4. **Player Settings**:
   - `Fullscreen Mode = Windowed`
   - `Default Screen Width = 1920`, `Height = 1080`
   - `Resizable Window = ✓`
   - `Active Input Handling = Both`
   - `Scripting Backend = Mono`
5. **Build** en `Builds/FICCT_Simulacro/`.
6. Ejecutar `FICCT_Simulacro.exe` **sin abrir Unity**.

### Desde Unity

1. Abrir el proyecto en **Unity 6000.4.9f1**.
2. Abrir `Assets/_FICCT/Scenes/Main.unity`.
3. Ejecutar **`Tools > FICCT > ▶ Full Setup (everything in order)`**.
4. `Ctrl+S` para guardar la escena.
5. Presionar **Play** (▶).

### Regenerar un módulo específico

Todos los menús están bajo `Tools > FICCT`:

Tools/FICCT/
├── ▶ Full Setup (everything in order) ← todo en un click
├── 1. Edificio/ ① Clean All · ② Build Building · ③ Build NavMesh · ④ Diagnose · ⑤ Fix
├── 2. NPCs/ ① Create Npc Profiles · ② Create Npc System
├── 3. Player/ ① Create Player
├── 4. Mecanicas/ ① Game Flow · ② Fire · ③ Smoke · ④ Extinguishers · ⑤ Missions · ⑥ Blocked Route · ⑦ Results
├── 5. Luces/ ① Place Exit Signs · ② Create Emergency Lighting
└── 6. HUD/ ① Create HUD


## Video demostración

https://drive.google.com/file/d/1jQ2uwZ8SHjO7AgwqiwbmnizcEdUaIiBA/view?usp=sharing