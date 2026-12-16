# Taller Mecánico - Avance AP1

## Cómo correrlo
1. Abrir `ProyectoFinalDSW1.sln` en Visual Studio.
2. Herramientas > Administrador de paquetes NuGet > Consola del Administrador de paquetes:
   `Add-Migration Chat`
   (crea la tabla nueva `MensajesChat` y la columna `TokenChat` de las órdenes;
   las órdenes que ya existían reciben su propio token automáticamente)
3. Ejecutar el proyecto con el perfil **https** (F5). Requiere el SDK de **.NET 7**.
   Al iniciar, el sistema aplica las migraciones, crea los procedimientos de `Data/Sp` y los usuarios iniciales.

## Usuarios iniciales (cambiar la contraseña al entrar)
| Rol | Correo | Contraseña |
|---|---|---|
| Admin | admin@taller.com | Admin#2026 |
| Mecánico | mecanico@taller.com | Mecanico#2026 |

## Chat cliente - mecánico (con fotos y videos)
- En **Órdenes > Detalle** aparece el *Enlace de chat para el cliente* (botones Copiar y WhatsApp) y el chat.
- El cliente **no necesita cuenta**: entra con ese enlace (`/Chat/Cliente/{token}`), ve el estado de su orden y chatea.
- Fotos (JPG, PNG, GIF, WEBP, máx. 10 MB) y videos (MP4, WEBM, MOV, máx. 50 MB).
  Se guardan en `App_Data/chat` (fuera de `wwwroot`) y solo se entregan a quien tiene permiso sobre esa orden.
- El chat se actualiza solo (consulta cada 3 segundos). Al entregar el vehículo el chat queda de solo lectura.


## Chat general administrador - cliente (estilo WhatsApp)
Además del chat por orden, ahora hay una conversación directa por cliente, sin depender de una orden.
- **Administrador:** menú **Mensajes** (o el botón **Chat** en Operación > Clientes). A la izquierda la lista de clientes con
  el último mensaje y el contador de **no leídos**; a la derecha la conversación.
- **Cliente:** no necesita cuenta. En la cabecera del chat el administrador ve el **enlace del cliente**
  (`/Mensajes/Cliente/{token}`) con botón Copiar. Con ese enlace el cliente escribe y recibe respuestas.
- **Tu WhatsApp (917834039):** se creó el cliente de prueba **Ana Castañeda** con ese teléfono (el DNI `00000000` es de relleno,
  edítalo en Clientes). El botón **WhatsApp** de la cabecera abre `https://wa.me/51917834039` con el enlace de su chat ya escrito.
  Opcional: si completas `WhatsApp:Token` y `WhatsApp:PhoneNumberId` en `appsettings.json` (API de WhatsApp Cloud de Meta),
  cada mensaje del administrador también llega al WhatsApp del cliente. Meta solo entrega texto libre dentro de las 24 h
  siguientes a que esa persona escribió al número de la empresa; fuera de eso hace falta una plantilla aprobada.

### Para probarlo
1. Corre `Add-Migration Chat` (una sola vez; incluye también `MensajesDirectos` y `Clientes.TokenChat`)
   y ejecuta con el perfil **https**.
2. Entra como `admin@taller.com` y abre **Mensajes** > Ana Castañeda. Copia su enlace y ábrelo en otra ventana (incógnito).
3. Escribe desde los dos lados.

