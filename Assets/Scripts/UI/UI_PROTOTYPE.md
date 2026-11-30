# Prototipo de interfaces Quinto Sol

1. Cambia a la rama `feature/main-menu` y abre el proyecto en Unity 6000.6.4f1.
2. Crea una escena vacía de prueba (no reemplaces SampleScene).
3. Crea un GameObject vacío llamado UIManager y añade el componente QuintoSolUI. No añadas MainMenuController al mismo objeto.
4. Pulsa Play. El Canvas y las nueve pantallas se generan en ejecución.

## Teclado
- W/S o flechas: seleccionar; Enter: confirmar.
- ESC: pausa o regresar; TAB desde HUD: inventario.
- F6 desde HUD: simular combate; F7: simular muerte.
- Desde inventario se accede a equipo y libreta.
- Guardar demo desde pausa permite probar Continuar y Cargar durante la misma sesión. No hay guardado persistente; en dificultad alta no se permite guardar.

## Alcance
Prototipo independiente con datos de prueba, colores aproximados del GDD y fuente integrada de Unity provisional. No incluye arte definitivo, mapa, movimiento, enemigos reales, XP, saqueo, guardado mediante objetos del escenario, ni conexión con escenas narrativas. El combate simula un enemigo y acciones básicas. No se ha compilado ni ejecutado en Unity desde ChatGPT. Los valores de combate son provisionales.

## Integración futura
Conectar BeginCombat y SetHealth con los sistemas de juego; sustituir los datos internos por modelos persistentes y la fuente por Typewriter_Condensed cuando esté disponible. Reemplazar los paneles provisionales por los diseños del GDD. El HUD no bloquea la vista del escenario, pero el prototipo no controla el movimiento ni pausa sistemas externos.
