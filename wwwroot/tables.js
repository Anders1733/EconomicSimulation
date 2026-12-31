// ============================================================
// tables.js — рендер таблиц мира: render() (оркестратор + дашборд),
//   жители, бизнесы (+детали), ресурсы, картели, рынок.
// Зависимости: core.js, i18n.js; late-связь: gov.js, ledger.js, charts.js.
// Глобалы: render, renderDebugUI, renderResidents, renderBusinesses,
//          renderBusinessDetails, buildWorkersBlock, renderResources,
//          renderCartels, renderMarket, applyMarketFilters, populateMarketResourceFilter.
// ============================================================

// ---------- Рендер ----------

function populateMarketResourceFilter(world) {
    const sel = document.getElementById('market-resource-filter');
    if (!sel) return;
    if (document.activeElement === sel) return; // пользователь выбирает — не трогаем

    const current = sel.value;
    let html = `<option value="">${escapeHtml(I18N.t('market.allResources'))}</option>`;
    for (const r of world.resources) {
        html += `<option value="${escapeHtml(r.id)}">${escapeHtml(resourceLabel(r.id, r.name))}</option>`;
    }
    sel.innerHTML = html;
    if (world.resources.some(r => r.id === current)) sel.value = current;
}

function applyMarketFilters() {
    state.marketFilters = {
        resourceId: document.getElementById('market-resource-filter')?.value || '',
        sort: document.getElementById('market-sort')?.value || 'quality_desc',
    };
    if (window.__lastState) renderMarket(window.__lastState);
}

function renderMarket(world) {
    const tbody = document.querySelector('#table-market tbody');
    if (!tbody) return;

    const filter = state.marketFilters.resourceId;
    const sortVal = state.marketFilters.sort;

    let listings = (world.market || []).slice();
    if (filter) listings = listings.filter(l => l.resourceId === filter);

    const [field, dir] = sortVal.split('_');
    listings.sort((a, b) => {
        let cmp = 0;
        if (field === 'quality') cmp = a.quality - b.quality;
        else if (field === 'price') cmp = a.price - b.price;
        else if (field === 'stock') cmp = a.stock - b.stock;
        return dir === 'desc' ? -cmp : cmp;
    });

    if (listings.length === 0) {
        tbody.innerHTML = '<tr><td colspan="6" class="muted" style="text-align:center;padding:20px;">' + escapeHtml(I18N.t('market.empty')) + '</td></tr>';
        return;
    }

    tbody.innerHTML = listings.map(l => {
        const stock = Number(l.stock ?? 0);
        const stockClass = stock <= 0 ? 'muted' : '';
        return `
      <tr>
        <td>${escapeHtml(resourceLabel(l.resourceId, l.resourceName))}</td>
        <td>${escapeHtml(l.businessName)}</td>
        <td>${escapeHtml(l.ownerName)}</td>
        <td class="num">${fmtMoney(l.price)}</td>
        <td class="num">${(l.quality ?? 0).toFixed(2)}</td>
        <td class="num ${stockClass}">${stock.toFixed(1)}</td>
      </tr>`;
    }).join('');
}

function render(world) {
    window.__lastState = world;
    populateAccountOptions(world);
    populateMarketResourceFilter(world);
    populateResourceLedgerFilters(world);
    renderMarket(world);
    renderDebugUI(world.debug || {});
    document.getElementById('tick').textContent = world.tick;
    document.getElementById('treasury').textContent = fmtMoney(world.government.treasury);
    document.getElementById('money-supply').textContent = fmtMoney(world.aggregate.moneySupply);
    const ext = Number(world.aggregate.externalSector ?? 0);
    document.getElementById('external-info').textContent =
        ext === 0
            ? I18N.t('aggregate.closedEconomy')
            : I18N.t('aggregate.external', { v: fmtMoney(ext) });
    document.getElementById('residents-count').textContent = world.aggregate.residentCount;
    document.getElementById('businesses-count').textContent = world.aggregate.businessCount;
    document.getElementById('cartels-count').textContent = world.aggregate.cartelCount;
    document.getElementById('avg-money').textContent = fmtMoney(world.aggregate.avgResidentMoney);
    document.getElementById('unemployed-info').textContent =
        I18N.t('aggregate.unemployed', { n: world.aggregate.unemployedCount });
    document.getElementById('vacancies-info').textContent =
        I18N.t('aggregate.vacancies', { n: world.aggregate.vacanciesCount });

    const analytics = world.analytics ?? {};
    document.getElementById('gini').textContent = Number(analytics.gini ?? 0).toFixed(3);
    document.getElementById('unemployment-rate').textContent = Number(analytics.unemploymentRate ?? 0).toFixed(1) + '%';
    document.getElementById('market-hhi').textContent = Number(analytics.marketHhi ?? 0).toFixed(3);
    document.getElementById('price-level').textContent = '×' + Number(analytics.priceLevel ?? 1).toFixed(2);

    renderResidents(world.residents);
    renderBusinesses(world.businesses);
    renderResources(world.resources);
    renderGovernment(world.government);
    renderGovernmentBudget(world.governmentBudget);
    renderCartels(world.cartels);
}

