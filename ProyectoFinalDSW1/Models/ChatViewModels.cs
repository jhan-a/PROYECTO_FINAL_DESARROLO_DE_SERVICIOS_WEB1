namespace ProyectoFinalDSW1.Models
{
    // Datos que necesita el panel de chat (_ChatPanel.cshtml), igual para el taller y para el cliente
    public class ChatPanelViewModel
    {
        // Dirección para leer mensajes nuevos (el JS le agrega &despues=ultimoId)
        public string UrlMensajes { get; set; } = string.Empty;

        // Dirección a la que se envía el mensaje (POST)
        public string UrlEnviar { get; set; } = string.Empty;

        // "taller" o "cliente": sirve para pintar las burbujas propias a la derecha
        public string Yo { get; set; } = "taller";

        // Si la orden ya fue entregada el chat queda solo de lectura
        public bool Cerrado { get; set; }

        public string Titulo { get; set; } = "Chat";

        // Campo oculto que identifica la orden al enviar: "ordenId" (taller) o "token" (cliente)
        public string CampoOculto { get; set; } = "ordenId";
        public string ValorOculto { get; set; } = string.Empty;
    }
}
