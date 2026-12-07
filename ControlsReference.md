# Controles — Billar VR para Meta Quest 3

## Dos modos de juego

El juego inicia en modo SENTADO. B del mando derecho alterna entre SENTADO y MOVIMIENTO FISICO. El visor conserva su seguimiento en ambos modos.

| Acción | Control |
|---|---|
| Desplazarse alrededor de la mesa | Joystick izquierdo, fuera del apuntado |
| Entrar o salir del apuntado | X del mando izquierdo |
| Cambiar modo sentado / movimiento físico | B del mando derecho |
| Mirar sin mover la cabeza, en ambos modos | Joystick derecho: horizontal y vertical, fuera del apuntado |
| Orientar y elevar el taco, en modo sentado y apuntado | Joystick derecho |
| Cargar fuerza, en modo sentado y apuntado | Mantener el gatillo de índice derecho |
| Golpear con la fuerza cargada | Soltar el gatillo derecho |
| Golpear en modo de movimiento físico | Retirar y avanzar el mando derecho contra la blanca |
| Apoyo opcional de dos manos, en modo físico | Grip izquierdo |

La carga máxima se alcanza aproximadamente en 1.22 segundos. La fuerza deja de aumentar al llegar al máximo. Durante la carga se bloquea la orientación del taco para conservar el tiro. El golpe pasa por el mismo detector de punta contra la blanca que utiliza el modo físico; mover el taco al apuntar no golpea las bolas.

Al apuntar se bloquea el desplazamiento y la cámara se coloca detrás de la blanca. En modo sentado la cámara acompaña los ajustes de dirección y elevación. Hay que esperar a que se detengan las bolas y termine la alineación antes de cargar otro tiro.

Al salir del apuntado, cambiar de modo, abrir un bloqueo de controles o desconectar el mando derecho se cancela una carga pendiente. Reconectarlo no debe disparar por sí solo. El modo sentado lee botones y joystick aunque no haya seguimiento de la posición del mando; el golpe físico sí requiere seguimiento. Se usa OpenXR con lectura de respaldo de los mandos Touch del SDK Meta.

Al detectar una pose válida del visor, se compensa el desplazamiento del área física y se alinea al jugador con su punto de inicio dentro del cuarto. La gravedad espera esa calibración. El giro vertical ocurre alrededor de los ojos, conservando su posición. Un cambio del origen de seguimiento vuelve a calibrar la vista. La altura sentada se compensa a 1.6 m; se conserva el seguimiento real de la cabeza.

## Menú y falta de blanca

- Inicio: primero elegir mesa, después dificultad. Joystick arriba/abajo para elegir y gatillo para confirmar en cada paso; soltar el gatillo entre pasos. Fácil: troneras de 17 cm; normal: 15 cm; difícil: 13 cm.
- La blanca rebota al llegar a una tronera. Si cae fuera de la mesa, espera a que se detengan las bolas, apunta a un lugar libre del paño y pulsa el gatillo derecho para colocarla.
- Las bolas de color pesan 90 g y la blanca pesa 130 g.

## Pruebas sin visor

En Meta XR Simulator se usan los estados OpenXR de los mismos mandos. Revisar sus asignaciones de teclado en la versión instalada; no confundir B del teclado con B del mando: B del teclado estaba asignada a A/X virtual. T representa el gatillo virtual; G/J y Y/H representan los ejes del joystick en la configuración utilizada.

Con foco en Game de Unity:

- F3: alternar sentado / movimiento físico.
- X: alternar desplazamiento / apuntado.
- J/L: horizontal; I/K: vertical. En sentado sirven para mirar o apuntar según el estado.
- Mantener Espacio y soltar: cargar y golpear en el control asistido.
- F2: alternar ayuda asistida en el editor durante el apuntado.
- Retroceso: reponer bolas durante el control asistido.
- 1-5: elegir mesa en el primer paso; 1-3: dificultad en el segundo; Enter: confirmar la opción seleccionada o la recolocación; Escape: volver de dificultad a mesas.

