using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoFinalDSW1.Data;
using ProyectoFinalDSW1.Models;
using ProyectoFinalDSW1.Services;

namespace ProyectoFinalDSW1.Controllers
{
    // Chat entre el taller (Admin / Mecánico) y el cliente, uno por orden de trabajo.
    //
    // Hay dos "puertas" que usan la misma lógica:
    //   - Taller:  acciones Mensajes / Enviar / Archivo. Exigen sesión y que la orden sea suya (o ser Admin).
    //   - Cliente: acciones Cliente / MensajesCliente / EnviarCliente / ArchivoCliente. Son [AllowAnonymous]
    //              porque el cliente no tiene cuenta: se identifica con el token secreto de su orden.
    //
    // El chat se actualiza consultando "mensajes nuevos" cada pocos segundos (ver wwwroot/js/chat.js).
    public class ChatController : Controller
    {
        private const int MaxTexto = 1000;

        // Tope de la petición completa: el video más grande (50 MB) más un margen para el formulario
        private const long LimiteSolicitud = 55L * 1024 * 1024;

        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public ChatController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private int IdActual() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // Mismo criterio que OrdenesController: el Admin ve todo; el mecánico solo sus órdenes
        private bool PuedeOperar(OrdenTrabajo orden) => User.IsInRole("Admin") || orden.MecanicoId == IdActual();

        // =====================================================================
        //  PUERTA DEL TALLER (requiere sesión iniciada)
        // =====================================================================

        // GET: Chat/Mensajes?ordenId=5&despues=20  -> mensajes con Id mayor a "despues"
        [HttpGet]
        public async Task<IActionResult> Mensajes(int ordenId, int despues = 0)
        {
            var orden = await _db.OrdenesTrabajo.AsNoTracking().FirstOrDefaultAsync(o => o.Id == ordenId);
            if (orden == null) return NotFound();
            if (!PuedeOperar(orden)) return Forbid();

            return await ListarMensajes(orden.Id, despues, id => Url.Action(nameof(Archivo), "Chat", new { ordenId, id }));
        }

        // POST: Chat/Enviar  (multipart: ordenId, texto, archivo)
        [HttpPost]
        [RequestSizeLimit(LimiteSolicitud)]
        [RequestFormLimits(MultipartBodyLengthLimit = LimiteSolicitud)]
        public async Task<IActionResult> Enviar(int ordenId, string? texto, IFormFile? archivo)
        {
            var orden = await _db.OrdenesTrabajo.FirstOrDefaultAsync(o => o.Id == ordenId);
            if (orden == null) return NotFound();
            if (!PuedeOperar(orden)) return Forbid();

            var nombre = User.Identity?.Name ?? "Taller";
            var resultado = await GuardarMensaje(orden, EmisorChat.Taller, nombre, texto, archivo);
            if (resultado.Error != null) return BadRequest(new { error = resultado.Error });

            return Ok(new { ok = true });
        }

        // GET: Chat/Archivo?ordenId=5&id=12  -> foto o video de un mensaje (solo personal autorizado)
        [HttpGet]
        [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client)]
        public async Task<IActionResult> Archivo(int ordenId, int id)
        {
            var orden = await _db.OrdenesTrabajo.AsNoTracking().FirstOrDefaultAsync(o => o.Id == ordenId);
            if (orden == null) return NotFound();
            if (!PuedeOperar(orden)) return Forbid();

            return await ServirArchivo(orden.Id, id);
        }

        // =====================================================================
        //  PUERTA DEL CLIENTE (sin cuenta: se entra con el token del enlace)
        // =====================================================================

        // GET: Chat/Cliente/{token}  -> la página de chat del cliente
        [AllowAnonymous]
        [HttpGet("Chat/Cliente/{token:guid}")]
        public async Task<IActionResult> Cliente(Guid token)
        {
            var orden = await OrdenPorToken(token);
            if (orden == null) return NotFound();

            ViewBag.Token = token;
            return View("Cliente", orden);
        }

        // GET: Chat/MensajesCliente?token=...&despues=20
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> MensajesCliente(Guid token, int despues = 0)
        {
            var orden = await OrdenPorToken(token);
            if (orden == null) return NotFound();

            return await ListarMensajes(orden.Id, despues, id => Url.Action(nameof(ArchivoCliente), "Chat", new { token, id }));
        }

        // POST: Chat/EnviarCliente  (multipart: token, texto, archivo)
        [AllowAnonymous]
        [HttpPost]
        [RequestSizeLimit(LimiteSolicitud)]
        [RequestFormLimits(MultipartBodyLengthLimit = LimiteSolicitud)]
        public async Task<IActionResult> EnviarCliente(Guid token, string? texto, IFormFile? archivo)
        {
            // Se necesita el rastreo de cambios para insertar el mensaje, por eso no se usa OrdenPorToken aquí
            var orden = await _db.OrdenesTrabajo
                .Include(o => o.Vehiculo).ThenInclude(v => v!.Cliente)
                .FirstOrDefaultAsync(o => o.TokenChat == token && token != Guid.Empty);
            if (orden == null) return NotFound();

            var nombre = orden.Vehiculo?.Cliente?.Nombre ?? "Cliente";
            var resultado = await GuardarMensaje(orden, EmisorChat.Cliente, nombre, texto, archivo);
            if (resultado.Error != null) return BadRequest(new { error = resultado.Error });

            return Ok(new { ok = true });
        }

