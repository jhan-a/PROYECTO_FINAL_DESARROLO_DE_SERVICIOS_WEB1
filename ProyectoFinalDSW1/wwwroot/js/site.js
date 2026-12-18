// Pasa a mayúsculas lo que se escribe en los campos con data-uppercase (por ejemplo la placa)
document.addEventListener('input', function (e) {
    var campo = e.target;
    if (campo && campo.hasAttribute && campo.hasAttribute('data-uppercase')) {
        campo.value = campo.value.toUpperCase();
    }
});

// Confirmación antes de enviar formularios marcados con data-confirmar
document.addEventListener('submit', function (e) {
    var form = e.target;
    var mensaje = form && form.getAttribute ? form.getAttribute('data-confirmar') : null;
    if (mensaje && !window.confirm(mensaje)) {
        e.preventDefault();
    }
});

// Botones con data-copiar-de="idDelCampo": copian el valor de ese campo al portapapeles
// (se usa para el enlace del chat del cliente en el detalle de la orden)
document.addEventListener('click', function (e) {
    var boton = e.target.closest ? e.target.closest('[data-copiar-de]') : null;
    if (!boton) return;

    var campo = document.getElementById(boton.getAttribute('data-copiar-de'));
    if (!campo) return;

    campo.select();
    var original = boton.textContent;
    var avisar = function () {
        boton.textContent = '¡Copiado!';
        setTimeout(function () { boton.textContent = original; }, 1500);
    };

    if (navigator.clipboard && window.isSecureContext) {
        navigator.clipboard.writeText(campo.value).then(avisar);
    } else {
        document.execCommand('copy'); // respaldo para navegadores sin la API moderna
        avisar();
    }
});
