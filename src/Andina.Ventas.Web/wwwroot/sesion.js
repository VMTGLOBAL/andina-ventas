// CA-16: en Blazor Server usar una pantalla abierta no hace peticiones HTTP, así que se avisa la actividad.
let ultimo = 0;

function avisar(evento) {
    // Sin sesión no hay nada que renovar, y al pulsar «Salir» renovar podría devolver la cookie recién borrada.
    if (!document.querySelector('[data-sesion]') || evento.target.closest?.('[data-sesion]')) return;
    if (Date.now() - ultimo < 10000) return;
    ultimo = Date.now();
    fetch('/sesion/actividad', { redirect: 'manual' });
}

for (const evento of ['click', 'keydown', 'input']) document.addEventListener(evento, avisar, true);
