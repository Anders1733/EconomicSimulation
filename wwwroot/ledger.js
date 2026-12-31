// ============================================================
// ledger.js — журналы денег и ресурсов: фильтры (MultiSelect),
//   рендер записей/сводок, переключение режимов.
// Зависимости: core.js, multiselect.js, i18n.js; late-связь: tables.js (render).
// Глобалы: refreshLedger, loadLedgerFilters, renderLedger, renderLedgerSummary,
//          directionClass, accountLabel, populateAccountOptions, maybeRefreshLedger,
//          populateResourceLedgerFilters, loadResourceLedgerFilters, refreshResourceLedger,
//          renderResourceLedger, renderResourceLedgerSummary, switchLedgerMode.
// ============================================================

// ---------- Ledger ----------

async function refreshLedger() {
    const from = document.getElementById('ledger-from').value;
    const to = document.getElementById('ledger-to').value;
    const limit = document.getElementById('ledger-limit').value;

    const params = new URLSearchParams();
    if (from) params.set('from', from);
    if (to) params.set('to', to);

    if (accountMs) accountMs.getSelected().forEach(a => params.append('account', a));
    if (reasonMs) reasonMs.getSelected().forEach(r => params.append('reason', r));

    params.set('limit', limit);

    try {
        const [result, summary] = await Promise.all([
            api('/ledger?' + params.toString()),
            api('/ledger/summary')
        ]);
        renderLedger(result);
        renderLedgerSummary(summary);
    } catch (e) {
        toast(I18N.t('ledger.errorPrefix') + e.message, true);
    }
}

async function loadLedgerFilters() {
    if (state.ledgerLoadedOnce) return;
    try {
        const filters = await api('/ledger/filters');
        state.moneyReasons = filters.reasons;
        if (reasonMs) {
            reasonMs.setOptions(filters.reasons.map(r => ({ value: r, label: reasonLabel(r) })));
        }
        state.ledgerLoadedOnce = true;
    } catch (e) {
        toast(I18N.t('ledger.filtersErrorPrefix') + e.message, true);
    }
}

function renderLedgerSummary(summary) {
    document.getElementById('ledger-summary-tick').textContent = summary.tick;
    document.getElementById('ledger-summary-ms').textContent = fmtMoney(summary.totalMoneySupply);
    document.getElementById('ledger-summary-current').textContent = summary.ledgerEntriesCurrentTick;
    document.getElementById('ledger-summary-total').textContent = summary.ledgerEntriesTotal;

    const breakdown = document.getElementById('ledger-breakdown');
    const entries = Object.entries(summary.currentTickByReason)
        .sort((a, b) => b[1] - a[1]);

    if (entries.length === 0) {
        breakdown.innerHTML = '<span class="muted">' + escapeHtml(I18N.t('ledger.noCurrentEntries')) + '</span>';
        return;
    }

    breakdown.innerHTML = entries.map(([reason, amount]) =>
        `<span class="breakdown-chip">
       <span class="reason">${escapeHtml(reasonLabel(reason))}</span>
       <span class="amount">${fmtMoney(amount)}</span>
     </span>`
    ).join('');
}

function renderLedger(result) {
    const tbody = document.querySelector('#table-ledger tbody');
    const meta = document.getElementById('ledger-meta');

    if (result.entries.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" class="muted" style="text-align:center;padding:20px;">' + escapeHtml(I18N.t('ledger.empty')) + '</td></tr>';
        meta.textContent = result.totalMatching === 0
            ? ''
            : I18N.t('ledger.meta', { shown: 0, total: result.totalMatching });
        return;
    }

    // Показываем новые сверху
    const entries = result.entries.slice().reverse();

    tbody.innerHTML = entries.map(e => {
        const dir = directionClass(e);
        return `
      <tr>
        <td class="num">${e.tick}</td>
        <td>${accountLabel(e.from)}</td>
        <td class="arrow">→</td>
        <td>${accountLabel(e.to)}</td>
        <td class="num ${dir}"><span class="amount">${fmtMoney(e.amount)}</span></td>
        <td class="reason">${escapeHtml(reasonLabel(e.reason))}</td>
        <td class="source">${escapeHtml(e.source)}</td>
      </tr>
    `;
    }).join('');

    meta.textContent = result.totalMatching > result.count
        ? I18N.t('ledger.metaLimited', { shown: result.count, total: result.totalMatching, limit: result.count })
        : I18N.t('ledger.meta', { shown: result.count, total: result.totalMatching });
}

