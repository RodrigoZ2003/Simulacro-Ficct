# Progreso del simulacro FICCT

## Oficinas independientes y actividad antes de la alarma

- Copia previa en `FICCT-antes-rutinas-f5f14492ce714875adc926e087d77421.zip` en la carpeta temporal del usuario.
- Un tabique continuo separa el Decanato del Vicedecanato. El Vicedecanato conserva su acceso propio con peldaños desde la entrada. Se actualizó la NavMesh y la ruta entre las oficinas pasa por el pasillo (12,17 m). Las cinco oficinas tienen ruta hasta el encuentro.
- Se alinearon las sillas con los puestos informáticos, se añadieron periféricos y se dio contenido a las pantallas. Las seis clases y el laboratorio tienen apuntes en las pizarras. Los alumnos usan cuadernos o computadoras con poses de brazos y piernas adaptadas a los asientos.
- Al inicio hay 33 personas sentadas. La directora de Informática y el decano se quedan en sus puestos. El director de Sistemas sale a caminar. La directora de Redes y el vicedecano conversan con los estudiantes 09 y 13, respectivamente. La alarma interrumpe los recorridos y las autoridades esperan ayuda en el lugar donde se encuentran.
- Los métodos `AmpliarOficinasFICCT.RevisarPuestos` y `AmpliarOficinasFICCT.AmbientarClases` preparan la escena. `PersonaEvacuando.cs` controla posturas y rutinas. `ValidarAmpliacionFICCT.cs` comprueba la separación, las conversaciones y los rescates.
- **Prueba en Play Mode.** Se verificaron las dos conversaciones, la colisión contra el tabique, el acceso independiente al Vicedecanato y 58 agentes sobre la NavMesh. Tras una primera partida con 9/10, se redujo la distancia de parada al entrar el jugador a la zona de encuentro. En la repetición los 28 alumnos se levantaron con la alarma, se orientó a Alex y los diez rescatables respondieron a **E**. La partida terminó con 10/10 rescates, 450/450 puntos y 4/4 misiones en 01:24 de simulación.

## Historial de la ampliación de oficinas y puntuación

- Punto de recuperación previo guardado en `FICCT-antes-oficinas-ac5591490e134a23bab48b5b38887f8a.zip` en la carpeta temporal del usuario.
- Unity MCP guardó las tres direcciones en Piso02, Decanato y Vicedecanato en Piso03, y la escalera interior de cuatro peldaños. Cada oficina tiene acceso desde el pasillo. Decanato conserva libre la circulación junto al tramo interior. El mobiliario y los materiales se construyeron con recursos del proyecto.
- Se guardaron cinco luces vinculadas al estado existente de emergencia, placas de oficinas y once reversos legibles en la señalización suspendida. Se conservan las 21 aulas, siete laboratorios, ambos núcleos principales y 23 señales con Shader Graph.
- Se registraron 58 NPC con identificadores únicos. Hay 46 estudiantes, siete docentes, tres directores, un vicedecano y un decano. Las aulas 12, 13, 22, 24, 33 y 34 y el laboratorio 43 tienen cada uno cuatro estudiantes y un docente. Siguen presentes Alex y los tres estudiantes rescatables originales.
- El gestor de misiones acredita diez rescates al entrar al punto de encuentro después de recibir ayuda. El máximo actual es 450 y se calcula a partir de la escena. El HUD y la pantalla final muestran puntos y rescates por rol. La alarma automática se ajustó a 26 s, el derrumbe a 36 s desde la alarma y el daño de humo a 6 puntos/s de pie y 2 agachado.

### Pruebas de la ampliación

- **Escena y NavMesh.** 58 de 58 agentes sobre la malla, cinco oficinas con ruta completa al encuentro, tramo interno navegable en ambos sentidos y 35 rutas completas en la comprobación general. El jugador recorrió los 16 tramos de los dos núcleos principales y el tramo interno en ambos sentidos. También entró al Vicedecanato desde el pasillo por su acceso propio.
- **Partida completa.** Los 28 estudiantes sentados se levantaron con la alarma y 47 NPC iniciaron la evacuación por su cuenta antes de orientar a Alex. Se usó **E** mediante el sistema de entrada para orientar a Alex y ayudar a los diez rescatables. La puntuación siguió en cero durante las interacciones. Las comprobaciones rechazaron el crédito fuera de la zona y los intentos de acreditación duplicados.
- **Resultado.** La última victoria completa terminó en 01:23 con 10/10 rescates, 4/4 objetivos, 100% de salud y **450/450** puntos. La suma fue 30 de estudiantes, 60 de docentes, 180 de directores, 80 del vicedecano y 100 del decano. El HUD mostró 310 puntos antes de que llegaran los últimos acompañantes. Otra partida terminó en victoria con 0/10 y 0/450. Al desactivar temporalmente al Decano en Play Mode, el máximo calculado bajó a 350 y el objetivo a nueve rescates.
- **Regresiones.** Se comprobaron movimiento, giro, carrera, agachado, alarma manual y automática con sonido, recogida y descarga del extintor, extinción de un foco pequeño, propagación, daño diferencial de humo, luz y señalización de emergencia. El derrumbe volvió a calcular la ruta de 20,99 m a 102,45 m por la alternativa. El contacto con fuego produjo derrota, vida cero y pausa. El reinicio restableció salud, puntuación, misiones y poses.
- **Consola y entrega.** `Escenario.unity` quedó guardada en Edit Mode, con cero errores activos y una advertencia de acceso a la cuenta de Unity AI Toolkit. Durante capturas y transiciones anteriores se registraron excepciones internas de Scene View y Unity Pipeline. La última prueba y la salida de Play Mode terminaron sin errores nuevos. Git carece de identidad de autor, por lo que los cambios quedaron locales.

