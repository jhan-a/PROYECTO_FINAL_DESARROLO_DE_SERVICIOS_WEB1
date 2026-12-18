using System.ComponentModel.DataAnnotations;

namespace ProyectoFinalDSW1.Models
{
    // Mensaje del chat GENERAL entre el administrador y un cliente (estilo WhatsApp).
    // A diferencia de MensajeChat, no pertenece a una orden: cada cliente tiene una sola conversación
    // con el taller. Todos los mensajes de esa conversación comparten el mismo ClienteId.
    public class MensajeDirecto
    {
        public int Id { get; set; }

        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        // Reutiliza EmisorChat: Cliente o Taller (aquí "Taller" es el administrador)
        public EmisorChat Emisor { get; set; }

        [Required]
        [StringLength(80)]
        public string NombreEmisor { get; set; } = string.Empty;

        [Required]
        [StringLength(1000, ErrorMessage = "El mensaje no puede superar los 1000 caracteres")]
        public string Texto { get; set; } = string.Empty;

        public DateTime Fecha { get; set; } = DateTime.Now;

        // true cuando la otra persona ya abrió la conversación (sirve para el contador de "no leídos")
        public bool Leido { get; set; }
    }
}
