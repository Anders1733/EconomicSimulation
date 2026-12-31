// ============================================================
// core.js — ядро UI: состояние (state), API-обёртка, форматтеры, утилиты.
// Зависимости: i18n.js (I18N).
// Глобалы: state, api, toast, fmtMoney, fmtPct, escapeHtml,
//          reasonLabel, resourceLabel, VIRTUAL_SOURCES, VIRTUAL_SINKS.
// ============================================================
const state = {
    autoTick: false,
    autoTickTimer: null,
    currentTab: 'residents',
    ledgerLoadedOnce: false,
    expandedBusinesses: new Set(),
    marketFilters: { resourceId: '', sort: 'quality_desc' },
    ledgerMode: 'money',
    resourceLedgerLoadedOnce: false,
    moneyReasons: null,
    resourceReasons: null,
    history: null,
};

const VIRTUAL_SOURCES = new Set(['emission', 'initial']);
const VIRTUAL_SINKS = new Set(['burned']);

// Локализуемая подпись причины движения денег/ресурсов (ключ 'reason.<Name>' в i18n.js).
// Если перевода нет — показываем канонное имя из API.
function reasonLabel(name) {
    const key = 'reason.' + name;
    return I18N.has(key) ? I18N.t(key) : name;
}

// Локализуемое имя ресурса по id (ключ 'resource.<id>'); иначе — имя из мира.
function resourceLabel(id, name) {
    const key = 'resource.' + id;
    return I18N.has(key) ? I18N.t(key) : name;
}

// ---------- API ----------

async function api(path, method = 'GET', body = null) {
    const opts = { method, headers: {} };
    if (body !== null) {
        opts.headers['Content-Type'] = 'application/json';
        opts.body = JSON.stringify(body);
    }
    const res = await fetch('/api' + path, opts);
    if (!res.ok) {
        let msg = res.statusText;
        try {
            const j = await res.json();
            if (j?.error) msg = j.error;
        } catch { }
        throw new Error(msg);
    }
    return res.json();
}

// ---------- Утилиты ----------

function toast(message, isError = false) {
    const el = document.getElementById('toast');
    el.textContent = message;
    el.classList.toggle('error', isError);
    el.classList.add('visible');
    clearTimeout(toast._timer);
    toast._timer = setTimeout(() => el.classList.remove('visible'), 2500);
}

function fmtMoney(v) { return Number(v).toFixed(2); }
function fmtPct(v) { return (Number(v) * 100).toFixed(1) + '%'; }

function escapeHtml(s) {
    return String(s).replace(/[&<>"']/g, c => ({
        '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    }[c]));
}