function renderDebugUI(debug) {
    document.querySelectorAll('input[data-debug]').forEach(cb => {
        if (document.activeElement === cb) return;
        cb.checked = !!debug[cb.dataset.debug];
    });

    const banner = document.getElementById('debug-banner');
    if (!banner) return;

    const active = Object.entries(debug)
        .filter(([, v]) => v)
        .map(([k]) => k);

    if (active.length > 0) {
        banner.style.display = 'block';
        const flagLabel = k => I18N.has('debug.flag.' + k) ? I18N.t('debug.flag.' + k) : k;
        document.getElementById('debug-banner-list').textContent = active.map(flagLabel).join(', ');
    } else {
        banner.style.display = 'none';
    }
}

function renderResidents(list) {
    const tbody = document.querySelector('#table-residents tbody');
    const businessesById = new Map((window.__lastState?.businesses ?? []).map(b => [b.id, b]));

    tbody.innerHTML = list.map(r => {
        const work = r.currentJobId == null
            ? '<span class="muted">—</span>'
            : `${escapeHtml(r.currentJobBusinessName ?? '?')}` +
            (r.currentJobIsOwner ? ' <span class="muted">' + escapeHtml(I18N.t('residents.ownerTag')) + '</span>' : '');

        let businessesCell;
        if (r.ownedBusinessIds.length === 0) {
            businessesCell = '0';
        } else {
            const names = r.ownedBusinessIds
                .map(id => businessesById.get(id)?.name ?? `#${id}`)
                .join('\n');
            businessesCell = `<span class="has-businesses" data-businesses="${escapeHtml(names)}">${r.ownedBusinessIds.length}</span>`;
        }

        return `
      <tr>
        <td>${r.id}</td>
        <td>${escapeHtml(r.fullName)}</td>
        <td class="num">${fmtMoney(r.money)}</td>
        <td>${work}</td>
        <td>${businessesCell}</td>
        <td class="num">${r.childrenCount ?? 0}</td>
        <td class="num">${fmtMoney(r.averageIncome ?? 0)}</td>
        <td class="num">${fmtPct(r.attentiveness)}</td>
        <td class="num">${fmtPct(r.education)}</td>
        <td class="num">${fmtPct(r.defectRate)}</td>
        <td class="num">${r.workEfficiency.toFixed(2)}</td>
      </tr>
    `;
    }).join('');
}

function renderBusinesses(list) {
    const tbody = document.querySelector('#table-businesses tbody');
    const residentsById = new Map((window.__lastState?.residents ?? []).map(r => [r.id, r]));

    tbody.innerHTML = list.flatMap(b => {
        const jobs = b.jobs || [];
        const filled = jobs.filter(j => !j.isVacant && !j.isOwnerJob).length;
        const total = jobs.filter(j => !j.isOwnerJob).length;

        const cash = Number(b.cash ?? 0);
        let cashClass = '';
        if (cash < 0) cashClass = 'bad';
        else if (cash < 20) cashClass = 'warn';
        else if (cash > 200) cashClass = 'good';

        const distress = b.distressLevel ?? 0;
        const distressCell = distress > 0
            ? `<span class="badge-distress">⚠ ${distress}</span>`
            : '<span class="muted">—</span>';

        const isExpanded = state.expandedBusinesses.has(b.id);
        const arrow = isExpanded ? '▼' : '▶';

        const mainRow = `
  <tr class="business-row" data-business-id="${b.id}">
    <td><span class="expand-arrow">${arrow}</span> ${b.id}</td>
    <td class="num">${b.ageTicks ?? 0}</td>
    <td>${escapeHtml(b.name)}</td>
    <td>${escapeHtml(b.ownerName)}</td>
    <td>${escapeHtml(b.producesResourceName)}</td>
    <td class="num">${fmtMoney(b.sellingPrice)}</td>
    <td class="num">${(b.quality ?? 0).toFixed(2)}</td>
    <td class="num">${Number(b.stock ?? 0).toFixed(1)}</td>
    <td class="num ${cashClass}">${fmtMoney(cash)}</td>
    <td class="num">${distressCell}</td>
    <td>${filled}/${total}</td>
    <td>${b.cartelId ?? '—'}</td>
  </tr>`;

        const detailsRow = `
  <tr class="business-details-row" data-business-id="${b.id}" ${isExpanded ? '' : 'style="display:none;"'}>
    <td colspan="12">${renderBusinessDetails(b, jobs, residentsById)}</td>
  </tr>`;

        return [mainRow, detailsRow];
    }).join('');

    // Графики баланса раскрытых бизнесов (данные из state.history).
    renderExpandedBusinessCharts();
}

function renderBusinessDetails(b, jobs, residentsById) {
    const workersBlock = (!jobs || jobs.length === 0)
        ? '<div class="muted">' + escapeHtml(I18N.t('business.noWorkers')) + '</div>'
        : buildWorkersBlock(jobs, residentsById);

    const cashChartBlock = `
      <div class="details-header">${escapeHtml(I18N.t('business.balanceHeader'))}</div>
      <canvas id="chart-biz-cash-${b.id}" width="640" height="160"></canvas>
      <div class="chart-meta" id="chart-biz-cash-latest-${b.id}">—</div>`;

    return `<div class="business-details">${workersBlock}${cashChartBlock}</div>`;
}

