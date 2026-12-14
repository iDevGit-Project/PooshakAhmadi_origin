// ==============================================
// D.14.9-B.1.3.5
// Final Integrated Brand Management Module
// PooshakAhmadi-Shop
// ==============================================

(function (window, document, $) {

    "use strict";


    // ==========================================
    // 1. Module State
    // ==========================================

    let brandDataTable = null;

    let isBrandFormLoading = false;

    let isBrandFormSubmitting = false;

    let brandTrashLoadRequest = null;

    let brandTrashLoadVersion = 0;

    const brandRequestLocks = new Set();

    const brandAjaxTimeout = 30000;


    // ==========================================
    // 2. Authorization Configuration
    // ==========================================

    const config = document.getElementById(
        'brandModuleConfiguration'
    );


    const brandPermissions = Object.freeze({

        canAddOrEdit:

            config?.dataset.canAddOrEdit === 'true',

        canToggleStatus:

            config?.dataset.canToggleStatus === 'true',

        canDelete:

            config?.dataset.canDelete === 'true',

        canRestore:

            config?.dataset.canRestore === 'true'

    });


    // ==========================================
    // 3. Unified Toastr Configuration
    // ==========================================

    toastr.options = {

        debug: false,

        closeButton: false,

        newestOnTop: false,

        progressBar: false,

        positionClass: 'toast-top-center',

        preventDuplicates: true,

        escapeHtml: true,

        showDuration: '600',

        hideDuration: '2200',

        timeOut: '2200',

        extendedTimeOut: '2200',

        showEasing: 'swing',

        hideEasing: 'linear',

        showMethod: 'fadeIn',

        hideMethod: 'fadeOut',

        rtl: true

    };


    // ==========================================
    // 4. Notification Helpers
    // ==========================================

    function getNotificationMessage(
        message,
        fallback
    ) {

        return (

            typeof message === 'string' &&

            message.trim() !== ''

        )

            ? message.trim()

            : fallback;
    }


    function notifySuccess(
        message,
        title = 'عملیات موفق'
    ) {

        toastr.success(

            getNotificationMessage(

                message,

                'عملیات با موفقیت انجام شد.'

            ),

            title,

            { escapeHtml: true }
        );
    }


    function notifyError(
        message,
        title = 'خطا در عملیات'
    ) {

        toastr.error(

            getNotificationMessage(

                message,

                'امکان انجام عملیات وجود ندارد.'

            ),

            title,

            { escapeHtml: true }
        );
    }


    function notifyWarning(
        message,
        title = 'هشدار'
    ) {

        toastr.warning(

            getNotificationMessage(

                message,

                'لطفاً اطلاعات را بررسی کنید.'

            ),

            title,

            { escapeHtml: true }
        );
    }


    function notifyInfo(
        message,
        title = 'اطلاع‌رسانی'
    ) {

        toastr.info(

            getNotificationMessage(

                message,

                'اطلاعات بروزرسانی شد.'

            ),

            title,

            { escapeHtml: true }
        );
    }


    // ==========================================
    // 5. Anti-Forgery Helpers
    // ==========================================

    function getBrandAntiForgeryToken() {

        const $tokens = $(

            '#brandAntiForgeryTokenProvider ' +

            'input[name="__RequestVerificationToken"]'

        );


        if ($tokens.length !== 1) {

            return null;
        }


        const token = $tokens.val();


        return (

            typeof token === 'string' &&

            token.trim() !== ''

        )

            ? token

            : null;
    }


    function getBrandAntiForgeryHeaders() {

        const token = getBrandAntiForgeryToken();


        if (!token) {

            return null;
        }


        return {

            RequestVerificationToken: token

        };
    }


    // ==========================================
    // 6. Validation Helpers
    // ==========================================

    function isValidBrandId(id) {

        return (

            Number.isSafeInteger(id) &&

            id > 0 &&

            id <= 2147483647

        );
    }


    function hasValidFormToken(formData) {

        if (!(formData instanceof FormData)) {

            return false;
        }


        const tokens = formData.getAll(

            '__RequestVerificationToken'

        );


        return (

            tokens.length === 1 &&

            typeof tokens[0] === 'string' &&

            tokens[0].trim() !== ''

        );
    }


    function getSafeLocalUrl(value) {

        if (

            typeof value !== 'string' ||

            value.trim() === ''

        ) {

            return null;
        }


        try {

            const url = new URL(

                value,

                window.location.origin

            );


            if (

                url.origin !== window.location.origin

            ) {

                return null;
            }


            return url;

        } catch {

            return null;
        }
    }


    // ==========================================
    // 7. Unified AJAX Error Handling
    // ==========================================

    function handleBrandAjaxError(xhr) {

        if (xhr?.statusText === 'abort') {

            return;
        }


        if (xhr?.statusText === 'timeout') {

            notifyWarning(

                'زمان انتظار برای دریافت پاسخ سرور به پایان رسید. ' +

                'لطفاً وضعیت اطلاعات را بررسی کنید.',

                'پایان زمان انتظار'
            );

            return;
        }


        switch (xhr?.status || 0) {

            case 400:

                notifyError(

                    'درخواست معتبر نیست. لطفاً صفحه را بروزرسانی کنید.',

                    'خطای اعتبارسنجی'
                );

                break;


            case 401:

                notifyWarning(

                    'نشست کاربری شما معتبر نیست. لطفاً مجدداً وارد سامانه شوید.',

                    'احراز هویت'
                );

                break;


            case 403:

                notifyError(

                    'شما مجوز انجام این عملیات را ندارید.',

                    'عدم دسترسی'
                );

                break;


            case 404:

                notifyError(

                    'اطلاعات یا مسیر موردنظر یافت نشد.',

                    'خطای دسترسی'
                );

                break;


            case 409:

                notifyWarning(

                    'وضعیت اطلاعات تغییر کرده است. لطفاً جدول را بروزرسانی کنید.',

                    'تداخل اطلاعات'
                );

                break;


            case 500:

                notifyError(

                    'خطایی هنگام پردازش اطلاعات در سرور رخ داد.',

                    'خطای سرور'
                );

                break;


            default:

                notifyError(

                    'امکان دریافت پاسخ معتبر از سرور وجود ندارد.',

                    'خطای ارتباط'
                );

                break;
        }
    }


    // ==========================================
    // 8. Confirmation Dialog
    // ==========================================

    function confirmBrandOperation(options) {

        return Swal.fire({

            title: 'آیا مطمئن هستید؟',

            text: 'آیا از انجام این عملیات اطمینان دارید؟',

            icon: 'warning',

            showCancelButton: true,

            confirmButtonColor: '#01CA9B',

            cancelButtonColor: '#6c757d',

            confirmButtonText: 'بله، انجام شود',

            cancelButtonText: 'انصراف',

            reverseButtons: true,

            allowOutsideClick: false,

            ...options

        });
    }


    // ==========================================
    // 9. Table And Trash Helpers
    // ==========================================

    function updateTrashBadge(count) {

        if (

            !Number.isSafeInteger(count) ||

            count < 0

        ) {

            return;
        }


        $('#trash-badge').text(count);
    }


    function refreshBrandRecords() {

        if (brandDataTable) {

            brandDataTable.ajax.reload(

                null,

                false
            );
        }
    }


    function setBrandOperationProcessing(
        id,
        isProcessing
    ) {

        const locked =

            isProcessing ||

            brandRequestLocks.has(id);


        $('#datatable_brands, #trash_table_body')

            .find('[data-brand-id]')

            .filter(function () {

                return Number(

                    $(this).attr('data-brand-id')

                ) === id;

            })

            .each(function () {

                const $element = $(this);


                $element.attr(

                    'aria-busy',

                    locked ? 'true' : 'false'
                );


                if ($element.is('button')) {

                    $element.prop(

                        'disabled',

                        locked
                    );

                } else {

                    $element.toggleClass(

                        'disabled',

                        locked
                    );
                }
            });
    }


    function restoreBrandRequestLocks() {

        brandRequestLocks.forEach(

            function (id) {

                setBrandOperationProcessing(

                    id,

                    true
                );
            }
        );
    }


    // ==========================================
    // 10. Secure DataTables Configuration
    // ==========================================

    function loadBrands() {

        const $table = $('#datatable_brands');


        $table

            .off('xhr.dt.brandSecurity')

            .on(

                'xhr.dt.brandSecurity',

                function (e, settings, json, xhr) {

                    if (json === null) {

                        handleBrandAjaxError(xhr);

                        return true;
                    }


                    if (

                        json &&

                        Number.isSafeInteger(json.trashCount)

                    ) {

                        updateTrashBadge(

                            json.trashCount
                        );
                    }
                }
            );


        brandDataTable = $table.DataTable({

            ajax: {

                url: '/Administrator/Brand/LoadBrands',

                type: 'GET',

                dataType: 'json',

                cache: false,

                timeout: brandAjaxTimeout,


                dataSrc: function (json) {

                    const data = Array.isArray(json?.data)

                        ? json.data

                        : [];


                    $('#total-brands-count')

                        .text(data.length);


                    return data;
                }
            },


            columns: [

                // ==============================
                // Column 1: Secure Brand Title
                // ==============================

                {

                    data: 'title',

                    class: 'text-start feature-title fs-6',

                    defaultContent: '',


                    render: function (data, type) {

                        const title =

                            typeof data === 'string'

                                ? data

                                : '';


                        if (type !== 'display') {

                            return title;
                        }


                        return $('<span>')

                            .text(title)

                            .prop('outerHTML');
                    }
                },


                // ==============================
                // Column 2: Brand Status
                // ==============================

                {

                    data: 'isActive',

                    class: 'text-center align-middle',


                    render: function (data, type) {

                        if (type !== 'display') {

                            return data === true;
                        }


                        return data === true

                            ? '<span class="badge bg-light-success text-success">فعال</span>'

                            : '<span class="badge bg-light-danger text-danger">غیرفعال</span>';
                    }
                },


                // ==============================
                // Column 3: Authorized Operations
                // ==============================

                {

                    data: 'id',

                    class: 'text-end align-middle',

                    defaultContent: '',

                    width: '15%',


                    render: function (data, type) {

                        const id = Number(data);


                        if (type !== 'display') {

                            return isValidBrandId(id)

                                ? id

                                : '';
                        }


                        if (!isValidBrandId(id)) {

                            return '<span class="badge badge-light-danger">نامعتبر</span>';
                        }


                        const locked =

                            brandRequestLocks.has(id);


                        const disabled = locked

                            ? 'disabled'

                            : '';


                        const toggleMenu =

                            brandPermissions.canToggleStatus

                                ? `

                                    <div class="menu-item px-3">

                                        <a href="javascript:void(0)"

                                           class="menu-link px-3 brand-toggle-action ${disabled}"

                                           data-brand-id="${id}">

                                            تغییر وضعیت

                                        </a>

                                    </div>

                                `

                                : '';


                        const editMenu =

                            brandPermissions.canAddOrEdit

                                ? `

                                    <div class="menu-item px-3">

                                        <a href="javascript:void(0)"

                                           class="menu-link px-3 brand-edit-action ${disabled}"

                                           data-brand-id="${id}">

                                            ویرایش

                                        </a>

                                    </div>

                                `

                                : '';


                        const deleteMenu =

                            brandPermissions.canDelete

                                ? `

                                    <div class="menu-item px-3 my-1">

                                        <a href="javascript:void(0)"

                                           class="menu-link px-3 text-danger bg-light-danger menu-item-delete brand-delete-action ${disabled}"

                                           data-brand-id="${id}">

                                            <i class="ki-outline ki-trash text-danger fs-4 me-2"></i>

                                            انتقال به زباله‌دان

                                        </a>

                                    </div>

                                `

                                : '';


                        if (

                            !toggleMenu &&

                            !editMenu &&

                            !deleteMenu

                        ) {

                            return '<span class="badge badge-light-secondary">فقط مشاهده</span>';
                        }


                        return `

                            <div class="card-toolbar text-end">

                                <button type="button"

                                        class="btn-icon btn btn-outline btn-sm btn-outline-solid btn-outline-gray btn-active-light-primary"

                                        data-kt-menu-trigger="click"

                                        data-kt-menu-placement="bottom-end">

                                    <i class="ki-outline ki-dots-vertical fs-3"></i>

                                </button>


                                <div class="menu menu-sub menu-sub-dropdown menu-column menu-rounded menu-gray-600 menu-state-bg-light-primary fw-semibold w-175px py-4"

                                     data-kt-menu="true">

                                    ${toggleMenu}

                                    ${editMenu}

                                    ${deleteMenu}

                                </div>

                            </div>

                        `;
                    }
                }
            ],


            destroy: true,

            ordering: false,

            scrollCollapse: true,

            paging: true,

            info: true,

            pageLength: 5,

            lengthMenu: [5, 10, 25, 50, 100],


            language: {

                url: '/Admin/assets/js/datatables/fa.json',

                lengthMenu: 'نمایش _MENU_ رکورد در صفحه',

                emptyTable: 'هیچ برندی یافت نشد.'
            },


            drawCallback: function () {

                if (typeof KTMenu !== 'undefined') {

                    KTMenu.createInstances();
                }


                $('.search-spinner')

                    .addClass('d-none');


                restoreBrandRequestLocks();
            }

        });
    }


    // ==========================================
    // 11. Dynamic Form Validation
    // ==========================================

    function initializeBrandFormValidation() {

        const $form = $('#form-modal')

            .find('#brandForm');


        if ($form.length !== 1) {

            return false;
        }


        if (

            typeof $.fn.validate !== 'function' ||

            typeof $.validator?.unobtrusive === 'undefined'

        ) {

            return false;
        }


        if (!$form.data('validator')) {

            $.validator.unobtrusive.parse($form);
        }


        return Boolean(

            $form.data('validator')

        );
    }


    // ==========================================
    // 12. Secure Partial Form Rendering
    // ==========================================

    function renderBrandForm(html) {

        if (

            typeof html !== 'string' ||

            html.trim() === ''

        ) {

            return false;
        }


        const nodes = $.parseHTML(

            html,

            document,

            false
        );


        if (!nodes) {

            return false;
        }


        const $container = $('<div>')

            .append(nodes);


        const $form = $container.find('#brandForm');


        if (

            $form.length !== 1 ||

            !$form.is('form')

        ) {

            return false;
        }


        $('#form-modal .modal-body')

            .empty()

            .append($container.contents());


        if (!initializeBrandFormValidation()) {

            $('#kt_modal_brand_submit')

                .prop('disabled', true);


            return false;
        }


        return true;
    }


    // ==========================================
    // 13. Form Processing State
    // ==========================================

    function setBrandFormProcessing(
        $form,
        isProcessing
    ) {

        $form.attr(

            'aria-busy',

            isProcessing ? 'true' : 'false'
        );


        const $submit = $form.find(

            '#kt_modal_brand_submit'
        );


        $submit.prop(

            'disabled',

            isProcessing
        );


        $form.find('#brandCancelButton')

            .prop('disabled', isProcessing);


        if (isProcessing) {

            $submit.attr(

                'data-kt-indicator',

                'on'
            );

        } else {

            $submit.removeAttr(

                'data-kt-indicator'
            );
        }
    }


    // ==========================================
    // 14. Secure Form Loading
    // ==========================================

    function showInPopup(url, title) {

        if (!brandPermissions.canAddOrEdit) {

            notifyWarning(

                'شما مجوز ایجاد یا ویرایش برند را ندارید.',

                'عدم دسترسی'
            );

            return;
        }


        if (

            isBrandFormLoading ||

            isBrandFormSubmitting

        ) {

            return;
        }


        const safeUrl = getSafeLocalUrl(url);


        if (!safeUrl) {

            notifyError(

                'مسیر بارگذاری فرم معتبر نیست.',

                'خطای امنیتی'
            );

            return;
        }


        isBrandFormLoading = true;


        $.ajax({

            type: 'GET',

            url: safeUrl.href,

            dataType: 'html',

            cache: false,

            timeout: brandAjaxTimeout,


            success: function (response) {

                if (!renderBrandForm(response)) {

                    notifyError(

                        'فرم دریافتی معتبر نیست یا به‌درستی مقداردهی نشده است.'

                    );

                    return;
                }


                $('#form-modal .modal-title')

                    .text(

                        getNotificationMessage(

                            title,

                            'مدیریت اطلاعات برند'
                        )
                    );


                $('#form-modal').modal('show');
            },


            error: function (xhr) {

                handleBrandAjaxError(xhr);
            },


            complete: function () {

                isBrandFormLoading = false;
            }

        });
    }


    // ==========================================
    // 15. Secure Brand Form Submission
    // ==========================================

    function jQueryAjaxPost(event, form) {

        event.preventDefault();


        if (!brandPermissions.canAddOrEdit) {

            notifyWarning(

                'شما مجوز ایجاد یا ویرایش برند را ندارید.',

                'عدم دسترسی'
            );

            return false;
        }


        if (isBrandFormSubmitting) {

            return false;
        }


        const $form = $(form);


        if (!initializeBrandFormValidation()) {

            notifyError(

                'امکان اعتبارسنجی فرم وجود ندارد.'

            );

            return false;
        }


        if (!$form.valid()) {

            return false;
        }


        const actionUrl = getSafeLocalUrl(

            form.action
        );


        if (!actionUrl) {

            notifyError(

                'مسیر ارسال فرم معتبر نیست.',

                'خطای امنیتی'
            );

            return false;
        }


        const formData = new FormData(form);


        if (!hasValidFormToken(formData)) {

            notifyError(

                'توکن امنیتی فرم معتبر نیست. لطفاً فرم را مجدداً باز کنید.',

                'خطای امنیتی'
            );

            return false;
        }


        const rawId = formData.get('Id');

        const brandId = Number(rawId);


        if (

            typeof rawId !== 'string' ||

            rawId.trim() === '' ||

            (

                brandId !== 0 &&

                !isValidBrandId(brandId)

            )

        ) {

            notifyError(

                'شناسه برند معتبر نیست.'

            );

            return false;
        }


        if (brandRequestLocks.has(brandId)) {

            notifyWarning(

                'عملیات دیگری برای این برند در حال انجام است.'

            );

            return false;
        }


        isBrandFormSubmitting = true;

        setBrandFormProcessing($form, true);


        $.ajax({

            type: 'POST',

            url: actionUrl.href,

            data: formData,

            contentType: false,

            processData: false,

            dataType: 'json',

            timeout: brandAjaxTimeout,


            success: function (response) {

                if (

                    !response ||

                    typeof response.success !== 'boolean'

                ) {

                    notifyError(

                        'پاسخ دریافتی از سرور معتبر نیست.'

                    );

                    return;
                }


                if (response.success === true) {

                    isBrandFormSubmitting = false;


                    document.activeElement?.blur();


                    $('#form-modal').modal('hide');


                    refreshBrandRecords();


                    notifySuccess(

                        response.message

                    );

                } else {

                    notifyError(

                        response.message

                    );
                }
            },


            error: function (xhr) {

                handleBrandAjaxError(xhr);

                refreshBrandRecords();
            },


            complete: function () {

                isBrandFormSubmitting = false;


                setBrandFormProcessing(

                    $form,

                    false
                );
            }

        });


        return false;
    }


    // ==========================================
    // 16. Secure Status Management
    // ==========================================

    async function toggleBrandStatus(id, title, isActive) {
        const panelTrigger = PanelIndicator.source();

        if (!brandPermissions.canToggleStatus) {

            notifyWarning(

                'شما مجوز تغییر وضعیت برند را ندارید.'

            );

            return;
        }


        if (

            !isValidBrandId(id) ||

            isBrandFormSubmitting ||

            brandRequestLocks.has(id)

        ) {

            return;
        }


        brandRequestLocks.add(id);

        setBrandOperationProcessing(id, true);


        let requestStarted = false;


        try {

            const actionText = isActive

                ? 'غیرفعال'

                : 'فعال';


            const result = await confirmBrandOperation({

                title: 'تغییر وضعیت برند',

                text:

                    `آیا از ${actionText} کردن برند "${title}" اطمینان دارید؟`,

                confirmButtonColor: isActive

                    ? '#CD0030'

                    : '#01CA9B'

            });


            if (!result.isConfirmed) {

                return;
            }


            const headers =

                getBrandAntiForgeryHeaders();


            if (!headers) {

                notifyError(

                    'توکن امنیتی درخواست در دسترس نیست.'

                );

                return;
            }


            requestStarted = true;


            const response = await $.ajax({
                panelTrigger,

                type: 'POST',

                url: '/Administrator/Brand/ToggleStatus',

                data: { id: id },

                headers: headers,

                dataType: 'json',

                timeout: brandAjaxTimeout

            });


            if (

                !response ||

                typeof response.success !== 'boolean'

            ) {

                notifyError(

                    'پاسخ دریافتی از سرور معتبر نیست.'

                );

                return;
            }


            if (response.success === true) {

                notifySuccess(response.message);

            } else {

                notifyError(response.message);
            }

        } catch (xhr) {

            handleBrandAjaxError(xhr);

        } finally {

            brandRequestLocks.delete(id);

            setBrandOperationProcessing(id, false);


            if (requestStarted) {

                refreshBrandRecords();
            }
        }
    }


    // ==========================================
    // 17. Secure Brand Soft Delete
    // ==========================================

    async function deleteBrand(id, title) {
        const panelTrigger = PanelIndicator.source();

        if (!brandPermissions.canDelete) {

            notifyWarning(

                'شما مجوز انتقال برند به زباله‌دان را ندارید.'

            );

            return;
        }


        if (

            !isValidBrandId(id) ||

            isBrandFormSubmitting ||

            brandRequestLocks.has(id)

        ) {

            return;
        }


        brandRequestLocks.add(id);

        setBrandOperationProcessing(id, true);


        let requestStarted = false;


        try {

            const result = await confirmBrandOperation({

                title: 'انتقال به زباله‌دان',

                text:

                    `آیا از انتقال برند "${title}" به زباله‌دان اطمینان دارید؟`,

                confirmButtonColor: '#f1416c',

                confirmButtonText: 'بله، منتقل شود'

            });


            if (!result.isConfirmed) {

                return;
            }


            const headers =

                getBrandAntiForgeryHeaders();


            if (!headers) {

                notifyError(

                    'توکن امنیتی درخواست در دسترس نیست.'

                );

                return;
            }


            requestStarted = true;


            const response = await $.ajax({
                panelTrigger,

                url: '/Administrator/Brand/Delete',

                type: 'POST',

                data: { id: id },

                headers: headers,

                dataType: 'json',

                timeout: brandAjaxTimeout

            });


            if (

                !response ||

                typeof response.success !== 'boolean'

            ) {

                notifyError(

                    'پاسخ دریافتی از سرور معتبر نیست.'

                );

                return;
            }


            if (response.success === true) {

                notifySuccess(

                    response.message,

                    'انتقال موفق'
                );

            } else {

                notifyError(response.message);
            }

        } catch (xhr) {

            handleBrandAjaxError(xhr);

        } finally {

            brandRequestLocks.delete(id);

            setBrandOperationProcessing(id, false);


            if (requestStarted) {

                refreshBrandRecords();


                if ($('#kt_modal_trash').hasClass('show')) {

                    loadTrashData();
                }
            }
        }
    }


    // ==========================================
    // 18. Open Trash Modal
    // ==========================================

    function openTrashModal() {

        $('#kt_modal_trash').modal('show');

        loadTrashData();
    }


    // ==========================================
    // 19. Secure Trash Loading
    // ==========================================

    function renderTrashMessage(message, cssClass) {

        const $cell = $('<td>')

            .attr('colspan', 2)

            .addClass(

                'text-center py-5 ' + cssClass
            )

            .text(message);


        $('#trash_table_body')

            .empty()

            .append(

                $('<tr>').append($cell)

            );
    }


    function loadTrashData() {

        const currentVersion =

            ++brandTrashLoadVersion;


        if (

            brandTrashLoadRequest &&

            brandTrashLoadRequest.readyState !== 4

        ) {

            brandTrashLoadRequest.abort();
        }


        const $tbody = $('#trash_table_body');


        $tbody.html(

            '<tr>' +

            '<td colspan="2" class="text-center py-5">' +

            '<div class="spinner-border text-primary" role="status"></div>' +

            '</td>' +

            '</tr>'

        );


        brandTrashLoadRequest = $.ajax({

            url: '/Administrator/Brand/GetDeletedBrands',

            type: 'GET',

            dataType: 'json',

            cache: false,

            timeout: brandAjaxTimeout,


            success: function (data) {

                if (

                    currentVersion !== brandTrashLoadVersion

                ) {

                    return;
                }


                if (!Array.isArray(data)) {

                    renderTrashMessage(

                        'پاسخ زباله‌دان معتبر نیست.',

                        'text-danger'
                    );

                    return;
                }


                $tbody.empty();


                if (data.length === 0) {

                    renderTrashMessage(

                        'زباله‌دان خالی است.',

                        'text-muted'
                    );

                    return;
                }


                data.forEach(function (item) {

                    const id = Number(item.id);


                    if (!isValidBrandId(id)) {

                        return;
                    }


                    const title =

                        typeof item.title === 'string'

                            ? item.title

                            : '';


                    const $row = $('<tr>')

                        .attr('id', 'trash-row-' + id);


                    const $titleCell = $('<td>')

                        .text(title);


                    const $operations = $('<td>')

                        .addClass('text-end');


                    if (brandPermissions.canRestore) {

                        const $restoreButton = $('<button>')

                            .attr({

                                type: 'button',

                                'data-brand-id': id

                            })

                            .addClass(

                                'btn btn-sm btn-light-primary brand-restore-action'

                            )

                            .data('brandTitle', title)

                            .prop(

                                'disabled',

                                brandRequestLocks.has(id)
                            )

                            .append(

                                $('<i>')

                                    .addClass('fa fa-recycle')

                            )

                            .append(

                                document.createTextNode(' بازیابی برند')

                            );


                        $operations.append($restoreButton);

                    } else {

                        $operations.append(

                            $('<span>')

                                .addClass(

                                    'badge badge-light-secondary'

                                )

                                .text('فقط مشاهده')

                        );
                    }


                    $row.append(

                        $titleCell,

                        $operations
                    );


                    $tbody.append($row);

                });


                restoreBrandRequestLocks();
            },


            error: function (xhr, textStatus) {

                if (

                    textStatus === 'abort' ||

                    currentVersion !== brandTrashLoadVersion

                ) {

                    return;
                }


                renderTrashMessage(

                    'خطا در دریافت اطلاعات زباله‌دان.',

                    'text-danger'
                );


                handleBrandAjaxError(xhr);
            },


            complete: function () {

                if (

                    currentVersion === brandTrashLoadVersion

                ) {

                    brandTrashLoadRequest = null;
                }
            }

        });
    }


    // ==========================================
    // 20. Secure Brand Restoration
    // ==========================================

    async function restoreBrand(id, title) {
        const panelTrigger = PanelIndicator.source();

        if (!brandPermissions.canRestore) {

            notifyWarning(

                'شما مجوز بازیابی برند را ندارید.'

            );

            return;
        }


        if (

            !isValidBrandId(id) ||

            isBrandFormSubmitting ||

            brandRequestLocks.has(id)

        ) {

            return;
        }


        brandRequestLocks.add(id);

        setBrandOperationProcessing(id, true);


        let requestStarted = false;


        try {

            const result = await confirmBrandOperation({

                title: 'بازیابی برند',

                text:

                    `آیا از بازیابی برند "${title}" اطمینان دارید؟ ` +

                    'برند در وضعیت غیرفعال بازیابی خواهد شد.',

                confirmButtonText: 'بله، بازیابی شود'

            });


            if (!result.isConfirmed) {

                return;
            }


            const headers =

                getBrandAntiForgeryHeaders();


            if (!headers) {

                notifyError(

                    'توکن امنیتی درخواست در دسترس نیست.'

                );

                return;
            }


            requestStarted = true;


            const response = await $.ajax({
                panelTrigger,

                url: '/Administrator/Brand/Restore',

                type: 'POST',

                data: { id: id },

                headers: headers,

                dataType: 'json',

                timeout: brandAjaxTimeout

            });


            if (

                !response ||

                typeof response.success !== 'boolean'

            ) {

                notifyError(

                    'پاسخ دریافتی از سرور معتبر نیست.'

                );

                return;
            }


            if (response.success === true) {

                notifySuccess(

                    response.message,

                    'بازیابی موفق'
                );

            } else {

                notifyError(response.message);
            }

        } catch (xhr) {

            handleBrandAjaxError(xhr);

        } finally {

            brandRequestLocks.delete(id);

            setBrandOperationProcessing(id, false);


            if (requestStarted) {

                refreshBrandRecords();

                loadTrashData();
            }
        }
    }


    // ==========================================
    // 21. Read DataTable Row Safely
    // ==========================================

    function getBrandRowData(element) {

        if (!brandDataTable) {

            return null;
        }


        const id = Number(

            $(element).attr('data-brand-id')

        );


        if (!isValidBrandId(id)) {

            return null;
        }


        const records = brandDataTable

            .rows()

            .data()

            .toArray();


        return records.find(

            record => Number(record.id) === id

        ) || null;
    }


    // ==========================================
    // 22. Register Secure Events
    // ==========================================

    function registerBrandEvents() {

        $(document)

            .off('click.brandEdit', '.brand-edit-action')

            .on(

                'click.brandEdit',

                '.brand-edit-action',

                function (event) {

                    event.preventDefault();


                    const row = getBrandRowData(this);


                    if (!row) {

                        return;
                    }


                    const id = Number(row.id);


                    if (

                        !isValidBrandId(id) ||

                        brandRequestLocks.has(id)

                    ) {

                        return;
                    }


                    showInPopup(

                        '/Administrator/Brand/AddOrEdit/' + id,

                        'ویرایش برند'
                    );
                }
            );


        $(document)

            .off('click.brandToggle', '.brand-toggle-action')

            .on(

                'click.brandToggle',

                '.brand-toggle-action',

                function (event) {

                    event.preventDefault();


                    const row = getBrandRowData(this);


                    if (!row) {

                        return;
                    }


                    toggleBrandStatus(

                        Number(row.id),

                        String(row.title || ''),

                        row.isActive === true
                    );
                }
            );


        $(document)

            .off('click.brandDelete', '.brand-delete-action')

            .on(

                'click.brandDelete',

                '.brand-delete-action',

                function (event) {

                    event.preventDefault();


                    const row = getBrandRowData(this);


                    if (!row) {

                        return;
                    }


                    deleteBrand(

                        Number(row.id),

                        String(row.title || '')
                    );
                }
            );


        $(document)

            .off('click.brandRestore', '.brand-restore-action')

            .on(

                'click.brandRestore',

                '.brand-restore-action',

                function (event) {

                    event.preventDefault();


                    const id = Number(

                        $(this).attr('data-brand-id')

                    );


                    const title = String(

                        $(this).data('brandTitle') || ''

                    );


                    restoreBrand(

                        id,

                        title
                    );
                }
            );
    }


    // ==========================================
    // 23. Export Required Public Functions
    // ==========================================

    // Required by existing Index and Partial Form.

    window.showInPopup = showInPopup;

    window.jQueryAjaxPost = jQueryAjaxPost;

    window.openTrashModal = openTrashModal;


    // ==========================================
    // 24. Page Initialization
    // ==========================================

    $(document).ready(function () {

        if (!document.getElementById('datatable_brands')) {

            return;
        }


        registerBrandEvents();


        loadBrands();


        // ======================================
        // Protect Form Modal During Submission
        // ======================================

        $('#form-modal')

            .off('hide.bs.modal.brandForm')

            .on(

                'hide.bs.modal.brandForm',

                function (event) {

                    if (isBrandFormSubmitting) {

                        event.preventDefault();
                    }
                }
            );


        // ======================================
        // Brand Search
        // ======================================

        $('#brandsSearch')

            .off('keyup.brandSearch')

            .on(

                'keyup.brandSearch',

                function () {

                    if (!brandDataTable) {

                        return;
                    }


                    $('.search-spinner')

                        .removeClass('d-none');


                    brandDataTable

                        .search($(this).val())

                        .draw();
                }
            );


        // ======================================
        // Refresh Brand DataTable
        // ======================================

        $('#kt_refresh_datatable')

            .off('click.brandRefresh')

            .on(

                'click.brandRefresh',

                function () {

                    if (!brandDataTable) {

                        return;
                    }


                    brandDataTable.ajax.reload(

                        function () {

                            notifyInfo(

                                'اطلاعات جدول برندها با موفقیت بروزرسانی شد.',

                                'بروزرسانی'
                            );
                        },

                        false
                    );
                }
            );

    });


    // ==========================================
    // Permanent Deletion Disabled
    // ==========================================

    // No HardDelete operation.
    // No direct database manipulation.
    // No automatic product modification.
    // Preserve all product relations.


})(window, document, window.jQuery);


