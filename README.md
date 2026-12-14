# Simulacro de Incendio FICCT

Simulacro universitario en primera persona ambientado en una interpretación jugable de la FICCT. El objetivo principal es llegar con vida al punto de encuentro después de la alarma. La partida también registra hasta diez rescates, la orientación de Alex y la activación manual de la alarma.

## Ejecución

- Abre el proyecto con Unity **6000.6.12f1**, carga `Assets/Scenes/Escenario.unity` y pulsa Play. Si nadie activa el pulsador, la alarma automática suena a los 26 segundos.
- Para exportar a **Windows x64** desde Unity, selecciona Windows de 64 bits en Build Profiles, verifica que `Escenario.unity` esté incluida y usa Build con destino `Builds/Windows/SimulacroFICCT.exe`. Conserva junto al ejecutable `SimulacroFICCT_Data` y los archivos auxiliares.
- El proyecto utiliza URP, Shader Graph, C#, AI Navigation, New Input System, TextMesh Pro y UGUI. La generación y las comprobaciones de editor usan Unity Pipeline.

## Controles

| Entrada | Acción |
|---|---|
| WASD | Moverse |
| Ratón | Mirar |
| Shift | Correr |
| Ctrl | Agacharse. El personaje comprueba el espacio superior al levantarse. |
| E | Interactuar con lo que marca la mira |
| Clic izquierdo sostenido | Descargar el extintor equipado |
| R o botón **Reiniciar** | Repetir desde la pantalla de resultados |

El punto de encuentro está en la explanada de la entrada corta. La salida posterior lleva al patio y permite rodear el edificio hasta la explanada. La escalera B permanece disponible cuando se bloquea el tramo inferior de la A. Los ascensores son elementos visuales.

## Edificio y partida

| Nivel | Distribución |
|---|---|
| Planta baja | Vestíbulo de doble altura, dos ascensores visuales, biblioteca, galería abierta al parqueo y accesos a ambas escaleras |
| Piso 1 | Aulas 11–17, balcón frontal, zona de descanso y dos baños |
| Piso 2 | Aulas 21–27 y direcciones de Informática, Sistemas, y Redes y Telecomunicaciones junto a la escalera delantera |
| Piso 3 | Aulas 31–37, Decanato y Vicedecanato. Un muro separa ambas oficinas y cada una tiene su entrada desde el pasillo. |
| Piso 4 | Laboratorios 41–47 |

Hay **58 personajes** en la facultad, entre ellos 46 estudiantes, siete docentes, tres directores, un vicedecano y un decano. En cada aula activa (12, 13, 22, 24, 33 y 34) hay cuatro estudiantes sentados con cuadernos y un docente. El laboratorio 43 tiene cuatro estudiantes en sus computadoras y un docente.

Las cinco autoridades comienzan sentadas frente a sus computadoras. El director de Sistemas recorre el pasillo y vuelve a su puesto. La directora de Redes y el vicedecano salen a conversar con estudiantes en sus pisos. La directora de Informática y el decano permanecen en sus despachos. Al sonar la alarma, las autoridades esperan ayuda en su ubicación actual. Busca también en los pasillos. En total, 47 NPC comienzan a evacuar por su cuenta, Alex espera orientación y diez personas esperan ayuda.

El extintor tiene carga finita. Los focos pequeños responden a la descarga y los grandes obligan a abandonar la zona. El humo ambiental crece paulatinamente y algunas zonas provocan daño local de 6 puntos de salud por segundo de pie y 2 agachado. A los 36 segundos de la emergencia, un derrumbe corta el tramo inferior de la ruta A y actualiza la navegación y las señales. La iluminación interior pasa a balizas de emergencia mientras permanece la luz natural.

## Rescates y puntuación

Pulsa **E** ante una persona que solicita ayuda. Cada rescate se registra cuando esa persona alcanza la zona de encuentro después de seguirte. Cada identificador puede puntuar una sola vez por partida. La orientación de Alex y la evacuación automática se registran por separado de los rescates puntuables.