## Organización de scripts

- Assets/Scripts/Controles agrupa visor, mandos, locomoción, cámara, agarre y apuntado asistido.
- Assets/Scripts/Controles/Interfaz contiene menús y el aviso de resultado.
- Assets/Scripts/Fisica contiene bolas, golpes, restricciones del taco, trayectoria y geometría de las troneras.
- Assets/Scripts/ReglasJuego contiene dificultad, recolocación y reglas del resultado.

BilliardBallBody anuncia una embocada mediante el evento Pocketed. ReglasPartida escucha ese aviso: embocar la negra con colores pendientes causa derrota; embocarla al final completa el nivel. Se bloquean los tiros y ResultadoPartida muestra el resultado. Después de soltar el gatillo, una pulsación nueva del gatillo derecho recarga la escena para empezar otra partida. En el editor también sirve Enter.

Los nombres de las clases existentes y sus archivos .meta se conservan. Los espacios de nombres siguen las tres carpetas y la interfaz usa Controles.Interfaz.

## Alcance

La guía de trayectoria es aproximada. Los golpes aplican impulso horizontal central; la elevación permite orientar el taco y librar bandas, pero no introduce saltos ni efectos. La validación de comodidad, seguimiento y rendimiento en Meta Quest 3 físico requiere probar la nueva versión en el visor. El APK anterior no incluye estos controles.


## Progresión de niveles

1. Mesa rectangular original: embocar las 14 bolas de color y después la negra.
2. Mesa triangular: tres troneras en los vértices. Se repiten las bolas y la misma regla.
3. Mesa circular: cuatro troneras y tres obstáculos cilíndricos fijos con colisión y rebote. Completarla permite avanzar a la estrella y después al minigolf.

La blanca conserva su protección contra troneras. La negra anticipada termina la partida en cualquier nivel. El gatillo derecho reinicia desde el nivel 1 después de victoria o derrota; en el editor también sirve Enter.

GestorNiveles cambia la mesa un segundo después de completar el nivel, conserva la dificultad, repone las mismas bolas en una formación nueva, actualiza las referencias de troneras/superficie y sale del apuntado. No cambia de escena ni descarga modelos.

Modelos editables: Assets/Prefabs/MesasNiveles (una variante por forma y dificultad). Las mallas, materiales y materiales de física propios están en Assets/Models/MesasNiveles. Las partes tienen nombres como Banda, Pata, Faldon, Tronera y ObstaculoFijo para editarlas por separado.

Assets/Editor/ModelarMesasNiveles.cs construye las mallas desde cero en Unity. El menú Billar > Modelar mesas de niveles regenera los seis prefabs y puede sobrescribir los cambios manuales hechos en ellos; duplicar un prefab antes de regenerarlo si se quieren conservar variantes propias. El paño permanece completamente horizontal y sus mallas de colisión tienen las aberturas reales de las troneras.


## Ajuste de juego sentado y reposo estable

La escena inicia en modo sentado. Joystick izquierdo: desplazamiento; derecho: mirar fuera del apuntado y dirección/elevación dentro del apuntado. X: alternar apuntado. Mantener gatillo derecho y soltar: potencia y golpe. No requiere retirar físicamente el mando. B conserva el modo físico opcional.

ControlPreciso.Eje aplica zona muerta de 0.18 y curva cuadrática. Velocidad máxima de mirada: 40 grados/s; apuntado horizontal: 20 grados/s; elevación: 12 grados/s. Los atajos de teclado mantienen su funcionamiento.

BilliardBallBody conserva los damping existentes y añade resistencia de rodadura aproximada de 0.14 m/s², únicamente al detectar contacto real con el collider del paño. El giro se reduce de forma proporcional al radio. No es un modelo completo de efectos ni de transición entre deslizamiento y rodadura.

