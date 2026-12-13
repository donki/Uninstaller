# Changelog

Todas las versiones siguen el esquema de fecha `AAAA.MM.DD.NN` (constitucion 11).

## 2026.12.13.00 — Android: código más pequeño (R8) y móviles de 32 bits

`versionCode`: 2026121300 · solo Android

- **Código DEX reducido con R8** (aviso de Google Play del 2026-12-10: toda app con más de 10 MB de
  DEX sin optimizar tiene que optimizarlo antes del 15-2-2027). `AndroidLinkTool=r8` en Release, con
  las reglas propias en `Platforms/Android/proguard.cfg`. El DEX pasa de 15,6 MB a 8,2 MB, por debajo
  del límite de 10 MB. Probada entera en un móvil real con Android 16 (lista, ordenar, buscar, apps
  del sistema, desinstalar hasta el diálogo de Android, Ajustes, cambio de idioma y Acerca de): sin
  cierres.
- **Móviles de 32 bits**: el paquete lleva también `armeabi-v7a`. Con .NET 10 solo iban arm64 y x64,
  y en un Android de 32 bits Play dejaba pulsar «Instalar» pero la descarga fallaba.
- Incluye los arreglos de Windows de la 2026.12.06.00, que no llegó a subirse a Play.

## 2026.12.06.00 — Windows: la aplicación ya no se cierra al desinstalar

`versionCode`: 2026120600 · Windows `2026.12.6.0` (MSIX `2026.12.600.0`)

- **Corregido (Windows): la aplicación se cerraba de golpe al desinstalar un programa** (tasa de
  cierres del 20 % en la Store el último mes: 22 cierres en 10 equipos, todos
  `STOWED_EXCEPTION_8000ffff_Microsoft.UI.Xaml.dll!CXcpDispatcher::CheckReentrancy`). La pila de
  Partner Center lo dice: el desinstalador se arrancaba (`Process.Start`, ShellExecuteEx) en el
  hilo de la interfaz; como casi todos piden permisos de administrador, Windows se queda esperando
  al control de cuentas con un bucle de mensajes propio (`AicLaunchAdminProcess`), y ese bucle le
  pasaba a WinUI la tecla que se soltaba (la Intro con la que se había confirmado) mientras WinUI
  aún estaba dentro del evento anterior: WinUI lo trata como una reentrada y cierra el proceso.
  Ahora el desinstalador, el script de «arreglar permisos» (que también pide elevación) y el
  Explorador se arrancan en un hilo aparte y la interfaz no espera.
- **Corregido (Windows): un error dentro de algo encolado al hilo de la interfaz cerraba la
  aplicación de golpe** (código 0xc000027b, sin aviso y sin registro). Lo que se encola con
  `Dispatcher.Dispatch`, los temporizadores o la cola de WinUI no pasa por el gestor global de
  excepciones (General §6.12): WinUI cierra el proceso antes. Ahora el gestor común
  (`Mobile/Shared/CrashGuard.cs`) envuelve todos los despachos de MAUI, y los sitios de la app que
  encolan directamente en WinUI (acciones de los menús, menú de la bandeja, arranque en la bandeja,
  avisos) van envueltos a mano: el error se registra, se avisa y la aplicación sigue.
- Pruebas: 398 (8 nuevas en `Uninstaller.WindowsTests` sobre la cola de WinUI de verdad: errores en
  `Dispatch`, `DispatchDelayed`, un temporizador, `TryEnqueue` y `MainThread`, el registro sin
  mensajes, y que lo que pide elevación se arranca en otro hilo STA sin parar la interfaz). Comprobado también en la app: con errores
  forzados en el arranque se registran y la ventana sigue abierta.

### English
- Fixed (Windows): the app closed when uninstalling a program that asks for administrator rights
  (the UAC wait ran a message loop on the UI thread and WinUI aborted on re-entrancy).
- Fixed (Windows): an error inside work queued to the UI thread closed the app instantly. It is now
  logged and reported, and the app keeps running.

## 2026.11.25.00 — Carpetas sin permiso a la vista y pruebas de toda la app

`versionCode`: 2026112500 · Windows `2026.11.25.0` (MSIX `2026.11.2500.0`)