//// تنظیمات سراسری Toastr
//toastr.options = {
//    "debug": false,
//    "closeButton": false,
//    "newestOnTop": false,
//    "progressBar": false,
//    "positionClass": "toast-top-center",
//    "preventDuplicates": false,
//    "showDuration": "600",
//    "hideDuration": "2200",
//    "timeOut": "2200",
//    "extendedTimeOut": "2200",
//    "showEasing": "swing",
//    "hideEasing": "linear",
//    "showMethod": "fadeIn",
//    "hideMethod": "fadeOut"
//};

//var brandDataTable;

//$(document).ready(function () {
//    loadBrands();

//    // جستجوی متنی با افکت اسپینر توکار
//    $('#brandsSearch').on('keyup', function () {
//        const spinner = document.querySelector('.search-spinner');
//        if (spinner) spinner.classList.remove('d-none');

//        if (brandDataTable) {
//            brandDataTable.search($(this).val()).draw();
//        }
//    });

//    // عملکرد دکمه بروزرسانی جدول
//    $('#kt_refresh_datatable').on('click', function () {
//        if (brandDataTable) {
//            brandDataTable.ajax.reload(null, false);
//            toastr.success('لیست برندها بروزرسانی شد.');
//        }
//    });
//});

//// 1. تابع لود کردن داده‌های جدول با استفاده از DataTables
//function loadBrands() {
//    brandDataTable = $('#datatable_brands').DataTable({
//        "ajax": {
//            "url": "/Administrator/Brand/LoadBrands",
//            "type": "GET",
//            "datatype": "json",
//            "dataSrc": function (json) {
//                var data = json.data ? json.data : json;
//                $('#total-brands-count').text(data && data.length > 0 ? data.length : 0);
//                return data || [];
//            },
//            "error": function (err) {
//                console.error("خطا در دریافت اطلاعات جدول:", err);
//            }
//        },
//        "columns": [
//            {
//                "data": "title",
//                "class": "text-start feature-title fs-6 ",
//            },
//            {
//                // بج های وضعیت (Status Badges)
//                "data": "isActive",
//                "class": "text-center align-middle",
//                "render": function (data, type, row) {
//                    if (data) {
//                        return `<span class="badge bg-light-success text-success">فعال</span>`;
//                    } else {
//                        return `<span class="badge bg-light-danger text-danger">غیرفعال</span>`;
//                    }
//                }
//            },
//            {
//                // منوی عملیات سه نقطه (Dropdown Actions)
//                "data": "id",
//                "class": "text-end align-middle",
//                "render": function (data, type, row) {
//                    const editUrl = `/Administrator/Brand/AddOrEdit/${data}`;
//                    const toggleUrl = `/Administrator/Brand/ToggleStatus/${data}`;

