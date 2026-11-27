"use strict";

// Dedicated Product/Trash page handler. The Product/Index modal is managed by product-ajax.js.
(function (window, $) {
    if (!$) return;
    if (document.getElementById('datatable_product')) return;
    if (!document.getElementById('trashDataTable') &&
        !document.getElementById('trash-table-container') &&
        !document.getElementById('table-container')) return;

    const toastOptions = {
        positionClass: 'toast-top-center',
        newestOnTop: true,
        progressBar: true,
        closeButton: false,
        preventDuplicates: true,
        timeOut: 2500,
        rtl: true
    };

    function notify(type, message) {
        if (window.toastr && typeof window.toastr[type] === 'function')
            window.toastr[type](message, undefined, toastOptions);
        else console[type === 'error' ? 'error' : 'info'](message);
    }

    function token() {
        return document.querySelector('#antiForgeryForm input[name="__RequestVerificationToken"]')?.value
            || document.querySelector('#deleteForm input[name="__RequestVerificationToken"]')?.value
            || document.querySelector('input[name="__RequestVerificationToken"]')?.value
            || window.productAjaxConfig?.antiForgeryToken || '';
    }

    function destination() {
        return $('#trash-table-container').length ? $('#trash-table-container') : $('#table-container');
    }

    function loadTrashTable() {
        const $target = destination();
        if (!$target.length) return;
        $target.html('<div class="text-center py-5"><span class="spinner-border text-primary"></span><p class="mt-2">در حال بارگذاری...</p></div>');
        $.ajax({ url: '/Administrator/Product/LoadTrashTable', type: 'GET', dataType: 'html' })
            .done(function (html) {
                $target.html(html);
                const $table = $target.find('#trashDataTable');
                if ($table.length && $.fn.DataTable) {
                    $table.DataTable({
                        destroy: true,
                        ordering: false,
                        pageLength: 5,
                        language: { url: '/Admin/assets/js/datatables/fa.json' }
                    });
                }
                if (window.KTMenu?.createInstances) window.KTMenu.createInstances();
            })
            .fail(function () {
                $target.html('<div class="alert alert-danger">در بارگذاری اطلاعات زباله‌دان خطایی رخ داد.</div>');
                notify('error', 'دریافت اطلاعات زباله‌دان ناموفق بود.');
            });
    }

    function restoreProduct(id) {
        const securityToken = token();
        if (!securityToken) return notify('error', 'توکن امنیتی فرم یافت نشد.');
        if (!window.confirm('آیا این محصول بازیابی شود؟')) return;
        $.ajax({
            url: '/Administrator/Product/Restore',
            type: 'POST',
            data: { id: id, __RequestVerificationToken: securityToken },
            headers: { RequestVerificationToken: securityToken },
            dataType: 'json'
        }).done(function (response) {
            if (response?.success) {
                notify('success', response.message || 'محصول بازیابی شد.');
                loadTrashTable();
            } else notify('error', response?.message || 'بازیابی محصول ناموفق بود.');
        }).fail(function () { notify('error', 'خطای ارتباط با سرور هنگام بازیابی.'); });
    }

    window.loadTrashTable = loadTrashTable;
    window.restoreProduct = restoreProduct;

    $(document).on('click', '.btn-restore', function (event) {
        event.preventDefault();
        if (this.hasAttribute('onclick')) return;
        restoreProduct($(this).data('id'));
    });

    $(document).on('click', '.btn-hard-delete', function (event) {
        event.preventDefault();
        event.stopImmediatePropagation();
        notify('warning', 'حذف دائمی تا اصلاح و تأیید عملیات HardDelete در سرور غیرفعال است.');
    });

    document.addEventListener('click', function (event) {
        const button = event.target.closest('.btn-hard-delete');
        if (!button) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        notify('warning', 'حذف دائمی تا اصلاح و تأیید عملیات HardDelete در سرور غیرفعال است.');
    }, true);

    $(function () { loadTrashTable(); });
})(window, window.jQuery);
