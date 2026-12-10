(() => {
    const selects=document.querySelectorAll('#themePreference, [data-theme-select]');
    const buttons=document.querySelectorAll('[data-theme-preference]');
    const media=matchMedia('(prefers-color-scheme: dark)');
    let preference='system';
    try {preference=localStorage.getItem('mailora.theme') || 'system';} catch {}
    if(!['system','light','dark'].includes(preference))preference='system';
    const apply=()=>{
        const mode=preference==='system' ? (media.matches?'dark':'light') : preference;
        document.documentElement.dataset.theme=mode;
        document.documentElement.dataset.bsTheme=mode;
        document.documentElement.style.colorScheme=mode;
        selects.forEach(select=>select.value=preference);
        buttons.forEach(button=>button.setAttribute('aria-pressed',String(button.dataset.themePreference===preference)));
    };
    const choose=value=>{
        preference=['light','dark','system'].includes(value)?value:'system';
        try{localStorage.setItem('mailora.theme',preference);}catch{}
        apply();
    };
    selects.forEach(select=>select.addEventListener('change',()=>choose(select.value)));
    buttons.forEach(button=>button.addEventListener('click',()=>choose(button.dataset.themePreference)));
    media.addEventListener('change',apply);
    window.addEventListener('storage',e=>{if(e.key==='mailora.theme'){preference=['dark','light'].includes(e.newValue)?e.newValue:'system';apply();}});
    apply();
    // Prevent accidental repeated native form submits while preserving submitter values.
    document.querySelectorAll('form[method="post"]').forEach(form=>{
        // Authentication components own their cooldown, validation and submit states.
        if (form.closest('.mailora-auth')) return;
        let busy=false;
        form.addEventListener('submit',e=>{
            if(e.defaultPrevented)return;
            if(busy){e.preventDefault();return;}
            busy=true;
            setTimeout(()=>{if(e.defaultPrevented){busy=false;return;}form.querySelectorAll('button[type=submit],button:not([type])').forEach(b=>b.disabled=true);},0);
        });
        window.addEventListener('pageshow',()=>{busy=false;form.querySelectorAll('button[type=submit],button:not([type])').forEach(b=>b.disabled=false);});
    });
})();