| Rol | Rescatables | Puntos por rescate | Subtotal posible |
|---|---:|---:|---:|
| Estudiante | 3 | 10 | 30 |
| Docente | 2 | 30 | 60 |
| Director de carrera | 3 | 60 | 180 |
| Vicedecano | 1 | 80 | 80 |
| Decano | 1 | 100 | 100 |
| **Total** | **10** | | **450** |

Al iniciar la partida, el componente `MisionesEvacuacion` busca los rescatables activos de la escena y calcula el máximo con los valores editables por rol en el Inspector. La puntuación es una mecánica del juego. En una evacuación real, sigue el protocolo de emergencia del lugar.

El HUD muestra los puntos acumulados, las misiones y el resumen de rescates por rol. Cada llegada confirmada muestra temporalmente el nombre de la persona y los puntos obtenidos. El resultado final muestra tiempo, salud, puntos obtenidos y posibles, total de rescates, desglose por rol y misiones completadas.

Hay **victoria** al llegar con vida al punto de encuentro durante la emergencia, incluso con rescates parciales. Si hay seguidores a menos de 15 m del encuentro, la partida espera hasta 13 segundos para que lleguen. Hay **derrota** si la salud llega a cero. Reiniciar recarga la escena y devuelve la puntuación a cero.

## Trazabilidad