- **Corregido: en el espacio en disco, una carpeta sin permiso salía vacía** (0 bytes, como si no
  tuviera nada) en vez de marcada como inaccesible. Así nunca saltaba el aviso de pedir permiso
  antes de borrarla. El escáner listaba cada carpeta con «ignorar lo inaccesible», que se tragaba el
  error. Lo encontró una prueba nueva.
- **Corregido: los títulos de las secciones del menú lateral no se traducían** (se quedaban en
  español con la aplicación en inglés). Se buscaba la ruta en el `FlyoutItem`, y la tiene el
  `ShellContent` de dentro. También lo encontró una prueba.
- **Pruebas de toda la app** (General §8.6): **390 pruebas** (antes 287) y cobertura de toda la app
  del **90,3 %**, contando solo código ejecutable (la medida de la constitución desde el 2026-11-25;
  con la de antes eran 47,5 %).
  - El proyecto de pruebas compila con MAUI los XAML de las páginas, el Shell y la App, y las pruebas
    pulsan sus controles y contestan sus diálogos.
  - Banco nuevo `Uninstaller.WindowsTests` para el código de Windows sobre el sistema de verdad:
    papelera, iconos, «Abrir con», menú del Explorador, inventario, «Arrancar con Windows», barra de
    tareas, bandeja y menús.
  - La cifra la da el script común `Mobile/Shared/cobertura-app.py`.
- Sin cambio visible:
  - La lógica de Android (qué paquetes salen, fechas, tamaños, la espera del diálogo de desinstalar)
    y los menús del botón derecho del espacio en disco salen de la plataforma y de la página a
    clases propias (`AndroidPackages`, `PortableShellActions`, `DiskMenus`).
  - El código de Windows lleva costuras finas (arranque de procesos, carpeta de iconos, clave `Run`,
    claves `Uninstall`) para probarlo sin abrir el Explorador ni el control de cuentas.
  - Las páginas preguntan si están en Windows con `OperatingSystem.IsWindows()`.

### English
- Fixed: in disk usage, a folder you have no permission to list showed as empty instead of
  inaccessible. Fixed: the side menu section titles stayed in Spanish.
- 390 automated tests; 90.3 % of the app's executable code covered.

## 2026.10.29.02 — Espacio en disco: botón derecho, ramas y filas planas

`versionCode`: 2026102902 · Windows `2026.10.29.2` (MSIX `2026.10.2902.0`)

- **Menú del botón derecho** (con el aspecto común de las apps sOC, General §6.14). En una carpeta
  del árbol: **Actualizar esta rama** (vuelve a escanear solo esa carpeta y lo que cuelga de ella,
  por la cola, y corrige los tamaños de las de encima), Ver en el Explorador, **Más opciones de
  Windows…** (el menú completo del Explorador: VS Code, Notepad++, 7-Zip, Enviar a…), Copiar ruta
  y **Borrar**. En un fichero (más grandes, duplicados): Abrir, **Abrir con ▸** (los programas que
  Windows tiene asignados a ese tipo, con su icono, y «Elegir otra aplicación…»), Ver en el
  Explorador, Más opciones de Windows…, Copiar ruta y Borrar.
- **Al borrar solo se actualizan las ramas donde estaba lo borrado**: salen sus filas y se repintan
  las carpetas de encima (y sus hijas a la vista, cuyo porcentaje cambia). El resto del árbol no se
  toca: no se rehace la lista, no se pliega nada y no se pierde la posición. De los más grandes y
  de los duplicados solo se quita lo borrado; borrar un duplicado ya no saca de esa vista.
- **Al desplegar una rama, la lista se queda donde estaba** (volvía arriba).
- **Las filas de las listas son rectángulos seguidos con una línea fina**, en vez de tarjetas
  sueltas con las esquinas redondeadas (también la lista de programas, en Windows).
- La cola enseña un icono fijo en la orden en marcha en lugar de la rueda animada de WinUI.

### English
- Right-click menu: refresh just that branch, show in Explorer, the full Windows context menu,
  Open with (assigned apps), copy path and delete. Deleting only refreshes the affected branches;
  expanding keeps the scroll position; flat list rows instead of rounded cards.

## 2026.10.29.01 — Windows: la versión correcta en «Acerca de»

`versionCode`: 2026102901 · Windows `2026.10.29.1` (MSIX `2026.10.2901.0`)

