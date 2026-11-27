"use strict";

// Product Index and its embedded Trash modal.
// Keeps existing Razor/Controller contracts; never performs unsafe hard deletion.
(function (window, $) {
    if (!$ || !document.getElementById('datatable_product')) return;

    const config = window.productAjaxConfig || {};
    let table = null;
    let pending = false;

    const toastOptions = {
        closeButton: false,
        newestOnTop: true,
        progressBar: true,
        positionClass: 'toast-top-center',
        preventDuplicates: true,
        timeOut: 2500,
        extendedTimeOut: 1200,
        rtl: true
    };

    function notify(level, message) {
        if (window.toastr && typeof window.toastr[level] === 'function') {
            window.toastr[level](message, undefined, toastOptions);
        } else if (level === 'error') {
            console.error(message);
        } else {
            console.info(message);
        }
    }

    function token() {
        return document.querySelector('#deleteForm input[name="__RequestVerificationToken"]')?.value
            || config.antiForgeryToken || '';
    }

    function ajaxPost(url, payload) {
        const antiforgery = token();
        if (!antiforgery) {
            notify('error', 'توکن امنیتی فرم یافت نشد. صفحه را بازآوری کنید.');
            return $.Deferred().reject().promise();
        }
        return $.ajax({
            url: url,
            method: 'POST',
            data: Object.assign({}, payload, { __RequestVerificationToken: antiforgery }),
            headers: { RequestVerificationToken: antiforgery },
            dataType: 'json'
        });
    }

    function showBusy(show) {
        $('#table-loader').stop(true, true)[show ? 'fadeIn' : 'fadeOut'](100);
    }

    function initializeMetronic(container) {
        if (window.KTMenu && typeof window.KTMenu.createInstances === 'function') {
            window.KTMenu.createInstances();
        }
        if (window.bootstrap && window.bootstrap.Tooltip) {
            $(container).find('[data-bs-toggle="tooltip"]').each(function () {
                window.bootstrap.Tooltip.getOrCreateInstance(this);
            });
        }
    }

    function initDataTable() {
        const $table = $('#datatable_product');
        if (!$table.length || !$.fn.DataTable) return;
        if ($.fn.DataTable.isDataTable($table[0])) {
            $table.DataTable().destroy();
        }
        table = $table.DataTable({
            ordering: false,
            scrollCollapse: true,
            paging: true,
            info: true,
            pageLength: 5,
            lengthMenu: [5, 10, 25, 50, 100],
            language: { url: '/Admin/assets/js/datatables/fa.json' }
        });
        const keyword = $('#ProductSearch').val();
        if (keyword) table.search(keyword).draw();
        initializeMetronic('#table-container');
    }

    function reloadTable() {
        showBusy(true);
        return $.ajax({
            url: config.loadTableUrl || '/Administrator/Product/LoadTable',
            method: 'GET',
            dataType: 'html'
        }).done(function (html) {
            if (table && $.fn.DataTable.isDataTable('#datatable_product')) {
                table.destroy();
                table = null;
            }
            $('#table-container').html(html);
            initDataTable();
        }).fail(function () {
            notify('error', 'بارگذاری فهرست محصولات ناموفق بود.');
        }).always(function () { showBusy(false); });
    }

    function updateDeletedCount() {
        if (!$('#deleted-count-badge').length) return;
        $.getJSON(config.getDeletedCountUrl || '/Administrator/Product/GetDeletedCount')
            .done(function (response) {
                const count = Number(response?.count);
                $('#deleted-count-badge')
                    .text(Number.isFinite(count) && count >= 0 ? count : 0)
                    .removeClass('d-none');
            })
            .fail(function () { notify('error', 'دریافت تعداد محصولات حذف‌شده ناموفق بود.'); });
    }

    function loadTrashData() {
        const $target = $('#trash-table-container');
        if (!$target.length) return;
        $target.html('<div class="text-center py-5"><span class="spinner-border text-primary" role="status"></span><p class="mt-3">در حال بارگذاری محصولات حذف‌شده...</p></div>');
        return $.ajax({
            url: config.loadTrashTableUrl || '/Administrator/Product/LoadTrashTable',
            method: 'GET',
            dataType: 'html'
        }).done(function (html) {
            $target.html(html);
            const $trashTable = $target.find('#trashDataTable');
            if ($trashTable.length && $.fn.DataTable) {
                $trashTable.DataTable({
                    destroy: true,
                    ordering: false,
                    pageLength: 5,
                    language: { url: '/Admin/assets/js/datatables/fa.json' }
                });
            }
            initializeMetronic('#trash-table-container');
        }).fail(function () {
            $target.html('<div class="alert alert-danger text-center">امکان نمایش زباله‌دان وجود ندارد.</div>');
            notify('error', 'بارگذاری محصولات حذف‌شده ناموفق بود.');
        });
    }

    function openTrashModal() {
        const modal = document.getElementById('trashModal');
        if (!modal) return notify('error', 'دسترسی به زباله‌دان امکان‌پذیر نیست.');
        if (window.bootstrap?.Modal) window.bootstrap.Modal.getOrCreateInstance(modal).show();
        else $(modal).modal('show');
        loadTrashData();
    }

    function confirmDelete(id) {
        if (pending || !Number.isInteger(Number(id)) || Number(id) <= 0) return;
        if (!window.confirm('این محصول به زباله‌دان منتقل شود؟')) return;
        pending = true;
        showBusy(true);
        ajaxPost(config.deleteUrl || '/Administrator/Product/Delete', { id: id })
            .done(function (response) {
                if (response?.success) {
                    notify('success', response.message || 'محصول به زباله‌دان منتقل شد.');
                    reloadTable();
                    updateDeletedCount();
                } else notify('error', response?.message || 'حذف محصول ناموفق بود.');
            }).fail(function (xhr) {
                if (xhr?.status) notify('error', 'خطای ارتباط با سرور هنگام حذف محصول.');
            }).always(function () { pending = false; showBusy(false); });
    }

    function toggleStatus(id, element) {
        if (pending || !element) return;
        const nextChecked = Boolean(element.checked);
        element.disabled = true;
        ajaxPost(config.toggleStatusUrl || '/Administrator/Product/ToggleStatus', { id: id })
            .done(function (response) {
                if (response?.success) notify('success', response.message || 'وضعیت محصول تغییر کرد.');
                else {
                    element.checked = !nextChecked;
                    notify('error', response?.message || 'تغییر وضعیت ناموفق بود.');
                }
            }).fail(function (xhr) {
                element.checked = !nextChecked;
                if (xhr?.status) notify('error', 'خطای ارتباط با سرور هنگام تغییر وضعیت.');
            }).always(function () { element.disabled = false; });
    }

    function restoreProduct(id) {
        if (pending || !Number.isInteger(Number(id)) || Number(id) <= 0) return;
        pending = true;
        ajaxPost(config.restoreUrl || '/Administrator/Product/Restore', { id: id })
            .done(function (response) {
                if (response?.success) {
                    notify('success', response.message || 'محصول بازیابی شد.');
                    loadTrashData();
                    reloadTable();
                    updateDeletedCount();
                } else notify('error', response?.message || 'بازیابی محصول ناموفق بود.');
            }).fail(function (xhr) {
                if (xhr?.status) notify('error', 'خطای ارتباط با سرور هنگام بازیابی.');
            }).always(function () { pending = false; });
    }

    function hardDeleteDisabled() {
        notify('warning', 'حذف دائمی محصول تا اصلاح عملیات HardDelete در Controller غیرفعال است. از حذف منطقی و بازیابی استفاده کنید.');
    }

    // Keep globals used by the existing Partial View and Index.cshtml.
    window.initDataTable = initDataTable;
    window.reloadTable = reloadTable;
    window.updateDeletedCount = updateDeletedCount;
    window.loadTrashData = loadTrashData;
    window.openTrashModal = openTrashModal;
    window.confirmDelete = confirmDelete;
    window.toggleStatus = toggleStatus;
    window.restoreProduct = restoreProduct;
    window.loadProductModal = function () {
        notify('info', 'ثبت و ویرایش کالا از صفحات اصلی انجام می‌شود.');
    };
    window.submitProductForm = function () {
        notify('info', 'از فرم اصلی ثبت یا ویرایش محصول استفاده کنید.');
        return false;
    };

    $(document).on('click', '#trashModal .btn-restore', function (e) {
        e.preventDefault();
        // If the button itself already calls restoreProduct through onclick,
        // leave that handler as the single source of the request.
        if (this.hasAttribute('onclick')) return;
        restoreProduct($(this).data('id'));
    });
    $(document).on('click', '#trashModal .btn-hard-delete', function (e) {
        e.preventDefault();
        e.stopImmediatePropagation();
        hardDeleteDisabled();
    });

    document.addEventListener('click', function (event) {
        const button = event.target.closest('#trashModal .btn-hard-delete');
        if (!button) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        hardDeleteDisabled();
    }, true);

    $(function () {
        initDataTable();
        updateDeletedCount();
        $('#ProductSearch').on('input', function () {
            if (table) table.search(this.value).draw();
        });
        $('#kt_refresh_datatable').on('click', function () { reloadTable(); });
    });
})(window, window.jQuery);
