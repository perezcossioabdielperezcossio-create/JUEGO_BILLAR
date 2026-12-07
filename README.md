# Juego de billar VR para Meta Quest 3

Prototipo de billar en Unity **6000.0.82f1**, con OpenXR, Meta XR All-in-One SDK **207.0.1** y Meta XR Simulator.

## Abrir el proyecto

1. Clonar el repositorio y añadir su carpeta a Unity Hub.
2. Abrir con Unity 6000.0.82f1 y esperar a que Package Manager restaure los paquetes declarados en `Packages/manifest.json`.
3. Abrir `Assets/Scenes/BilliardsPrototype.unity`.
4. Para pruebas sin visor, instalar y activar Meta XR Simulator desde las herramientas de Meta y ejecutar Play.

Los SDK externos se restauran mediante Package Manager; no se distribuye la caché `Library`. Para compilar a Quest se necesita el módulo Android de Unity y validar la configuración XR de la plataforma.

## Dificultad inicial

Al iniciar aparece un menú con Fácil (troneras de 17 cm), Normal (15 cm) y Difícil (13 cm). Fácil está seleccionada por defecto. En el simulador se elige con Y/H y se confirma con T; en Game de Unity se puede usar 1-5 para la mesa y luego 1-3 para la dificultad. El tamaño cambia también en la geometría y los colliders, manteniendo el paño plano.

## Controles

### Meta XR Simulator

| Acción | Teclas |
|---|---|
| Alternar movimiento / apuntado | B, equivalente a X izquierdo virtual |
| Joystick de desplazamiento en movimiento | Y/H adelante/atrás y G/J izquierda/derecha |
| Apuntar en modo apuntado | G/J horizontal, Y/H elevación |
| Cargar y golpear en la ayuda de práctica | Mantener T y soltar T |

La ayuda de práctica debe estar activa. U da prioridad al agarre por manos simuladas. Los atajos pueden variar si se reasignan en Input bindings del simulador.

### Game de Unity con foco

X alterna los modos. J/L apuntan horizontalmente e I/K cambian la elevación. Mantener y soltar Espacio ejecuta el golpe. Retroceso repone las bolas. F2 alterna ayuda de práctica y manos mientras se apunta.

### Quest 3 físico: implementación pendiente de validar en hardware

Joystick izquierdo para desplazarse y X izquierdo para entrar o salir de apuntado. El taco se equipa en la mano derecha; el golpe usa la retirada y el avance del mando derecho. Grip izquierdo ofrece apoyo opcional. El gatillo no dispara en el visor: el modo de carga con tecla/gatillo es una ayuda exclusiva del Editor.

## Funciones actuales

- Mesa con seis troneras amplias de 20 cm, bandas y colliders.
- Bolas numeradas: 1–8 lisas, 9–15 rayadas y blanca sin número.
- Bolas de 130 g, física ajustable, estela y guía aproximada de trayectoria.
- Apuntado horizontal y vertical, rumbo inicial según la mirada, vista detrás de la blanca y preparación entre tiros.
- Restricción del taco contra la mesa y aislamiento de las bolas respecto a manos, cuerpo y contacto del taco.
- Impulso explícito a la blanca durante un golpe válido.
- Retirada de bolas embocadas; falta de la blanca con recolocación manual en un lugar libre.

## Estructura

```text
Assets/
  Models/
  Materials/
  Prefabs/
  Scenes/
  Scripts/
    Controles/
      Interfaz/
    Fisica/
    ReglasJuego/
```

`ControlsReference.md` contiene los detalles de controles y las verificaciones realizadas.

## Estado

Validado con pruebas controladas en Unity y pruebas de apuntado y golpe en Meta XR Simulator. La experiencia completa en Quest 3 físico sigue pendiente. La guía de trayectoria es aproximada; todavía no hay reglas completas de bola 8, turnos, victoria, efectos o saltos.


## Niveles

El menú inicial permite elegir mesa rectangular, triangular, circular, estrella o minigolf y después su dificultad. Se puede comenzar directamente en cualquiera de ellas. Embocar todos los colores y después la negra lleva a la mesa triangular con tres troneras. Completarla lleva a la mesa circular con cuatro troneras y tres obstáculos fijos. La negra antes de tiempo causa derrota; completar la circular permite avanzar a la estrella y al minigolf.

Las mesas se modelan desde cero con Unity en `Assets/Editor/ModelarMesasNiveles.cs`. Sus seis prefabs editables (dos formas por tres dificultades) están en `Assets/Prefabs/MesasNiveles`; las mallas y materiales propios se guardan en `Assets/Models/MesasNiveles`. La progresión está en `Assets/Scripts/ReglasJuego/GestorNiveles.cs` y conserva la dificultad elegida.


## Menú de mesa y dificultad

Paso 1: seleccionar Rectangular, Triangular o Circular con obstáculos. Paso 2: seleccionar Fácil, Normal o Difícil para jugar. El botón Volver a elegir mesa permite cambiar la forma antes de comenzar.

Con mandos se navega con el joystick vertical y se confirma con el gatillo, soltándolo entre los dos pasos. En Unity se usa 1-5 para la mesa y 1-3 para la dificultad o Enter para la opción resaltada; Escape vuelve al selector de mesas. En el simulador, según las asignaciones instaladas, Y/H y T.

Se conservan los seis prefabs editables de Assets/Prefabs/MesasNiveles y la mesa rectangular de la escena. La selección de inicio reutiliza GestorNiveles y mantiene la progresión a las mesas posteriores.


## Cinco niveles y reto de minigolf

Se añaden la estrella como nivel 4 y el minigolf como nivel 5, ambos seleccionables desde el menú inicial. La estrella usa sus prefabs propios de cinco puntas. El minigolf tiene un hueco central, obstáculos fijos y solo blanca y negra. La negra pesa tres veces más; se requieren tres impactos de la blanca para abrir el hueco. Embocarla después completa la partida.

Modelos y prefabs: `Assets/Models/Nivel5Minigolf`. Reglas: `RetoMinigolf` y `ContadorImpactosNegra`. Documentación e imagen: `Documentation/Nivel5`. Teclado en Game: 1-5 para la mesa, después 1-3 para la dificultad. Los controles de Quest y Meta XR Simulator conservan joystick vertical y gatillo para seleccionar.
