// ============================================================
// wire.js — связывание событий, локализация (applyLocale) и bootstrap.
// Загружается ПОСЛЕДНИМ: вызывает все модули в рантайме (init()).
// Зависимости: core.js, multiselect.js, charts.js, tables.js, gov.js,
//   ledger.js, actions.js, i18n.js.
// Глобалы: wireEvents, applyLocale, init.
// ============================================================
// ---------- Связывание событий ----------

function wireEvents() {
    document.getElementById('btn-tick-1').addEventListener('click', () => tick(1));
    document.querySelector('#table-businesses tbody').addEventListener('click', async e => {
        const row = e.target.closest('tr.business-row');
        if (!row) return;

        const id = parseInt(row.dataset.businessId);
        if (isNaN(id)) return;

        const expanded = !state.expandedBusinesses.has(id);
        if (expanded) state.expandedBusinesses.add(id);
        else state.expandedBusinesses.delete(id);

        const detailsRow = document.querySelector(
            `tr.business-details-row[data-business-id="${id}"]`);
        if (detailsRow) detailsRow.style.display = expanded ? '' : 'none';

        const arrow = row.querySelector('.expand-arrow');
        if (arrow) arrow.textContent = expanded ? '▼' : '▶';

        // При раскрытии рисуем график баланса (подгружаем историю, если ещё не загружена).
        if (expanded) {
            await ensureHistoryLoaded();
            const biz = (window.__lastState?.businesses ?? []).find(x => x.id === id);
            if (biz) drawBusinessCashChart(biz);
        }
    });
    document.getElementById('btn-tick-10').addEventListener('click', () => tick(10));
    document.getElementById('btn-tick-100').addEventListener('click', () => tick(100));
    document.getElementById('btn-auto').addEventListener('click', toggleAutoTick);
    document.getElementById('btn-save').addEventListener('click', saveWorld);
    document.getElementById('btn-load').addEventListener('click', loadWorld);
    document.getElementById('btn-seed').addEventListener('click', seedNames);
    document.getElementById('btn-rebuild').addEventListener('click', rebuildWorld);
    document.getElementById('btn-settings-rebuild').addEventListener('click', rebuildWithSettings);
    document.getElementById('btn-market-apply').addEventListener('click', applyMarketFilters);

    document.getElementById('btn-treasury-add').addEventListener('click', () => {
        const amt = parseFloat(document.getElementById('treasury-amount').value);
        if (!isNaN(amt)) adjustTreasury('add', amt);
    });
    document.getElementById('btn-treasury-take').addEventListener('click', () => {
        const amt = parseFloat(document.getElementById('treasury-amount').value);
        if (!isNaN(amt)) adjustTreasury('take', amt);
    });

    document.getElementById('btn-gift').addEventListener('click', () => {
        const id = parseInt(document.getElementById('gift-resident-id').value);
        const amt = parseFloat(document.getElementById('gift-amount').value);
        if (!isNaN(id) && !isNaN(amt)) giftResident(id, amt);
    });

    document.getElementById('btn-cartel-create').addEventListener('click', () => {
        const name = document.getElementById('cartel-name').value.trim();
        const mult = parseFloat(document.getElementById('cartel-mult').value);
        if (name && !isNaN(mult)) createCartel(name, mult);
    });
    document.getElementById('btn-cartel-join').addEventListener('click', () => {
        const cid = parseInt(document.getElementById('cartel-join-cartel-id').value);
        const bid = parseInt(document.getElementById('cartel-join-business-id').value);
        if (!isNaN(cid) && !isNaN(bid)) joinCartel(cid, bid);
    });
    document.getElementById('btn-cartel-leave').addEventListener('click', () => {
        const bid = parseInt(document.getElementById('cartel-leave-business-id').value);
        if (!isNaN(bid)) leaveCartel(bid);
    });

    document.querySelectorAll('.tab').forEach(tab => {
        tab.addEventListener('click', async () => {
            document.querySelectorAll('.tab').forEach(t => t.classList.remove('active'));
            document.querySelectorAll('.tab-panel').forEach(p => p.classList.remove('active'));
            tab.classList.add('active');
            document.getElementById('panel-' + tab.dataset.tab).classList.add('active');
            state.currentTab = tab.dataset.tab;

            if (tab.dataset.tab === 'ledger') {
                await maybeRefreshLedger();
            } else if (tab.dataset.tab === 'analytics') {
                await refreshAnalytics();
            }
        });
    });

    document.getElementById('btn-ledger-apply').addEventListener('click', async () => {
        await loadLedgerFilters();
        await refreshLedger();
    });

    document.getElementById('btn-ledger-reset').addEventListener('click', async () => {
        document.getElementById('ledger-from').value = '';
        document.getElementById('ledger-to').value = '';
        document.getElementById('ledger-limit').value = '500';
        if (accountMs) accountMs.clear();
        if (reasonMs) reasonMs.clear();
        await loadLedgerFilters();
        await refreshLedger();
    });

    document.getElementById('btn-ledger-mode-money')
        .addEventListener('click', () => switchLedgerMode('money'));
    document.getElementById('btn-ledger-mode-resources')
        .addEventListener('click', () => switchLedgerMode('resources'));

    document.getElementById('btn-res-ledger-apply')
        .addEventListener('click', async () => {
            await loadResourceLedgerFilters();
            await refreshResourceLedger();
        });

    document.getElementById('btn-res-ledger-reset')
        .addEventListener('click', async () => {
            document.getElementById('res-ledger-from').value = '';
            document.getElementById('res-ledger-to').value = '';
            document.getElementById('res-ledger-limit').value = '500';
            if (resBizMs) resBizMs.clear();
            if (resResourceMs) resResourceMs.clear();
            if (resReasonMs) resReasonMs.clear();
            await loadResourceLedgerFilters();
            await refreshResourceLedger();
        });

    document.getElementById('btn-clear-resource-ledger')
        .addEventListener('click', async () => {
            try {
                render(await api('/debug/clear-resource-ledger', 'POST'));
                toast(I18N.t('toast.resLedgerCleared'));
                if (state.currentTab === 'ledger' && state.ledgerMode === 'resources')
                    await refreshResourceLedger();
            } catch (err) {
                toast(I18N.t('error.prefix') + err.message, true);
            }
        });

    document.querySelectorAll('input[data-debug]').forEach(cb => {
        cb.addEventListener('change', async e => {
            try {
                const payload = {};
                payload[e.target.dataset.debug] = e.target.checked;
                render(await api('/debug/flags', 'POST', payload));
                toast(`Debug: ${e.target.dataset.debug} = ${e.target.checked}`);
            } catch (err) {
                toast(I18N.t('error.prefix') + err.message, true);
            }
        });
    });

    document.getElementById('btn-clear-ledger').addEventListener('click', async () => {
        try {
            render(await api('/debug/clear-ledger', 'POST'));
            toast(I18N.t('toast.ledgerCleared'));
            if (state.currentTab === 'ledger') await maybeRefreshLedger();
        } catch (err) {
            toast(I18N.t('error.prefix') + err.message, true);
        }
    });
}