### Archivos de la ampliación

- Escena y navegación en `Assets/Scenes/Escenario.unity`, `Assets/FICCT/Navegacion_FICCT.asset` y `Assets/FICCT/Oficinas_TramoCorto.asset`.
- Roles, puntuación e interfaz en `Assets/Scripts/SimulacroFICCT/RolPersona.cs`, `MisionesEvacuacion.cs` y `HudSimulacro.cs`. Seguimiento y margen de evacuación en `Assets/Scripts/Emergencia/PersonaEvacuando.cs` y `GestorEmergencia.cs`.
- Edición y pruebas reproducibles en `AgentScripts/AmpliarOficinasFICCT.cs`, `IntegrarAmpliacionFICCT.cs` y `ValidarAmpliacionFICCT.cs`.

## Historial de la versión base

### Punto de partida

- Unity 6000.6.12f1 respondió vía MCP. `Escenario` estaba activa y guardada, con cero errores activos de compilación.
- Copia de recuperación previa: `C:/Users/Usuario/AppData/Local/Temp/FICCT-antes-simulacro-50033cc50bb9450daf9e67d6d7f938cd.zip`.
- Git está inicializado en `main` sin commits ni identidad configurada. La implementación continúa localmente.

### Avances guardados

- Fase 1: Unity generó y guardó cinco niveles, 21 aulas, siete laboratorios, dos escaleras y dos salidas. El generador incluye entrada corta de doble altura, balcón en Piso01, biblioteca, baños, dos ascensores visuales y parqueo lateral.
- Fases 2–12: la escena integra gestor único, 20 personas normales (incluido Alex), tres rescatables, interacciones, extintores, cuatro focos, humo, iluminación, bloqueo, Shader Graph, HUD y resultados.
- Verificación de escena: 28 ambientes numerados, 35 rutas completas, 23 de 23 agentes sobre NavMesh, 23 señales con el grafo URP, un balcón, dos ascensores y biblioteca.
- Primera sesión Play Mode: actividad normal, alarma manual por raycast, orientación, tres interacciones de rescate, luces de emergencia y daño diferencial de humo comprobados. Se corrigió una permanencia del daño después de recolocar el controlador durante las pruebas.
- Se escribieron `README.md` y `DEMOSTRACION.md`.
- Repetición en Play Mode: victoria con 3/3 rescatados, sin duplicados, 15 estudiantes normales ya evacuados, 91.27 de vida y 68.62 segundos de simulación. Se comprobaron descarga por raycast, extinción del foco pequeño, resistencia del grande, propagación, tasas de humo de 8 y 2 puntos/s, señales en verde y rojo, cambio de luces y carving. La ruta desde la escalera A pasó de 20.99 m a 102.69 m por la alternativa disponible.
- Derrota: el botón reinició la escena en estado normal sin misiones ni bloqueo heredados. La alarma automática se activó y el contacto con el fuego dejó la vida a cero, pausó la partida y abrió el panel final.
- Escaleras: los 16 tramos comprobados con el CharacterController (cuatro subidas y cuatro bajadas en cada núcleo) se completaron.
- Revisión final guardada: victoria en 65.75 s con 3/3 rescatados, 4/4 objetivos y 91.24 de salud. Se repitió la derrota con vida cero después del reinicio. La entrada simulada por New Input System verificó WASD, Shift, Ctrl, giro, E para alarma y recogida, y clic izquierdo para descarga, espuma y extinción del foco pequeño.
- Se revisaron visualmente la fachada corta, el balcón, el lateral y el parqueo desde la cámara del juego.

### Archivos

- Escena: `Assets/Scenes/Escenario.unity`.
- Recursos: `Assets/FICCT`. Incluyen `Navegacion_FICCT.asset`, `SenalEvacuacion.shadergraph`, `Materiales/SenalEvacuacion.mat` y `Prefabs/EstudianteFICCT.prefab`.
- Scripts existentes actualizados: `ControladorPrimeraPersona`, `GestorEmergencia`, `PersonaEvacuando`, `Fuego`, `HumoAmbiente`, `LucesAlarma` y `SaludJugador`.
- Componentes nuevos: `Assets/Scripts/SimulacroFICCT`. Automatización nueva: `AgentScripts/IntegrarSimulacro.cs`, `CrearShaderSenal.cs` y `ValidarSimulacro.cs`; se amplió `ConstruirFICCT.cs`.
- Documentación: `README.md`, `DEMOSTRACION.md` y este registro.

### Consola y entregables de la versión base

- Unity quedó en modo edición y la escena quedó guardada. La consola no reportó fallos de compilación ni errores de scripts del simulacro. Quedó un error activo interno de Unity Pipeline por una respuesta HTTP ya cerrada, junto con advertencias de Pipeline y Unity AI Toolkit.
- Build de Windows x64: Unity tiene instalado el soporte para Windows y la escena está incluida en Build Settings. La solicitud real a MCP para generar `Builds/Windows/SimulacroFICCT.exe` fue rechazada porque la sesión no admite la aprobación exigida. Se verificó que el archivo EXE aún no existe.
- Video: quedó preparado `DEMOSTRACION.md`. Las herramientas utilizadas permitieron capturar imágenes de Play Mode, pero no grabar la partida continua.
- Git: no hay identidad de autor ni commits iniciales. Los cambios quedaron locales y no hubo publicación.

