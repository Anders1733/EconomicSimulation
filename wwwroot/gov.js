// ============================================================
// gov.js — панель государства: слайдеры налогов, абсолютные сборы,
//   ценовые ограничения (пол/потолок) и бюджет (окна 1/10/30 тиков).
// Зависимости: core.js, i18n.js; late-связь: actions.js (setTax), tables.js (render).
// Глобалы: renderGovernment, renderGovernmentBudget.
// ============================================================

function renderGovernment(gov) {
    // --- Процентные налоги (слайдеры) ---
    const taxContainer = document.getElementById('tax-controls');
    const existingSliders = taxContainer.querySelectorAll('input[data-tax]');
    const expectedCount = Object.keys(gov.taxRates).length;

    if (existingSliders.length === 0 || existingSliders.length !== expectedCount) {
        taxContainer.innerHTML = Object.entries(gov.taxRates).map(([name, rate]) => `
    <div class="tax-row">
      <label>${escapeHtml(reasonLabel(name))}</label>
      <input type="range" min="0" max="1" step="0.01" value="${rate}" data-tax="${escapeHtml(name)}">
      <span class="tax-value">${fmtPct(rate)}</span>
    </div>
  `).join('');

        taxContainer.querySelectorAll('input[data-tax]').forEach(input => {
            const valueLabel = input.nextElementSibling;
            input.addEventListener('input', e => {
                valueLabel.textContent = fmtPct(parseFloat(e.target.value));
            });
            input.addEventListener('change', async e => {
                await setTax(e.target.dataset.tax, parseFloat(e.target.value));
            });
        });
    } else {
        // Перестраивать слайдеры не нужно — только обновляем значения тех, что не в фокусе.
        existingSliders.forEach(input => {
            if (document.activeElement === input) return;
            const name = input.dataset.tax;
            const rate = gov.taxRates[name];
            if (rate === undefined) return;
            input.value = rate;
            const label = input.nextElementSibling;
            if (label) label.textContent = fmtPct(rate);
            const nameEl = input.previousElementSibling;
            if (nameEl) nameEl.textContent = reasonLabel(name);
        });
    }

    // --- Абсолютные поля (числовые input) ---
    const absInputs = document.querySelectorAll('input[data-gov]');
    absInputs.forEach(input => {
        const key = input.dataset.gov;

        // Не перезаписываем значение, пока пользователь в нём печатает.
        if (document.activeElement !== input) {
            input.value = gov[key] ?? 0;
        }

        input.onchange = async e => {
            const val = parseFloat(e.target.value);
            if (isNaN(val)) return;
            try {
                const payload = {}; payload[key] = val;
                render(await api('/government', 'POST', payload));
                toast(`${key} = ${val}`);
            } catch (err) { toast(I18N.t('error.prefix') + err.message, true); }
        };
    });

    // --- Ценовые ограничения по ресурсам ---
    const priceTbody = document.querySelector('#table-price-control tbody');
    const resources = window.__lastState?.resources ?? [];

    const existingRows = Array.from(priceTbody.querySelectorAll('tr'));
    const sameResources = existingRows.length === resources.length &&
        resources.every((res, i) => existingRows[i].dataset.resourceId === res.id);

    if (!sameResources) {
        priceTbody.innerHTML = '';
        resources.forEach(res => {
            const tr = document.createElement('tr');
            tr.dataset.resourceId = res.id;
            tr.innerHTML = `
      <td>${escapeHtml(resourceLabel(res.id, res.name))}</td>
      <td class="num">${fmtMoney(res.basePrice)}</td>
      <td class="num"><input type="number" step="0.5" min="0" placeholder="—"></td>
      <td class="num"><input type="number" step="0.5" min="0" placeholder="—"></td>
      <td><button>${escapeHtml(I18N.t('btn.apply'))}</button></td>
    `;
            const [floorInput, ceilInput] = tr.querySelectorAll('input');
            tr.querySelector('button').onclick = async () => {
                const f = floorInput.value === '' ? null : parseFloat(floorInput.value);
                const c = ceilInput.value === '' ? null : parseFloat(ceilInput.value);
                try {
                    render(await api('/price-control', 'POST', {
                        resourceId: res.id, floor: f, ceiling: c
                    }));
                    toast(I18N.t('toast.capsApplied', { name: resourceLabel(res.id, res.name) }));
                } catch (err) { toast(I18N.t('error.prefix') + err.message, true); }
            };
            priceTbody.appendChild(tr);
        });
    }

    // Значения обновляем только у не сфокусированных полей; подписи — всегда в текущей локали.
    resources.forEach((res, i) => {
        const tr = priceTbody.children[i];
        if (!tr) return;
        const cells = tr.querySelectorAll('td');
        if (cells[0]) cells[0].textContent = resourceLabel(res.id, res.name);
        const btn = tr.querySelector('button');
        if (btn) btn.textContent = I18N.t('btn.apply');
        const [floorInput, ceilInput] = tr.querySelectorAll('input');
        if (document.activeElement !== floorInput) {
            floorInput.value = gov.priceFloor?.[res.id] ?? '';
        }
        if (document.activeElement !== ceilInput) {
            ceilInput.value = gov.priceCeiling?.[res.id] ?? '';
        }
    });
}