//                    // ارسال ID و Title به تابع حذف به جای URL مستقیم
//                    return `
//                    <div class="card-toolbar text-end">
//                        <button class="btn-icon btn btn-outline btn-sm btn-outline-solid btn-outline-gray btn-active-light-primary" data-kt-menu-trigger="click" data-kt-menu-placement="bottom-end">
//                            <i class="ki-outline ki-dots-vertical fs-3"></i>
//                        </button>
//                        <div class="menu menu-sub menu-sub-dropdown menu-column menu-rounded menu-gray-600 menu-state-bg-light-primary fw-semibold w-175px py-4" data-kt-menu="true">
//                            <div class="menu-item px-3">
//                                <a href="javascript:void(0)" class="menu-link px-3" onclick="toggleStatus('${toggleUrl}')">
//                                    تغییر وضعیت 
//                                </a>
//                            </div>
//                            <div class="menu-item px-3">
//                                <a href="javascript:void(0)" class="menu-link px-3" onclick="showInPopup('${editUrl}', 'ویرایش برند')">
//                                    ویرایش
//                                </a>
//                            </div>
//                            <!-- گزینه انتقال به زباله‌دان (استایل لایت-قرمز به همراه آیکون) -->
//                            <div class="menu-item px-3 my-1">
//                                <a href="javascript:void(0)" class="menu-link px-3 text-danger bg-light-danger menu-item-delete" onclick="deleteBrand(${data}, '${row.title}')">
//                                    <i class="ki-outline ki-trash text-danger fs-4 me-2"></i>
//                                    انتقال به زباله‌دان
//                                </a>
//                            </div>                           
//                        </div>
//                    </div>
//                    `;
//                },
//                "width": "15%"
//            }
//        ],
//        "destroy": true,
//        "ordering": false,
//        "scrollCollapse": true,
//        "paging": true,
//        "info": true,
//        "pageLength": 5,
//        "lengthMenu": [5, 10, 25, 50, 100],
//        "language": {
//            "url": "/Admin/assets/js/datatables/fa.json",
//            "lengthMenu": "نمایش _MENU_ رکورد در صفحه",
//            "emptyTable": "هیچ برندی یافت نشد."
//        },
//        "drawCallback": function (settings) {
//            // فعال‌سازی مجدد منوهای مترونیک بعد از هر بار لود جدول
//            if (typeof KTMenu !== 'undefined') {
//                KTMenu.createInstances();
//            }

