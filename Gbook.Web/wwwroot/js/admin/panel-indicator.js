// Metronic indicators for Administrator layouts, including dynamically loaded forms.
(() => {
    'use strict';
    if (window.PanelIndicator) return;
    const pending = new Map();
    const navigation = new Set();
    const controls = 'button, a.btn, a.menu-link, a.page-link, a[onclick],a[href="#"], [role="button"], .dropzone-start, label.btn';
    const noop = () => {};
    let source = null;
    function pageLink(event) {
        if (event.defaultPrevented || event.button || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return null;
        const link = event.target.closest('a.btn[href],a.page-link[href]');
        if (!link || link.target && link.target !== '_self' || link.hasAttribute('download') ||
            link.matches('[data-bs-toggle="modal"],[data-bs-toggle="collapse"],[data-bs-toggle="tab"],[data-bs-dismiss],.ajax-link,.disabled') ||
            !link.getAttribute('href') || link.getAttribute('href').startsWith('#') ||
            link.origin !== location.origin) return null;
        return link;
    }

    // Each operation releases only its own indicator. Keep the original DOM nodes
    // and leave ownership of disabled, name/value and validation to the form.
    function start(button) {
        if (!button?.isConnected || button.matches('[data-indicator-skip]')) return noop;
        let state = pending.get(button);
        if (!state) {
            const original = button.getAttribute('data-kt-indicator');
            const busy = button.getAttribute('aria-busy');
            const compact = button.matches('.btn-icon,.dropzone-start') || !button.textContent.trim();
            let progress = button.querySelector(':scope > .indicator-progress');
            const added = !progress;
            let wrapper;
            if (added) {
                progress = document.createElement('span');
                progress.className = 'indicator-progress';
                const message = document.createElement('span');
                if (compact) message.className = 'visually-hidden';
                message.textContent = 'لطفاً صبر کنید…';
                const spinner = document.createElement('span');
                spinner.className = 'spinner-border spinner-border-sm align-middle' + (compact ? '' : ' ms-2');
                spinner.setAttribute('aria-hidden', 'true');
                progress.append(message, spinner);
                button.append(progress);
            }
            if (!button.querySelector(':scope > .indicator-label')) {
                wrapper = document.createElement('span');
                wrapper.className = 'indicator-label';
                for (const node of [...button.childNodes]) {
                    if (node !== progress && !node.matches?.('input,select,textarea')) wrapper.append(node);
                }
                button.prepend(wrapper);
            }
            button.setAttribute('aria-busy', 'true');
            button.setAttribute('data-kt-indicator', 'on');
            state = { count: 0, reset() {
                if (added) progress.remove();
                if (wrapper?.parentNode === button) wrapper.replaceWith(...wrapper.childNodes);
                if (original !== 'on') {
                    if (original === null) button.removeAttribute('data-kt-indicator');
                    else button.setAttribute('data-kt-indicator', original);
                }
                if (busy === null) button.removeAttribute('aria-busy');
                else button.setAttribute('aria-busy', busy);
                pending.delete(button);
            }};
            pending.set(button, state);
        }
        state.count++;
        let done = false;
        return () => {
            if (done) return;
            done = true;
            if (--state.count === 0) state.reset();
        };
    }

    function navigate(button) {
        if (!button || pending.has(button)) return;
        const end = start(button);
        const clear = () => { end(); navigation.delete(clear); clearTimeout(timer); };
        const timer = setTimeout(clear, 30000);
        navigation.add(clear);
    }
    function clearNavigation() { for (const clear of navigation) clear(); }
    window.addEventListener('pageshow', clearNavigation);
    window.addEventListener('pagehide', clearNavigation);

    function remember(control) {
        source = control;
        setTimeout(() => { if (source === control) source = null; }, 0);
    }
    function blocked(event, button) {
        if (!pending.has(button)) return false;
        event.preventDefault();
        event.stopImmediatePropagation();
        return true;
    }
    document.addEventListener('click', event => {
        const button = event.target.closest(controls);
        if (blocked(event, button)) return;
        remember(button);
        // Existing global-loader.js supports no-loader for native navigation.
        const link = pageLink(event);
        if (link && !link.classList.contains('no-loader')) {
            link.classList.add('no-loader');
            setTimeout(() => link.classList.remove('no-loader'), 0);
        }
    }, true);
    document.addEventListener('submit', event => {
        const button = event.submitter || event.target.querySelector('button[type="submit"]:enabled');
        if (blocked(event, button)) return;
        remember(button);
    }, true);
    window.addEventListener('submit', event => {
        const form = event.target;
        if (event.defaultPrevented || form.method === 'dialog' || form.target === '_blank') return;
        navigate(event.submitter || form.querySelector('button[type="submit"]:enabled'));
    });
    window.addEventListener('click', event => {
        navigate(pageLink(event));
    });

    // Capture only the request initiated by this action. Deferred confirmations
    // retain the originating element through the panelTrigger option.
    if (window.jQuery) {
        jQuery(document).on('ajaxSend.panelIndicator', (_, request, options) => {
            const button = options.panelTrigger === undefined ? source : options.panelTrigger;
            if (!button) return;
            source = null;
            request.always(start(button));
        });
    }
    window.PanelIndicator = { start, navigate, source: () => source };
})();