| Requerimiento | Implementación | Script responsable | Objeto o recurso | Demostración |
|---|---|---|---|---|
| Cinco niveles y 28 ambientes numerados | Integrado | `AgentScripts/ConstruirFICCT.cs` | `Edificio_FICCT/Piso01` a `Piso04` | Recorrer el pasillo y leer las placas de aula o laboratorio. |
| Entrada corta, doble altura, murales, balcón, baños y ascensores | Integrado | `AgentScripts/ConstruirFICCT.cs` | `EstructuraExterior`, `PlantaBaja`, `Piso01`, `Ascensores` | Mirar desde la explanada y luego desde el único balcón. |
| Biblioteca, lateral abierto, parqueo y patio | Integrado | `AgentScripts/ConstruirFICCT.cs` | `PlantaBaja/Aulas/Biblioteca`, `Pasillo derecho abierto`, `Exterior/Parqueo lateral` | Entrar a la biblioteca desde la galería y observar el parqueo entre los pilares. |
| Dos escaleras, dos salidas y colisiones | Integrado | `AgentScripts/ConstruirFICCT.cs`, `LimiteEscenario.cs` | `Escaleras`, `Salidas`, `Jugador` | Subir y bajar por A y B, probar los bordes y recorrer ambas salidas. |
| Cinco oficinas independientes y actividad en pasillos | Integrado | `AgentScripts/AmpliarOficinasFICCT.cs`, `PersonaEvacuando.cs` | `Piso02/Direcciones de carrera`, `Piso03/Decanato y Vicedecanato` | Visitar los puestos de trabajo y observar las conversaciones antes de la alarma. |
| NavMesh de todos los niveles y de las oficinas | Integrado | `AgentScripts/AmpliarOficinasFICCT.cs` | `Assets/FICCT/Navegacion_FICCT.asset` | Verificar las rutas desde salas y oficinas hasta el encuentro. |
| Estado central, alarma automática y pulsador manual | Integrado | `GestorEmergencia.cs`, `PulsadorAlarma.cs` | `Emergencia/GestorEmergencia`, `Interactuables/PulsadoresAlarma` | Esperar la activación automática o pulsar E. El segundo intento no reinicia el cronómetro. |
| Actividad normal, seis aulas, un laboratorio y evacuación | Integrado | `PersonaEvacuando.cs`, `AgentScripts/IntegrarAmpliacionFICCT.cs` | `Personas`, `Assets/FICCT/Prefabs/EstudianteFICCT.prefab` | Observar una clase antes de la alarma y la transición de los estudiantes sentados al movimiento. |
| Orientar a Alex y rescatar a diez personajes | Integrado | `PersonaEvacuando.cs`, `RolPersona.cs`, `MisionesEvacuacion.cs`, `PuntoEncuentro.cs` | `Personas`, `Exterior/PuntoEncuentro` | Interactuar con diferentes roles y comprobar que el contador cambia al llegar al encuentro. |
| Puntuación, desglose y reinicio | Integrado | `MisionesEvacuacion.cs`, `HudSimulacro.cs` | `HUD/Interfaz simulacro` | Comprobar el aviso de llegada, los puntos por rol en los resultados y el reinicio a cero. |
| Movimiento, agachado, carrera e interacción E | Integrado | `ControladorPrimeraPersona.cs`, `InteraccionJugador.cs` | `Jugador` | Probar los controles y mirar un pulsador, extintor o estudiante. |
| Recogida, descarga, partículas y tipos de fuego | Integrado | `ExtintorRecogible.cs`, `ExtintorJugador.cs`, `Fuego.cs` | `Interactuables/Extintores`, `Jugador/Main Camera/Extintor equipado`, `Emergencia/Fuego_1`, `Emergencia/Fuego_2` | Recoger un equipo. Apagar el foco pequeño y comprobar la advertencia del grande. |
| Propagación del fuego y del humo | Integrado | `PropagacionEmergencia.cs`, `Fuego.cs`, `HumoAmbiente.cs`, `ZonaHumo.cs` | `Emergencia/Propagacion`, `Focos adicionales`, `ZonasHumo` | Observar el crecimiento y la activación escalonada de focos y humo. |
| Daño por quemadura, humo y mitigación por postura | Integrado | `SaludJugador.cs`, `ZonaHumo.cs` | `Jugador`, `Emergencia/ZonasHumo`, `HUD/BarraVida` | Medir el descenso de salud de pie y agachado en un mismo volumen de humo. |
| Derrumbe dinámico y ruta alternativa | Integrado | `BloqueoRuta.cs`, `PersonaEvacuando.cs` | `Emergencia/Bloqueos/Derrumbe ruta A` | Esperar la activación del `NavMeshObstacle` con carving y seguir indicaciones hacia B. |
| Shader Graph URP con estados y emisión | Integrado | `SenalEvacuacion.cs`, `AgentScripts/CrearShaderSenal.cs` | `Assets/FICCT/SenalEvacuacion.shadergraph`, `Assets/FICCT/Materiales/SenalEvacuacion.mat` | Comparar verde fijo, verde pulsante y rojo pulsante en las señales de A bloqueada. |
| Iluminación normal y de emergencia | Integrado | `LucesAlarma.cs` | `Edificio_FICCT`, `Emergencia/LucesEmergencia` | Activar la alarma y observar luces interiores apagadas y balizas encendidas. |
| HUD, cronómetro, retroalimentación, mira y controles | Integrado | `HudSimulacro.cs` | `HUD/Interfaz simulacro/Partida` | Seguir los indicadores al activar la alarma, usar equipo y completar misiones. |
| Victoria, derrota, resultados y reinicio | Integrado | `GestorEmergencia.cs`, `SaludJugador.cs`, `HudSimulacro.cs` | `Gestores`, `HUD/Interfaz simulacro/Resultados` | Terminar vivo en el encuentro y repetir una partida hasta perder la salud. |
| Evidencia y reproducción | Ver `PROGRESO.md` | `AgentScripts/ValidarAmpliacionFICCT.cs`, `AgentScripts/ValidarSimulacro.cs` | `Escenario.unity` | Revisar las pruebas de Unity y seguir el guion de demostración. |

La escena guardada contiene la ampliación lista para jugar. `AmpliarOficinasFICCT.Construir`, `IntegrarAmpliacionFICCT.Instalar` y `AmpliarOficinasFICCT.RevisarPuestos` documentan los pasos de edición ejecutados vía Unity Pipeline. `ValidarAmpliacionFICCT.cs` cubre oficinas, personajes, rescates, puntuación y regresiones de la ampliación.

# Enlace del Video 
https://drive.google.com/file/d/1j6rluE1sGHpLurtbN6GUoUi1BdHn6Zzh/view?usp=drive_link
