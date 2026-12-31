// ============================================================
// charts.js — графики: аналитика (история метрик) и баланс бизнеса.
// Зависимости: core.js (state, api, fmtMoney, escapeHtml), i18n.js.
// Глобалы: CHART_COLORS, drawChart, renderChartLegend, renderAnalyticsCharts,
//          refreshAnalytics, maybeRefreshAnalytics, renderExpandedBusinessCharts,
//          drawBusinessCashChart, ensureHistoryLoaded, maybeRefreshBusinessCashCharts.
// ============================================================

// ---------- График баланса раскрытого бизнеса ----------

function renderExpandedBusinessCharts() {
    const businesses = window.__lastState?.businesses ?? [];
    for (const b of businesses) {
        if (state.expandedBusinesses.has(b.id))
            drawBusinessCashChart(b);
    }
}

function drawBusinessCashChart(b) {
    const pts = state.history?.points ?? [];
    const ticks = pts.map(p => p.tick);
    const values = pts.map(p => {
        const v = p.businessCash?.[b.id];
        return typeof v === 'number' ? Number(v) : null;
    });

    drawChart(`chart-biz-cash-${b.id}`,
        [{ label: b.name, color: CHART_COLORS[0], values }], ticks);

    const latestEl = document.getElementById(`chart-biz-cash-latest-${b.id}`);
    if (!latestEl) return;

    let lastVal = null;
    for (let i = values.length - 1; i >= 0; i--)
        if (typeof values[i] === 'number') { lastVal = values[i]; break; }

    latestEl.textContent = typeof lastVal === 'number'
        ? I18N.t('analytics.latest', { v: fmtMoney(lastVal) })
        : I18N.t('analytics.noData');
}

async function ensureHistoryLoaded() {
    if (state.history) return;
    try { state.history = await api('/history'); } catch { /* история не критична */ }
}

async function maybeRefreshBusinessCashCharts() {
    if (state.expandedBusinesses.size === 0) return;
    try { state.history = await api('/history'); } catch { return; }
    renderExpandedBusinessCharts();
}

// ---------- Аналитика: история и графики ----------

const CHART_COLORS = ['#4fc3f7', '#81c784', '#ffb74d', '#e57373', '#ba68c8', '#64b5f6', '#f06292', '#ffd54f'];

async function refreshAnalytics() {
    try {
        state.history = await api('/history');
        renderAnalyticsCharts();
    } catch (e) { toast(I18N.t('error.prefix') + e.message, true); }
}

async function maybeRefreshAnalytics() {
    if (state.currentTab !== 'analytics') return;
    await refreshAnalytics();
}

function drawChart(canvasId, series, ticks) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    const W = canvas.width, H = canvas.height;
    const padL = 6, padR = 6, padT = 8, padB = 14;
    ctx.clearRect(0, 0, W, H);

    const numeric = series.flatMap(s => s.values).filter(v => typeof v === 'number');
    if (numeric.length === 0 || ticks.length === 0) {
        ctx.fillStyle = '#e6edf3';
        ctx.font = '13px sans-serif';
        ctx.fillText(I18N.t('analytics.noData'), 10, H / 2);
        return;
    }

    const tMin = Math.min(...ticks), tMax = Math.max(...ticks);
    const span = (tMax - tMin) || 1;
    let vMin = Math.min(...numeric), vMax = Math.max(...numeric);
    if (vMax - vMin < 1e-9) { vMin -= 0.5; vMax += 0.5; }
    else { const pad = (vMax - vMin) * 0.1; vMin -= pad; vMax += pad; }

    ctx.strokeStyle = '#2c3641';
    ctx.beginPath();
    ctx.moveTo(padL, H - padB);
    ctx.lineTo(W - padR, H - padB);
    ctx.stroke();

    const X = t => padL + (t - tMin) / span * (W - padL - padR);
    const Y = v => padT + (vMax - v) / (vMax - vMin) * (H - padT - padB);

    for (const s of series) {
        ctx.strokeStyle = s.color;
        ctx.lineWidth = 1.5;
        ctx.beginPath();
        let started = false;
        for (let i = 0; i < s.values.length && i < ticks.length; i++) {
            const v = s.values[i];
            if (typeof v !== 'number') continue;
            const x = X(ticks[i]), y = Y(v);
            if (!started) { ctx.moveTo(x, y); started = true; }
            else ctx.lineTo(x, y);
        }
        ctx.stroke();
    }
}

