namespace ProyectoFinalDSW1.Models
{
    // Datos de la pantalla del chat general del administrador (Views/Mensajes/Index.cshtml)
    public class MensajesIndexViewModel
    {
        // Cliente con la conversación abierta. 0 si todavía no hay clientes.
        public int ClienteId { get; set; }
        public string Titulo { get; set; } = string.Empty;

        // Teléfono del cliente (9 dígitos) y enlaces para escribirle / compartirle su chat
        public string? Telefono { get; set; }
        public string? EnlaceCliente { get; set; }
        public string? EnlaceWhatsApp { get; set; }
    }
}