function renderGovernmentBudget(budget) {
    const container = document.getElementById('gov-budget');
    if (!container) return;

    if (!budget || !budget.windows || budget.windows.length === 0) {
        container.innerHTML = '<span class="muted">' + escapeHtml(I18N.t('budget.noData')) + '</span>';
        return;
    }

    const fmtReasonRows = (dict) => Object.entries(dict || {})
        .filter(([, v]) => v !== 0)
        .sort((a, b) => b[1] - a[1])
        .map(([reason, amount]) =>
            `<div class="budget-reason-row">
                <span class="reason">${escapeHtml(reasonLabel(reason))}</span>
                <span>${fmtMoney(amount)}</span>
             </div>`)
        .join('');

    container.innerHTML = '<div class="budget-windows">' + budget.windows.map(w => {
        const incRows = fmtReasonRows(w.incomeByReason);
        const expRows = fmtReasonRows(w.expenseByReason);
        const netClass = w.net >= 0 ? 'positive' : 'negative';
        const title = w.ticks === 1 ? I18N.t('budget.window1')
            : (w.ticks < 5 ? I18N.t('budget.windowFew', { n: w.ticks }) : I18N.t('budget.windowMany', { n: w.ticks }));

        return `<div class="budget-window">
            <div class="budget-window-title">${escapeHtml(title)}</div>
            <div class="budget-totals">
                <div class="budget-line income">
                    <span class="label">${escapeHtml(I18N.t('budget.income'))}</span>
                    <span class="value">${fmtMoney(w.incomeTotal)}</span>
                </div>
                <div class="budget-line expense">
                    <span class="label">${escapeHtml(I18N.t('budget.expense'))}</span>
                    <span class="value">${fmtMoney(w.expenseTotal)}</span>
                </div>
                <div class="budget-line net">
                    <span class="label">${escapeHtml(I18N.t('budget.net'))}</span>
                    <span class="value ${netClass}">${w.net >= 0 ? '+' : ''}${fmtMoney(w.net)}</span>
                </div>
            </div>
            ${incRows ? `<div class="budget-breakdown"><h4>${escapeHtml(I18N.t('budget.incomeByReason'))}</h4>${incRows}</div>` : ''}
            ${expRows ? `<div class="budget-breakdown"><h4>${escapeHtml(I18N.t('budget.expenseByReason'))}</h4>${expRows}</div>` : ''}
            ${!incRows && !expRows ? `<div class="muted" style="font-size:12px;">${escapeHtml(I18N.t('budget.noMovements'))}</div>` : ''}
        </div>`;
    }).join('') + '</div>';
}
