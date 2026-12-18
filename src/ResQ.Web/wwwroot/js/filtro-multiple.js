// Desplegables con casillas ([data-multi]): el boton resume lo elegido. Si estan dentro de un
// formulario con data-autoenviar, al cerrarlos con cambios (boton Aplicar o clic afuera) se envia el formulario.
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

        // Aplicar cierra el desplegable (y ahi se envia lo elegido); Limpiar destilda todo y aplica.
        const pie = m.querySelector('[data-multi-pie]');
        pie.hidden = false;
        const cerrar = () => bootstrap.Dropdown.getOrCreateInstance(m.querySelector('[data-bs-toggle="dropdown"]')).hide();
        pie.querySelector('[data-multi-aplicar]').addEventListener('click', cerrar);
        pie.querySelector('[data-multi-limpiar]').addEventListener('click', () => {
            m.querySelectorAll('input:checked').forEach(i => { i.checked = false; });
            resumirMulti(m);
            cerrar();
        });
    });
});
