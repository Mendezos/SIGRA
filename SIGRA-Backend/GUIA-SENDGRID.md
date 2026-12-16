# Guía: hacer que SendGrid funcione en SIGRA

Con esto SIGRA puede enviar correos reales: recuperación de contraseña, aviso de contraseña cambiada por administración, comprobantes y encuestas.

## 1. Crear la cuenta de SendGrid
1. Entre a https://sendgrid.com y cree una cuenta (el plan gratis alcanza para pruebas).
2. Confirme el correo y complete el formulario inicial que le pide.

## 2. Verificar el remitente (sin esto no sale ningún correo)
El remitente es la dirección que aparece como "De:". Importante: **no use un correo gratuito (hotmail, outlook, gmail, yahoo) como remitente**. Microsoft, Google y Yahoo rechazan o mandan a spam los correos que salen de SendGrid con esas direcciones, y SendGrid mismo lo desaconseja. Los correos de prueba pueden llegar a un hotmail sin problema como *destinatario*; el problema es usarlo como *remitente*.

Opción recomendada (la correcta para producción): **autenticar un dominio propio** (por ejemplo `radifaxcr.com`).
1. Menú **Settings → Sender Authentication → Authenticate Your Domain**.
2. SendGrid le da unos registros DNS (CNAME). Quien administre el DNS del dominio los agrega.
3. Cuando SendGrid los valide, cualquier dirección de ese dominio sirve como remitente, por ejemplo `no-responder@radifaxcr.com`.

Opción rápida solo para probar: **Single Sender Verification** con una dirección que usted controle.
1. **Settings → Sender Authentication → Verify a Single Sender → Create New Sender**.
2. Ponga la dirección y, en *From Name*, `SIGRA`. SendGrid envía un correo de confirmación: abra el enlace.
3. Si usa una dirección gratuita, SendGrid muestra una advertencia y los correos pueden no llegar. Úsela solo para ver que la conexión funciona.

La dirección que verifique es la que va en `SendGrid__FromEmail` en el paso 4. Debe ser idéntica.

## 3. Crear la API key
1. Menú **Settings → API Keys → Create API Key**.
2. Nombre: `SIGRA`. Permisos: **Restricted Access** y active solo **Mail Send → Full Access**.
3. Pulse **Create & View** y **copie la llave ahora** (empieza con `SG.`). SendGrid no la vuelve a mostrar.
4. No la pegue en el repositorio ni en el chat: va solo en la configuración del servidor.

## 4. Configurar la API en Azure (App Service)
1. Portal de Azure → su App Service de la API → **Settings → Environment variables → App settings**.
2. Agregue estas (el doble guion bajo reemplaza los `:` del JSON):

| Nombre | Valor |
|---|---|
| `SendGrid__ApiKey` | la llave `SG.…` del paso 3 |
| `SendGrid__FromEmail` | el remitente verificado del paso 2 |
| `SendGrid__FromName` | `SIGRA` |
| `SendGrid__Activado` | `true` |
| `Frontend__BaseUrl` | la dirección pública del frontend (Static Web App), sin `/` al final |

3. Pulse **Apply / Save** y reinicie el App Service (**Overview → Restart**).

`Frontend__BaseUrl` es importante: con ella se arma el enlace del correo de "Olvidé mi contraseña". Si queda en `localhost`, el enlace no sirve.

### Para probar en su computador
Cree `SIGRA-Backend/SIGRA.API/appsettings.Local.json` (no se sube a git) con:

```json
{
  "SendGrid": {
    "Activado": true,
    "ApiKey": "SG.su-llave",
    "FromEmail": "su-remitente-verificado@ejemplo.com",
    "FromName": "SIGRA"
  },
  "Frontend": { "BaseUrl": "http://localhost:5173" }
}
```

## 5. Probar
1. Entre al sitio y pulse **Olvidé mi contraseña**.
2. Escriba el correo de una cuenta temporal que haya creado en Usuarios con un buzón al que tenga acceso (desactívela al terminar la prueba).
3. Revise la bandeja **y la carpeta de spam**. El correo trae el enlace para crear una contraseña nueva.
4. Segunda prueba: entre como administrador o gerente, cambie la contraseña de otra cuenta y revise que llegue el aviso (no incluye la contraseña).

## Si no llega el correo
- **Nada llega y no hay error visible:** el sistema no muestra el fallo al usuario a propósito. Revise en **Auditoría** la acción `RECUPERACION_EMAIL_FALLIDO` o el registro de la API (App Service → Log stream).
- **Error 401/403 de SendGrid:** la llave está mal copiada o no tiene el permiso *Mail Send*.
- **Error 403 "from address does not match a verified Sender":** `FromEmail` no es igual al remitente verificado.
- **No llega o llega a spam:** casi siempre es por un remitente gratuito o sin dominio autenticado (ver paso 2).
- **El enlace del correo abre localhost:** falta `Frontend__BaseUrl`.
- Los correos de prueba `@radifaxcr.com` no existen: no pueden recibir nada. Solo las 3 cuentas de desarrollo reciben correos reales.