function directionClass(e) {
    if (VIRTUAL_SINKS.has(e.to)) return 'dir-burn';
    if (VIRTUAL_SOURCES.has(e.from)) return 'dir-emit';

    if (e.to === 'gov') return 'dir-tax';
    if (e.from === 'gov') return 'dir-spend';
    return 'dir-transfer';
}

function accountLabel(account) {
    if (!account) return '—';

    if (account === 'gov') return `<span class="breakdown-chip">${escapeHtml(I18N.t('account.gov'))}</span>`;
    if (account === 'ext') return `<span class="breakdown-chip">${escapeHtml(I18N.t('account.ext'))}</span>`;
    if (account === 'emission') return `<span class="breakdown-chip">${escapeHtml(I18N.t('account.emission'))}</span>`;
    if (account === 'burned') return `<span class="breakdown-chip">${escapeHtml(I18N.t('account.burned'))}</span>`;
    if (account === 'initial') return `<span class="breakdown-chip">${escapeHtml(I18N.t('account.initial'))}</span>`;

    if (account.startsWith('res:')) {
        const id = parseInt(account.slice(4));
        const r = window.__lastState?.residents?.find(x => x.id === id);
        return r
            ? `<strong>${escapeHtml(r.fullName)}</strong> <span class="muted">#${id}</span>`
            : `<span class="muted">${escapeHtml(I18N.t('account.residentPrefix'))}${id}</span>`;
    }

    if (account.startsWith('biz:')) {
        const id = parseInt(account.slice(4));
        const b = window.__lastState?.businesses?.find(x => x.id === id);
        return b
            ? `<strong>${escapeHtml(b.name)}</strong> <span class="muted">#${id}</span>`
            : `<span class="muted">${escapeHtml(I18N.t('account.businessPrefix'))}${id}</span>`;
    }

    return escapeHtml(account);
}

function populateAccountOptions(world) {
    if (!accountMs) return;
    if (accountMs.root.contains(document.activeElement)) return;

    const opts = [
        { value: 'gov', label: I18N.t('account.gov') },
        { value: 'ext', label: I18N.t('account.ext') },
        { value: 'emission', label: I18N.t('account.emission') },
        { value: 'burned', label: I18N.t('account.burned') },
        { value: 'initial', label: I18N.t('account.initial') },
        ...world.residents.map(r => ({ value: `res:${r.id}`, label: r.fullName })),
        ...world.businesses.map(b => ({ value: `biz:${b.id}`, label: b.name }))
    ];

    accountMs.setOptions(opts);
}

async function maybeRefreshLedger() {
    if (state.currentTab !== 'ledger') return;
    if (state.ledgerMode === 'money') {
        initLedgerMultiSelects();
        await loadLedgerFilters();
        await refreshLedger();
    } else {
        await loadResourceLedgerFilters();
        await refreshResourceLedger();
    }
}

// ---------- Resource Ledger ----------

function populateResourceLedgerFilters(world) {
    if (!resBizMs || !resResourceMs) return;

    // Не перерисовываем, пока пользователь ищет внутри компонента.
    if (!resBizMs.root.contains(document.activeElement)) {
        resBizMs.setOptions(world.businesses.map(b => ({ value: String(b.id), label: `${b.name} (#${b.id})` })));
    }
    if (!resResourceMs.root.contains(document.activeElement)) {
        resResourceMs.setOptions(world.resources.map(r => ({ value: r.id, label: resourceLabel(r.id, r.name) })));
    }
}

async function loadResourceLedgerFilters() {
    initResourceLedgerMultiSelects();
    if (state.resourceLedgerLoadedOnce) return;
    try {
        const filters = await api('/resource-ledger/filters');
        state.resourceReasons = filters.reasons;
        if (resReasonMs) {
            resReasonMs.setOptions(filters.reasons.map(r => ({ value: r, label: reasonLabel(r) })));
        }
        state.resourceLedgerLoadedOnce = true;
    } catch (e) {
        toast(I18N.t('ledger.resFiltersErrorPrefix') + e.message, true);
    }
}

