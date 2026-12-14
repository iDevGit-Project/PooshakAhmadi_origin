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

    function ajaxPost(url, payload, panelTrigger) {
        const antiforgery = token();
        if (!antiforgery) {
            notify('error', 'توکن امنیتی فرم یافت نشد. صفحه را بازآوری کنید.');
            return $.Deferred().reject().promise();
        }
        return $.ajax({
            panelTrigger,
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

    // ==========================================
    // D.14.8.2-C.3
    // Product Soft Delete Confirmation
    // SweetAlert2 + AJAX + Toastr
    // ==========================================

    async function confirmDelete(id) {
        const panelTrigger = PanelIndicator.source();

        const productId = Number(id);

        if (
            pending ||
            !Number.isInteger(productId) ||
            productId <= 0
        ) {
            return;
        }

        pending = true;

        try {

            // ==================================
            // 1. Confirmation Dialog
            // ==================================

            let isConfirmed = false;

            if (
                window.Swal &&
                typeof window.Swal.fire === 'function'
            ) {

                const result = await window.Swal.fire({

                    title: 'انتقال محصول به زباله‌دان',

                    html: `
                    <div class="text-center">

                        <div class="fw-semibold fs-5 mb-3">
                            آیا از انتقال این محصول
                            به زباله‌دان اطمینان دارید؟
                        </div>

                        <div class="text-muted fs-7">
                            در صورت وجود موجودی یا
                            رزرو کالا، عملیات حذف
                            توسط سیستم متوقف می‌شود.
                        </div>

                    </div>
                `,

                    icon: 'warning',

                    showCancelButton: true,

                    confirmButtonText: 'بله، منتقل شود',

                    cancelButtonText: 'انصراف',

                    reverseButtons: true,

                    buttonsStyling: false,

                    customClass: {

                        confirmButton:
                            'btn btn-danger fw-bold',

                        cancelButton:
                            'btn btn-light fw-bold me-3'

                    },

                    allowOutsideClick: false,

                    allowEscapeKey: true,

                    focusCancel: true

                });

                isConfirmed = result.isConfirmed === true;

            } else {

                isConfirmed = window.confirm(
                    'آیا از انتقال این محصول ' +
                    'به زباله‌دان اطمینان دارید؟'
                );

            }

            // ==================================
            // 2. Cancel Operation
            // ==================================

            if (!isConfirmed) {
                return;
            }

            // ==================================
            // 3. Send AJAX Request
            // ==================================

            showBusy(true);

            const response = await ajaxPost(

                config.deleteUrl ||
                '/Administrator/Product/Delete',

                {
                    id: productId
                },
                panelTrigger
            );

            // ==================================
            // 4. Handle Server Response
            // ==================================

            if (!response || response.success !== true) {

                notify(
                    'error',
                    response?.message ||
                    'امکان انتقال محصول به زباله‌دان وجود ندارد.'
                );

                return;
            }

            // ==================================
            // 5. Success
            // ==================================

            notify(
                'success',
                response.message ||
                'محصول با موفقیت به زباله‌دان منتقل شد.'
            );

            // ==================================
            // 6. Synchronize Product Table
            // ==================================

            await reloadTable();

            updateDeletedCount();

        } catch (error) {

            notify(
                'error',
                'امکان تأیید نتیجه عملیات وجود ندارد. ' +
                'فهرست محصولات مجدداً بررسی می‌شود.'
            );

            // A failed HTTP response does not
            // necessarily mean the server failed
            // to save the operation.

            await reloadTable();

            updateDeletedCount();

        } finally {

            pending = false;

            showBusy(false);

        }
    }

    // ==========================================
    // D.14.8.2-B
    // Professional Product Status Toggle
    // SweetAlert2 + AJAX + Server Synchronization
    // ==========================================

    async function toggleStatus(id, element) {
        const panelTrigger = PanelIndicator.source();

        if (!element) {
            return;
        }

        // ======================================
        // 1. Validate Request
        // ======================================

        const productId = Number(id);

        const requestedStatus = Boolean(element.checked);

        const previousStatus = !requestedStatus;

        // Restore the visual state immediately.
        // The server has not confirmed the change.

        element.checked = previousStatus;

        if (
            pending ||
            !Number.isInteger(productId) ||
            productId <= 0
        ) {
            return;
        }

        // ======================================
        // 2. Identify Product
        // ======================================

        const productName = (
            element.getAttribute('aria-label') || ''
        )
            .replace(/^تغییر وضعیت\s*/, '')
            .trim() || 'محصول انتخاب‌شده';

        const isActivating = requestedStatus;

        const actionTitle = isActivating
            ? 'فعال‌سازی محصول'
            : 'غیرفعال‌سازی محصول';

        const actionText = isActivating
            ? 'آیا از فعال‌سازی این محصول اطمینان دارید؟'
            : 'آیا از غیرفعال‌سازی این محصول اطمینان دارید؟';

        // ======================================
        // 3. Lock Current Operation
        // ======================================

        pending = true;

        element.disabled = true;

        try {

            // ==================================
            // 4. Confirmation Dialog
            // ==================================

            let isConfirmed = false;

            if (
                window.Swal &&
                typeof window.Swal.fire === 'function'
            ) {

                const result = await window.Swal.fire({

                    title: actionTitle,

                    html: `
                    <div class="text-center">

                        <div class="fw-bold fs-5 mb-3">
                            ${actionText}
                        </div>

                        <div class="text-muted fs-6">
                            نام محصول:
                        </div>

                        <div class="fw-semibold fs-5 mt-2"
                             id="swal-product-name">
                        </div>

                    </div>
                `,

                    icon: isActivating
                        ? 'question'
                        : 'warning',

                    showCancelButton: true,

                    confirmButtonText: isActivating
                        ? 'بله، فعال شود'
                        : 'بله، غیرفعال شود',

                    cancelButtonText: 'انصراف',

                    reverseButtons: true,

                    buttonsStyling: false,

                    customClass: {

                        confirmButton: isActivating
                            ? 'btn btn-success fw-bold'
                            : 'btn btn-danger fw-bold',

                        cancelButton:
                            'btn btn-light fw-bold me-3'

                    },

                    allowOutsideClick: false,

                    allowEscapeKey: true,

                    focusCancel: true,

                    didOpen: () => {

                        const nameElement =
                            document.getElementById(
                                'swal-product-name'
                            );

                        if (nameElement) {
                            nameElement.textContent = productName;
                        }

                    }

                });

                isConfirmed = result.isConfirmed === true;

            } else {

                // Fallback when SweetAlert2 is unavailable.

                isConfirmed = window.confirm(
                    `${actionTitle}\n\n` +
                    `${productName}\n\n` +
                    `${actionText}`
                );

            }

            // ==================================
            // 5. Cancel Operation
            // ==================================

            if (!isConfirmed) {

                element.checked = previousStatus;

                return;
            }

            // ==================================
            // 6. Send AJAX Request
            // ==================================

            showBusy(true);

            const response = await ajaxPost(

                config.toggleStatusUrl ||
                '/Administrator/Product/ToggleStatus',

                {
                    id: productId
                },
                panelTrigger
            );

            // ==================================
            // 7. Handle Server Response
            // ==================================

            if (!response || response.success !== true) {

                element.checked = previousStatus;

                notify(
                    'error',
                    response?.message ||
                    'تغییر وضعیت محصول انجام نشد.'
                );

                return;
            }

            // ==================================
            // 8. Success
            // ==================================

            element.checked = requestedStatus;

            notify(
                'success',
                response.message ||
                'وضعیت محصول با موفقیت تغییر کرد.'
            );

            // ==================================
            // 9. Synchronize Product Table
            // ==================================

            // The existing reloadTable method
            // retrieves the updated data via AJAX.
            //
            // No full browser refresh is required.

            await reloadTable();

        } catch (error) {

            // ==================================
            // 10. Handle Communication Errors
            // ==================================

            element.checked = previousStatus;

            notify(
                'error',
                'امکان تأیید وضعیت نهایی محصول وجود ندارد. ' +
                'فهرست محصولات مجدداً بررسی می‌شود.'
            );

            // A network failure does not always mean
            // that the server failed to save the change.
            //
            // Reload the table to retrieve the latest
            // persisted state.

            await reloadTable();

        } finally {

            // ==================================
            // 11. Release Operation Lock
            // ==================================

            pending = false;

            element.disabled = false;

            showBusy(false);

        }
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
