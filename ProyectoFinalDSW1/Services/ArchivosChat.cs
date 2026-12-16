using ProyectoFinalDSW1.Models;

namespace ProyectoFinalDSW1.Services
{
    // Reglas para las fotos y videos del chat: qué se acepta, cuánto pesa y dónde se guarda.
    // Los archivos se guardan FUERA de wwwroot (App_Data/chat) para que nadie pueda abrirlos
    // con solo adivinar la dirección: siempre se sirven desde ChatController, que revisa el permiso.
    public static class ArchivosChat
    {
        public const long MaxImagen = 10L * 1024 * 1024; // 10 MB
        public const long MaxVideo = 50L * 1024 * 1024;  // 50 MB

        // Solo estas extensiones. No se acepta SVG ni HTML porque pueden ejecutar scripts.
        private static readonly Dictionary<string, (TipoArchivoChat Tipo, string Mime)> Permitidos =
            new(StringComparer.OrdinalIgnoreCase)
            {
                [".jpg"] = (TipoArchivoChat.Imagen, "image/jpeg"),
                [".jpeg"] = (TipoArchivoChat.Imagen, "image/jpeg"),
                [".png"] = (TipoArchivoChat.Imagen, "image/png"),
                [".gif"] = (TipoArchivoChat.Imagen, "image/gif"),
                [".webp"] = (TipoArchivoChat.Imagen, "image/webp"),
                [".mp4"] = (TipoArchivoChat.Video, "video/mp4"),
                [".webm"] = (TipoArchivoChat.Video, "video/webm"),
                [".mov"] = (TipoArchivoChat.Video, "video/quicktime")
            };

        public static string Carpeta(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "App_Data", "chat");

        // Tipo MIME según la extensión con la que se guardó el archivo (para servirlo)
        public static string? MimeDe(string nombreGuardado)
            => Permitidos.TryGetValue(Path.GetExtension(nombreGuardado), out var info) ? info.Mime : null;

        // Revisa extensión, tamaño y que el contenido realmente sea lo que dice la extensión
        public static async Task<(bool Ok, string? Error, TipoArchivoChat Tipo, string Extension)> ValidarAsync(IFormFile archivo)
        {
            var extension = Path.GetExtension(archivo.FileName ?? string.Empty).ToLowerInvariant();

            if (!Permitidos.TryGetValue(extension, out var info))
            {
                return (false, "Formato no permitido. Usa JPG, PNG, GIF, WEBP, MP4, WEBM o MOV.", TipoArchivoChat.Ninguno, extension);
            }

            var limite = info.Tipo == TipoArchivoChat.Imagen ? MaxImagen : MaxVideo;
            if (archivo.Length > limite)
            {
                var texto = info.Tipo == TipoArchivoChat.Imagen ? "Las fotos" : "Los videos";
                return (false, $"{texto} no pueden pesar más de {limite / 1024 / 1024} MB.", info.Tipo, extension);
            }

            if (!await FirmaValidaAsync(archivo, extension))
            {
                return (false, "El archivo está dañado o no coincide con su formato.", info.Tipo, extension);
            }

            return (true, null, info.Tipo, extension);
        }

        // Lee los primeros bytes ("firma") del archivo y los compara con los del formato esperado.
        // Evita que alguien suba un .exe renombrado como .jpg.
        private static async Task<bool> FirmaValidaAsync(IFormFile archivo, string extension)
        {
            var cab = new byte[16];
            await using var flujo = archivo.OpenReadStream();
            var leidos = await flujo.ReadAsync(cab.AsMemory(0, cab.Length));
            if (leidos < 12) return false;

            switch (extension)
            {
                case ".jpg":
                case ".jpeg":
                    return cab[0] == 0xFF && cab[1] == 0xD8 && cab[2] == 0xFF;
                case ".png":
                    return cab[0] == 0x89 && cab[1] == 0x50 && cab[2] == 0x4E && cab[3] == 0x47;
                case ".gif":
                    return cab[0] == 0x47 && cab[1] == 0x49 && cab[2] == 0x46 && cab[3] == 0x38; // "GIF8"
                case ".webp": // "RIFF" .... "WEBP"
                    return cab[0] == 0x52 && cab[1] == 0x49 && cab[2] == 0x46 && cab[3] == 0x46
                        && cab[8] == 0x57 && cab[9] == 0x45 && cab[10] == 0x42 && cab[11] == 0x50;
                case ".mp4":
                case ".mov": // la caja "ftyp" está en los bytes 4 a 7
                    return cab[4] == 0x66 && cab[5] == 0x74 && cab[6] == 0x79 && cab[7] == 0x70;
                case ".webm":
                    return cab[0] == 0x1A && cab[1] == 0x45 && cab[2] == 0xDF && cab[3] == 0xA3;
                default:
                    return false;
            }
        }
    }
}