        // GET: Chat/ArchivoCliente?token=...&id=12
        [AllowAnonymous]
        [HttpGet]
        [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client)]
        public async Task<IActionResult> ArchivoCliente(Guid token, int id)
        {
            var ordenId = await _db.OrdenesTrabajo
                .Where(o => o.TokenChat == token && token != Guid.Empty)
                .Select(o => (int?)o.Id)
                .FirstOrDefaultAsync();
            if (ordenId == null) return NotFound();

            return await ServirArchivo(ordenId.Value, id);
        }

        // =====================================================================
        //  LÓGICA COMPARTIDA
        // =====================================================================

        private Task<OrdenTrabajo?> OrdenPorToken(Guid token)
        {
            // Guid.Empty nunca es un token válido
            if (token == Guid.Empty) return Task.FromResult<OrdenTrabajo?>(null);

            return _db.OrdenesTrabajo
                .AsNoTracking()
                .Include(o => o.Vehiculo).ThenInclude(v => v!.Cliente)
                .Include(o => o.Mecanico)
                .FirstOrDefaultAsync(o => o.TokenChat == token);
        }

        // Devuelve los mensajes de la orden con Id > "despues".
        // Primera carga (despues = 0): los últimos 100. Después: solo los nuevos, en orden.
        private async Task<IActionResult> ListarMensajes(int ordenId, int despues, Func<int, string?> urlArchivo)
        {
            var consulta = _db.MensajesChat
                .AsNoTracking()
                .Where(m => m.OrdenTrabajoId == ordenId && m.Id > despues);

            List<MensajeChat> lista;
            if (despues == 0)
            {
                lista = await consulta.OrderByDescending(m => m.Id).Take(100).ToListAsync();
                lista.Reverse();
            }
            else
            {
                lista = await consulta.OrderBy(m => m.Id).Take(100).ToListAsync();
            }

            var mensajes = lista.Select(m => new
            {
                id = m.Id,
                emisor = m.Emisor == EmisorChat.Cliente ? "cliente" : "taller",
                nombre = m.NombreEmisor,
                texto = m.Texto,
                tipo = m.TipoArchivo == TipoArchivoChat.Imagen ? "imagen"
                     : m.TipoArchivo == TipoArchivoChat.Video ? "video" : "",
                archivo = m.ArchivoGuardado != null ? urlArchivo(m.Id) : null,
                nombreArchivo = m.ArchivoOriginal,
                fecha = m.Fecha.ToString("dd/MM/yyyy HH:mm")
            });

            return Json(new { mensajes });
        }

        // Valida y guarda un mensaje (con su foto o video si trae). Devuelve el mensaje o un texto de error.
        private async Task<(MensajeChat? Mensaje, string? Error)> GuardarMensaje(
            OrdenTrabajo orden, EmisorChat emisor, string nombre, string? texto, IFormFile? archivo)
        {
            texto = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
            var traeArchivo = archivo != null && archivo.Length > 0;

            if (orden.Estado == EstadoOrden.Entregado)
                return (null, "La orden ya fue entregada: el chat está cerrado.");
            if (texto == null && !traeArchivo)
                return (null, "Escribe un mensaje o adjunta una foto o video.");
            if (texto != null && texto.Length > MaxTexto)
                return (null, $"El mensaje no puede superar los {MaxTexto} caracteres.");

            var mensaje = new MensajeChat
            {
                OrdenTrabajoId = orden.Id,
                Emisor = emisor,
                NombreEmisor = nombre.Length > 80 ? nombre[..80] : nombre,
                Texto = texto,
                Fecha = DateTime.Now
            };

            string? rutaFisica = null;
            if (traeArchivo)
            {
                var validacion = await ArchivosChat.ValidarAsync(archivo!);
                if (!validacion.Ok) return (null, validacion.Error);

                // El archivo se guarda con un nombre aleatorio: así nunca se usa el nombre que mandó el usuario
                var carpeta = ArchivosChat.Carpeta(_env);
                Directory.CreateDirectory(carpeta);
                var nombreGuardado = $"{Guid.NewGuid():N}{validacion.Extension}";
                rutaFisica = Path.Combine(carpeta, nombreGuardado);

                await using (var destino = new FileStream(rutaFisica, FileMode.CreateNew))
                {
                    await archivo!.CopyToAsync(destino);
                }

                var original = Path.GetFileName(archivo.FileName ?? string.Empty);
                mensaje.TipoArchivo = validacion.Tipo;
                mensaje.ArchivoGuardado = nombreGuardado;
                mensaje.ArchivoOriginal = original.Length > 150 ? original[..150] : original;
            }

            try
            {
                _db.MensajesChat.Add(mensaje);
                await _db.SaveChangesAsync();
            }
            catch
            {
                // Si no se pudo guardar el mensaje, no se deja el archivo huérfano en disco
                if (rutaFisica != null && System.IO.File.Exists(rutaFisica)) System.IO.File.Delete(rutaFisica);
                throw;
            }

            return (mensaje, null);
        }

        // Entrega el archivo con soporte de "Range" para que los videos se puedan adelantar/retroceder
        private async Task<IActionResult> ServirArchivo(int ordenId, int mensajeId)
        {
            var mensaje = await _db.MensajesChat
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == mensajeId && m.OrdenTrabajoId == ordenId);
            if (mensaje?.ArchivoGuardado == null) return NotFound();

            var ruta = Path.Combine(ArchivosChat.Carpeta(_env), mensaje.ArchivoGuardado);
            if (!System.IO.File.Exists(ruta)) return NotFound();

            var mime = ArchivosChat.MimeDe(mensaje.ArchivoGuardado) ?? "application/octet-stream";
            return PhysicalFile(ruta, mime, enableRangeProcessing: true);
        }

    }
}