function renderChartLegend(elementId, series) {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.innerHTML = series.map(s =>
        `<span class="legend-item"><span class="legend-swatch" style="background:${s.color}"></span>${escapeHtml(s.label)}</span>`
    ).join('');
}

function renderAnalyticsCharts() {
    const h = state.history;
    const pts = h?.points ?? [];
    const meta = document.getElementById('analytics-meta');
    if (meta) {
        meta.textContent = pts.length
            ? I18N.t('analytics.meta', { from: pts[0].tick, to: pts[pts.length - 1].tick, count: h.count })
            : I18N.t('analytics.empty');
    }

    const ticks = pts.map(p => p.tick);
    const money = pts.map(p => Number(p.moneySupply));
    const unemp = pts.map(p => Number(p.unemploymentRate));
    const gini = pts.map(p => Number(p.gini));
    const priceLevel = pts.map(p => Number(p.priceLevel));
    const inflation = priceLevel.map((v, i) =>
        i === 0 || Math.abs(priceLevel[i - 1]) < 1e-9
            ? null
            : (v - priceLevel[i - 1]) / Math.abs(priceLevel[i - 1]) * 100);

    drawChart('chart-money', [{ label: '', color: CHART_COLORS[0], values: money }], ticks);
    drawChart('chart-unemployment', [{ label: '', color: CHART_COLORS[1], values: unemp }], ticks);
    drawChart('chart-gini', [{ label: '', color: CHART_COLORS[2], values: gini }], ticks);
    drawChart('chart-price-level', [{ label: '', color: CHART_COLORS[3], values: priceLevel }], ticks);
    drawChart('chart-inflation', [{ label: '', color: CHART_COLORS[4], values: inflation }], ticks);

    // Цены по ресурсам — несколько линий с легендой.
    const names = {};
    (window.__lastState?.resources ?? []).forEach(r => { names[r.id] = r.name; });
    const resIds = [...new Set(pts.flatMap(p => Object.keys(p.prices ?? {})))];
    const priceSeries = resIds.map((id, k) => ({
        label: resourceLabel(id, names[id] ?? id),
        color: CHART_COLORS[k % CHART_COLORS.length],
        values: pts.map(p => (p.prices ?? {})[id] ?? null)
    }));
    drawChart('chart-prices', priceSeries, ticks);
    renderChartLegend('chart-prices-legend', priceSeries);

    // Посл. значения для однолинейных графиков.
    const last = pts.length ? pts[pts.length - 1] : null;
    const setLatest = (id, text) => { const el = document.getElementById(id); if (el) el.textContent = text; };
    setLatest('chart-money-latest', last ? I18N.t('analytics.latest', { v: fmtMoney(last.moneySupply) }) : '—');
    setLatest('chart-unemployment-latest', last ? I18N.t('analytics.latest', { v: Number(last.unemploymentRate).toFixed(1) + '%' }) : '—');
    setLatest('chart-gini-latest', last ? I18N.t('analytics.latest', { v: Number(last.gini).toFixed(3) }) : '—');
    setLatest('chart-price-level-latest', last ? I18N.t('analytics.latest', { v: '×' + Number(last.priceLevel).toFixed(2) }) : '—');
    const lastInfl = inflation.length ? inflation[inflation.length - 1] : null;
    setLatest('chart-inflation-latest',
        typeof lastInfl === 'number' && !Number.isNaN(lastInfl)
            ? I18N.t('analytics.latest', { v: Number(lastInfl).toFixed(2) + '%' })
            : '—');
}
