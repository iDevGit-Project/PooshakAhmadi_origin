(() => {
    'use strict';
    const host = document.getElementById('app-toasts');
    if (!host || window.AppToast) return;
    const template = document.getElementById('app-toast-template');
    const data = JSON.parse(document.getElementById('app-toast-data').textContent);
    const types = {
        success: ['موفقیت', 'success', '✓'],
        error: ['خطا', 'danger', '✕'],
        warning: ['هشدار', 'warning', '⚠'],
        info: ['اطلاع‌رسانی', 'info', 'ⓘ']
    };
    const digits = text => String(text).replace(/[0-9٠-٩]/g, c =>
        '۰۱۲۳۴۵۶۷۸۹'[c.charCodeAt(0) % 16]);
    function localized(value, type = 'error') {
        const text = String(value ?? '').trim().replace(/\s+/g, ' ');
        if (!text) return '';
        if (/^(the value .* is (invalid|not valid)|invalid value|please enter a valid value)/i.test(text))
            return 'مقدار واردشده معتبر نیست.';
        if (/^please enter at least \d+ characters/i.test(text)) return 'حداقل ' + digits(text.match(/\d+/)[0]) + ' نویسه وارد کنید.';
        if (/^please enter no more than \d+ characters/i.test(text)) return 'حداکثر ' + digits(text.match(/\d+/)[0]) + ' نویسه وارد کنید.';
        if (/^please enter only digits/i.test(text)) return 'فقط رقم وارد کنید.';
        if (/^please enter a valid date/i.test(text)) return 'تاریخ معتبر وارد کنید.';
        if (/required field|field is required|this field is required|please fill out/i.test(text))
            return 'تکمیل این فیلد الزامی است.';
        if (/valid email|e-mail address|valid e-mail/i.test(text)) return 'نشانی ایمیل معتبر وارد کنید.';
        if (/valid number|must be a number/i.test(text)) return 'عدد معتبر وارد کنید.';
        if (/^please enter the same value/i.test(text)) return 'مقدار واردشده با فیلد قبلی یکسان نیست.';
        if (/^[a-z]/i.test(text) && !/[\u0600-\u06ff]/.test(text)) {
            if (type === 'success') return 'عملیات با موفقیت انجام شد.';
            if (type === 'info') return digits(text);
            return 'اطلاعات واردشده را بررسی کنید و دوباره تلاش کنید.';
        }
        return digits(text.replace(/ي/g, 'ی').replace(/ك/g, 'ک'));
    }

    const active = new Map();
    const pending = [];
    function pump() {
        while (pending.length && host.childElementCount < 3) {
            const item = pending.shift();
            if (active.get(item.key) !== item) continue;
            const { node, options } = item;
            host.append(node);
            if (window.bootstrap?.Toast) {
                item.instance = new bootstrap.Toast(node, { autohide: options.timeOut !== 0, delay: item.delay });
                item.instance.show();
            } else {
                node.classList.add('show');
                if (options.timeOut !== 0) item.timer = setTimeout(item.remove, item.delay);
            }
        }
    }
    function toast(type, message, options = {}) {
        if (!Object.hasOwn(types, type)) type = 'info';
        const text = localized(message, type);
        if (!text) return;
        const key = type + ':' + (options.title || '') + ':' + text;
        if (active.has(key)) return active.get(key).node;
        const [title, color, icon] = types[type];
        const node = template.content.firstElementChild.cloneNode(true);
        node.setAttribute('role', type === 'error' ? 'alert' : 'status');
        const head = node.querySelector('.toast-header');
        head.classList.add('bg-' + color, color === 'warning' ? 'text-dark' : 'text-white');
        head.querySelector('strong').textContent = icon + '  ' + (options.title ? localized(options.title) : title);
        const body = node.querySelector('.toast-body');
        body.textContent = text;
        // Bootstrap uses left-aligned text-start in the shop and right-aligned text-start in the RTL panel.
        const align = host.dataset.panel === 'rtl' ? 'text-start' : 'text-end';
        body.classList.add(align);
        head.classList.add(align);
        if (options.link) {
            options.link.className = 'd-block mt-2 fw-bold text-primary';
            body.append(options.link);
        }
        if (options.action) {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'btn btn-sm btn-primary d-block mt-2';
            button.textContent = options.action.label;
            button.addEventListener('click', () => {
                item.remove();
                options.action.run();
            }, { once: true });
            body.append(button);
        }
        const item = { key, node, options, delay: Math.min(14000, Math.max(type === 'error' ? 7000 : 4800, text.length * 80)) };
        item.remove = () => {
            if (active.get(key) !== item) return;
            clearTimeout(item.timer);
            item.instance?.dispose();
            active.delete(key);
            node.remove();
            options.onClose?.();
            pump();
        };
        node.addEventListener('hidden.bs.toast', item.remove, { once: true });
        node.querySelector('button').addEventListener('click', item.remove);
        active.set(key, item);
        pending.push(item);
        pump();
        return node;
    }
    window.AppToast = toast;
    window.AdminFeedback = Object.assign(window.AdminFeedback || {}, { toast });
    // Preserve the calls used by earlier AJAX screens, including clear(loadingMessage).
    const legacy = window.toastr || (window.toastr = {});
    for (const type of Object.keys(types)) {
        legacy[type] = (message, title, settings) => toast(type, message, { timeOut: settings?.timeOut, onClose: settings?.onHidden ?? legacy.options?.onHidden });
    }
    legacy.clear = legacy.remove = target => {
        for (const item of [...active.values()]) {
            if (!target || target === item.node) item.remove();
        }
    };

    const validation = new Set();
    let flush;
    function report(message) {
        const text = localized(message);
        if (!text) return;
        validation.add(text);
        clearTimeout(flush);
        flush = setTimeout(() => {
            for (const error of validation) toast('error', error);
            validation.clear();
        }, 60);
    }
    function fieldError(field) {
        const validity = field.validity;
        const label = field.labels?.[0]?.textContent.trim() || field.placeholder || 'این فیلد';
        const name = label.replace(/\s*\*\s*$/, '');
        if (validity.customError) return field.validationMessage;
        if (validity.valueMissing) return field.dataset.valRequired || 'تکمیل «' + name + '» الزامی است.';
        if (validity.typeMismatch && field.type === 'email') return 'نشانی ایمیل معتبر وارد کنید.';
        if (validity.rangeUnderflow) return 'حداقل مقدار «' + name + '» برابر ' + field.min + ' است.';
        if (validity.rangeOverflow) return 'حداکثر مقدار «' + name + '» برابر ' + field.max + ' است.';
        if (validity.tooShort) return 'حداقل طول «' + name + '» برابر ' + field.minLength + ' نویسه است.';
        if (validity.tooLong) return 'حداکثر طول «' + name + '» برابر ' + field.maxLength + ' نویسه است.';
        return field.dataset.valRegex || 'مقدار «' + name + '» معتبر نیست.';
    }
    let focusTarget;
    document.addEventListener('invalid', event => {
        const field = event.target;
        if (!field.validity || field.disabled || field.tagName === 'FORM') return;
        event.preventDefault();
        field.classList.add('is-invalid');
        field.setAttribute('aria-invalid', 'true');
        report(fieldError(field));
        if (!focusTarget && field.getClientRects().length) {
            focusTarget = field;
            requestAnimationFrame(() => { focusTarget.focus(); focusTarget = null; });
        }
    }, true);
    for (const event of ['input', 'change']) {
        document.addEventListener(event, e => {
            if (!e.target.matches('input, textarea, select')) return;
            e.target.classList.remove('is-invalid');
            e.target.removeAttribute('aria-invalid');
        });
    }

    // MVC partials and jQuery validation can replace the whole form or just a message node.
    const selector = 'p[role="alert"], label.error, [data-valmsg-for], .validation-summary-errors li, .invalid-feedback, .fv-plugins-message-container, #code-validation-error, #form-errors, [data-toast-message], .flat-alert, .notification_error, .notification_ok';

    const bound = new WeakSet();
    function bindForm(form) {
        if (!window.jQuery || bound.has(form)) return;
        bound.add(form);
        jQuery(form).on('invalid-form.validate', (_, validator) => {
            for (const error of validator?.errorList || []) {
                error.element.classList.add('is-invalid');
                report(error.message);
            }
        });
    }
    function scan(el) {
        if (!el || el.closest('#app-toasts, template, script, style')) return;
        if (el.matches('form')) bindForm(el);
        else el.querySelectorAll('form').forEach(bindForm);
        const candidates = el.matches(selector) ? [el] : el.querySelectorAll(selector);
        for (const element of candidates) {
            const message = element.textContent.trim();
            if (!message) continue;

            if (element.matches('.invalid-feedback') && !element.getClientRects().length) continue;

            element.classList.add('visually-hidden');
            if (element.matches('.validation-summary-errors li')) element.closest('.validation-summary-errors').classList.add('visually-hidden');
            if (element.matches('.notification_ok, .msg-success')) {
                toast('success', element.matches('.notification_ok') ? 'عضویت در خبرنامه با موفقیت انجام شد.' : 'پیام شما با موفقیت ارسال شد.');
            } else if (element.matches('.notification_error, .msg-error')) {
                report(/duplicate/i.test(message) ? 'این ایمیل قبلاً ثبت شده است.' :
                    /email/i.test(message) ? 'نشانی ایمیل معتبر وارد کنید.' : 'ارسال درخواست انجام نشد. دوباره تلاش کنید.');
            } else report(message);
        }
    }
    const observer = new MutationObserver(changes => {
        const targets = new Set();
        for (const change of changes) {
            const el = change.target.nodeType === 1 ? change.target : change.target.parentElement;
            const parent = el?.closest(selector);
            if (parent) targets.add(parent);
            for (const child of change.addedNodes) if (child.nodeType === 1) targets.add(child);
        }
        targets.forEach(scan);
    });
    function init() {
        data.notices.forEach(entry => toast(entry.type, entry.message));
        data.errors.forEach(report);
        scan(document.body);
        observer.observe(document.body, { childList: true, subtree: true, characterData: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init, { once: true });
    else init();
})();
