# Drone Escape

## Descripción

Pilota un dron por la ciudad, el campo y la montaña. Esquiva otros drones, edificios, árboles y picos. Al chocar, puedes reintentar el vuelo, volver al menú principal o salir.

## Características

- Cuatro niveles de dificultad: Fácil, Normal, Difícil e Imposible.

- Elige Clásico, Zen, Rush, Persecución o Tutorial en el selector de modo.

- En Persecución, esquiva al dron tras cada aviso y supera tres persecuciones por etapa. Entre ataques hay un breve descanso.

- Seis skins para el dron: Clásico, Naranja, Verde, Azul, Negro y Blanco y Negro.

- Puntuación por obstáculos superados, con récord por modo y dificultad.

- En Clásico, Zen y Rush, pasa a la siguiente etapa al superar la cantidad de obstáculos indicada o al alcanzar el tiempo marcado, lo que ocurra primero.

- La ruta comienza en la ciudad, sigue por el campo y la montaña y vuelve a la ciudad en la etapa 4. El objetivo superior cuenta el progreso de la etapa actual. Los marcadores laterales conservan el total del vuelo. El tutorial termina al completar su recorrido.

- Por defecto, la pista cambia cada 80 puntos entre césped, carretera, desierto y pista nocturna. Las marcas del suelo se desplazan junto con los edificios.

- La rueda de ajustes reúne las opciones de control, imagen, sonido y paisaje.

- Cuenta atrás al empezar y acceso al volumen y al silencio desde **Ajustes > Sonido** y el menú de pausa.

## Controles

- Movimiento horizontal: teclas A (izquierda) y D (derecha) o flechas izquierda y derecha.

- Movimiento vertical: teclas W (arriba) y S (abajo) o flechas arriba y abajo.

- Mantén pulsado Espacio durante el vuelo para activar el turbo. Al soltarlo, el dron recupera gradualmente su velocidad normal.

- Pausar y reanudar: tecla ESC.

- Reiniciar tras un "Game Over": Espacio, Enter o el botón "Reintentar".

- En móvil, arrastra el dedo para volar. Si hay un sensor compatible, puedes elegir el control por inclinación en el menú y usar Recentrar durante la partida.

## Requisitos

Unity 6.7 LTS (`6000.7.1f1`). 

## Estructura del Proyecto

### Escenas (`Assets/Scenes`)

- `MainScene`: menú principal.

- `GameScene`: partida.

### Scripts (`Assets/Scripts`)

- `Core` reúne las preferencias de partida y los récords en `RunSettings`, el sonido en `GameAudioSettings`, la imagen en `DisplaySettings` y el paisaje en `SkySettings`. `DifficultySettings` define cuánto cambia el juego con la dificultad y el modo. También contiene los tipos `FlightMode`, `FlightControl`, `FlightRegion`, `PursuitPhase` y `SkyMode`.
- `Game` contiene `GameController`, que dirige la partida; `StageProgress` lleva el recorrido de etapas, `RunObjective` define la meta de cada una, `RunScore` la puntuación y el récord, `RunMessages` compone los textos de pausa y "Game Over", `GameAudio` reproduce los sonidos de la partida, `StartCountdown` hace la cuenta atrás y `FlightInstructions` elige las indicaciones de vuelo.
- `Drone` agrupa el movimiento y las colisiones en `DroneController`, que recibe el teclado, el táctil y la inclinación de `DroneInput`, las skins en `DroneSkinController`, el destello del choque en `DroneCrashFlash`, la cámara en `CameraFollow` y el sonido en `MovementSoundController` y `SpaceSoundController`, que comparten la pausa de `GamePauseAudio`.
- `Obstacles` agrupa la generación y el movimiento de los obstáculos en `ObstacleSpawner` y `ObstacleMovement`, el recorrido del tutorial en `TutorialCourse`, el ciclo de la persecución en `PursuitDirector` y el comportamiento del perseguidor en `ErraticDroneMovement`.
- `Environment` contiene `BuildingSpawner` y `FlightScenery` para los edificios, árboles y montañas, `BuildingFacades` para las fachadas, `EnvironmentStyler` para el cielo, la niebla y la iluminación, `FlightGround` para la pista, y `TerrainGenerator` para el terreno.
- `UI` contiene el menú principal en `MainMenu`, sus animaciones en `MenuAnimations`, el fundido entre escenas en `ScreenFade`, la elección de skin en `MenuSkinSelector`, el dron del menú en `MenuDroneShowcase` y la ventana de ajustes en `SettingsPanel`, con una clase por ficha (`SettingsGeneralPage`, `SettingsDisplayPage`, `SettingsAudioPage` y `SettingsLandscapePage`) y sus controles en `SettingsWidgets`. `GameMenu` muestra la ventana de pausa y "Game Over", con el aspecto de sus botones en `MenuButtonStyle`. En la partida, `GameHud` muestra los marcadores, el objetivo y las instrucciones, `HudEffects` anima los puntos, las etapas y el choque, y `FlightButtons` gestiona Pausa y Recentrar en pantalla.

## Instalación y Ejecución

1. Clona este repositorio o descarga el código.

2. Abre el proyecto en Unity.

3. Abre la escena `Assets/Scenes/MainScene.unity`.

4. Abre la pestaña Game para ver el menú. Pulsa Play y después Empezar para volar.