- **En Windows, «Acerca de» y el menú enseñan la versión de verdad** (2026.10.29.01). Leían la
  versión del ejecutable, que estaba fija a mano en el csproj (2026.9.30.0) y no se subía con cada
  versión. Ahora `AssemblyVersion`, `FileVersion` e `InformationalVersion` salen de
  `ApplicationDisplayVersion`, y la aplicación enseña ese mismo texto también desde el MSIX (que
  si no daría 2026.10.2901.0).

### English
- On Windows, About and the menu show the real version; it was stuck at 2026.9.30.0.

## 2026.10.29.00 — Espacio en disco: borrar en segundo plano, sin cuelgues

`versionCode`: 2026102900 · Windows `2026.10.29.0` (MSIX `2026.10.2900.0`)

- **Borrar ya no bloquea la pantalla: las órdenes se encolan y se hacen en segundo plano.** Abajo
  aparece la cola con cada orden (papelera, borrar definitivamente, cambiar permisos, exportar a
  CSV), su progreso y un botón para pararla; mientras tanto se puede seguir escaneando, mirando
  otras vistas y mandando más cosas a borrar. Las que fallan se quedan en la lista con el motivo.
- **Al borrar se elige: enviar a la papelera, borrar definitivamente o cancelar.** El borrado
  definitivo va fichero a fichero (con progreso y se puede parar) y no entra en las uniones ni en
  los enlaces simbólicos: los quita sin tocar lo que hay al otro lado.
- **Arreglado el spinner de «Enviando a la papelera» que no se iba nunca**: la ventana de progreso de
  Windows (sin dueño, a veces detrás de la aplicación) ya no se usa; el progreso va en la cola. Y un
  diálogo que se retiraba porque llegaba otro encima dejaba esperando para siempre a quien lo abrió.
- **Arreglados los bloqueos y cierres del espacio en disco**: al acabar un escaneo grande se pedía al
  sistema el nombre y el icono de *todas* las carpetas (cientos de miles) en el hilo de la
  interfaz; ahora solo las que se ven, y el resto al desplegarlas. Borrar mientras se escaneaba
  modificaba el árbol que el escaneo estaba rellenando desde otros hilos; ahora se aplica al
  acabar. Un error al buscar duplicados (o en cualquier botón) cerraba la aplicación; ahora se
  explica.
- **Los botones para desplegar el árbol son más grandes**: zona de 40 × 40 con una flecha, y se
  marcan al pasar el ratón.
- **Al maximizar o salir de pantalla completa, el árbol y las listas ocupan el ancho nuevo** (el
  CollectionView de WinUI a veces se quedaba con el de antes).

### English
- Deleting no longer blocks the screen: orders are queued and run in the background, with progress
  and a stop button, while you keep working. When deleting you choose Recycle Bin, delete
  permanently or cancel. Fixed the never-ending “Moving to the Recycle Bin” spinner, freezes after
  scanning large drives and crashes when deleting during a scan. Bigger tree expand buttons; lists
  resize correctly when the window is maximized.

## 2026.10.16.00 — El menú de la bandeja, como en el resto de apps sOC

`versionCode`: 2026101600 · Windows `2026.10.16.0` (MSIX `2026.10.1600.0`)

- **En Windows, el menú del icono junto al reloj tiene el mismo aspecto que en el resto de
  aplicaciones sOC, con iconos, en tema claro y oscuro.**
- En Windows, el menú de la bandeja tiene el aspecto común de las apps sOC (General §6.14): un menú
  WinUI con tarjeta de esquinas redondeadas, iconos y los colores del tema claro u oscuro, en lugar
  del menú gris del sistema.

### English
- On Windows, the menu of the icon next to the clock looks the same as in the other sOC apps,
  with icons, in light and dark theme.

## 2026.10.01.00 — La lógica de las pantallas, a clases con pruebas

`versionCode`: 2026100100 · Windows `2026.10.1.0` (MSIX `2026.10.100.0`)