// ---------- Локализация ----------

// Перерендер динамической части UI при смене локали:
// статический DOM переводит i18n.js, таблицы/чипы/тосты — этот вызов.
function applyLocale() {
    // Плейсхолдеры MultiSelect (выбор пользователя сбрасывать не нужно).
    if (accountMs) { accountMs.placeholder = I18N.t('filter.allAccounts'); accountMs.renderChips(); }
    if (reasonMs) { reasonMs.placeholder = I18N.t('filter.allReasons'); reasonMs.renderChips(); }
    if (resBizMs) { resBizMs.placeholder = I18N.t('filter.allBusinesses'); resBizMs.renderChips(); }
    if (resResourceMs) { resResourceMs.placeholder = I18N.t('filter.allResources'); resResourceMs.renderChips(); }
    if (resReasonMs) { resReasonMs.placeholder = I18N.t('filter.allReasons'); resReasonMs.renderChips(); }

    // Опции «Причина» — заново с подписями текущей локали (значения остаются каноническими).
    if (reasonMs && state.moneyReasons) {
        reasonMs.setOptions(state.moneyReasons.map(r => ({ value: r, label: reasonLabel(r) })));
    }
    if (resReasonMs && state.resourceReasons) {
        resReasonMs.setOptions(state.resourceReasons.map(r => ({ value: r, label: reasonLabel(r) })));
    }

    // Текст кнопки авто-тика и статус зависят от состояния — их не трогает data-i18n.
    const btn = document.getElementById('btn-auto');
    if (btn) btn.textContent = state.autoTick ? I18N.t('controls.autoStop') : I18N.t('controls.autoStart');
    const status = document.getElementById('auto-status');
    if (status) status.textContent = state.autoTick ? I18N.t('header.autoOn') : I18N.t('header.autoOff');

    if (window.__lastState) render(window.__lastState);
    if (state.currentTab === 'ledger') maybeRefreshLedger();
    if (state.currentTab === 'analytics') renderAnalyticsCharts();
}

async function init() {
    wireEvents();
    I18N.onChange = applyLocale;
    await loadSettings();
    await refresh();
    // Тексты, зависящие от состояния (i18n.js их не переводит).
    applyLocale();
    // Периодическое обновление, если авто-тик выключен
    setInterval(() => { if (!state.autoTick) refresh(); }, 5000);
}

init();
