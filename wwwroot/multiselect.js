// ============================================================
// multiselect.js — компонент множественного выбора (чипы + поиск).
// Зависимости: core.js (escapeHtml), i18n.js; late-связь с ledger.js
//   (populateAccountOptions / populateResourceLedgerFilters — в рантайме).
// Глобалы: MultiSelect, accountMs, reasonMs, resBizMs, resResourceMs,
//          resReasonMs, initLedgerMultiSelects, initResourceLedgerMultiSelects.
// ============================================================

class MultiSelect {
    constructor(root, { placeholder = I18N.t('ms.placeholder') } = {}) {
        this.root = root;
        this.placeholder = placeholder;
        this.selected = new Set();
        this.options = [];
        this.search = '';

        this.root.classList.add('multi-select');
        this.root.innerHTML = `
      <div class="ms-control">
        <div class="ms-chips"></div>
        <input type="text" class="ms-search" placeholder="${escapeHtml(placeholder)}" autocomplete="off">
      </div>
      <div class="ms-dropdown"><div class="ms-options"></div></div>
    `;

        this.control = this.root.querySelector('.ms-control');
        this.chipsEl = this.root.querySelector('.ms-chips');
        this.searchEl = this.root.querySelector('.ms-search');
        this.dropdown = this.root.querySelector('.ms-dropdown');
        this.optionsEl = this.root.querySelector('.ms-options');

        this.control.addEventListener('click', e => {
            if (e.target === this.searchEl) return;
            this.toggleOpen();
        });
        this.searchEl.addEventListener('focus', () => this.open());
        this.searchEl.addEventListener('input', () => {
            this.search = this.searchEl.value.toLowerCase();
            this.renderOptions();
        });
        document.addEventListener('click', e => {
            if (!this.root.contains(e.target)) this.close();
        });

        this.renderChips();
        this.renderOptions();
    }

    open() {
        this.root.classList.add('open');
        this.renderOptions();
    }

    close() {
        this.root.classList.remove('open');
        this.search = '';
        this.searchEl.value = '';
    }

    toggleOpen() {
        if (this.root.classList.contains('open')) this.close();
        else this.open();
    }

    setOptions(options) {
        this.options = options;
        this.renderChips();
        this.renderOptions();
    }

    getSelected() {
        return Array.from(this.selected);
    }

    clear() {
        this.selected.clear();
        this.renderChips();
        this.renderOptions();
    }

    renderChips() {
        if (this.selected.size === 0) {
            this.chipsEl.innerHTML = '';
            this.searchEl.placeholder = this.placeholder;
            return;
        }

        this.searchEl.placeholder = '';

        this.chipsEl.innerHTML = Array.from(this.selected).map(v => {
            const opt = this.options.find(o => o.value === v);
            const label = opt ? opt.label : v;
            return `<span class="ms-chip" data-value="${escapeHtml(v)}">
        <span class="ms-chip-label">${escapeHtml(label)}</span>
        <span class="ms-chip-remove" data-value="${escapeHtml(v)}">×</span>
      </span>`;
        }).join('');

        this.chipsEl.querySelectorAll('.ms-chip-remove').forEach(el => {
            el.addEventListener('click', e => {
                e.stopPropagation();
                this.selected.delete(el.dataset.value);
                this.renderChips();
                this.renderOptions();
            });
        });
    }

    renderOptions() {
        const filtered = this.options.filter(o =>
            !this.search ||
            o.label.toLowerCase().includes(this.search) ||
            o.value.toLowerCase().includes(this.search)
        );

        if (filtered.length === 0) {
            this.optionsEl.innerHTML = '<div class="ms-empty">' + I18N.t('ms.nothingFound') + '</div>';
            return;
        }

        this.optionsEl.innerHTML = filtered.map(o => {
            const checked = this.selected.has(o.value);
            const showValue = o.value !== o.label;

            return `<label class="ms-option">
        <input type="checkbox" ${checked ? 'checked' : ''} value="${escapeHtml(o.value)}">
        <span class="ms-option-label">${escapeHtml(o.label)}</span>
        ${showValue ? `<span class="ms-option-value">${escapeHtml(o.value)}</span>` : ''}
      </label>`;
        }).join('');

        this.optionsEl.querySelectorAll('input[type=checkbox]').forEach(cb => {
            cb.addEventListener('change', e => {
                const v = e.target.value;
                if (e.target.checked) this.selected.add(v);
                else this.selected.delete(v);
                this.renderChips();
            });
        });
    }
}

let accountMs = null;
let reasonMs = null;
let resBizMs = null;
let resResourceMs = null;
let resReasonMs = null;

function initLedgerMultiSelects() {
    if (accountMs) return;

    accountMs = new MultiSelect(document.getElementById('ledger-account-ms'),
        { placeholder: I18N.t('filter.allAccounts') });
    reasonMs = new MultiSelect(document.getElementById('ledger-reason-ms'),
        { placeholder: I18N.t('filter.allReasons') });

    if (window.__lastState) populateAccountOptions(window.__lastState);
}

function initResourceLedgerMultiSelects() {
    if (resBizMs) return;

    resBizMs = new MultiSelect(document.getElementById('res-ledger-business-ms'),
        { placeholder: I18N.t('filter.allBusinesses') });
    resResourceMs = new MultiSelect(document.getElementById('res-ledger-resource-ms'),
        { placeholder: I18N.t('filter.allResources') });
    resReasonMs = new MultiSelect(document.getElementById('res-ledger-reason-ms'),
        { placeholder: I18N.t('filter.allReasons') });

    if (window.__lastState) populateResourceLedgerFilters(window.__lastState);
}