//            // مخفی کردن اسپینر سرچ در صورت اتمام لود
//            const spinner = document.querySelector('.search-spinner');
//            if (spinner) spinner.classList.add('d-none');
//        }
//    });
//}

//// 2. تابع باز کردن Modal فرم ها
//function showInPopup(url, title) {
//    $.ajax({
//        type: 'GET',
//        url: url,
//        success: function (res) {
//            $('#form-modal .modal-body').html(res);
//            $('#form-modal').modal('show');
//        },
//        error: function (err) {
//            toastr.error("خطا در بارگذاری فرم.");
//        }
//    });
//}

//// 3. تابع ارسال فرم (Submit) با Ajax 
//// تابع ارسال فرم (Submit) با Ajax 
//function jQueryAjaxPost(event, form) { // 1. اضافه شدن event به ورودی‌ها
//    try {
//        // 2. جلوگیری از سابمیت پیش‌فرض فرم
//        event.preventDefault();

//        // 3. اعتبارسنجی سمت کلاینت (در صورت استفاده از jQuery Validation)
//        if ($(form).valid && !$(form).valid()) {
//            return false;
//        }

//        var submitButton = $(form).find('button[type="submit"]');
//        var originalButtonText = submitButton.html();
//        submitButton.prop("disabled", true);
//        submitButton.html('<span class="spinner-border spinner-border-sm align-middle ms-2"></span> در حال ثبت...');

