using System.ComponentModel.DataAnnotations;

namespace ProyectoFinalDSW1.Models
{
    // Quién escribió el mensaje: el cliente (entra con su enlace) o alguien del taller (Admin o Mecánico)
    public enum EmisorChat
    {
        Cliente = 1,
        Taller = 2
    }

    // Tipo de archivo adjunto que trae el mensaje
    public enum TipoArchivoChat
    {
        Ninguno = 0,
        Imagen = 1,
        Video = 2
    }

    // Un mensaje del chat de una orden de trabajo (cada orden tiene su propia conversación)
    public class MensajeChat
    {
        public int Id { get; set; }

        // Orden a la que pertenece la conversación
        public int OrdenTrabajoId { get; set; }
        public OrdenTrabajo? OrdenTrabajo { get; set; }

        public EmisorChat Emisor { get; set; }

        // Nombre que se muestra en la burbuja (nombre del cliente o del usuario del taller)
        [Required]
        [StringLength(80)]
        public string NombreEmisor { get; set; } = string.Empty;

        // Texto del mensaje. Puede ser null si solo se envió una foto o un video
        [StringLength(1000, ErrorMessage = "El mensaje no puede superar los 1000 caracteres")]
        public string? Texto { get; set; }

        public TipoArchivoChat TipoArchivo { get; set; } = TipoArchivoChat.Ninguno;

        // Nombre con el que se guardó el archivo en el servidor (GUID + extensión, nunca el nombre original)
        [StringLength(100)]
        public string? ArchivoGuardado { get; set; }

        // Nombre original del archivo, solo para mostrarlo
        [StringLength(150)]
        public string? ArchivoOriginal { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Now;
    }
}
