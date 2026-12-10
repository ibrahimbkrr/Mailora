(() => {
    'use strict';
    document.querySelectorAll('form').forEach(form => {
        const fields = [...form.querySelectorAll('[data-recipient-input]')];
        const entries = [];
        const maxRecipients = Number(form.dataset.maxRecipients) || 20;
        const updateCount = () => {
            const count = fields.reduce((total, field) => total + field.value.split(',').filter(value => value.trim()).length, 0);
            form.querySelectorAll('[data-recipient-count]').forEach(el => el.textContent = count + ' / ' + maxRecipients + ' alıcı.');
        };
        fields.forEach(input => {
            if (input.readOnly) { input.addEventListener('keydown', e => { if(e.key === 'Enter' && !e.ctrlKey && !e.metaKey) e.preventDefault(); }); return; }
            const wrap = document.createElement('div'); wrap.className = 'recipient-editor';
            const chips = document.createElement('div'); chips.className = 'recipient-chips';
            const entry = document.createElement('input'); entry.type = 'text'; entry.autocomplete = 'off';
            entry.placeholder = 'Adres yazıp Enter veya virgül kullanın';
            entry.setAttribute('aria-label', input.name + ' e-posta adresi');
            input.after(wrap); wrap.append(chips, entry);
            entry.id = input.id + '-entry';
            const validation = document.createElement('span'); validation.className = 'recipient-error';
            validation.id = entry.id + '-error'; validation.setAttribute('role', 'alert'); wrap.append(validation);
            entry.setAttribute('aria-describedby', [input.getAttribute('aria-describedby'), validation.id].filter(Boolean).join(' '));
            entry.addEventListener('invalid', () => { validation.textContent = entry.validationMessage; entry.setAttribute('aria-invalid', 'true'); });
            form.querySelectorAll('label').forEach(label => { if(label.htmlFor === input.id) label.htmlFor = entry.id; });
            input.hidden = true; input.required = false;
            const state = { input, entry, chips, values: input.value.split(',').map(x => x.trim()).filter(Boolean) };
            entries.push(state);
            const render = () => {
                input.value = state.values.join(', ');
                chips.replaceChildren(); updateCount();
                state.values.forEach((value, index) => {
                    const chip = document.createElement('span'); chip.className = 'recipient-chip';
                    const label = document.createElement('span'); label.className = 'recipient-address'; label.textContent = value; label.title = value; chip.append(label);
                    const remove = document.createElement('button'); remove.type = 'button'; remove.textContent = '×';
                    remove.setAttribute('aria-label', value + ' alıcısını kaldır');
                    remove.onclick = () => { state.values.splice(index, 1); render(); entry.focus(); input.dispatchEvent(new Event('change', {bubbles:true})); };
                    chip.append(remove); chips.append(chip);
                });
            };
            state.commit = () => {
                entry.setCustomValidity(''); validation.textContent = ''; entry.removeAttribute('aria-invalid');
                const values = entry.value.split(',').map(x => x.trim()).filter(Boolean);
                if (!values.length) return true;
                const seen = new Set(fields.flatMap(f => f.value.split(',').map(v => v.trim().toLowerCase())).filter(Boolean));
                for (const value of values) {
                    const probe = document.createElement('input'); probe.type = 'email'; probe.value = value;
                    if (value.length > 256 || !probe.checkValidity() || /[\r\n]/.test(value)) {
                        entry.setCustomValidity('Geçerli bir e-posta adresi girin.'); entry.reportValidity(); return false;
                    }
                    if (seen.has(value.toLowerCase())) { entry.setCustomValidity('Bu adres zaten eklendi.'); entry.reportValidity(); return false; }
                    seen.add(value.toLowerCase());
                }
                if (seen.size > maxRecipients) { entry.setCustomValidity('En fazla ' + maxRecipients + ' alıcı eklenebilir.'); entry.reportValidity(); return false; }
                state.values.push(...values); entry.value = ''; render(); input.dispatchEvent(new Event('change', {bubbles:true})); return true;
            };
            entry.addEventListener('input', () => { entry.setCustomValidity(''); validation.textContent=''; entry.removeAttribute('aria-invalid'); form.dispatchEvent(new Event('change', {bubbles:true})); });
            entry.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ',') { e.preventDefault(); state.commit(); } });
            entry.addEventListener('blur', () => { if (entry.value.trim()) state.commit(); });
            input.addEventListener('input', () => { entry.value=''; entry.setCustomValidity(''); validation.textContent=''; entry.removeAttribute('aria-invalid'); state.values = input.value.split(',').map(x => x.trim()).filter(Boolean); render(); });
            render();
        });
        updateCount();
        form.addEventListener('submit', e => {
            for (const state of entries) if (!state.commit()) { e.preventDefault(); return; }
            const to = fields.find(f => f.name === 'ReceiverEmail');
            if (!e.submitter?.formNoValidate && to && !to.value.trim()) {
                e.preventDefault(); const target = entries.find(x => x.input === to)?.entry;
                target?.setCustomValidity('En az bir alıcı ekleyin.'); target?.reportValidity();
            }
        }, true);
    });
    document.querySelectorAll('[data-attachment-picker]').forEach(picker => {
        const input = picker.querySelector('[type=file]');
        const list = picker.querySelector('[data-new-files]');
        const error = picker.querySelector('[data-file-error]');
        let selected = [];
        const maxCount = Number(picker.dataset.maxCount);
        const maxFileSize = Number(picker.dataset.maxFileSize);
        const maxTotalSize = Number(picker.dataset.maxTotalSize);
        const retained = () => [...picker.querySelectorAll('[data-existing-files] .attachment-card')].filter(row => !row.querySelector('input').checked);
        const sync = () => {
            const data = new DataTransfer(); selected.forEach(file => data.items.add(file)); input.files = data.files;
            list.replaceChildren();
            selected.forEach((file, index) => {
                const card = document.createElement('div'); card.className = 'attachment-card';
                const icon = document.createElement('i');
                const ext = file.name.split('.').pop().toLowerCase();
                icon.className = 'bi ' + (ext === 'pdf' ? 'bi-file-earmark-pdf' : ['png','jpg','jpeg'].includes(ext) ? 'bi-file-earmark-image' : 'bi-file-earmark-text');
                icon.setAttribute('aria-hidden', 'true');
                const info = document.createElement('span'); info.className = 'attachment-info';
                const name = document.createElement('strong'); name.textContent = file.name; name.title = file.name;
                const meta = document.createElement('small'); meta.textContent = ext.toUpperCase() + ' · ' + (file.size / 1024).toFixed(1) + ' KB · Henüz yüklenmedi';
                info.append(name, meta); card.append(icon, info);
                const remove = document.createElement('button'); remove.type = 'button'; remove.textContent = 'Kaldır';
                remove.setAttribute('aria-label', file.name + ' dosyasını kaldır');
                remove.onclick = () => { selected.splice(index,1); error.textContent = validate(selected); sync(); input.focus(); picker.closest('form').dispatchEvent(new Event('change', {bubbles:true})); };
                card.append(remove); list.append(card);
            });
            picker.querySelector('[data-file-count]').textContent = (selected.length + retained().length) + ' / ' + maxCount + ' dosya';
        };
        const validate = files => {
            const old = retained();
            if (files.length + old.length > maxCount) return 'En fazla ' + maxCount + ' dosya ekleyebilirsiniz.';
            if (files.some(f => f.size <= 0 || f.size > maxFileSize)) return 'Dosya başına sınır ' + (maxFileSize / 1024 / 1024) + ' MB; boş dosya eklenemez.';
            if (files.reduce((n,f) => n+f.size,0) + old.reduce((n,r) => n+Number(r.dataset.size),0) > maxTotalSize) return 'Toplam dosya boyutu ' + (maxTotalSize / 1024 / 1024) + ' MB sınırını aşıyor.';
            if (files.some(f => !/\.(pdf|png|jpe?g|txt|csv)$/i.test(f.name))) return 'Bu dosya türüne izin verilmiyor.';
            return '';
        };
        const add = files => {
            const next = [...selected,...files]; const problem = validate(next);
            error.textContent = problem;
            if (!problem) selected = next;
            sync(); picker.closest('form').dispatchEvent(new Event('change', {bubbles:true}));
        };
        input.addEventListener('change', () => add([...input.files]));
        picker.addEventListener('dragover', e => { e.preventDefault(); picker.classList.add('dragover'); });
        picker.addEventListener('dragleave', () => picker.classList.remove('dragover'));
        picker.addEventListener('drop', e => { e.preventDefault(); picker.classList.remove('dragover'); add([...e.dataTransfer.files]); });
        picker.querySelectorAll('[type=checkbox]').forEach(box => box.addEventListener('change', () => { error.textContent = validate(selected); sync(); }));
        picker.closest('form').addEventListener('submit', e => { const problem = validate(selected); error.textContent = problem; if(problem) e.preventDefault(); }, true);
        picker.closest('form').addEventListener('mailora-clear', () => { selected=[]; error.textContent=''; sync(); });
        sync();
    });
})();