//        // 4. حذف setTimeout برای جلوگیری از کندی مصنوعی سیستم
//        $.ajax({
//            type: 'POST',
//            url: form.action,
//            data: new FormData(form),
//            contentType: false,
//            processData: false,
//            success: function (res) {
//                if (res.success) {
//                    if (document.activeElement) {
//                        document.activeElement.blur();
//                    }

//                    $('#form-modal').modal('hide');
//                    toastr.success(res.message);

//                    // رفرش کردن دیتا تیبل
//                    if (typeof brandDataTable !== 'undefined') {
//                        brandDataTable.ajax.reload(null, false);
//                    }
//                } else {
//                    toastr.error(res.message);
//                }
//            },
//            error: function (err) {
//                // نمایش جزئیات خطا در کنسول برای دیباگ بهتر
//                console.error("Server/Network Error:", err);
//                toastr.error("خطای سیستمی رخ داد. لطفا تب Network را بررسی کنید.");
//            },
//            complete: function () {
//                submitButton.prop("disabled", false);
//                submitButton.html(originalButtonText);
//            }
//        });

//    } catch (e) {
//        console.error("Ajax Post Error: ", e);
//    }

//    return false;
//}

//// 4. تابع تغییر وضعیت (بهینه‌شده برای منوی کشویی)
//function toggleStatus(url) {
//    $.ajax({
//        type: 'POST',
//        url: url,
//        success: function (res) {
//            if (res.success) {
//                toastr.success(res.message);
//                brandDataTable.ajax.reload(null, false);
//            } else {
//                toastr.error(res.message);
//                brandDataTable.ajax.reload(null, false);
//            }
//        },
//        error: function () {
//            toastr.error('ارتباط با سرور برقرار نشد.');
//            brandDataTable.ajax.reload(null, false);
//        }
//    });
//}