- **Cobertura de toda la app: del 28,5 al 50,8 %** (General §8.6; 267 pruebas, antes 168). La lógica
  de las pantallas sale a `ViewModels/`: la lista de aplicaciones (`MainViewModel`: cargar, ordenar,
  buscar, marcar, desinstalar con progreso, atrás), el espacio en disco (`DiskUsageViewModel`:
  unidades, escaneo, árbol, vistas, duplicados, mapa, copiar, papelera con permisos y riesgo,
  exportar a CSV), Ajustes y Acerca de. Las páginas quedan como enlace fino que vuelca el estado en
  los controles. Lo que depende del sistema va detrás de interfaces con su doble en las pruebas:
  diálogos (`IDialogService`), versión/navegador/correo (`IAppEnvironment`), bandeja y arranque con
  Windows (`IDesktopIntegration`). La lectura de las claves `Uninstall` del registro sale a
  `Services/UninstallRegistry.cs` y la comprobación de versión recibe el cliente HTTP. El usuario
  no ve ningún cambio.
- **Medida corregida**: el `coverlet.runsettings` excluía `CompilerGeneratedAttribute`, que deja
  fuera los cuerpos de los métodos `async` y de las lambdas. Con la medida vieja la versión anterior
  daba 28,0 %; con la corregida, 28,5 %.

### English
- Screen logic moved into testable view-models; registry reading, dialogs and system services
  behind testable classes and interfaces. No visible change. 267 tests; whole-app coverage 50.8 %
  (was 28.5 %).

## 2026.09.30.00 — El mapa de espacio ya no agranda las subcarpetas

`versionCode`: 2026093000 · Windows `2026.9.30.0` (MSIX `2026.9.3000.0`)

- **Mapa de espacio (Windows)**: en una carpeta con ficheros sueltos además de subcarpetas, las
  subcarpetas se estiraban hasta llenar todo el rectángulo y parecían más grandes de lo que son
  (con la mitad del peso en ficheros sueltos, salían al doble). Ahora cada una ocupa lo que le toca
  y lo suelto queda como hueco.
- **Ficheros más grandes**: si todos pesaban 0 bytes, la barra de cada fila recibía 0/0 y no se
  sabía pintar. Ahora sale vacía.
- **Papelera**: el nombre original de una ficha antigua (`$I` de la versión 1) se corta en el
  primer nulo; si detrás había relleno sucio, antes se colaba en el nombre.
- **Pruebas automatizadas** (`Uninstaller.Tests`, 168 pruebas). La detección del instalador, la
  papelera, las carpetas protegidas y el orden y búsqueda de la lista salen de las páginas y del
  código de Windows a `Services/` para poder probarlos; se comportan igual.

*English:* the disk map no longer inflates subfolders of a folder that also holds loose files; the
largest-files list no longer breaks when every file is empty. Automated tests added.

## 2026.09.29.00 — Los textos ya no nombran instaladores de otros

`versionCode`: 2026092900 · Windows `2026.9.29.0` (MSIX `2026.9.2900.0`)

- **El aviso de desinstalar desatendido** ya no nombra instaladores concretos (constitución Web §4,
  aplicada también dentro de las apps): «Windows Installer, Inno Setup, NSIS y apps de la Store»
  pasa a «Windows Installer, los instaladores más habituales y apps de la Store». El README, igual.

