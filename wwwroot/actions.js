// ============================================================
// actions.js — действия пользователя: тики, refresh, налоги, казна,
//   подарки, картели, save/load/rebuild, настройки, авто-тик.
// Зависимости: core.js; late-связь: tables.js (render), ledger.js, charts.js.
// Глобалы: refresh, tick, setTax, adjustTreasury, giftResident, createCartel,
//          joinCartel, leaveCartel, saveWorld, rebuildWorld, loadWorld,
//          seedNames, loadSettings, rebuildWithSettings, stopAutoTick, toggleAutoTick,
//          refreshWarnings.
// ============================================================
// ---------- Действия ----------

async function refresh() {
    try { render(await api('/state')); }
    catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
    await maybeRefreshAnalytics();
    await maybeRefreshBusinessCashCharts();
    await refreshWarnings();
}

// Индикатор нарушений денежного инварианта (эндпоинт /api/debug/warnings).
// Пусто — баннер скрыт; при нарушениях показываем последнее сообщение.
async function refreshWarnings() {
    try {
        const w = await api('/debug/warnings');
        const banner = document.getElementById('warn-banner');
        const list = document.getElementById('warn-banner-list');
        if (!banner) return;
        if (w.count > 0) {
            banner.style.display = 'block';
            if (list) list.textContent = w.messages[w.messages.length - 1];
        } else {
            banner.style.display = 'none';
        }
    } catch { /* не критично */ }
}

async function tick(count) {
    try {
        render(await api('/tick', 'POST', { count }));
        await maybeRefreshLedger();
        await maybeRefreshAnalytics();
        await maybeRefreshBusinessCashCharts();
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function setTax(name, rate) {
    try { render(await api('/tax', 'POST', { name, rate })); }
    catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function adjustTreasury(action, amount) {
    try {
        render(await api('/treasury', 'POST', { action, amount }));
        toast(action === 'add' ? I18N.t('toast.treasuryAdded') : I18N.t('toast.treasuryTaken'));
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function giftResident(residentId, amount) {
    try {
        render(await api('/gift', 'POST', { residentId, amount }));
        toast(I18N.t('toast.giftGiven'));
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function createCartel(name, multiplier) {
    try {
        render(await api('/cartel', 'POST', { name, multiplier }));
        toast(I18N.t('toast.cartelCreated'));
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function joinCartel(cartelId, businessId) {
    try {
        render(await api('/cartel/join', 'POST', { cartelId, businessId }));
        toast(I18N.t('toast.cartelJoined'));
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function leaveCartel(businessId) {
    try {
        render(await api('/cartel/leave', 'POST', { businessId }));
        toast(I18N.t('toast.cartelLeft'));
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function saveWorld() {
    try { await api('/world/save', 'POST'); toast(I18N.t('toast.saved')); }
    catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function rebuildWorld() {
    if (!confirm(I18N.t('confirm.rebuild'))) return;

    stopAutoTick();
    state.expandedBusinesses.clear();

    try {
        render(await api('/world/rebuild', 'POST'));
        toast(I18N.t('toast.rebuilt'));
        if (state.currentTab === 'ledger') await maybeRefreshLedger();
        await maybeRefreshAnalytics();
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function loadWorld() {
    stopAutoTick();
    state.expandedBusinesses.clear();

    try {
        render(await api('/world/load', 'POST'));
        toast(I18N.t('toast.loaded'));
        if (state.currentTab === 'ledger') await maybeRefreshLedger();
        await maybeRefreshAnalytics();
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function seedNames() {
    try { await api('/names/seed', 'POST'); toast(I18N.t('toast.namesSeeded')); }
    catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function loadSettings() {
    try {
        const s = await api('/settings');
        const r = document.getElementById('settings-residents');
        const b = document.getElementById('settings-businesses');
        const m = document.getElementById('settings-money');
        const t = document.getElementById('settings-treasury');
        if (r) r.value = s.initialResidents;
        if (b) b.value = s.initialBusinesses;
        if (m) m.value = s.initialResidentMoney;
        if (t) t.value = s.initialTreasury;
    } catch { /* не критично */ }
}

async function rebuildWithSettings() {
    const residents = parseInt(document.getElementById('settings-residents').value);
    const businesses = parseInt(document.getElementById('settings-businesses').value);
    const money = parseFloat(document.getElementById('settings-money').value);
    const treasury = parseFloat(document.getElementById('settings-treasury').value);

    if (isNaN(residents) || isNaN(businesses) || isNaN(money) || isNaN(treasury)) {
        toast(I18N.t('toast.fillAllFields'), true);
        return;
    }

    if (!confirm(I18N.t('confirm.rebuildSettings', { residents, businesses, money, treasury }))) return;

    stopAutoTick();
    state.expandedBusinesses.clear();

    try {
        render(await api('/settings/rebuild', 'POST', {
            initialResidents: residents,
            initialBusinesses: businesses,
            initialResidentMoney: money,
            initialTreasury: treasury
        }));
        toast(I18N.t('toast.rebuiltWithSettings'));
        if (state.currentTab === 'ledger') await maybeRefreshLedger();
    } catch (e) {
        toast(I18N.t('error.prefix') + e.message, true);
    }
}

function stopAutoTick() {
    if (!state.autoTick) return;

    state.autoTick = false;
    if (state.autoTickTimer) {
        clearInterval(state.autoTickTimer);
        state.autoTickTimer = null;
    }

    const btn = document.getElementById('btn-auto');
    const status = document.getElementById('auto-status');
    if (btn) btn.textContent = I18N.t('controls.autoStart');
    if (status) status.textContent = I18N.t('header.autoOff');
}

function toggleAutoTick() {
    if (state.autoTick) {
        stopAutoTick();
        return;
    }

    state.autoTick = true;
    const speed = parseInt(document.getElementById('speed').value);
    state.autoTickTimer = setInterval(() => tick(1), speed);

    document.getElementById('btn-auto').textContent = I18N.t('controls.autoStop');
    document.getElementById('auto-status').textContent = I18N.t('header.autoOn');
}

