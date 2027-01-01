# Guía del proyecto

Dos cosas en un solo sitio: dónde se cambia cada cosa y por qué el código está organizado así. Lo que hace cada carpeta y clase está resumido en el [README](../README.md#scripts-assetsscripts).

## Antes de cambiar un valor: dónde manda cada uno

En este proyecto un valor puede vivir en tres sitios. Conviene saber cuál es, porque si no el cambio parece que no hace nada.

| Dónde vive | Cómo reconocerlo | Dónde se cambia |
|---|---|---|
| Un asset | La dificultad y los modos | En el asset, desde el Inspector |
| Un componente puesto en la escena | Aparece en el Inspector sin pulsar Play | En la escena. **El valor de la escena gana** al que está escrito en el código |
| Un componente que se añade al jugar, o una constante | No aparece en el Inspector hasta pulsar Play, o no aparece nunca | En el código. Lo que se toque en el Inspector durante Play se pierde |

## Quiero cambiar…

Para los valores del Inspector: abre la escena, selecciona el objeto en la jerarquía, cambia el campo en el componente y guarda con **Ctrl+S**. Al dejar el cursor sobre un campo aparece su explicación.

### Vuelo

| Quiero cambiar… | Dónde |
|---|---|
| Velocidades, turbo, inclinación, límites de vuelo | `GameScene` › `Drone Primary` › `DroneController` |
| Sensibilidad de la inclinación del móvil | `GameScene` › `Drone Primary` › `DroneInput` |
| Teclas de movimiento | Acción `Move` del mapa `Player`, en `Assets/InputSystem_Actions.inputactions` |
| Tecla del turbo y lectura del táctil | `Drone/DroneInput.cs` |
| Cámara y sacudida del choque | `GameScene` › `Main Camera` › `CameraFollow` |

### Obstáculos y dificultad

| Quiero cambiar… | Dónde |
|---|---|
| Cuánto cambian dificultad y modo, y la meta de cada etapa | `Assets/Resources/DifficultySettings.asset` |
| Frecuencia, distancia y velocidad base de los drones | `GameScene` › `ObstacleSpawner` › `ObstacleSpawner` |
| Tamaño de las oleadas y primer dron | Constantes al principio de `Obstacles/ObstacleSpawner.cs` |
| Edificios: distancias, tamaños, paso central y colores | `GameScene` › `BuildingSpawner` › `BuildingSpawner` |
| Árboles y montañas | `Environment/FlightScenery.cs` |
| Aviso, duración y tregua de la persecución | `GameScene` › `ObstacleSpawner` › `PursuitDirector` |
| Cómo embiste y cuánto desestabiliza el perseguidor | `Obstacles/ErraticDroneMovement.cs` (se añade al jugar; el `ErratikDrone` de la escena se elimina al empezar) |
| Recorrido del tutorial | `Obstacles/TutorialCourse.cs` |
| Orden y nombre de las etapas | `Game/StageProgress.cs` |

### Textos, interfaz y menú

| Quiero cambiar… | Dónde |
|---|---|
| Textos de pausa y "Game Over" | `Game/RunMessages.cs` |
| Indicaciones durante el vuelo | `Game/FlightInstructions.cs` |
| Marcadores y objetivo en pantalla | `UI/GameHud.cs` |
| Botones de Pausa y Recentrar | `GameScene` › `GameController` › `FlightButtons` |
| Ventana de pausa y "Game Over" | `UI/GameMenu.cs` y `UI/MenuButtonStyle.cs` |
| Animaciones de puntos y choque | `GameScene` › `GameController` › `HudEffects` y `UI/HudEffects.cs` |
| Ventana de ajustes | `UI/SettingsPanel.cs`, una clase por ficha, y colores en `UI/SettingsWidgets.cs` |
| Menú principal: posiciones y textos fijos | `MainScene` › `Canvas` › `StartMenu` |
| Menú principal: animaciones | `MainScene` › `MainMenu` › `MainMenu` |
| Dron que flota en el menú | `MainScene` › `Drone Primary` › `MenuDroneShowcase` |
| Nombres de las skins | `UI/MenuSkinSelector.cs` |
| Colores de las skins | `Drone/DroneSkinController.cs`, en el mismo orden que los nombres |

### Sonido y ambiente

| Quiero cambiar… | Dónde |
|---|---|
| Sonido del motor | `GameScene` › `MovementSoundController` |
| Sonido del turbo | `GameScene` › `SpaceSoundController` |
| Sonidos de inicio y final | `GameScene` › `GameController` › `GameAudio` |
| Niebla, luz y puntos entre cambios de pista | `Environment/EnvironmentStyler.cs` (se añade al jugar) |
| Cielo, clima y suelo | Ver [Cielo y clima](../README.md#cielo-y-clima) y [Suelo](../README.md#suelo-y-marcas-de-pista) |

### Preferencias del jugador

| Quiero cambiar… | Dónde |
|---|---|
| Modo, dificultad, control, skin y récords guardados | `Core/RunSettings.cs` |
| Volumen y silencio | `Core/GameAudioSettings.cs` |
| Brillo, contraste y saturación | `Core/DisplaySettings.cs` |
| Cielo y suelo elegidos | `Core/SkySettings.cs` |

## Por qué se ha organizado así

El juego ha ido creciendo, y con él algunas clases. Es lo normal en un proyecto que avanza rápido: primero se hace que funcione y, cuando ya hay bastante, se ordena. Ninguno de estos cambios añade funciones; buscan que las siguientes cuesten menos.

### Una clase, una responsabilidad

- **Antes:** unas pocas clases grandes hacían muchas cosas. La que dirigía la partida también se ocupaba del sonido, los menús, los marcadores y los objetivos.
- **El problema:** para cambiar un texto había que leer cientos de líneas, y un cambio en el sonido podía romper la pausa. Dos personas trabajando a la vez tocaban el mismo archivo y aparecían conflictos.
- **Ahora:** cada cosa tiene su clase (`GameAudio`, `GameMenu`, `GameHud`, `RunObjective`…) y `GameController` las coordina.
- **A cambio:** hay más archivos. Por eso existe la tabla de arriba.

### No repetir lógica

- **Antes:** los dos sonidos del dron tenían copiado el mismo código de pausa, y varias clases guardaban la skin cada una por su cuenta.
- **El problema:** al corregir una copia es fácil olvidar la otra.
- **Ahora:** la pausa está en `GamePauseAudio` y la skin pasa por `RunSettings`, como el resto de preferencias.

### Campos privados con `[SerializeField]`

- **Antes:** había campos `public` solo para poder verlos en el Inspector.
- **El problema:** cualquier otra clase podía cambiarlos, y no se sabía quién dependía de quién.
- **Ahora:** son `private` con `[SerializeField]`: se ajustan desde el Inspector, pero solo su clase los modifica. `[Header]` los agrupa, `[Tooltip]` explica cada uno y `[Min]` o `[Range]` evitan valores sin sentido al editarlos.

### Dificultad en un `ScriptableObject`

- **Antes:** los factores de dificultad y modo estaban repartidos como números dentro de varias clases.
- **El problema:** para equilibrar el juego había que buscarlos, cambiar código y volver a compilar.
- **Ahora:** están juntos en `DifficultySettings.asset`. Se comparan de un vistazo y se cambian sin tocar código.

### Documentación XML

- **Antes:** para saber qué hacía un método había que leerlo entero.
- **Ahora:** cada uno lleva su `/// <summary>`, y el editor de código lo muestra al pasar el cursor por encima de cualquier llamada.

## Lo que queda pendiente y por qué espera

| Pendiente | Por qué conviene | Por qué no todavía |
|---|---|---|
| Asignar en el Inspector los objetos que hoy se buscan por nombre (`Terrain`, `Drone Primary`, `HudRightPanel`) | Renombrar un objeto deja de romper cosas | Modifica las escenas |
| Agrupar los paneles y textos del HUD en `GameScene` | Una jerarquía que se entiende al abrirla | Modifica las escenas |
| Revisar los colisionadores de los generadores | Quitar restos que confunden | Modifica las escenas |
| Pasar a prefabs la interfaz creada por código | Se podría diseñar desde el editor | Va ligado al diseño de la interfaz |
| Decidir qué hacer con `TerrainGenerator`, que ahora no se usa | Menos código que mantener | Hay que acordarlo antes de borrarlo |
| Pruebas automáticas de puntuación, etapas y dificultad | Detectan errores sin jugar la partida | Antes hay que separar el código en ensamblados |

Los cambios en escenas esperan por una razón práctica: Unity las guarda como archivos de texto muy largos, y cuando dos ramas modifican la misma escena, Git rara vez puede combinarlas solo. Es mejor hacerlos cuando no haya otro trabajo abierto sobre ellas y avisando antes.