*English:* the unattended-uninstall notice no longer names specific third-party installers ("Windows
Installer, the most common installers and Store apps").

## 2026.09.28.00 — Un error ya no cierra la aplicación y el botón de atrás hace lo que se espera

`versionCode`: 2026092800 · Windows `2026.9.28.0` (MSIX `2026.9.2800.0`)

- **Un error inesperado ya no cierra la aplicación**, en Android ni en Windows (constitución General
  §6.12): se apunta con su traza en `crash.log`, sale un aviso en tu idioma y la aplicación sigue.
- **Botón de atrás del móvil** (Mobile §7): en Android 16 cerraba la aplicación desde cualquier
  pantalla. Ahora cierra primero el diálogo que haya abierto; con el buscador abierto, lo pliega;
  con aplicaciones marcadas, quita la selección; desde Ajustes o Acerca de vuelve a Inicio, y en
  Inicio la aplicación se oculta sin cerrarse.
- **Con la letra grande** el contador de arriba («188 aplicaciones instaladas · Fecha de
  instalación») se parte en dos líneas en vez de cortar el criterio de orden.

*English:* an unexpected error no longer closes the app on Android or Windows (it is logged and you
get a notice in your language). The back button closes an open dialog or the search, or clears the
selection first, returns to Home from Settings and About, and on Home hides the app without closing
it. With large fonts the counter at the top wraps instead of being cut.

## 2026.09.22.02 — La papelera: se borra definitivamente y con los nombres de verdad

`versionCode`: 2026092202 · Windows `2026.9.22.2`

- **Lo que ya está en la papelera se borra definitivamente.** Mandar a la papelera algo que ya está
  dentro no hace nada, así que ahora se borra de verdad: el botón y el aviso cambian a **«Borrar
  definitivamente»** y dicen que no se podrá recuperar. Si en la misma tanda hay cosas de fuera y de
  dentro, se avisa de cuántas se van sin vuelta atrás. Se borra también la ficha `$I…` que acompaña a
  cada elemento, para no dejar entradas fantasma en la papelera.
- **Nombres de verdad, no los del sistema.** El árbol enseña el nombre con el que el Explorador
  llama a cada carpeta: «Archivos de programa», «Usuarios», **«Papelera de reciclaje»** (con el
  usuario dueño de cada una, en vez del SID). Y dentro de la papelera, cada elemento sale con **el
  nombre que tenía antes de borrarlo** (leído de su ficha `$I…`) en vez de `$RA1B2C3`; también en
  «los más grandes» y en los avisos de borrado.

## 2026.09.22.01 — Espacio en disco: el árbol se ve crecer, iconos del sistema, permisos y aviso de carpetas del sistema

`versionCode`: 2026092201 · Windows `2026.9.22.1`

- **El árbol se llena mientras se escanea**: la raíz aparece nada más empezar y cada medio segundo se
  ven las carpetas descubiertas con lo que llevan acumulado (tamaño, ficheros, subcarpetas); se
  pueden desplegar ya. Al parar el escaneo, lo recorrido se queda a la vista. Al terminar, cada nivel
  queda ordenado por tamaño con los totales exactos.
- **Iconos del sistema**: la carpeta (o el icono propio de la unidad en la raíz) en el árbol y el
  icono de cada tipo de fichero en «los más grandes» y en «duplicados». Se sacan del shell de
  Windows por extensión y se guardan en caché como PNG.
- **Sin permisos para borrar**: si la papelera no se lleva algo (o el escaneo ni pudo entrar), se
  ofrece **hacerse dueño y darse control total sobre la carpeta y todo su contenido** (Windows pide
  permiso de administrador: `takeown` + `icacls`, quitando también las denegaciones explícitas) y se
  vuelve a intentar. Los errores de Windows ya no salen por su cuenta: los trata la aplicación.
- **Aviso de carpetas del sistema**: antes de enviar a la papelera algo que forma parte de Windows,
  un programa instalado (Archivos de programa), ProgramData, el perfil de usuario (o AppData), otro
  perfil, o lo reservado en la raíz de la unidad (papelera, restauración, arranque, memoria virtual),
  se explica el riesgo y hay que elegir «Seguir de todos modos» (el botón principal es Cancelar).

## 2026.09.22.00 — Espacio en disco: marcar varios y enviarlos a la papelera de una vez

`versionCode`: 2026092200 · Windows `2026.9.22.0`

- **Casillas en Espacio en disco**: cada carpeta del árbol, cada fichero de «los más grandes» y cada
  copia de «duplicados» lleva una casilla. Con varias marcadas, la papelera se las lleva **todas en
  una sola operación** (un solo diálogo de progreso de Windows y un solo «deshacer»), tras confirmar
  cuántas son y cuánto ocupan; lo que no se pudo enviar se lista. Si una carpeta marcada cuelga de
  otra también marcada, va solo la de arriba. Copiar ruta copia todas las marcadas (una por línea).
  Sin nada marcado, los botones actúan sobre la fila elegida, como hasta ahora.

## 2026.09.21.00 — Arreglo: enviar a la papelera cerraba la aplicación

`versionCode`: 2026092100 · Windows `2026.9.21.0`

- **Espacio en disco › Enviar a la papelera** hacía saltar la aplicación al aceptar. La estructura
  que se pasa a `SHFileOperation` iba empaquetada (`Pack = 1`), que solo es correcto en 32 bits: en
  x64 shell32 leía los punteros desplazados. Además, la llamada se hacía desde un hilo del pool
  (MTA) y el shell quiere STA. Ahora va sin empaquetar y en un hilo STA propio.
## 2026.09.19.07 — Pantalla de Ajustes: idioma, bandeja y arranque con Windows

`versionCode`: 2026091907 · Windows `2026.9.19.7`

- **Ajustes** nuevo en el menú, en todas las plataformas. El idioma se cambia aquí (antes estaba
  en «Acerca de»).
- En Windows, dos interruptores: **quedarse en el área de notificación al minimizar** (se puede
  apagar para que minimice como siempre) y **arrancar con Windows** (entrada en `HKCU\…\Run`
  con `--tray`: arranca escondida en la bandeja).

## 2026.09.19.06 — Se puede anclar a la barra de tareas

`versionCode`: 2026091906 · Windows `2026.9.19.6`

- **Anclar a la barra de tareas** no funcionaba: la ventana es del exe interno (en la carpeta
  versionada de `%LOCALAPPDATA%`) y Windows intentaba anclar ese. Ahora la ventana lleva su
  identidad (AppUserModelID) y el comando de relanzamiento apunta al lanzador `sOCUninstaller.exe`,
  que es lo que se ancla y lo que sigue valiendo tras actualizar.

## 2026.09.19.05 — Espacio en disco: una fila de botones y progreso en las operaciones

`versionCode`: 2026091905 · Windows `2026.9.19.5`

- Los botones de Espacio en disco van en **una sola fila a todo el ancho** (vistas y acciones), y
  el botón que abre la utilidad desde la lista lleva fondo: es otra herramienta, no un filtro más.
- **Progreso a la vista** al enviar a la papelera y al exportar: la operación va en segundo plano
  con un aviso en pantalla, y al borrar Windows enseña además su propio diálogo de progreso.

## 2026.09.19.04 — Espacio en disco: mapa de rectángulos

`versionCode`: 2026091904 · Windows `2026.9.19.4`

- **Mapa de rectángulos** (treemap) en Espacio en disco: cada carpeta es un rectángulo proporcional
  a su tamaño, con sus subcarpetas dentro (reparto «squarified», que las deja lo más cuadradas
  posible). Un toque elige la carpeta (y valen los botones de Explorador, copiar ruta y papelera),
  dos toques entran en ella y la flecha sube un nivel. `--map` junto a `--disk` abre directamente
  el mapa.

## 2026.09.19.03 — Espacio en disco (estilo TreeSize), en Windows

`versionCode`: 2026091903 · Windows `2026.9.19.3`

- **Espacio en disco**: botón nuevo en la cabecera (y entrada en el menú), solo en Windows. Se
  escanea una unidad, una carpeta o una ruta de red (`\\servidor\recurso`) y se ve el **árbol de
  carpetas** con lo que ocupa cada una (tamaño, porcentaje del padre, ficheros, carpetas, última
  modificación), desplegable por fila; los **ficheros más grandes**; el reparto **por tipo de
  fichero** y **por antigüedad**; y los **ficheros duplicados** (mismo tamaño y mismo hash: primero
  los primeros 64 KB y después el fichero entero), con lo que se recuperaría dejando una copia.
- Sobre lo elegido: **ver en el Explorador**, **copiar la ruta** y **enviar a la papelera** (con
  deshacer; el árbol se actualiza sin volver a escanear). **Exportar** la vista a CSV en Documentos.
- Escaneo en paralelo y cancelable, con progreso; los enlaces simbólicos y puntos de unión no se
  siguen; las carpetas sin permiso se marcan y se sigue. `sOCUninstaller.exe --disk [ruta]` abre la
  utilidad directamente (y escanea la ruta si se da).

## 2026.09.19.02 — Progreso al desinstalar

`versionCode`: 2026091902 · Windows `2026.9.19.2`

- Mientras se desinstala, atendido o desatendido, se ve el progreso: cuál va (n de N), su nombre y
  la barra. Antes, entre un desinstalador y el siguiente la pantalla se quedaba muda.

## 2026.09.19.01 — Windows: lo que ocupa cada aplicación

`versionCode`: 2026091901 · Windows `2026.9.19.1`

- En Windows, el tamaño sale también para las apps de la Microsoft Store y para los programas que
  no lo declaran en el registro: se mide lo que ocupa su carpeta de instalación (en paralelo, para
  no retrasar la lista). Ordenar por tamaño ya sirve para ver qué se lleva el disco.

## 2026.09.19.00 — Windows: un solo exe, modo desatendido y bandeja

`versionCode`: 2026091900 · Windows `2026.9.19.0`

- **Un solo exe** (`sOCUninstaller.exe`): WinUI no admite el «single file» de .NET (falla al
  activar Microsoft.UI.Xaml), así que un lanzador pequeño lleva la aplicación dentro comprimida, la
  desempaqueta en `%LOCALAPPDATA%\sOCUninstaller\app\<versión>` la primera vez (o cuando cambia la
  versión) y la arranca desde ahí. Lo genera `tools\publicar-windows.ps1`, junto con el MSIX.
- **Modo desatendido**: al confirmar, si alguno de los marcados lo admite, pregunta si hacerlo
  desatendido (sin preguntas) o con el asistente de cada uno. Sin preguntas van Windows Installer
  (`/qn /norestart`), Inno Setup (`/VERYSILENT`), NSIS (`/S`), los que traen `QuietUninstallString`
  y las apps de la Store; el resto abre su asistente igualmente. Windows puede pedir permiso de
  administrador de todas formas.
- **Al minimizar se va a la bandeja** (icono en el área de notificación): clic para volver, botón
  derecho para Abrir o Salir.

## 2026.09.18.00 — También para Windows

`versionCode`: 2026091800 · Windows `2026.9.18.0`

- **Versión para Windows con el mismo proyecto MAUI** (constitución, anexo A.1): lista los
  programas Win32 del registro (64 bits, 32 bits y por usuario) y las apps de la Microsoft Store,
  con icono, editor, versión, fecha y tamaño estimado; buscador, ordenación y selección múltiple
  como en Android. Desinstalar abre el desinstalador de cada programa uno detrás de otro (o
  `msiexec`), y las apps de la Store se quitan directamente. «Apps del sistema» son los componentes
  de Windows. Se entrega como EXE autocontenido y MSIX.
- El proyecto pasa a .NET 10 (`net10.0-android36.0` y `net10.0-windows10.0.19041.0`).
- La segunda línea de cada fila es el editor en Windows (en Android sigue siendo el paquete).

## 2026.08.28.1

`versionCode`: 202608281

- **Buscador** en la cabecera: filtra por nombre visible y por nombre de paquete, para no tener
  que recorrer un centenar de aplicaciones hasta dar con la que se busca (nota de autor del
  2026-08-25). El contador refleja lo que queda a la vista, y *Seleccionar todo* marca solo lo
  filtrado: marcar de golpe lo que el buscador esconde seria una trampa. El contador de
  seleccionadas sigue siendo el total, porque al desinstalar se desinstalan todas las marcadas.

## 2026.08.01.0

`versionCode`: 202608010

- **Cada fila muestra ya sus propiedades**: fecha de instalación, fecha de la última actualización
  y tamaño (los APK instalados, base y splits). Se leen sin ningún permiso nuevo: el tamaño total
  con datos y caché exigiría `PACKAGE_USAGE_STATS`.
- **Ordenación visible y ampliada**: el criterio activo se muestra junto al contador
  («19 aplicaciones · por Fecha de instalación») y el selector se abre también pulsando ese texto,
  no solo con el botón. Se añade **Tamaño** a los criterios y el activo sale marcado con ✓.
  Antes no se veía que la lista se pudiera ordenar (nota de autor del 2026-08-01).
- Los textos de ordenación estaban fijos en el código en castellano e inglés; ahora salen del
  diccionario de traducciones como el resto (constitución 8).
- `Resources\AppIcon\play_store_icon.png` regenerado desde los SVG actuales, que habían cambiado
  en el rediseño índigo del 28-jul.

## 2026.07.19.0

- Version inicial. App MAUI solo Android (`com.socratic.uninstaller`).
- Listado de aplicaciones instaladas con icono, nombre y paquete, via `PackageManager`.
- Filtro apps de usuario / todas (incluye sistema), persistido en preferencias.
- Seleccion multiple con checkbox y accion "Desinstalar seleccionadas" que lanza el
  intent del sistema por cada app en secuencia (el usuario confirma cada una).
- Refresco de la lista al terminar; manejo de errores con avisos localizados.
- Internacionalizacion es/en por diccionarios (`LocalizationService`).
- Menu hamburguesa (Shell Flyout) con Inicio y Acerca de.
- Pantalla "Acerca de" con las 7 tarjetas de la constitucion (A.9).
- Comprobacion de version al arrancar contra `appcast.json` (constitucion 15).
- Sistema de diseño (Colors.xaml + Styles.xaml, tokens claro/oscuro).