Para ver el encuadre de la partida sin pulsar Play, abre `GameScene` y selecciona la pestaña Game. El grupo `Vista previa de vuelo` muestra una ciudad de ejemplo. Se desactiva al jugar y Unity lo excluye de las compilaciones mediante la etiqueta `EditorOnly`.

## Personalización

La [guía del proyecto](docs/GUIA_DEL_PROYECTO.md) indica dónde se cambia cada cosa y explica por qué el código está organizado así.

### Ajustes

Pulsa la rueda de la esquina superior derecha del menú principal. Puedes pulsar una ficha, usar las flechas de la pantalla o cambiar de ficha con **←** y **→**. Usa **Tab**, **↑** o **↓** para recorrer los botones. **Volver** o **Esc** guarda los cambios y cierra el panel.

- **General** muestra el modo de control y permite cambiarlo si el dispositivo admite varias opciones. El modo de juego, la dificultad y el aspecto del dron se eligen en el menú principal.
- **Pantalla** ajusta el brillo, el contraste y la saturación del escenario sin alterar los textos de la interfaz. Pulsa **Restablecer imagen** para recuperar los valores originales.
- **Sonido** permite silenciar el juego y regular el volumen general, el del motor y el turbo, y el de los avisos y puntos.
- **Paisaje** permite previsualizar y elegir el cielo del menú, el de la partida y el suelo.

### Cielo y clima

En **Paisaje**, el menú y la partida comparten el cielo por defecto. Para configurarlos por separado, desactiva **Mismo cielo en ambos** y elige una opción en **Cielo del menú** y otra en **Cielo de partida**. Al volver a vincularlos se usa la selección activa.

- **Dinámico** alterna entre atardecer y tormenta. Se detiene al pausar la partida. Puedes desactivar los destellos y conservar el movimiento de las nubes.
- **Aleatorio** elige un cielo fijo al entrar en el menú o al iniciar una partida. Cada escena hace su propio sorteo.
- **Atardecer**, **Nublado** y **Tormenta** mantienen el cielo quieto y sin destellos.
- **Color sólido** permite elegir entre azul, gris y oscuro, sin nubes, destellos ni cambios de iluminación por el clima.

Para ajustar el modo dinámico desde Unity, selecciona el material compartido `Assets/Settings/Sky/FlightSky.mat` en el Inspector antes de pulsar Play.

- **Ciclo en segundos** controla la duración de una vuelta completa. Con el valor inicial de 80, el cielo empieza a nublarse a los 10 segundos y alcanza la tormenta entre los segundos 34 y 46.
- **Tormenta** permite previsualizar un atardecer (0), un cielo cubierto (0,5) o una tormenta (1). Para mantener ese clima durante el juego, pon el ciclo en 0.
- **Velocidad del viento** ajusta el movimiento de las dos capas de nubes. **Resplandor en las nubes** controla la luz de tormenta. Ponlo en 0 para desactivarla.

El ciclo se inicia al entrar en cada escena y es independiente de los cambios de terreno por puntuación.

### Suelo y marcas de pista

En **Paisaje > Suelo**, elige **Por puntos** para que la pista cambie cada 80 puntos o fija una superficie con **Césped**, **Carretera**, **Desierto** o **Nocturno**. Fijar el suelo mantiene la progresión de las etapas y sus objetivos.

El menú y la partida usan el material `Assets/Settings/FlightPreview/Suelo.mat`. Puedes ajustar en el Inspector los colores de las cuatro superficies. El shader `Assets/Settings/FlightGround.shader` dibuja el pavimento, las marcas y las balizas. El cielo sólido y la opción de desactivar destellos reducen la intensidad de las balizas durante el vuelo.

En `EnvironmentStyler`, `scorePerBiome` determina los puntos entre cambios. Cada transición dura dos segundos de juego y se detiene al pausar. La pista nocturna conserva el cielo elegido en los ajustes.

### Dificultad y modos

Selecciona `Assets/Resources/DifficultySettings.asset` y edítalo en el Inspector:

- Cada nivel de dificultad tiene un factor para los drones y otro para los edificios.
- Cada modo tiene sus factores de velocidad, huecos y paso central, el tamaño máximo de las oleadas y la meta de cada etapa.
- Los factores multiplican los valores base de `ObstacleSpawner` y `BuildingSpawner`, en `GameScene`.

### Vuelo e interfaz

- En `GameScene`, ajusta la velocidad de vuelo en `DroneController`. El valor predeterminado de `Turbo Multiplier` es 1,75 y aumenta el avance de 8 a 14 unidades por segundo.

- Textos de pausa y "Game Over": se generan en `RunMessages.cs`; la ventana y sus botones están en `GameMenu.cs`.

- Edita el menú principal en `MainScene > Canvas > StartMenu`. Al jugar, `UI/MainMenu.cs` carga las preferencias y conecta los controles.

## Futuras Mejoras

- Añadir nuevos niveles.

- Añadir música.

- Mejorar los gráficos y animaciones del dron.

- Habilitar soporte para controladores externos.

## Contribuciones

¡Este proyecto está abierto a contribuciones! Si deseas agregar nuevas características o corregir errores, no dudes en enviar un pull request.

## Licencia

Este proyecto se publica bajo la licencia MIT. Puedes usarlo, modificarlo y distribuirlo libremente siempre que incluyas una copia de esta licencia.

#### ¡Gracias por jugar Drone Escape! 🚀