function buildWorkersBlock(jobs, residentsById) {
    // Порядок: владелец → наёмные работники → вакансии
    const rank = j => j.isOwnerJob ? 0 : (j.isVacant ? 2 : 1);
    const sorted = jobs.slice().sort((a, c) => rank(a) - rank(c));

    const rows = sorted.map(j => {
        if (j.isVacant) {
            return `
        <tr>
          <td><span class="muted">${escapeHtml(I18N.t('business.vacancy'))}</span></td>
          <td class="num">${fmtMoney(j.salary)}</td>
          <td class="num">—</td>
          <td class="num">—</td>
          <td class="num">—</td>
          <td class="num">—</td>
        </tr>`;
        }

        const r = residentsById.get(j.workerId);
        if (!r) {
            return `
        <tr>
          <td>${escapeHtml(j.workerName ?? '?')}</td>
          <td class="num">${j.isOwnerJob ? '<span class="muted">—</span>' : fmtMoney(j.salary)}</td>
          <td class="num">—</td>
          <td class="num">—</td>
          <td class="num">—</td>
          <td class="num">—</td>
        </tr>`;
        }

        const roleLabel = j.isOwnerJob ? ' <span class="badge-owner">' + escapeHtml(I18N.t('business.ownerBadge')) + '</span>' : '';

        return `
      <tr>
        <td>${escapeHtml(j.workerName ?? r.fullName)}${roleLabel}</td>
        <td class="num">${j.isOwnerJob ? '<span class="muted">—</span>' : fmtMoney(j.salary)}</td>
        <td class="num">${fmtPct(r.attentiveness)}</td>
        <td class="num">${fmtPct(r.education)}</td>
        <td class="num">${fmtPct(r.defectRate)}</td>
        <td class="num">${r.workEfficiency.toFixed(2)}</td>
      </tr>`;
    }).join('');

    return `
      <div class="details-header">${escapeHtml(I18N.t('business.workersHeader'))}</div>
      <table class="details-table">
        <thead>
          <tr>
            <th>${escapeHtml(I18N.t('th.worker'))}</th>
            <th class="num">${escapeHtml(I18N.t('th.salary'))}</th>
            <th class="num">${escapeHtml(I18N.t('th.attentiveness'))}</th>
            <th class="num">${escapeHtml(I18N.t('th.education'))}</th>
            <th class="num">${escapeHtml(I18N.t('th.defect'))}</th>
            <th class="num">${escapeHtml(I18N.t('th.efficiency'))}</th>
          </tr>
        </thead>
        <tbody>${rows}</tbody>
      </table>`;
}

function renderResources(list) {
    const tbody = document.querySelector('#table-resources tbody');
    tbody.innerHTML = list.map(r => {
        const market = r.marketPrice === null
            ? '<span class="muted">' + escapeHtml(I18N.t('resources.notProduced')) + '</span>'
            : fmtMoney(r.marketPrice);

        // Подсветка отклонения от базовой цены
        let marketClass = '';
        if (r.marketPrice !== null) {
            if (r.marketPrice > r.basePrice * 1.01) marketClass = 'up';
            else if (r.marketPrice < r.basePrice * 0.99) marketClass = 'down';
        }

        const qualityCell = r.marketQuality == null
            ? '<span class="muted">—</span>'
            : r.marketQuality.toFixed(2);

        const minMax = r.minPrice === null
            ? '—'
            : `${fmtMoney(r.minPrice)} / ${fmtMoney(r.maxPrice)}`;

        return `
      <tr>
        <td>${escapeHtml(r.id)}</td>
        <td>${escapeHtml(resourceLabel(r.id, r.name))}</td>
        <td>${r.type === 'Renewable' ? escapeHtml(I18N.t('resourceType.renewable')) : escapeHtml(I18N.t('resourceType.nonRenewable'))}</td>
        <td class="num">${fmtMoney(r.basePrice)}</td>
        <td class="num ${marketClass}">${market}</td>
        <td class="num">${qualityCell}</td>
        <td class="num">${minMax}</td>
        <td class="num">${r.producersCount}</td>
        <td class="num">${Number(r.availableSupply ?? 0).toFixed(1)}</td>
        <td class="num">${Number(r.worldStock ?? 0).toFixed(1)}</td>
        <td>${r.isBasicConsumptionGood ? '✓' : '—'}</td>
      </tr>
    `;
    }).join('');
}

function renderCartels(list) {
    const tbody = document.querySelector('#table-cartels tbody');
    tbody.innerHTML = list.map(c => `
    <tr>
      <td>${c.id}</td>
      <td>${escapeHtml(c.name)}</td>
      <td class="num">${c.priceMultiplier.toFixed(2)}</td>
      <td>${c.memberNames.map(escapeHtml).join(', ') || '—'}</td>
    </tr>
  `).join('');
}