//// 5. تابع انتقال به زباله دان (Soft Delete)
//function deleteBrand(id, title) {
//    Swal.fire({
//        title: "انتقال به زباله‌دان؟",
//        text: `آیا از انتقال برند "${title}" به زباله‌دان اطمینان دارید؟`,
//        icon: "warning",
//        showCancelButton: true,
//        confirmButtonText: "بله، منتقل شود!",
//        cancelButtonText: "انصراف",
//        customClass: { confirmButton: "btn btn-danger", cancelButton: "btn btn-light" }
//    }).then((result) => {
//        if (result.isConfirmed) {
//            $.ajax({
//                url: '/Administrator/Brand/Delete',
//                type: 'POST',
//                data: { id: id, __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val() },
//                success: function (res) {
//                    if (res.success) {
//                        toastr.success(res.message);
//                        brandDataTable.ajax.reload(null, false); // رفرش جدول اصلی

//                        // فراخوانی تابع دریافت تعداد از سرور
//                        refreshTrashBadgeFromServer();
//                    } else {
//                        toastr.error(res.message);
//                    }
//                },
//                error: function () {
//                    toastr.error("خطا در ارتباط با سرور");
//                }
//            });
//        }
//    });
//}

//// 6. تابع باز کردن مودال زباله‌دان
//function openTrashModal() {
//    $('#kt_modal_trash').modal('show');
//    loadTrashData();
//}

