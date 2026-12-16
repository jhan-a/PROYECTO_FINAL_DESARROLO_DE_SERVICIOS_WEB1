// Chat de una orden (lo usan el taller y el cliente; cambia solo de qué lado se pintan las burbujas).
// Funcionamiento:
//   1. Al abrir la página pide los últimos mensajes.
//   2. Cada 3 segundos pide solo los mensajes nuevos (Id mayor al último que ya se mostró).
//   3. Al enviar, manda texto y/o un archivo (foto o video) con una barra de progreso.
(function () {
    'use strict';

    var panel = document.getElementById('chat');
    if (!panel) return;

    // Todo lo que cambia entre el taller y el cliente llega por atributos data-* del panel
    var urlMensajes = panel.dataset.urlMensajes;
    var urlEnviar = panel.dataset.urlEnviar;
    var yo = panel.dataset.yo; // "taller" o "cliente": las burbujas propias van a la derecha
    var csrf = (document.querySelector('meta[name="csrf-token"]') || {}).content || '';

    var lista = document.getElementById('chat-lista');
    var formulario = document.getElementById('chat-form'); // no existe si la orden está entregada (solo lectura)
    var ultimoId = 0;
    var consultando = false;

    // Mismos límites que el servidor (Services/ArchivosChat.cs). El servidor vuelve a validar todo.
    var MAX_IMAGEN = 10 * 1024 * 1024;
    var MAX_VIDEO = 50 * 1024 * 1024;
    var EXT_IMAGEN = /\.(jpe?g|png|gif|webp)$/i;
    var EXT_VIDEO = /\.(mp4|webm|mov)$/i;

    // ---------- Dibujar mensajes ----------

    // Se crean los elementos con textContent (no innerHTML) para que nadie pueda inyectar HTML en el chat
    function crearBurbuja(m) {
        var fila = document.createElement('div');
        fila.className = 'chat-fila ' + (m.emisor === yo ? 'chat-propio' : 'chat-ajeno');

        var burbuja = document.createElement('div');
        burbuja.className = 'chat-burbuja';

        var quien = document.createElement('div');
        quien.className = 'chat-nombre';
        quien.textContent = m.nombre + (m.emisor === 'cliente' ? ' (cliente)' : '');
        burbuja.appendChild(quien);

        if (m.archivo && m.tipo === 'imagen') {
            var enlace = document.createElement('a');
            enlace.href = m.archivo;
            enlace.target = '_blank';
            enlace.rel = 'noopener';
            var img = document.createElement('img');
            img.src = m.archivo;
            img.alt = m.nombreArchivo || 'Foto';
            img.loading = 'lazy';
            img.className = 'chat-media';
            // Cuando la foto termina de cargar, se baja al final (cambia el alto del chat)
            img.addEventListener('load', function () { bajarAlFinal(false); });
            enlace.appendChild(img);
            burbuja.appendChild(enlace);
        } else if (m.archivo && m.tipo === 'video') {
            var video = document.createElement('video');
            video.src = m.archivo;
            video.controls = true;
            video.preload = 'metadata';
            video.playsInline = true;
            video.className = 'chat-media';
            video.addEventListener('loadedmetadata', function () { bajarAlFinal(false); });
            burbuja.appendChild(video);
        }

        if (m.texto) {
            var texto = document.createElement('div');
            texto.className = 'chat-texto';
            texto.textContent = m.texto;
            burbuja.appendChild(texto);
        }

        var hora = document.createElement('div');
        hora.className = 'chat-hora';
        hora.textContent = m.fecha;
        burbuja.appendChild(hora);

        fila.appendChild(burbuja);
        return fila;
    }

    function estaAlFinal() {
        return lista.scrollHeight - lista.scrollTop - lista.clientHeight < 80;
    }

    // "forzar" = true cuando es mi propio mensaje; si no, solo baja si ya estaba leyendo lo último
    function bajarAlFinal(forzar) {
        if (forzar || lista.dataset.alFinal === '1') {
            lista.scrollTop = lista.scrollHeight;
        }
    }

    lista.addEventListener('scroll', function () {
        lista.dataset.alFinal = estaAlFinal() ? '1' : '0';
    });
    lista.dataset.alFinal = '1';

    function mostrarVacio() {
        if (lista.children.length === 0) {
            var vacio = document.createElement('div');
            vacio.className = 'chat-vacio';
            vacio.id = 'chat-vacio';
            vacio.textContent = 'Todavía no hay mensajes. ¡Escribe el primero!';
            lista.appendChild(vacio);
        }
    }

    // ---------- Pedir mensajes nuevos ----------

    function cargar(forzarBajar) {
        if (consultando) return Promise.resolve(); // evita pedidos encimados si el servidor se demora
        consultando = true;

        var url = new URL(urlMensajes, window.location.origin);
        url.searchParams.set('despues', ultimoId);

        return fetch(url, { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
            .then(function (r) {
                if (!r.ok) throw new Error('No se pudo leer el chat (' + r.status + ')');
                return r.json();
            })
            .then(function (datos) {
                var nuevos = datos.mensajes || [];
                if (nuevos.length === 0) { mostrarVacio(); return; }

                var vacio = document.getElementById('chat-vacio');
                if (vacio) vacio.remove();

                nuevos.forEach(function (m) {
                    lista.appendChild(crearBurbuja(m));
                    if (m.id > ultimoId) ultimoId = m.id;
                });
                bajarAlFinal(forzarBajar);
            })
            .catch(function () { /* si falla una consulta se reintenta en la siguiente vuelta */ })
            .then(function () { consultando = false; });
    }

    // Cada 3 segundos, pero solo si la pestaña se está viendo (ahorra peticiones)
    setInterval(function () { if (!document.hidden) cargar(false); }, 3000);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) cargar(false); });

    cargar(true);

    // ---------- Enviar ----------

    if (!formulario) return;

    var campoTexto = document.getElementById('chat-texto');
    var campoArchivo = document.getElementById('chat-archivo');
    var adjunto = document.getElementById('chat-adjunto');
    var adjuntoNombre = document.getElementById('chat-adjunto-nombre');
    var quitarAdjunto = document.getElementById('chat-adjunto-quitar');
    var cajaError = document.getElementById('chat-error');
    var botonEnviar = document.getElementById('chat-enviar');
    var barra = document.getElementById('chat-progreso');
    var barraInterna = barra ? barra.querySelector('.progress-bar') : null;

    function mostrarError(texto) {
        cajaError.textContent = texto || '';
        cajaError.classList.toggle('d-none', !texto);
    }

    function limpiarArchivo() {
        campoArchivo.value = '';
        adjunto.classList.add('d-none');
    }

    // Revisa el archivo apenas se elige, para avisar antes de empezar a subirlo
    campoArchivo.addEventListener('change', function () {
        mostrarError('');
        var f = campoArchivo.files[0];
        if (!f) { limpiarArchivo(); return; }

        var esImagen = EXT_IMAGEN.test(f.name);
        var esVideo = EXT_VIDEO.test(f.name);
        if (!esImagen && !esVideo) {
            limpiarArchivo();
            mostrarError('Formato no permitido. Usa JPG, PNG, GIF, WEBP, MP4, WEBM o MOV.');
            return;
        }
        if (f.size > (esImagen ? MAX_IMAGEN : MAX_VIDEO)) {
            limpiarArchivo();
            mostrarError(esImagen ? 'Las fotos no pueden pesar más de 10 MB.' : 'Los videos no pueden pesar más de 50 MB.');
            return;
        }
        adjuntoNombre.textContent = (esImagen ? 'Foto: ' : 'Video: ') + f.name;
        adjunto.classList.remove('d-none');
    });

    quitarAdjunto.addEventListener('click', function () { limpiarArchivo(); mostrarError(''); });

    // Enter envía; Shift+Enter hace salto de línea
    campoTexto.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            formulario.requestSubmit();
        }
    });

    formulario.addEventListener('submit', function (e) {
        e.preventDefault();
        mostrarError('');

        var texto = campoTexto.value.trim();
        var archivo = campoArchivo.files[0];
        if (!texto && !archivo) return;

        // FormData arma el multipart con los campos que espera ChatController (texto, archivo y ordenId o token)
        var datos = new FormData();
        datos.append('texto', texto);
        if (archivo) datos.append('archivo', archivo);
        // Campos ocultos del formulario (ordenId para el taller, token para el cliente)
        formulario.querySelectorAll('input[type=hidden]').forEach(function (h) { datos.append(h.name, h.value); });

        // Se usa XMLHttpRequest (y no fetch) porque permite medir el progreso de subida de los videos
        var xhr = new XMLHttpRequest();
        xhr.open('POST', urlEnviar);
        xhr.setRequestHeader('RequestVerificationToken', csrf);

        botonEnviar.disabled = true;
        botonEnviar.textContent = 'Enviando...';
        if (archivo && barra) { barra.classList.remove('d-none'); barraInterna.style.width = '0%'; }

        xhr.upload.onprogress = function (ev) {
            if (ev.lengthComputable && barraInterna) {
                barraInterna.style.width = Math.round((ev.loaded / ev.total) * 100) + '%';
            }
        };

        function terminar() {
            botonEnviar.disabled = false;
            botonEnviar.textContent = 'Enviar';
            if (barra) barra.classList.add('d-none');
        }

        xhr.onload = function () {
            terminar();
            if (xhr.status >= 200 && xhr.status < 300) {
                campoTexto.value = '';
                limpiarArchivo();
                cargar(true); // trae enseguida mi mensaje sin esperar los 3 segundos
            } else {
                var mensaje = 'No se pudo enviar el mensaje.';
                try { mensaje = JSON.parse(xhr.responseText).error || mensaje; } catch (err) { }
                if (xhr.status === 413) mensaje = 'El archivo es demasiado grande.';
                mostrarError(mensaje);
            }
        };
        xhr.onerror = function () { terminar(); mostrarError('Error de conexión. Intenta de nuevo.'); };

        xhr.send(datos);
    });
})();
