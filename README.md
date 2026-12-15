# Ruta del Desierto

Carrera contrarreloj en Unity y C#. El objetivo es completar tres vueltas por un circuito de asfalto rodeado de arena. El cronómetro y el contador de vueltas permiten seguir la carrera desde la cámara exterior o desde la cabina.

## Cómo probarla

El repositorio contiene la carpeta `Assets`. Las carpetas `Packages` y `ProjectSettings` no están versionadas. La copia de desarrollo utiliza Unity 6000.3.28f1.

1. Crea un proyecto 3D vacío en Unity 6 e importa la carpeta `Assets` conservando los archivos `.meta`.
2. Habilita la entrada clásica en **Active Input Handling** con **Input Manager (Old)** o **Both**. El controlador utiliza `UnityEngine.Input`.
3. Abre [RutaDelDesierto.unity](Assets/Ruta/RutaDelDesierto.unity) y pulsa **Play**. Comprueba las referencias del coche, las cámaras y las capas de colisión si recreaste la configuración.

| Teclas | Acción |
| --- | --- |
| W / S o ↑ / ↓ | Acelerar y retroceder |
| A / D o ← / → | Girar |
| Espacio | Frenar |
| C | Cambiar de cámara |
| R | Reiniciar |
| Enter | Volver a correr al terminar |

## Qué observar en pista

Prueba salir del asfalto y volver a él. La velocidad máxima disminuye sobre la arena. Después intenta recortar una curva saltándote un control. La carrera pide regresar al punto pendiente antes de dar la vuelta por válida.

[Carrera.cs](Assets/Scripts/Carrera.cs) controla el coche, las cámaras, el tiempo y las vueltas. [Circuito.cs](Assets/Scripts/Circuito.cs) define el trazado y comprueba la superficie y el paso por los controles.