async function refreshResourceLedger() {
    const from = document.getElementById('res-ledger-from').value;
    const to = document.getElementById('res-ledger-to').value;
    const limit = document.getElementById('res-ledger-limit').value;

    const params = new URLSearchParams();
    if (from) params.set('from', from);
    if (to) params.set('to', to);

    // Множественный выбор — как у денежного журнала: повторяющиеся параметры.
    if (resBizMs) resBizMs.getSelected().forEach(id => params.append('businessId', id));
    if (resResourceMs) resResourceMs.getSelected().forEach(r => params.append('resourceId', r));
    if (resReasonMs) resReasonMs.getSelected().forEach(r => params.append('reason', r));

    params.set('limit', limit);

    try {
        const [result, summary] = await Promise.all([
            api('/resource-ledger?' + params.toString()),
            api('/resource-ledger/summary')
        ]);
        renderResourceLedger(result);
        renderResourceLedgerSummary(summary);
    } catch (e) {
        toast(I18N.t('ledger.resErrorPrefix') + e.message, true);
    }
}

function renderResourceLedgerSummary(summary) {
    document.getElementById('res-ledger-summary-tick').textContent = summary.tick;
    document.getElementById('res-ledger-summary-current').textContent = summary.currentTickEntries;
    document.getElementById('res-ledger-summary-total').textContent = summary.totalEntries;

    const breakdown = document.getElementById('res-ledger-breakdown');
    const entries = Object.entries(summary.currentTickByReason)
        .sort((a, b) => Math.abs(b[1]) - Math.abs(a[1]));

    if (entries.length === 0) {
        breakdown.innerHTML = '<span class="muted">' + escapeHtml(I18N.t('ledger.noCurrentEntries')) + '</span>';
        return;
    }

    breakdown.innerHTML = entries.map(([reason, delta]) =>
        `<span class="breakdown-chip">
            <span class="reason">${escapeHtml(reasonLabel(reason))}</span>
            <span class="amount">${delta > 0 ? '+' : ''}${delta.toFixed(2)}</span>
        </span>`
    ).join('');
}

function renderResourceLedger(result) {
    const tbody = document.querySelector('#table-resource-ledger tbody');
    const meta = document.getElementById('res-ledger-meta');

    if (result.entries.length === 0) {
        tbody.innerHTML = '<tr><td colspan="6" class="muted" style="text-align:center;padding:20px;">' + escapeHtml(I18N.t('ledger.empty')) + '</td></tr>';
        meta.textContent = result.totalMatching === 0 ? '' : I18N.t('ledger.meta', { shown: 0, total: result.totalMatching });
        return;
    }

    const entries = result.entries.slice().reverse();

    tbody.innerHTML = entries.map(e => {
        const cls = e.delta > 0 ? 'delta-plus' : (e.delta < 0 ? 'delta-minus' : '');
        const sign = e.delta > 0 ? '+' : '';
        return `
      <tr>
        <td class="num">${e.tick}</td>
        <td>${escapeHtml(e.businessName)} <span class="muted">#${e.businessId}</span></td>
        <td>${escapeHtml(resourceLabel(e.resourceId, e.resourceName))} <span class="muted">${escapeHtml(e.resourceId)}</span></td>
        <td class="num ${cls}">${sign}${e.delta.toFixed(2)}</td>
        <td class="reason">${escapeHtml(reasonLabel(e.reason))}</td>
        <td class="source">${escapeHtml(e.source)}</td>
      </tr>`;
    }).join('');

    meta.textContent = result.totalMatching > result.count
        ? I18N.t('ledger.metaLimited', { shown: result.count, total: result.totalMatching, limit: result.count })
        : I18N.t('ledger.meta', { shown: result.count, total: result.totalMatching });
}

async function switchLedgerMode(mode) {
    if (state.ledgerMode === mode) return;
    state.ledgerMode = mode;

    document.getElementById('btn-ledger-mode-money')
        .classList.toggle('primary', mode === 'money');
    document.getElementById('btn-ledger-mode-resources')
        .classList.toggle('primary', mode === 'resources');

    document.getElementById('ledger-money-section').style.display = mode === 'money' ? '' : 'none';
    document.getElementById('ledger-resources-section').style.display = mode === 'resources' ? '' : 'none';

    if (mode === 'resources') {
        await loadResourceLedgerFilters();
        await refreshResourceLedger();
    } else {
        await loadLedgerFilters();
        await refreshLedger();
    }
}

