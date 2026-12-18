using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoFinalDSW1.Data;
using ProyectoFinalDSW1.Models;
using ProyectoFinalDSW1.Services;

// La acción "Cliente" de este controlador tapa el nombre del modelo Cliente; el alias evita el choque
using ClienteModelo = ProyectoFinalDSW1.Models.Cliente;

namespace ProyectoFinalDSW1.Controllers
{
    // Chat GENERAL entre el administrador y cada cliente, estilo WhatsApp (una conversación por cliente,
    // no ligada a una orden; el chat por orden sigue en ChatController).
    //
    // Hay dos "puertas" que usan la misma lógica, igual que en ChatController:
    //   - Administrador: Index / Leer / Enviar / Conversaciones. Exigen sesión con rol Admin.
    //   - Cliente: Cliente / LeerCliente / EnviarCliente. Son [AllowAnonymous] porque el cliente no tiene cuenta:
    //              se identifica con el token secreto de SU enlace (Cliente.TokenChat).
    //
    // La pantalla se actualiza consultando "mensajes nuevos" cada pocos segundos (ver wwwroot/js/mensajes.js).
    [Authorize(Roles = "Admin")]
    public class MensajesController : Controller
    {
        private const int MaxTexto = 1000;

        private readonly AppDbContext _db;
        private readonly WhatsAppService _whatsApp;

        public MensajesController(AppDbContext db, WhatsAppService whatsApp)
        {
            _db = db;
            _whatsApp = whatsApp;
        }

        // =====================================================================
        //  PUERTA DEL ADMINISTRADOR
        // =====================================================================

        // GET: Mensajes?clienteId=3
        [HttpGet]
        public async Task<IActionResult> Index(int clienteId = 0)
        {
            var clientes = _db.Clientes.AsNoTracking().Where(c => c.Activo);
            var cliente = clienteId > 0
                ? await clientes.FirstOrDefaultAsync(c => c.Id == clienteId)
                : await clientes.OrderBy(c => c.Nombre).FirstOrDefaultAsync();

            var modelo = new MensajesIndexViewModel
            {
                ClienteId = cliente?.Id ?? 0,
                Titulo = cliente?.Nombre ?? "Sin clientes todavía"
            };

            if (cliente != null)
            {
                modelo.Telefono = cliente.Telefono;
                modelo.EnlaceCliente = EnlaceDe(cliente.TokenChat);
                modelo.EnlaceWhatsApp = WhatsAppService.Enlace(cliente.Telefono,
                    $"Hola {cliente.Nombre}, te escribimos del Taller Mecánico. Chatea con nosotros aquí: {modelo.EnlaceCliente}");
            }

            return View(modelo);
        }

        // GET: Mensajes/Leer?clienteId=3&despues=20  -> mensajes con Id mayor a "despues"
        [HttpGet]
        public async Task<IActionResult> Leer(int clienteId, int despues = 0)
        {
            if (!await _db.Clientes.AnyAsync(c => c.Id == clienteId)) return NotFound();
            return await ListarMensajes(clienteId, despues, EmisorChat.Cliente);
        }

        // POST: Mensajes/Enviar  (clienteId, texto)
        [HttpPost]
        public async Task<IActionResult> Enviar(int clienteId, string? texto)
        {
            var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clienteId && c.Activo);
            if (cliente == null) return NotFound();

            var nombre = User.Identity?.Name ?? "Taller";
            var resultado = await GuardarMensaje(cliente.Id, EmisorChat.Taller, nombre, texto);
            if (resultado.Error != null) return BadRequest(new { error = resultado.Error });

            // Aviso al cliente por WhatsApp (si está configurada la API)
            var mensaje = resultado.Mensaje!;
            var enlace = EnlaceDe(cliente.TokenChat);
            await _whatsApp.EnviarTextoAsync(cliente.Telefono,
                $"💬 Taller Mecánico - {nombre}: {mensaje.Texto}\n\nResponde aquí: {enlace}");

            return Ok(new { ok = true });
        }

        // GET: Mensajes/Conversaciones  -> lista de clientes con último mensaje y "no leídos"
        [HttpGet]
        public async Task<IActionResult> Conversaciones()
        {
            var clientes = await _db.Clientes
                .AsNoTracking()
                .Where(c => c.Activo)
                .Select(c => new { c.Id, c.Nombre })
                .ToListAsync();

            // Por cada cliente: Id de su último mensaje y cuántos del cliente siguen sin leer
            var resumen = await _db.MensajesDirectos
                .AsNoTracking()
                .GroupBy(m => m.ClienteId)
                .Select(g => new
                {
                    ClienteId = g.Key,
                    UltimoId = g.Max(m => m.Id),
                    NoLeidos = g.Sum(m => (m.Emisor == EmisorChat.Cliente && !m.Leido) ? 1 : 0)
                })
                .ToListAsync();

            var idsUltimos = resumen.Select(r => r.UltimoId).ToList();
            var ultimos = await _db.MensajesDirectos
                .AsNoTracking()
                .Where(m => idsUltimos.Contains(m.Id))
                .ToDictionaryAsync(m => m.ClienteId);

            var hoy = DateTime.Now.Date;
            var lista = clientes
                .Select(c =>
                {
                    var r = resumen.FirstOrDefault(x => x.ClienteId == c.Id);
                    ultimos.TryGetValue(c.Id, out var ultimo);
                    return new
                    {
                        id = c.Id,
                        nombre = c.Nombre,
                        ultimo = ultimo == null ? "" : (ultimo.Emisor == EmisorChat.Taller ? "Tú: " : "") + ultimo.Texto,
                        fecha = ultimo == null ? "" : (ultimo.Fecha.Date == hoy ? ultimo.Fecha.ToString("HH:mm") : ultimo.Fecha.ToString("dd/MM")),
                        orden = ultimo?.Id ?? 0,
                        noLeidos = r?.NoLeidos ?? 0
                    };
                })
                // Primero las conversaciones con actividad reciente, después el resto por nombre
                .OrderByDescending(c => c.orden)
                .ThenBy(c => c.nombre)
                .ToList();

            return Json(new { conversaciones = lista });
        }