//// 7. لود اطلاعات زباله‌دان به صورت Ajax
//function loadTrashData() {
//    var tbody = $('#trash_table_body');
//    tbody.html('<tr><td colspan="2" class="text-center"><div class="spinner-border text-primary" role="status"></div></td></tr>');

//    $.ajax({
//        url: '/Administrator/Brand/GetDeletedBrands',
//        type: 'GET',
//        success: function (data) {
//            tbody.empty();
//            if (data.length === 0) {
//                tbody.append('<tr><td colspan="2" class="text-center text-muted py-5">زباله‌دان خالی است.</td></tr>');
//            } else {
//                $.each(data, function (index, item) {
//                    tbody.append(`
//                        <tr id="trash-row-${item.id}">
//                            <td>${item.title}</td>
//                            <td class="text-end">
//                                <button onclick="restoreBrand(${item.id}, '${item.title}')" class="btn btn-sm btn-light-primary">
//                                    <i class="fa fa-recycle"></i> بازیابی محصول
//                                </button>
//                            </td>
//                        </tr>
//                    `);
//                });
//            }
//        },
//        error: function () {
//            tbody.empty();
//            tbody.append('<tr><td colspan="2" class="text-center text-danger py-5">خطا در دریافت اطلاعات زباله‌دان.</td></tr>');
//        }
//    });
//}

