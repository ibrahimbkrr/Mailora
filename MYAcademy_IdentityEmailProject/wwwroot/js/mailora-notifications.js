(() => {
    const config = document.getElementById('notificationConfig');
    if (!config || config.dataset.initialized) return;
    config.dataset.initialized = 'true';
    const token = config.querySelector('input').value;
    const list = document.getElementById('notificationList');
    const status = document.getElementById('notificationConnection');
    const feedback = document.getElementById('notificationFeedback');
    const previous = document.getElementById('previousNotifications');
    const next = document.getElementById('nextNotifications');
    const readAll = document.getElementById('readAllNotifications');
    const retry = document.getElementById('retryNotifications');
    let page = 1, pages = 1, unread = 0, loading = false, pending = false, loaded = false, changing = false;
    const node = (tag, className, text) => {
        const el = document.createElement(tag); el.className = className;
        if (text !== undefined) el.textContent = text;
        return el;
    };
    const icon = name => { const el = node('i', 'bi ' + name); el.setAttribute('aria-hidden', 'true'); return el; };
    function controls() {
        previous.disabled = loading || changing || page <= 1;
        next.disabled = loading || changing || page >= pages;
        readAll.disabled = loading || changing || !loaded || unread === 0;
        retry.disabled = loading || changing;
    }
    function state(text, symbol) {
        const box = node('div', 'notification-state'); box.append(icon(symbol), node('p', '', text)); list.replaceChildren(box);
    }
    // EF's UTC DateTime may serialize without a suffix; explicit offsets are left intact.
    function timestamp(value) {
        const time = node('time', 'notification-time');
        if (typeof value !== 'string' || !value.trim()) { time.textContent = 'Tarih bilgisi yok'; return time; }
        const iso = /(?:Z|[+-]\d{2}:\d{2})$/i.test(value) ? value : value + 'Z';
        const date = new Date(iso);
        if (!Number.isFinite(date.getTime())) { time.textContent = 'Tarih bilgisi yok'; return time; }
        time.dateTime = date.toISOString();
        time.textContent = new Intl.DateTimeFormat('tr-TR', {day:'numeric', month:'short', hour:'2-digit', minute:'2-digit', ...(date.getFullYear() !== new Date().getFullYear() ? {year:'numeric'} : {})}).format(date);
        time.title = new Intl.DateTimeFormat('tr-TR', {dateStyle:'full', timeStyle:'long'}).format(date);
        time.setAttribute('aria-label', time.title);
        return time;
    }
    async function post(url, data) {
        const response = await fetch(url, {method:'POST', credentials:'same-origin', body:new URLSearchParams({...data, __RequestVerificationToken:token})});
        if (!response.ok || response.redirected) throw new Error();
    }
    const badge = (id,value) => { const el=document.getElementById(id); if(el) el.textContent = value || ''; };
    async function markRead(data) {
        if (changing || loading) return;
        changing = true; controls();
        list.querySelectorAll('.notification-read').forEach(button => button.disabled = true);
        feedback.textContent = 'Okundu bilgisi kaydediliyor…';
        try { await post(config.dataset.read, data); await refresh(); }
        catch { feedback.textContent = 'İşlem tamamlanamadı. Tekrar deneyebilirsiniz.'; }
        finally { changing = false; controls(); list.querySelectorAll('.notification-read').forEach(button => button.disabled = false); }
    }
    async function refresh(targetPage = page) {
        if (loading) { pending = true; return; }
        loading = true; controls(); list.setAttribute('aria-busy', 'true');
        feedback.textContent = loaded ? 'Bildirimler güncelleniyor…' : 'Bildirimler yükleniyor…';
        const active = document.activeElement;
        const focusId = list.contains(active) ? active.dataset.notificationId : null;
        const focusAction = focusId ? active.dataset.notificationAction : null;
        try {
            const response=await fetch(config.dataset.list+'?page='+targetPage,{credentials:'same-origin',cache:'no-store'});
            if(!response.ok || response.redirected) throw new Error();
            const data=await response.json(); page=data.page; pages=data.pages; unread=data.unread;
            const count = document.getElementById('notificationCount');
            count.hidden = unread === 0; count.textContent = unread > 99 ? '99+' : String(unread);
            count.title = unread + ' okunmamış bildirim';
            document.getElementById('notificationToggle').setAttribute('aria-label', 'Bildirimler, ' + unread + ' okunmamış');
            document.getElementById('notificationSummary').textContent = unread ? unread + ' okunmamış bildirim' : 'Okunmamış bildiriminiz yok';
            badge('dbBadgeInbox',data.inbox);
            document.querySelectorAll('[data-inbox-unread]').forEach(el => el.textContent=data.inbox); badge('dbBadgeStarred',data.starred); badge('dbBadgeDrafts',data.drafts);
            badge('dbBadgeTrash',data.trash); badge('badgeArchive',data.archive);
            document.querySelectorAll('[data-category-count]').forEach(el => {el.textContent=data.categories.find(c=>String(c.id)===el.dataset.categoryCount)?.count || '';});
            list.replaceChildren();
            if(!data.items.length) state('Henüz bildiriminiz yok.', 'bi-bell');
            data.items.forEach(item => {
                const row=node('div', 'notification-row' + (item.isRead ? '' : ' is-unread'));
                const form=document.createElement('form'); form.method='post'; form.action=config.dataset.open;
                for (const [name,value] of Object.entries({id:item.id,__RequestVerificationToken:token})) {
                    const field=document.createElement('input'); field.type='hidden'; field.name=name; field.value=value; form.append(field);
                }
                const open=node('button', 'notification-open'); open.type='submit';
                open.dataset.notificationId = String(item.id); open.dataset.notificationAction = 'open';
                const content=node('span', 'notification-content');
                content.append(node('strong', 'notification-subject', item.subject || 'Konu yok'));
                const meta=node('span', 'notification-meta'); meta.append(node('span', 'notification-read-state', item.isRead ? 'Okundu' : 'Okunmadı'), timestamp(item.createdDate));
                content.append(meta); open.append(icon(item.isRead ? 'bi-envelope-open' : 'bi-envelope'), content);
                open.title = item.subject || 'Konu yok'; form.append(open); row.append(form);
                if(!item.isRead) {
                    const read=node('button', 'notification-read', ''); read.type='button'; read.append(icon('bi-check2'));
                    read.title='Okundu olarak işaretle'; read.setAttribute('aria-label', (item.subject || 'Konu yok') + ': okundu olarak işaretle');
                    read.dataset.notificationId=String(item.id); read.dataset.notificationAction='read';
                    read.onclick=()=>markRead({id:item.id}); row.append(read);
                }
                list.append(row);
            });
            if (focusId && document.activeElement === document.body) {
                const buttons = [...list.querySelectorAll('[data-notification-id]')];
                (buttons.find(button => button.dataset.notificationId === focusId && button.dataset.notificationAction === focusAction) || buttons.find(button => button.dataset.notificationId === focusId) || retry).focus();
            }
            document.getElementById('notificationPage').textContent = 'Sayfa ' + page + ' / ' + pages;
            loaded=true; feedback.textContent='';
        } catch {
            feedback.textContent='Bildirimler alınamadı. Yenile düğmesiyle tekrar deneyin.';
            if(!loaded) state('Bildirim geçmişi şu anda yüklenemiyor.', 'bi-exclamation-circle');
        } finally {
            loading=false; list.setAttribute('aria-busy', 'false'); controls();
            if(pending) { pending=false; refresh(); }
        }
    }
    previous.onclick=()=>{if(!loading && !changing && page>1) refresh(page-1);};
    next.onclick=()=>{if(!loading && !changing && page<pages) refresh(page+1);};
    retry.onclick=()=>refresh();
    readAll.onclick=()=>markRead({all:true});
    if(window.signalR) {
        const connection=new signalR.HubConnectionBuilder().withUrl(config.dataset.hub).withAutomaticReconnect([0,2000,10000,30000]).build();
        connection.on('NewMessage',()=>{refresh();window.Mailora?.showToast('Yeni bir uygulama içi mesajınız var.', 'bi-envelope');});
        connection.onreconnecting(()=>{status.textContent='Yeniden bağlanılıyor…';});
        connection.onreconnected(()=>{status.textContent='Anlık bildirimler bağlı';refresh();});
        async function start(){try{await connection.start();status.textContent='Anlık bildirimler bağlı';refresh();}catch{status.textContent='Bağlantı bekleniyor…';setTimeout(start,15000);}}
        connection.onclose(()=>{status.textContent='Anlık bağlantı kesildi; yeniden denenecek.';setTimeout(start,15000);});
        start();
    } else status.textContent='Anlık bağlantı yüklenemedi; bildirim geçmişi kullanılabilir.';
    document.addEventListener('visibilitychange',()=>{if(!document.hidden)refresh();});
    refresh();
})();