El reposo explícito requiere velocidades inferiores a 0.008 m/s y 0.3 rad/s durante 0.3 s; entonces se anulan ambas velocidades y se llama a Sleep. sleepThreshold por bola: 0.0001; solverIterations: 8; solverVelocityIterations: 4. Los cuerpos ya dormidos no reciben escrituras de velocidad ni la corrección de tronera de la blanca. Un nuevo golpe despierta la blanca y un choque puede despertar otra bola. ResetBall limpia el temporizador y despierta el cuerpo para validar apoyo con gravedad.

DesktopCuePractice y la recuperación de la blanca consultan EnReposo, en vez de permitir otro tiro por debajo de 5 cm/s. La guía de trayectoria espera ese mismo reposo. El paño usa fricción estática 0.15, dinámica 0.10, combinación de fricción Average y rebote 0 combinado mediante Minimum. Se conserva Fixed Timestep de 0.02 s y las masas existentes. Todos estos valores deben afinarse con rendimiento y comodidad medidos en el visor físico.


## Selección directa de mesa al iniciar

El menú inicial tiene dos pasos. Primero se elige Rectangular, Triangular, Circular, Estrella o Minigolf. Después se elige Fácil, Normal o Difícil, que inicia la partida en la mesa escogida. Se puede volver al primer paso con el botón VOLVER A ELEGIR MESA, X izquierdo o Escape en Unity.

Quest: joystick arriba/abajo y gatillo para confirmar cada paso. Simulador: Y/H y T según las asignaciones actuales. Unity con foco en Game: 1-5 para la mesa y 1-3 para la dificultad, o Enter para la opción resaltada. Se debe soltar el gatillo entre ambas confirmaciones. Los controles permanecen bloqueados hasta terminar la selección.

DifficultyMenu solo gestiona la interfaz y llama a GestorNiveles.SeleccionarMesaInicial. El gestor aplica la dificultad y usa los prefabs existentes de Assets/Prefabs/MesasNiveles, recoloca las mismas bolas y actualiza superficie, troneras, trayectoria y obstáculos del taco. Las piezas de la mesa anterior quedan desactivadas y se excluyen de las restricciones del taco.

Se puede empezar en cualquiera de los cinco niveles; la victoria final se obtiene al completar el minigolf. La negra anticipada sigue causando derrota. Reiniciar desde el resultado vuelve a abrir el selector inicial.


## Niveles 4 y 5

La estrella es el nivel 4 y tiene cinco troneras. Conserva la regla de embocar primero todos los colores y después la negra. Al completarla se pasa al nivel 5.

El nivel 5 es una mesa de minigolf de billar, con un único hueco central, un bloque cuadrado, dos barreras en zigzag y dos postes. Solo participan la blanca y la negra; las otras bolas se ocultan. La negra pesa tres veces más que la blanca. El hueco permanece cerrado hasta recibir tres impactos separados de la blanca, con velocidad relativa mínima de 0.08 m/s y una separación de 0.35 s para evitar contar vibraciones repetidas. Entonces se retira su tapa y embocar la negra da la victoria final. La blanca conserva su protección frente a troneras.

RetoMinigolf configura la masa y la tapa. ContadorImpactosNegra recibe las colisiones de la negra y solo acepta contactos con la blanca. PocketTrigger.Bloqueada impide capturar bolas mientras el objetivo está cerrado. La tapa lleva SuperficieRodadura para permitir un reposo estable sobre ella. Las bolas ocultas se excluyen de la espera entre tiros. Retroceso en el editor reinicia ambas bolas y vuelve a cerrar el objetivo del minigolf.

El selector inicial ofrece los cinco niveles. En Unity se usa 1-5 para elegir mesa y luego 1-3 para dificultad; con mandos, joystick arriba/abajo y gatillo en ambos pasos. El HUD muestra los impactos acumulados y si el hueco está cerrado o abierto. Los modelos del nivel 5 se guardan en Assets/Models/Nivel5Minigolf; la imagen y las notas están en Documentation/Nivel5.
