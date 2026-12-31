# Drone Escape

## Descripción

Este es un sencillo juego de drones desarrollado en Unity. El jugador controla un dron que avanza por una ciudad esquivando edificios y otros drones. Al chocar, aparece un menú de "Game Over" desde donde se puede reiniciar la partida, volver al menú principal o salir.

## Características

- Cuatro niveles de dificultad: Fácil, Normal, Difícil e Imposible.

- Elige Clásico, Zen, Rush, Persecución o Tutorial en el selector de modo.

- En Persecución, esquiva al dron tras cada aviso y supera tres persecuciones. Entre ataques hay un breve descanso.

- Seis skins para el dron: Clásico, Naranja, Verde, Azul, Negro y Blanco y Negro.

- Puntuación por obstáculos superados, con récord por modo y dificultad.

- Objetivo en cada partida: superar un número de obstáculos o aguantar un tiempo determinado.

- El escenario cambia según la puntuación: Verde, Carretera, Desierto y Nocturno.

- Cuenta atrás al empezar, menú de pausa y ajustes de volumen y silencio en ambos menús.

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

- `Core`: `RunSettings` (modo, dificultad, control elegido y récords), `GameAudioSettings` (volumen y silencio) y los tipos `FlightMode`, `FlightControl` y `PursuitPhase`.
- `Game`: `GameController` (estado del juego, puntuación, objetivos, interfaz y menús).
- `Drone`: `DroneController` (movimiento y colisiones), `DroneSkinController` (skins), `CameraFollow` (cámara y efecto de choque) y los sonidos en `MovementSoundController` y `SpaceSoundController`.
- `Obstacles`: `ObstacleSpawner` y `ObstacleMovement` (generación y movimiento de los obstáculos) y `ErraticDroneMovement` (dron perseguidor).
- `Environment`: `BuildingSpawner` (edificios), `EnvironmentStyler` (cielo, niebla, iluminación y suelo) y `TerrainGenerator` (terreno).
- `UI`: `MainMenu` (menú principal y ajustes de la partida) y `MenuDroneShowcase` (dron del menú).

## Instalación y Ejecución

1. Clona este repositorio o descarga el código.

2. Abre el proyecto en Unity.

3. Abre la escena `Assets/Scenes/MainScene.unity`.

4. Abre la pestaña Game para ver el menú. Pulsa Play y después Empezar para volar.

Para ver el encuadre de la partida sin pulsar Play, abre `GameScene` y selecciona la pestaña Game. El grupo `Vista previa de vuelo` muestra una ciudad de ejemplo. Se desactiva al jugar y Unity lo excluye de las compilaciones mediante la etiqueta `EditorOnly`.

## Personalización

- En `GameScene`, ajusta la velocidad de vuelo en `DroneController`. El valor predeterminado de `Turbo Multiplier` es 1,75 y aumenta el avance de 8 a 14 unidades por segundo.

- Textos de pausa y "Game Over": se generan en `GameController.cs`.

- Edita el menú principal en `MainScene > Canvas > StartMenu`. Al jugar, `MainMenu.cs` carga las preferencias y conecta los controles.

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
