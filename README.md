# IdlePulse

IdlePulse es una aplicación nativa de bandeja para Windows 11. Tras el tiempo de inactividad configurado, mueve el cursor alrededor de su posición actual. Al mover el mouse, hacer clic, usar la rueda o pulsar una tecla física, vuelve a esperar.

## Uso

1. Ejecutá `IdlePulse.exe`. Aparece un ícono de pulso junto al reloj, posiblemente dentro del menú de íconos ocultos.
2. Hacé doble clic en el ícono o elegí **Abrir configuración** en su menú. También podés volver a ejecutar el mismo archivo para abrir la configuración de la instancia que ya está en marcha. Al minimizar o cerrar la ventana, IdlePulse vuelve a la bandeja.
3. Ajustá los valores y pulsá **Guardar**. **Probar ahora** usa los valores de la ventana durante un máximo de 8 segundos, sin guardarlos.
4. Usá **Pausar**, **Reanudar** o **Salir** desde el menú de la bandeja. Reanudar empieza una espera nueva.

Para abrir la configuración directamente, ejecutá `.\IdlePulse.exe --settings` desde PowerShell en la carpeta del ejecutable.

| Control | Rango y comportamiento |
| --- | --- |
| Inactividad | Entre 2 y 3600 segundos. El valor predeterminado es 120 segundos. Para intervenir antes de que se apague la pantalla, elegí un tiempo menor que el de apagado de Windows. |
| Aleatoriedad | De 0 a 100 %. En 0 %, alterna horizontalmente entre desplazamientos de hasta 2 px. Los valores intermedios generan curvas suaves. En 100 %, cambia de dirección con pausas breves variables. |
| Amplitud máxima | Entre 1 y 120 px alrededor del punto de partida. La aleatoriedad determina cuánto de esa amplitud se usa. |
| Intervalo | Entre 50 y 250 ms en pasos de 25 ms. Con el desplazamiento suave, indica el tiempo previsto de cada recorrido. Los recorridos largos pueden tardar más para mantener el paso corto. |
| Desplazamiento suave | Activo por defecto. El cursor recorre posiciones intermedias. Si lo desactivás, va directamente al siguiente destino en cada intervalo. |

## Permisos y configuración

- El manifiesto declara `asInvoker` y `uiAccess="false"`. IdlePulse se ejecuta como usuario estándar.
- **Guardar** escribe `IdlePulse.json` al lado del ejecutable. Si esa carpeta es de solo lectura o pertenece a Windows o Program Files, usa silenciosamente `%APPDATA%\IdlePulse\<id-de-la-carpeta>\IdlePulse.json`. Si hay dos copias válidas de los ajustes, al iniciar usa la última guardada.
- Windows aplica UIPI a `SendInput`. Una instancia normal no puede inyectar entrada en una ventana con mayor nivel de integridad. Si Windows rechaza el movimiento, IdlePulse se pausa. Desde una ventana normal, elegí **Reanudar**. En el escritorio seguro de UAC los hooks de la sesión normal tampoco actúan.
- La aplicación depende de que Windows acepte la entrada simulada y la cuente para la inactividad de pantalla. El tiempo de apagado y las políticas de energía se administran desde Windows.

## Implementación

| Ruta | Contenido |
| --- | --- |
| `src/IdlePulse/IdlePulse.csproj` | Proyecto WinForms con .NET 8 e ícono incrustado. |
| `src/IdlePulse/app.manifest` | Nivel de ejecución y compatibilidad con Windows. |
| `Program.cs`, `TrayContext.cs`, `SettingsForm.cs` | Inicio de una sola instancia por sesión, bandeja y configuración. |
| `NativeInput.cs`, `InputMonitor.cs` | Interoperabilidad con Win32, reloj de inactividad y hooks. |
| `MovementController.cs`, `CursorMotion.cs` | Estados, intervalo de movimiento y trayectorias. |
| `AppSettings.cs`, `SettingsStore.cs` | Validación y persistencia de los ajustes. |

`GetLastInputInfo` mide la inactividad de la sesión. `WH_MOUSE_LL` y `WH_KEYBOARD_LL` detectan la entrada física incluso durante el movimiento. Cada llamada a `SendInput` marca su evento con `dwExtraInfo`. Los callbacks descartan esa marca y los flags de inyección como señales de actividad física, de modo que el bucle no reacciona a sus propios movimientos. La primera entrada física detiene el movimiento antes del siguiente envío. Al salir se liberan los hooks y se retira el ícono.

Referencias de Microsoft para [GetLastInputInfo](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getlastinputinfo), [SendInput y UIPI](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-sendinput) y [hooks de mouse de bajo nivel](https://learn.microsoft.com/windows/win32/winmsg/lowlevelmouseproc).

## Compilar el ejecutable portátil

Desde la raíz del repo, con el SDK de .NET 8 instalado:

```powershell
dotnet publish src/IdlePulse/IdlePulse.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/win-x64
```

El resultado es `artifacts/win-x64/IdlePulse.exe`. Se puede copiar y abrir como un solo archivo, sin instalador ni una instalación previa de .NET. Al iniciar, el runtime extrae sus bibliotecas nativas en el directorio temporal del usuario. [Documentación de publicación en archivo único](https://learn.microsoft.com/dotnet/core/deploying/single-file/overview).