        // =====================================================================
        //  PUERTA DEL CLIENTE (sin cuenta: se entra con el token del enlace)
        // =====================================================================

        // GET: Mensajes/Cliente/{token}  -> la página de chat del cliente
        [AllowAnonymous]
        [HttpGet("Mensajes/Cliente/{token:guid}")]
        public async Task<IActionResult> Cliente(Guid token)
        {
            var cliente = await ClientePorToken(token);
            if (cliente == null) return NotFound();

            ViewBag.Token = token;
            return View("Cliente", cliente);
        }

        // GET: Mensajes/LeerCliente?token=...&despues=20
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> LeerCliente(Guid token, int despues = 0)
        {
            var cliente = await ClientePorToken(token);
            if (cliente == null) return NotFound();
            return await ListarMensajes(cliente.Id, despues, EmisorChat.Taller);
        }

        // POST: Mensajes/EnviarCliente  (token, texto)
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> EnviarCliente(Guid token, string? texto)
        {
            var cliente = await ClientePorToken(token);
            if (cliente == null) return NotFound();

            var resultado = await GuardarMensaje(cliente.Id, EmisorChat.Cliente, cliente.Nombre, texto);
            if (resultado.Error != null) return BadRequest(new { error = resultado.Error });

            return Ok(new { ok = true });
        }

        // =====================================================================
        //  LÓGICA COMPARTIDA
        // =====================================================================

        private Task<ClienteModelo?> ClientePorToken(Guid token)
        {
            // Guid.Empty nunca es un token válido
            if (token == Guid.Empty) return Task.FromResult<ClienteModelo?>(null);
            return _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.TokenChat == token && c.Activo);
        }

        private string EnlaceDe(Guid token)
            => Url.Action("Cliente", "Mensajes", new { token }, Request.Scheme) ?? "";

        // Devuelve los mensajes con Id > "despues" y marca como leídos los que escribió la otra persona
        // ("emisorOtro"). Primera carga (despues = 0): los últimos 100. Después: solo los nuevos, en orden.
        private async Task<IActionResult> ListarMensajes(int clienteId, int despues, EmisorChat emisorOtro)
        {
            var consulta = _db.MensajesDirectos
                .AsNoTracking()
                .Where(m => m.ClienteId == clienteId && m.Id > despues);

            List<MensajeDirecto> lista;
            if (despues == 0)
            {
                lista = await consulta.OrderByDescending(m => m.Id).Take(100).ToListAsync();
                lista.Reverse();
            }
            else
            {
                lista = await consulta.OrderBy(m => m.Id).Take(100).ToListAsync();
            }

            // El JS solo consulta con la pestaña visible, así que "pedirlos" equivale a "verlos"
            await _db.MensajesDirectos
                .Where(m => m.ClienteId == clienteId && m.Emisor == emisorOtro && !m.Leido)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Leido, true));

            var hoy = DateTime.Now.Date;
            var mensajes = lista.Select(m => new
            {
                id = m.Id,
                emisor = m.Emisor == EmisorChat.Cliente ? "cliente" : "taller",
                nombre = m.NombreEmisor,
                texto = m.Texto,
                fecha = m.Fecha.Date == hoy ? m.Fecha.ToString("HH:mm") : m.Fecha.ToString("dd/MM HH:mm")
            });

            return Json(new { mensajes });
        }

        private async Task<(MensajeDirecto? Mensaje, string? Error)> GuardarMensaje(
            int clienteId, EmisorChat emisor, string nombre, string? texto)
        {
            texto = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
            if (texto == null) return (null, "Escribe un mensaje.");
            if (texto.Length > MaxTexto) return (null, $"El mensaje no puede superar los {MaxTexto} caracteres.");

            var mensaje = new MensajeDirecto
            {
                ClienteId = clienteId,
                Emisor = emisor,
                NombreEmisor = nombre.Length > 80 ? nombre[..80] : nombre,
                Texto = texto,
                Fecha = DateTime.Now
            };
            _db.MensajesDirectos.Add(mensaje);
            await _db.SaveChangesAsync();
            return (mensaje, null);
        }

    }
}