//// 8. تابع بازیابی رکورد از زباله‌دان
//function restoreBrand(id, title) {
//    $.ajax({
//        url: '/Administrator/Brand/Restore',
//        type: 'POST',
//        data: { id: id, __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val() },
//        success: function (response) {
//            if (response.success) {
//                toastr.success(response.message);

//                // حذف سطر از جدول داخل مودال زباله‌دان
//                $('#trash-row-' + id).fadeOut(300, function () { $(this).remove(); });

//                // رفرش جدول اصلی
//                if (typeof brandDataTable !== 'undefined') {
//                    brandDataTable.ajax.reload(null, false);
//                }

//                // فراخوانی تابع دریافت تعداد از سرور
//                refreshTrashBadgeFromServer();

//            } else {
//                toastr.error(response.message);
//            }
//        },
//        error: function () {
//            toastr.error("خطا در ارتباط با سرور");
//        }
//    });
//}

//// 9. تابع جدید: دریافت زنده تعداد زباله‌دان از سرور
//function refreshTrashBadgeFromServer() {
//    $.ajax({
//        url: '/Administrator/Brand/GetDeletedCount',
//        type: 'GET',
//        success: function (res) {
//            // آپدیت کردن مستقیم متن Badge با عددی که از دیتابیس آمده است
//            $('#trash-badge').text(res.count);
//        },
//        error: function () {
//            console.error("خطا در دریافت تعداد به‌روز زباله‌دان از سرور.");
//        }
//    });
//}
