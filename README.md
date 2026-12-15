# FICCT — Simulacro de incendio

Simulador 3D en primera persona del simulacro de incendio de la FICCT (UAGRM). El jugador debe evacuar el edificio, rescatar personas atrapadas y llegar al punto de encuentro antes de que el fuego y el humo lo impidan.

Proyecto desarrollado para el Segundo Parcial de **Programación Gráfica**.

## Requisitos técnicos

- **Unity:** 6000.4.9f1 (Unity 6)
- **Render Pipeline:** URP 17.4.0
- **Input:** Input Manager (`Active Input Handling = Both`)
- **Plataforma probada:** Windows 10/11 x86_64

## Controles

| Tecla | Acción |
|---|---|
| **W A S D** | Moverse |
| **Mouse** | Mirar |
| **Shift** | Correr |
| **C** / **Ctrl** | Agacharse (el humo daña menos agachado) |
| **E** | Interactuar (puertas, rescatar personas, pulsador) |
| **Clic izquierdo** | Usar el extintor |
| **F** | Linterna |
| **Esc** | Liberar cursor |
| **ENTER** | Comenzar el simulacro |
| **R** | Reiniciar (al terminar) |

## Misiones

1. **Evacuar** el edificio y llegar al punto de encuentro en el patio.
2. **Rescatar al menos 3 personas atrapadas** (hay 4 repartidas por los pisos).
3. **Activar el pulsador de alarma** antes de que suene automáticamente.
4. *(Opcional)* **Cerrar la puerta del aula en llamas** para frenar el humo.

Al final aparece la pantalla de resultados con tiempo de evacuación, personas salvadas, misiones cumplidas y si el simulacro fue exitoso o fallido.

## Requerimiento → Implementación

| # | Requerimiento | Implementación |
|---|---|---|
| **R1** | Ambiente FICCT (5 niveles, aulas, oficinas, laboratorio, auditorio, baños, 2 salidas, patio, colisiones) | `Assets/_FICCT/Editor/BuildingBuilder*.cs`, `Scripts/Building/` |
| **R2** | ≥20 personas con NavMesh, rutinas previas, variedad, desorientado | `Scripts/NPC/NpcController.cs`, `NpcRoutine.cs`, `NpcSpawner.cs`, `DisorientedBehaviour.cs` |
| **R3** | Misiones: salvar ≥3 personas (E), misión extra, pantalla de resultados | `Scripts/Missions/TrappedPerson.cs`, `MissionManager.cs`, `AlarmPullStation.cs`, `CloseDoorMission.cs`, `Scripts/UI/ResultsScreen.cs` |
| **R4.1** | Extintor con raycast y partículas; fuegos grandes no se apagan | `Scripts/Fire/Extinguisher.cs`, `ExtinguisherPickup.cs`, `FireSource.cs` |
| **R4.2** | Propagación de fuego/humo; daño mayor de pie que agachado | `Scripts/Fire/FireSpreadManager.cs`, `SmokeZone.cs`, `SmokeManager.cs` |
| **R4.3** | Ruta bloqueada con `NavMeshObstacle` (carve) + recálculo | `Scripts/Fire/BlockedRoute.cs`, `Scripts/NPC/NpcReplanner.cs` |
| **R4.4** | Señales con Shader Graph + corte de luces normales | `Scripts/Lighting/ExitSign.cs`, `EmergencyLightingManager.cs` |

## Cómo ejecutar

### Build (sin Unity)
Descomprimir `FICCT_Simulacro_Windows.zip` y ejecutar `FICCT_Simulacro.exe`.

### Desde Unity
1. Abrir el proyecto en **Unity 6000.4.9f1**.
2. Abrir `Assets/_FICCT/Scenes/Main.unity`.
3. Presionar **Play**.

## Cómo compilar

1. **File > Build Profiles** → Windows.
2. **Scene List:** solo `Assets/_FICCT/Scenes/Main.unity`.
3. **Player Settings:** Mono backend, Active Input Handling = Both.
4. **Build** en `Builds/FICCT_Simulacro/`.

## Equipo

- **Estudiante:** Ponce Yepez Andres Reyes 220002223 
- **Docente:** Ing. Kenji Kawaida
- **Materia:** Programación Gráfica — FICCT/UAGRM — 2026

## Video demostración

https://drive.google.com/file/d/1jQ2uwZ8SHjO7AgwqiwbmnizcEdUaIiBA/view?usp=sharing
