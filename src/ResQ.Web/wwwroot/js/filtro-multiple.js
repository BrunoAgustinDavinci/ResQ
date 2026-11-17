// Desplegables con casillas ([data-multi]): el boton resume lo elegido. Si estan dentro de un
// formulario con data-autoenviar, al cerrarlos con cambios se envia el formulario.
function resumirMulti(multi) {
    const marcadas = [...multi.querySelectorAll('input:checked')];
    multi.querySelector('[data-resumen]').textContent =
        marcadas.length === 0 ? multi.dataset.todos
        : marcadas.length === 1 ? marcadas[0].nextElementSibling.textContent.trim()
        : marcadas.length + ' seleccionados';
}

document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-multi]').forEach(m => {
        resumirMulti(m);
        m.addEventListener('change', () => resumirMulti(m));

        const form = m.closest('form[data-autoenviar]');
        if (!form) return;
        const foto = () => [...m.querySelectorAll('input:checked')].map(i => i.value).join(',');
        let antes = foto();
        m.addEventListener('show.bs.dropdown', () => { antes = foto(); });
        m.addEventListener('hidden.bs.dropdown', () => { if (foto() !== antes) form.requestSubmit(); });
    });
});
