(() => {
    let preference='system';
    try { preference=localStorage.getItem('mailora.theme') || 'system'; } catch {}
    if(!['system','light','dark'].includes(preference)) preference='system';
    const dark=preference==='dark' || preference==='system' && matchMedia('(prefers-color-scheme: dark)').matches;
    document.documentElement.dataset.theme=dark?'dark':'light';
    document.documentElement.dataset.bsTheme=dark?'dark':'light';
    document.documentElement.style.colorScheme=dark?'dark':'light';
})();
