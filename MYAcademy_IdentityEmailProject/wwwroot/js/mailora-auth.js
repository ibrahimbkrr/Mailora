(() => {
    if (!document.body.classList.contains('mailora-auth')) return;
    // Connect server messages without changing the component validation handlers.
    document.querySelectorAll('[data-valmsg-for]').forEach((message, index) => {
        const form = message.closest('form');
        if (!form) return;
        const input = [...form.elements].find(field => field.name === message.dataset.valmsgFor && field.type !== 'hidden');
        if (!input) return;
        message.id ||= 'auth-validation-' + index;
        input.setAttribute('aria-describedby', [input.getAttribute('aria-describedby'), message.id].filter(Boolean).join(' '));
        if (message.textContent.trim()) input.setAttribute('aria-invalid', 'true');
        input.addEventListener('input', () => input.removeAttribute('aria-invalid'));
    });
})();
