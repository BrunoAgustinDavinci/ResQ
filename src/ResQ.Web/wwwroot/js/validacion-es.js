// Los mensajes nativos del navegador salen en el idioma del sistema (ingles en muchos celulares).
// Aca se reemplazan por mensajes en español para todos los campos de la app.
(function () {
    const fecha = v => /^\d{4}-\d{2}-\d{2}$/.test(v) ? v.split('-').reverse().join('/') : v;
    function mensaje(c) {
        const v = c.validity;
        if (v.valueMissing) return c.type === 'checkbox' || c.type === 'radio' ? 'Marcá una opción para continuar.' : 'Completá este campo.';
        if (v.typeMismatch) return c.type === 'email' ? 'Ingresá un correo electrónico válido.' : 'Ingresá un valor válido.';
        if (v.patternMismatch) return c.title || 'El formato no es válido.';
        if (v.rangeUnderflow) return c.type === 'date' ? `Ingresá una fecha igual o posterior al ${fecha(c.min)}.` : `Ingresá un valor mayor o igual a ${c.min}.`;
        if (v.rangeOverflow) return c.type === 'date' ? `Ingresá una fecha igual o anterior al ${fecha(c.max)}.` : `Ingresá un valor menor o igual a ${c.max}.`;
        if (v.tooShort) return `Usá al menos ${c.minLength} caracteres.`;
        if (v.tooLong) return `Usá como máximo ${c.maxLength} caracteres.`;
        if (v.stepMismatch) return 'Ingresá un valor válido.';
        if (v.badInput) return 'Ingresá un valor válido.';
        return '';
    }
    document.addEventListener('invalid', e => {
        const c = e.target;
        c.setCustomValidity('');
        c.setCustomValidity(mensaje(c));
    }, true);
    const limpiar = e => { if (e.target.setCustomValidity) e.target.setCustomValidity(''); };
    document.addEventListener('input', limpiar, true);
    document.addEventListener('change', limpiar, true);
})();
