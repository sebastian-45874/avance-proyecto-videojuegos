# El Pequeño Chasqui

Juego de acción y aventura 2D hecho en Unity e inspirado en los paisajes andinos y en los chasquis, mensajeros del mundo inca.

Recorre Los Cultivos, El Sendero y La Plaza. Supera las oleadas, elige bendiciones y derrota a los tres minijefes para recuperar los quipus. Entrégalos a la Guardiana para reabrir la ruta de la aldea.

**[Jugar en itch.io](https://oliver-quila.itch.io/proyecto-final)**

## Abrir el proyecto

1. Instala **Unity 6.6 (6000.6.3f1)** desde Unity Hub. Añade el módulo **Web Build Support** si vas a exportar para el navegador.
2. Si clonas el repositorio, instala Git LFS y ejecuta `git lfs pull` en la carpeta que contiene `Assets`, `Packages` y `ProjectSettings`.
3. En Unity Hub, usa **Add → Add project from disk** y selecciona esa carpeta.
4. Abre `Assets/Scenes/MenuInicio.unity` y presiona **Play**.

## Controles

| Control | Acción |
| --- | --- |
| WASD o flechas | Mover al Chasqui |
| Clic izquierdo sobre un enemigo | Lanzar una lanza |
| Caminar sobre el botín | Recogerlo |
| E junto a un puesto | Comprar una ración |
| E junto a la Guardiana | Entregar los quipus al completar el recorrido |
| Clic en el panel de bendiciones | Elegir una bendición |

## Exportación web

En Unity, usa **Chasqui → Generar build web con menú de inicio** para exportar la portada y la escena de juego. Para subirlo a itch.io, comprime el contenido de la exportación con `index.html` en la raíz del ZIP.

## Créditos

Diseño y desarrollo en Unity por **Oliver Quila, Vinicio Ruiz y Andres Sigcha**.

Se utilizó IA generativa como apoyo para crear ilustraciones, sprites, la portada y partes del código.
