// Chat general administrador - cliente (lo usan los dos; cambia solo de qué lado se pintan las burbujas).
// Funcionamiento:
//   1. Al abrir la página pide los últimos mensajes de la conversación.
//   2. Cada 3 segundos pide solo los mensajes nuevos (Id mayor al último que ya se mostró).
//   3. El administrador además refresca cada 4 segundos la lista de clientes (último mensaje y "no leídos").
//   4. Al enviar, manda el texto con fetch y enseguida vuelve a pedir los mensajes nuevos.
(function () {
    'use strict';

    var panel = document.getElementById('chat');
    if (!panel) return;

    // Todo lo que cambia entre administrador y cliente llega por atributos data-* del panel
    var urlMensajes = panel.dataset.urlLeer;
    var urlEnviar = panel.dataset.urlEnviar;
    var urlConversaciones = panel.dataset.urlConversaciones; // vacío para el cliente
    var urlChat = panel.dataset.urlPantalla;
    var yo = panel.dataset.yo; // "taller" o "cliente": las burbujas propias van a la derecha
    // Cómo se identifica la conversación: el administrador manda "clienteId"; el cliente manda su "token"
    var campo = panel.dataset.campo;
    var valor = panel.dataset.valor;
    var clienteId = parseInt(panel.dataset.clienteId, 10) || 0; // 0 = el administrador aún no tiene clientes
    var csrf = (document.querySelector('meta[name="csrf-token"]') || {}).content || '';

    var lista = document.getElementById('chat-lista');
    var formulario = document.getElementById('chat-form'); // no existe si el admin todavía no tiene clientes
    var ultimoId = 0;
    var consultando = false;

    // Si la sesión venció el servidor redirige al login: se recarga para mostrarlo
    function revisarSesion(r) {
        if (r.redirected || r.status === 401) { window.location.reload(); throw new Error('sesion'); }
        return r;
    }

    // ---------- Dibujar mensajes ----------

    // Se crean los elementos con textContent (no innerHTML) para que nadie pueda inyectar HTML en el chat
    function crearBurbuja(m) {
        var fila = document.createElement('div');
        fila.className = 'wa-fila ' + (m.emisor === yo ? 'wa-propio' : 'wa-ajeno');

        var burbuja = document.createElement('div');
        burbuja.className = 'wa-burbuja';
        burbuja.title = m.nombre;

        var texto = document.createElement('div');
        texto.className = 'wa-texto';
        texto.textContent = m.texto;
        burbuja.appendChild(texto);

        var hora = document.createElement('div');
        hora.className = 'wa-hora';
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
        if (lista.children.length === 0 && clienteId !== 0) {
            var vacio = document.createElement('div');
            vacio.className = 'wa-vacio';
            vacio.id = 'chat-vacio';
            vacio.textContent = 'Todavía no hay mensajes. ¡Escribe el primero!';
            lista.appendChild(vacio);
        }
    }

    // ---------- Pedir mensajes nuevos ----------

    function cargar(forzarBajar) {
        if (clienteId === 0) return Promise.resolve();
        if (consultando) return Promise.resolve(); // evita pedidos encimados si el servidor se demora
        consultando = true;

        var url = new URL(urlMensajes, window.location.origin);
        url.searchParams.set(campo, valor);
        url.searchParams.set('despues', ultimoId);

        return fetch(url, { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
            .then(revisarSesion)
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
    document.addEventListener('visibilitychange', function () {
        if (!document.hidden) { cargar(false); cargarConversaciones(); }
    });

    cargar(true);

    // ---------- Lista de clientes (solo administrador) ----------

    var contenedorLista = document.getElementById('wa-conversaciones');

    function crearItem(c) {
        var item = document.createElement('a');
        item.className = 'wa-item' + (c.id === clienteId ? ' wa-item-activo' : '');
        item.href = urlChat + '?clienteId=' + c.id;

        var avatar = document.createElement('div');
        avatar.className = 'wa-avatar';
        avatar.textContent = (c.nombre || '?').charAt(0).toUpperCase();
        item.appendChild(avatar);

        var centro = document.createElement('div');
        centro.className = 'wa-item-centro';
        var nombre = document.createElement('div');
        nombre.className = 'wa-item-nombre';
        nombre.textContent = c.nombre;
        var ultimo = document.createElement('div');
        ultimo.className = 'wa-item-ultimo';
        ultimo.textContent = c.ultimo || 'Sin mensajes';
        centro.appendChild(nombre);
        centro.appendChild(ultimo);
        item.appendChild(centro);

        var lado = document.createElement('div');
        lado.className = 'wa-item-lado';
        var fecha = document.createElement('div');
        fecha.className = 'wa-item-fecha';
        fecha.textContent = c.fecha || '';
        lado.appendChild(fecha);
        if (c.noLeidos > 0) {
            var badge = document.createElement('span');
            badge.className = 'wa-badge';
            badge.textContent = c.noLeidos > 99 ? '99+' : c.noLeidos;
            lado.appendChild(badge);
        }
        item.appendChild(lado);
        return item;
    }

    function cargarConversaciones() {
        if (!urlConversaciones || !contenedorLista) return;
        fetch(urlConversaciones, { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
            .then(revisarSesion)
            .then(function (r) { if (!r.ok) throw new Error(); return r.json(); })
            .then(function (datos) {
                var items = (datos.conversaciones || []).map(crearItem);
                contenedorLista.replaceChildren.apply(contenedorLista, items);
            })
            .catch(function () { });
    }

    if (urlConversaciones) {
        cargarConversaciones();
        setInterval(function () { if (!document.hidden) cargarConversaciones(); }, 4000);
    }

    // ---------- Enviar ----------

    if (!formulario) return;

    var campoTexto = document.getElementById('chat-texto');
    var cajaError = document.getElementById('chat-error');
    var botonEnviar = document.getElementById('chat-enviar');

    function mostrarError(texto) {
        cajaError.textContent = texto || '';
        cajaError.classList.toggle('d-none', !texto);
    }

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
        if (!texto) return;

        botonEnviar.disabled = true;

        var datos = new URLSearchParams();
        datos.append(campo, valor);
        datos.append('texto', texto);

        fetch(urlEnviar, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'RequestVerificationToken': csrf, 'Accept': 'application/json' },
            body: datos
        })
            .then(revisarSesion)
            .then(function (r) {
                if (r.ok) {
                    campoTexto.value = '';
                    return cargar(true).then(cargarConversaciones); // muestra mi mensaje sin esperar los 3 segundos
                }
                return r.json().catch(function () { return {}; }).then(function (e) {
                    mostrarError(e.error || 'No se pudo enviar el mensaje.');
                });
            })
            .catch(function (err) {
                if (err && err.message === 'sesion') return;
                mostrarError('Error de conexión. Intenta de nuevo.');
            })
            .then(function () { botonEnviar.disabled = false; campoTexto.focus(); });
    });
})();
