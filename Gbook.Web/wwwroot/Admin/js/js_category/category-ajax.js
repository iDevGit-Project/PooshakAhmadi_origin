// D.14.9-B.2.3 - Integrated Category Management (Administrator)
// Keep the existing hierarchical DataTable and transfer/restore modal workflow.
(function (window, document) {
    'use strict';

    // Initialize only after the actual DOM and the shared jQuery instance are ready.
    // Keep the existing module, endpoints, and permission contract intact.
    function initializeCategoryModule($) {
        const tableElement = document.getElementById('datatable_category');
        if (!tableElement || tableElement.dataset.categoryModuleInitialized === 'true') return;

        const config = document.getElementById('categoryModuleConfiguration');
        const flags = config ? config.dataset : {};
        const permissions = Object.freeze({
            canCreate: flags.canCreate === 'true',
            canEdit: flags.canEdit === 'true',
            canToggleStatus: flags.canToggleStatus === 'true',
            canDelete: flags.canDelete === 'true',
            canRestore: flags.canRestore === 'true'
        });
        const timeout = 30000;
        const baseUrl = '/Administrator/Category/';
        const select2Language = {
            noResults: () => 'هیچ نتیجه‌ای یافت نشد',
            searching: () => 'در حال جستجو...',
            errorLoading: () => 'امکان بارگذاری نتایج وجود ندارد.',
            inputTooShort: args => 'لطفاً ' + (args.minimum - args.input.length) + ' کاراکتر دیگر وارد کنید'
        };
        let categoryDataTable = null;
        let formLoading = false;
        let formSubmitting = false;
        let mainModalActive = false;
        let mainModalReady = false;
        let actionModalReady = false;
        let trashModalActive = false;
        let actionOpening = false;
        let actionBusy = false;
        let categoryAction = null;
        let reopenTrash = false;
        let trashShown = false;
        let trashRequest = null;
        let trashVersion = 0;

        function categoryEscape(value) {
            return $('<div>').text(value == null ? '' : String(value)).html();
        }

        function categoryToast(type, message, fallback = 'خطایی رخ داده است.') {
            const text = typeof message === 'string' && message.trim() ? message.trim() : fallback;
            if (window.toastr && typeof window.toastr[type] === 'function') {
                window.toastr[type](text, '', { escapeHtml: true });
            } else {
                console[type === 'error' ? 'error' : 'log'](text);
            }
        }

        function validId(id) {
            return Number.isSafeInteger(id) && id > 0 && id <= 2147483647;
        }

        function handleAjaxError(xhr, textStatus) {
            if (xhr && xhr.userMessage) {
                categoryToast('error', xhr.userMessage);
                return;
            }
            const statusText = textStatus || (xhr && xhr.statusText);
            if (statusText === 'abort') return;
            if (statusText === 'timeout') {
                categoryToast('warning', 'زمان انتظار برای پاسخ سرور پایان یافت. وضعیت اطلاعات را بررسی کنید.');
                return;
            }
            const messages = {
                400: 'درخواست نامعتبر است یا توکن امنیتی منقضی شده است. صفحه را به‌روزرسانی کنید.',
                401: 'نشست کاربری پایان یافته است. مجدداً وارد سامانه شوید.',
                403: 'شما مجوز انجام این عملیات را ندارید.',
                404: 'اطلاعات یا مسیر موردنظر یافت نشد.',
                409: 'وضعیت اطلاعات تغییر کرده است. فهرست را به‌روزرسانی کنید.',
                500: 'خطایی هنگام پردازش اطلاعات در سرور رخ داد.'
            };
            categoryToast('error', messages[xhr && xhr.status] || 'امکان دریافت پاسخ معتبر از سرور وجود ندارد.');
        }

        function categoryToken() {
            const $tokens = $('#categoryAntiForgeryTokenProvider input[name="__RequestVerificationToken"]');
            if ($tokens.length !== 1) return null;
            const token = $tokens.val();
            return typeof token === 'string' && token.trim() ? token : null;
        }

        function requireToken() {
            const token = categoryToken();
            if (!token) throw { userMessage: 'توکن امنیتی درخواست در دسترس نیست. صفحه را به‌روزرسانی کنید.' };
            return token;
        }

        function categoryPost(action, data) {
            return $.ajax({
                url: baseUrl + action,
                type: 'POST',
                data: data,
                headers: { RequestVerificationToken: requireToken() },
                dataType: 'json',
                timeout: timeout
            });
        }

        function safeFormUrl(value) {
            try {
                if (typeof value !== 'string' || !value.trim()) return null;
                const url = new URL(value, window.location.href);
                if (url.origin !== window.location.origin || url.username || url.password) return null;
                const match = url.pathname.match(/\/Administrator\/Category\/(Create|Edit)(?:\/([0-9]+))?\/?$/i);
                if (!match) return null;
                const mode = match[1].toLowerCase();
                if (mode === 'create' && !permissions.canCreate) return null;
                if (mode === 'edit' && !permissions.canEdit) return null;
                if (match[2] && !validId(Number(match[2]))) return null;
                return { url, mode };
            } catch { return null; }
        }

        // Keep Bootstrap/Metronic modal behavior and support its native API when
        // the optional jQuery modal bridge is unavailable.
        function setModalVisibility($modal, visible) {
            const element = $modal[0];
            if (!element) throw { userMessage: 'مودال موردنظر در صفحه یافت نشد.' };
            if (typeof $modal.modal === 'function') {
                $modal.modal(visible ? 'show' : 'hide');
                return;
            }
            const Modal = window.bootstrap && window.bootstrap.Modal;
            if (typeof Modal !== 'function') throw { userMessage: 'کتابخانه مودال صفحه بارگذاری نشده است.' };
            const instance = typeof Modal.getOrCreateInstance === 'function'
                ? Modal.getOrCreateInstance(element)
                : (typeof Modal.getInstance === 'function' && Modal.getInstance(element)) || new Modal(element);
            if (visible) instance.show();
            else instance.hide();
        }

        function blurModalFocus($modal) {
            const active = document.activeElement;
            if (active && $modal[0] && $modal[0].contains(active) && typeof active.blur === 'function') active.blur();
        }

        function updateTrashBadge(count) {
            if (Number.isSafeInteger(count) && count >= 0) $('#deleted-count-badge').text(count);
        }

        function updateRootFilter(records) {
            const $select = $('#parentCategoryFilter');
            const selected = String($select.val() || '');
            const roots = records.filter(row => validId(Number(row.id)) && Number(row.depth) === 0 && Number(row.rootCategoryId) === Number(row.id));
            $select.empty().append($('<option>').val('').text('همه دسته‌بندی‌ها'));
            roots.forEach(row => {
                $select.append($('<option>').val(String(row.id)).text('زیردسته‌های "' + String(row.name || '') + '"'));
            });
            $select.val(roots.some(row => String(row.id) === selected) ? selected : '');
            // Refresh Select2 display without firing the DataTable filter again in dataSrc.
            $select.trigger('change.select2');
        }

        function categoryReload(callback) {
            if (categoryDataTable) categoryDataTable.ajax.reload(callback || null, false);
        }

        function canStartAction() {
            return !actionOpening && !actionBusy && !categoryAction && !formLoading && !formSubmitting && !mainModalActive;
        }

        function getRowById(id) {
            if (!categoryDataTable || !validId(id)) return null;
            return categoryDataTable.rows().data().toArray().find(row => Number(row.id) === id) || null;
        }

        function loadCategoriesDataTable() {
            $.fn.dataTable.ext.search.push(function (settings, data, dataIndex, rowData) {
                if (!settings.nTable || settings.nTable.id !== 'datatable_category') return true;
                const selectedRoot = $('#parentCategoryFilter').val();
                if (!selectedRoot) return true;
                return !!rowData && Number(rowData.rootCategoryId) === Number(selectedRoot);
            });

            $(tableElement).off('xhr.dt.categorySecurity').on('xhr.dt.categorySecurity', function (e, settings, json, xhr) {
                if (json == null) {
                    handleAjaxError(xhr);
                    return true; // Suppress DataTables' generic alert; our handler reports the error.
                }
                updateTrashBadge(json.trashCount);
            });

            categoryDataTable = $(tableElement).DataTable({
                ajax: {
                    url: baseUrl + 'LoadCategories',
                    type: 'GET',
                    dataType: 'json',
                    cache: false,
                    timeout: timeout,
                    dataSrc: function (json) {
                        if (!json || !Array.isArray(json.data)) {
                            categoryToast('error', 'پاسخ فهرست دسته‌بندی‌ها معتبر نیست.');
                            return [];
                        }
                        updateRootFilter(json.data);
                        return json.data;
                    }
                },
                columns: [
                    {
                        data: null, defaultContent: '', className: 'text-start', width: '5%', orderable: false, searchable: false,
                        render: function (data, type, row, meta) {
                            return meta.row + meta.settings._iDisplayStart + 1;
                        }
                    },
                    {
                        data: 'name', className: 'text-start', width: '40%', defaultContent: '',
                        render: function (data, type, row) {
                            if (type !== 'display') return data || '';
                            const depth = Math.min(10, Math.max(0, Number(row.depth) || 0));
                            const indent = '&nbsp;&nbsp;&nbsp;&nbsp;'.repeat(depth);
                            const name = categoryEscape(data);
                            const rootName = categoryEscape(row.rootCategoryName);
                            const invalidRoot = Number(row.rootCategoryId) === 0;
                            const badge = invalidRoot
                                ? '<span class="badge badge-light-warning ms-2">ساختار والد نامعتبر</span>'
                                : (depth === 0
                                    ? '<span class="fw-semibold badge badge-light-success ms-2">دسته اصلی</span>'
                                    : '<small class="text-primary ms-1">(زیردسته: ' + rootName + ')</small>');
                            return indent + '<span class="' + (depth === 0 ? 'text-primary fw-semibold' : 'text-dark') + '">' +
                                (depth > 0 ? '↳ ' : '') + name + '</span>' + badge;
                        }
                    },
                    {
                        data: 'slug', className: 'text-center FEN', width: '20%', defaultContent: '',
                        render: function (data, type) {
                            return type === 'display' ? '<span dir="ltr">' + categoryEscape(data) + '</span>' : (data || '');
                        }
                    },
                    {
                        data: 'isActive', className: 'text-center', width: '15%',
                        render: function (data, type) {
                            if (type !== 'display') return data === true;
                            return data === true ? '<span class="badge badge-light-success">فعال</span>' : '<span class="badge badge-light-danger">غیرفعال</span>';
                        }
                    },
                    {
                        data: 'id', className: 'text-end align-middle', width: '15%',
                        render: function (data, type) {
                            if (type !== 'display') return data;
                            const id = Number(data);
                            if (!validId(id)) return '<span class="badge badge-light-danger">نامعتبر</span>';
                            const toggle = permissions.canToggleStatus
                                ? '<div class="menu-item px-3"><a href="#" class="menu-link px-3 category-toggle" data-id="' + id + '">تغییر وضعیت</a></div>' : '';
                            const edit = permissions.canEdit
                                ? '<div class="menu-item px-3"><a href="#" class="menu-link px-3 category-edit" data-id="' + id + '">ویرایش</a></div>' : '';
                            const remove = permissions.canDelete
                                ? '<div class="menu-item px-3 my-1"><a href="#" class="menu-link px-3 text-danger bg-light-danger menu-item-delete category-delete" data-id="' + id + '"><i class="ki-outline ki-trash text-danger fs-4 me-2"></i>انتقال به زباله‌دان</a></div>' : '';
                            if (!toggle && !edit && !remove) return '<span class="badge badge-light-secondary">فقط مشاهده</span>';
                            return '<div class="card-toolbar text-end">' +
                                '<button type="button" class="btn-icon btn btn-outline btn-sm btn-outline-solid btn-outline-gray btn-active-light-primary" data-kt-menu-trigger="click" data-kt-menu-placement="bottom-end"><i class="ki-outline ki-dots-vertical"></i></button>' +
                                '<div class="menu menu-sub menu-sub-dropdown menu-column menu-rounded menu-gray-600 menu-state-bg-light-primary fw-semibold w-175px py-4" data-kt-menu="true">' +
                                toggle + edit + remove + '</div></div>';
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
                    emptyTable: 'هیچ دسته‌بندی یافت نشد.'
                },
                // ==========================================
                // D.14.9-B.2.4-FIX.03
                // Automatic Row Number Recalculation
                // ==========================================

                drawCallback: function () {

                    // ======================================
                    // 1. Get Current DataTable API
                    // ======================================

                    const api = this.api();


                    // ======================================
                    // 2. Get Current Pagination Information
                    // ======================================

                    const pageInfo = api.page.info();


                    // ======================================
                    // 3. Recalculate Visible Row Numbers
                    // ======================================

                    api.column(0, {
                        page: 'current',
                        search: 'applied',
                        order: 'applied'
                    })
                        .nodes()
                        .each(function (cell, index) {

                            cell.textContent = String(
                                pageInfo.start + index + 1
                            );

                        });


                    // ======================================
                    // 4. Reinitialize Metronic Menus
                    // ======================================

                    if (
                        window.KTMenu &&
                        typeof window.KTMenu.createInstances === 'function'
                    ) {

                        window.KTMenu.createInstances();

                    }


                    // ======================================
                    // 5. Hide Search Spinner
                    // ======================================

                    $('.search-spinner').addClass('d-none');

                }
            });
        }

        // ------------------------------------------
        // Dynamic Create/Edit forms
        // ------------------------------------------
        function disposeFormSelect2() {
            if (typeof $.fn.select2 !== 'function') return;
            $('#modalContent select.select2-hidden-accessible').each(function () {
                try { $(this).select2('destroy'); } catch (error) { /* Optional UI plugin cleanup. */ }
            });
        }

        function renderCategoryForm(html, mode) {
            if (typeof html !== 'string' || !html.trim()) return false;
            const nodes = $.parseHTML(html, document, false);
            if (!nodes) return false;
            const $container = $('<div>').append(nodes);
            const $form = $container.find('form.ajax-form');
            const expectedId = mode === 'create' ? 'createCategoryForm' : 'editCategoryForm';
            if ($form.length !== 1 || $form.attr('id') !== expectedId) return false;
            const formUrl = safeFormUrl($form[0].action);
            if (!formUrl || formUrl.mode !== mode || String($form.attr('method')).toLowerCase() !== 'post') return false;
            const $tokens = $form.find('input[name="__RequestVerificationToken"]');
            if ($tokens.length !== 1 || !String($tokens.val() || '').trim()) return false;
            if (typeof $.fn.validate !== 'function' || !$.validator || !$.validator.unobtrusive) return false;

            disposeFormSelect2();
            $('#modalContent').empty().append($container.contents());
            $.validator.unobtrusive.parse($form);
            return !!$form.data('validator');
        }

        function initializeFormSelect2() {
            if (typeof $.fn.select2 !== 'function') return;
            $('#modalContent select[data-control="select2"]').each(function () {
                const $select = $(this);
                if ($select.hasClass('select2-hidden-accessible')) $select.select2('destroy');
                $select.select2({
                    dropdownParent: $('#mainModal'),
                    language: select2Language,
                    width: '100%',
                    allowClear: true,
                    placeholder: $select.attr('data-placeholder') || 'انتخاب دسته‌بندی والد یا اصلی'
                });
            });
        }

        async function loadModal(url) {
            if (!canStartAction() || trashModalActive) return;
            const safe = safeFormUrl(url);
            if (!safe) {
                categoryToast('error', 'مسیر فرم معتبر نیست یا مجوز دسترسی ندارید.');
                return;
            }
            formLoading = true;
            try {
                const html = await $.ajax({ type: 'GET', url: safe.url.href, dataType: 'html', cache: false, timeout: timeout });
                if (!renderCategoryForm(html, safe.mode)) {
                    categoryToast('error', 'فرم دریافتی معتبر نیست یا اعتبارسنجی آن مقداردهی نشده است.');
                    return;
                }
                setModalVisibility($('#mainModal'), true);
            } catch (xhr) {
                handleAjaxError(xhr);
            } finally {
                formLoading = false;
            }
        }

        function setFormBusy($form, busy) {
            $form.attr('aria-busy', busy ? 'true' : 'false');
            const $submit = $form.find('button[type="submit"]');
            $submit.prop('disabled', busy);
            $('#modalContent [data-bs-dismiss="modal"]').prop('disabled', busy);
            if (busy) $submit.attr('data-kt-indicator', 'on');
            else $submit.removeAttr('data-kt-indicator');
        }

        async function submitCategoryForm(event) {
            event.preventDefault();
            if (!mainModalReady || formSubmitting || actionOpening || actionBusy || categoryAction) return false;
            const form = this;
            const $form = $(form);
            const safe = safeFormUrl(form.action);
            const expectedMode = form.id === 'createCategoryForm' ? 'create' : (form.id === 'editCategoryForm' ? 'edit' : '');
            if (!safe || safe.mode !== expectedMode || String($form.attr('method')).toLowerCase() !== 'post') {
                categoryToast('error', 'فرم یا مجوز ارسال آن معتبر نیست.');
                return false;
            }
            if (typeof $.fn.valid !== 'function' || !$form.data('validator')) {
                categoryToast('error', 'امکان اعتبارسنجی فرم وجود ندارد. فرم را دوباره باز کنید.');
                return false;
            }
            if (!$form.valid()) return false;
            const data = new FormData(form);
            const tokens = data.getAll('__RequestVerificationToken');
            if (tokens.length !== 1 || typeof tokens[0] !== 'string' || !tokens[0].trim()) {
                categoryToast('error', 'توکن امنیتی فرم معتبر نیست.');
                return false;
            }
            // ==========================================
            // D.14.9-B.2.4-FIX.02
            // Create / Edit Identifier Validation
            // ==========================================

            const rawId = data.get('Id');


            // ==========================================
            // Create Category
            // ==========================================

            if (expectedMode === 'create') {

                if (
                    rawId !== null &&
                    String(rawId).trim() !== '' &&
                    Number(rawId) !== 0
                ) {

                    categoryToast(
                        'error',
                        'شناسه دسته‌بندی جدید معتبر نیست.'
                    );

                    return false;
                }

                // New categories must always have Id = 0.
                data.set('Id', '0');
            }


            // ==========================================
            // Edit Category
            // ==========================================

            else if (expectedMode === 'edit') {

                const id = Number(rawId);

                if (
                    typeof rawId !== 'string' ||
                    rawId.trim() === '' ||
                    !validId(id)
                ) {

                    categoryToast(
                        'error',
                        'شناسه دسته‌بندی موردنظر برای ویرایش معتبر نیست.'
                    );

                    return false;
                }
            }


            // ==========================================
            // Invalid Operation
            // ==========================================

            else {

                categoryToast(
                    'error',
                    'نوع عملیات دسته‌بندی معتبر نیست.'
                );

                return false;
            }
            const slug = String(data.get('Slug') || '').trim().toLowerCase();
            if (slug.length > 100 || !/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(slug)) {
                categoryToast('warning', 'لینک دسته‌بندی باید شامل حروف انگلیسی، اعداد و خط تیره میان بخش‌ها باشد.');
                return false;
            }
            data.set('Slug', slug);
            formSubmitting = true;
            setFormBusy($form, true);
            try {
                const response = await $.ajax({
                    url: safe.url.href, type: 'POST', data, processData: false, contentType: false,
                    dataType: 'json', timeout: timeout
                });
                if (!response || typeof response.success !== 'boolean') {
                    categoryToast('error', 'پاسخ دریافتی از سرور معتبر نیست.');
                    categoryReload();
                    return false;
                }
                if (response.success === true) {
                    formSubmitting = false;
                    setFormBusy($form, false);
                    blurModalFocus($('#mainModal'));
                    setModalVisibility($('#mainModal'), false);
                    categoryToast('success', response.message, 'اطلاعات با موفقیت ذخیره شد.');
                    categoryReload();
                } else {
                    categoryToast('error', response.message, 'ثبت اطلاعات ناموفق بود.');
                }
            } catch (xhr) {
                handleAjaxError(xhr);
                categoryReload();
            } finally {
                formSubmitting = false;
                setFormBusy($form, false);
            }
            return false;
        }

        // ------------------------------------------
        // Existing confirmation/transfer modal
        // ------------------------------------------
        function categoryCreateActionModal() {
            if ($('#category_action_modal').length) return;
            $('body').append(
                '<div class="modal fade" id="category_action_modal" tabindex="-1" aria-labelledby="category-action-title" aria-hidden="true" data-bs-backdrop="static" data-bs-keyboard="false">' +
                '<div class="modal-dialog modal-dialog-centered"><div class="modal-content">' +
                '<div class="modal-header"><h5 class="modal-title" id="category-action-title"></h5><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="بستن"></button></div>' +
                '<div class="modal-body"><p id="category-action-description"></p>' +
                '<div id="category-action-transfer" class="d-none"><label for="category-action-parent" class="form-label">دسته‌بندی والد جدید</label>' +
                '<select id="category-action-parent" class="form-select mb-3"></select>' +
                '<div class="form-check"><input type="checkbox" class="form-check-input" id="category-action-root">' +
                '<label class="form-check-label" for="category-action-root">انتقال به دسته اصلی (بدون والد)</label></div></div></div>' +
                '<div class="modal-footer"><button type="button" class="btn btn-light" data-bs-dismiss="modal">انصراف</button>' +
                '<button id="category-action-submit" type="button" class="btn btn-primary">تأیید</button></div></div></div></div>'
            );
        }

        function setActionBusy(busy) {
            actionBusy = busy;
            const $modal = $('#category_action_modal');
            $modal.attr('aria-busy', busy ? 'true' : 'false');
            $('#category-action-submit').prop('disabled', busy).text(busy ? 'در حال پردازش...' : (categoryAction ? categoryAction.confirmText : 'تأیید'));
            $modal.find('[data-bs-dismiss="modal"]').prop('disabled', busy);
            $('#category-action-root').prop('disabled', busy);
            $('#category-action-parent').prop('disabled', busy || $('#category-action-root').prop('checked'));
        }

        function resetTransferOptions() {
            $('#category-action-parent').empty().append($('<option>').val('').text('— انتخاب دسته‌بندی جایگزین —'));
            $('#category-action-root').prop('checked', false);
        }

        async function fetchTransferOptions(id) {
            resetTransferOptions();
            const categories = await $.ajax({
                url: baseUrl + 'GetCategoriesForTransfer', type: 'GET', data: { excludeId: id },
                dataType: 'json', cache: false, timeout: timeout
            });
            if (!Array.isArray(categories)) throw { userMessage: 'پاسخ فهرست دسته‌بندی‌های مقصد معتبر نیست.' };
            const $select = $('#category-action-parent');
            categories.forEach(item => {
                const optionId = Number(item.id);
                if (validId(optionId)) $select.append($('<option>').val(String(optionId)).text(String(item.name || '')));
            });
        }

        function configureAction(action) {
            $('#category-action-title').text(action.title);
            $('#category-action-description').text(action.description);
            $('#category-action-transfer').toggleClass('d-none', !action.needsTransfer);
            $('#category-action-submit').removeClass('btn-danger btn-success btn-warning btn-primary')
                .addClass(action.kind === 'delete' ? 'btn-danger' : action.kind === 'restore' ? 'btn-success' : 'btn-primary');
            setActionBusy(false);
        }

        function actionAllowed(kind) {
            return kind === 'delete' ? permissions.canDelete : kind === 'restore' ? permissions.canRestore : kind === 'toggle' && permissions.canToggleStatus;
        }

        async function beginAction(action) {
            if (!canStartAction() || !validId(action.id) || !actionAllowed(action.kind)) return;
            const $trash = $('#kt_modal_trash');
            if (trashModalActive && (!trashShown || action.kind !== 'restore')) return;
            if (action.kind === 'restore' && !trashShown) return;
            actionOpening = true;
            try {
                resetTransferOptions();
                if (action.needsTransfer) await fetchTransferOptions(action.id);
                categoryAction = action;
                configureAction(action);
                if ($trash.hasClass('show')) {
                    reopenTrash = true;
                    // Bootstrap supports one modal at a time; wait for the real transition.
                    $trash.one('hidden.bs.modal.categoryActionOpen', function () {
                        setModalVisibility($('#category_action_modal'), true);
                    });
                    blurModalFocus($trash);
                    setModalVisibility($trash, false);
                } else {
                    setModalVisibility($('#category_action_modal'), true);
                }
            } catch (xhr) {
                categoryAction = null;
                handleAjaxError(xhr);
            } finally {
                actionOpening = false;
            }
        }

        function toggleStatus(id, isActive, hasChildren, categoryName) {
            const active = isActive === true;
            beginAction({
                kind: 'toggle', id, name: categoryName, desiredStatus: !active, needsTransfer: false,
                title: active ? 'غیرفعال‌سازی دسته‌بندی' : 'فعال‌سازی دسته‌بندی',
                description: (active ? 'دسته‌بندی «' + categoryName + '» غیرفعال شود؟' : 'دسته‌بندی «' + categoryName + '» فعال شود؟') +
                    (active && hasChildren ? ' در صورت نبود محصول فعال در شاخه، زیردسته‌های حذف‌نشده نیز غیرفعال خواهند شد.' : ''),
                confirmText: active ? 'غیرفعال شود' : 'فعال شود'
            });
        }

        function confirmDelete(id, name, hasChildren) {
            beginAction({
                kind: 'delete', id, name, needsTransfer: hasChildren === true,
                title: 'انتقال دسته‌بندی به زباله‌دان',
                description: hasChildren === true
                    ? 'دسته‌بندی «' + name + '» دارای زیردسته است. مقصد انتقال زیردسته‌های حذف‌نشده را مشخص کنید.'
                    : 'دسته‌بندی «' + name + '» به زباله‌دان منتقل شود؟',
                confirmText: 'تأیید انتقال'
            });
        }

        function restoreCategory(id, name) {
            beginAction({
                kind: 'restore', id, name, needsTransfer: false,
                title: 'بازیابی دسته‌بندی',
                description: 'دسته‌بندی «' + name + '» در وضعیت غیرفعال بازیابی شود؟',
                confirmText: 'بازیابی شود'
            });
        }

        async function requestNewParent(action, message) {
            // Stay in the same modal. This also handles a stale Delete request that now needs a destination.
            action.needsTransfer = true;
            action.title = action.kind === 'restore' ? 'انتخاب والد جدید برای بازیابی' : 'انتخاب مقصد انتقال زیردسته‌ها';
            action.description = typeof message === 'string' && message.trim() ? message : 'والد معتبر یا ریشه را انتخاب کنید.';
            $('#category-action-title').text(action.title);
            $('#category-action-description').text(action.description);
            $('#category-action-transfer').removeClass('d-none');
            try { await fetchTransferOptions(action.id); }
            catch (xhr) { handleAjaxError(xhr); }
        }

        async function submitCategoryAction() {
            if (!actionModalReady || !categoryAction || actionBusy || actionOpening || !actionAllowed(categoryAction.kind)) return;
            const action = categoryAction;
            if (!validId(action.id)) return;
            let parentId = null;
            let moveToRoot = false;
            if (action.needsTransfer) {
                const selected = $('#category-action-parent').val();
                parentId = selected ? Number(selected) : null;
                moveToRoot = $('#category-action-root').prop('checked') === true;
                if ((parentId !== null && !validId(parentId)) || (moveToRoot && parentId !== null) || (!moveToRoot && parentId === null)) {
                    categoryToast('warning', 'یک والد معتبر انتخاب کنید یا گزینه انتقال به دسته اصلی را فعال کنید.');
                    return;
                }
            }
            setActionBusy(true);
            try {
                let response;
                if (action.kind === 'toggle') {
                    response = await categoryPost('ToggleStatus', { id: action.id, isActive: action.desiredStatus });
                } else {
                    response = await categoryPost(action.kind === 'delete' ? 'Delete' : 'Restore', {
                        id: action.id, newParentId: parentId === null ? '' : parentId, moveToRoot
                    });
                }
                if (!response || typeof response.success !== 'boolean') {
                    categoryToast('error', 'پاسخ دریافتی از سرور معتبر نیست.');
                    categoryReload();
                    return;
                }
                if (response.success === true) {
                    setActionBusy(false);
                    blurModalFocus($('#category_action_modal'));
                    setModalVisibility($('#category_action_modal'), false);
                    categoryToast('success', response.message, 'عملیات با موفقیت انجام شد.');
                    categoryReload();
                } else if (response.requiresNewParent === true && action.kind !== 'toggle') {
                    categoryToast('warning', response.message, 'انتخاب والد جدید لازم است.');
                    await requestNewParent(action, response.message);
                } else {
                    categoryToast('error', response.message, 'انجام عملیات امکان‌پذیر نیست.');
                }
            } catch (xhr) {
                handleAjaxError(xhr);
                if (!xhr || !xhr.userMessage) categoryReload();
            } finally {
                setActionBusy(false);
            }
        }

        // ------------------------------------------
        // Trash modal (safe DOM rendering)
        // ------------------------------------------
        function renderTrashMessage(message, cssClass) {
            $('#trash_table_body').empty().append($('<tr>').append(
                $('<td>').attr('colspan', 3).addClass('text-center py-4 ' + cssClass).text(message)
            ));
        }

        function openTrashModal() {
            if (!canStartAction() || trashModalActive) return;
            try {
                setModalVisibility($('#kt_modal_trash'), true);
                loadTrashData();
            } catch (error) {
                handleAjaxError(error);
            }
        }

        function loadTrashData() {
            const version = ++trashVersion;
            if (trashRequest && trashRequest.readyState !== 4) trashRequest.abort();
            const $tbody = $('#trash_table_body');
            $tbody.html('<tr><td colspan="3" class="text-center py-4"><div class="spinner-border text-primary" role="status"></div></td></tr>');
            trashRequest = $.ajax({
                url: baseUrl + 'GetDeletedCategories', type: 'GET', dataType: 'json', cache: false, timeout: timeout,
                success: function (items) {
                    if (version !== trashVersion) return;
                    if (!Array.isArray(items)) {
                        renderTrashMessage('پاسخ زباله‌دان معتبر نیست.', 'text-danger');
                        return;
                    }
                    $tbody.empty();
                    if (items.length === 0) {
                        renderTrashMessage('هیچ دسته‌بندی حذف‌شده‌ای یافت نشد.', 'text-muted');
                        return;
                    }
                    items.forEach(item => {
                        const id = Number(item.id);
                        if (!validId(id)) return;
                        const name = String(item.title || '');
                        const $row = $('<tr>').attr('id', 'trash-row-' + id);
                        $('<td>').addClass('text-center fs-6').text(name).appendTo($row);
                        $('<td>').addClass('text-center fs-6').text(String(item.parentTitle || 'ندارد')).appendTo($row);
                        const $action = $('<td>').addClass('text-center').appendTo($row);
                        if (permissions.canRestore) {
                            $('<button>').attr({ type: 'button', title: 'بازیابی دسته‌بندی' })
                                .addClass('btn btn-sm btn-light-success btn-restore m-1').text('بازیابی دسته‌بندی')
                                .on('click', function () { restoreCategory(id, name); }).appendTo($action);
                        } else {
                            $('<span>').addClass('badge badge-light-secondary').text('فقط مشاهده').appendTo($action);
                        }
                        $tbody.append($row);
                    });
                    if (!$tbody.children().length) renderTrashMessage('رکورد معتبری دریافت نشد.', 'text-muted');
                },
                error: function (xhr, status) {
                    if (version !== trashVersion || status === 'abort') return;
                    renderTrashMessage('خطا در دریافت اطلاعات زباله‌دان.', 'text-danger');
                    handleAjaxError(xhr, status);
                },
                complete: function () { if (version === trashVersion) trashRequest = null; }
            });
        }

        // Explicit, page-specific exports prevent collisions with other modules.
        window.categoryLoadModal = loadModal;
        window.categoryOpenTrashModal = openTrashModal;
        // Preserve the previous public names for existing Category callers only.
        window.loadModal = loadModal;
        window.openTrashModal = openTrashModal;

        // Register the core events before optional plugins and DataTables startup.
        categoryCreateActionModal();
        $('#categoriesSearch').off('input.category').on('input.category', function () {
            if (!categoryDataTable) return;
            $('.search-spinner').removeClass('d-none');
            categoryDataTable.search(this.value).draw();
        });
        $('#parentCategoryFilter').off('change.category').on('change.category', function () {
            if (categoryDataTable) categoryDataTable.draw();
        });
        $('#kt_refresh_datatable').off('click.category').on('click.category', function () {
            if (!canStartAction()) return;
            categoryReload(() => categoryToast('success', 'فهرست دسته‌بندی‌ها به‌روزرسانی شد.'));
        });

        // Document delegation also works when Metronic moves its dropdown outside the table.
        $(document).off('click.categoryEdit', '.category-edit').on('click.categoryEdit', '.category-edit', function (event) {
            event.preventDefault();
            const id = Number($(this).attr('data-id'));
            if (permissions.canEdit && getRowById(id)) loadModal(baseUrl + 'Edit/' + id);
        });
        $(document).off('click.categoryDelete', '.category-delete').on('click.categoryDelete', '.category-delete', function (event) {
            event.preventDefault();
            const row = getRowById(Number($(this).attr('data-id')));
            if (permissions.canDelete && row) confirmDelete(Number(row.id), String(row.name || ''), row.hasChildren === true);
        });
        $(document).off('click.categoryToggle', '.category-toggle').on('click.categoryToggle', '.category-toggle', function (event) {
            event.preventDefault();
            const row = getRowById(Number($(this).attr('data-id')));
            if (permissions.canToggleStatus && row) toggleStatus(Number(row.id), row.isActive === true, row.hasChildren === true, String(row.name || ''));
        });

        // Scope the form handler to this page's modal, not Product Quick Add or other forms.
        $(document).off('submit.categoryForm', '#modalContent form.ajax-form')
            .on('submit.categoryForm', '#modalContent form.ajax-form', submitCategoryForm);
        $('#mainModal').on('show.bs.modal.categoryForm', function () { mainModalActive = true; mainModalReady = false; })
            .on('shown.bs.modal.categoryForm', function () {
                mainModalReady = true;
                try { initializeFormSelect2(); }
                catch (error) { categoryToast('warning', 'فهرست انتخاب والد با حالت ساده در دسترس است.'); }
            })
            .on('hide.bs.modal.categoryForm', function (event) {
                if (formSubmitting) event.preventDefault();
                else { mainModalReady = false; blurModalFocus($(this)); }
            }).on('hidden.bs.modal.categoryForm', function () {
                mainModalActive = false;
                mainModalReady = false;
                try { disposeFormSelect2(); }
                finally { $('#modalContent').empty(); }
            });

        $('#category-action-submit').off('click.categoryAction').on('click.categoryAction', submitCategoryAction);
        $('#category-action-root').off('change.categoryAction').on('change.categoryAction', function () {
            $('#category-action-parent').val('').prop('disabled', actionBusy || this.checked);
        });
        $('#category_action_modal').on('shown.bs.modal.categoryAction', function () { actionModalReady = true; })
            .on('hide.bs.modal.categoryAction', function (event) {
                if (actionBusy) event.preventDefault();
                else { actionModalReady = false; blurModalFocus($(this)); }
            }).on('hidden.bs.modal.categoryAction', function () {
                actionModalReady = false;
                categoryAction = null;
                setActionBusy(false);
                if (reopenTrash) {
                    reopenTrash = false;
                    setModalVisibility($('#kt_modal_trash'), true);
                    loadTrashData();
                }
            });
        $('#kt_modal_trash').on('show.bs.modal.categoryTrash', function () { trashModalActive = true; trashShown = false; })
            .on('shown.bs.modal.categoryTrash', function () { trashShown = true; })
            .on('hide.bs.modal.categoryTrash', function () {
                trashShown = false;
                blurModalFocus($(this));
            }).on('hidden.bs.modal.categoryTrash', function () {
                trashModalActive = false;
                trashShown = false;
                ++trashVersion;
                if (trashRequest && trashRequest.readyState !== 4) trashRequest.abort();
                trashRequest = null;
            });
        // Mark initialized only after core event registration succeeded.
        tableElement.dataset.categoryModuleInitialized = 'true';

        if (!config) {
            categoryToast('warning', 'تنظیمات مجوزهای دسته‌بندی در صفحه یافت نشد. عملیات تغییر اطلاعات غیرفعال است.');
        }

        if (window.toastr) {
            window.toastr.options = $.extend({}, window.toastr.options, {
                closeButton: false, newestOnTop: true, progressBar: false,
                positionClass: 'toast-top-center', preventDuplicates: true,
                timeOut: 3500, extendedTimeOut: 1500, escapeHtml: true, rtl: true
            });
        }

        // Select2 is optional. Its initialization must not stop all page handlers.
        // Do not change global Select2 defaults for other Administrator modules.
        if (typeof $.fn.select2 === 'function') {
            try {
                const $filter = $('#parentCategoryFilter');
                if (!$filter.hasClass('select2-hidden-accessible')) {
                    $filter.select2({ language: select2Language, width: '200px' });
                }
            } catch (error) {
                categoryToast('warning', 'فیلتر دسته‌بندی با حالت ساده در دسترس است.');
            }
        }

        // A table initialization failure must not disable Create or Trash modals.
        try {
            if (typeof $.fn.DataTable !== 'function' || !$.fn.dataTable || !$.fn.dataTable.ext) {
                throw { userMessage: 'کتابخانه جدول دسته‌بندی‌ها بارگذاری نشده است.' };
            }
            loadCategoriesDataTable();
        } catch (error) {
            handleAjaxError(error);
        }
    }

    function startCategoryModule() {
        const $ = window.jQuery;
        if (typeof $ !== 'function' || !$.fn) {
            // Shared scripts may be deferred by the existing layout.
            if (document.readyState !== 'complete') {
                window.addEventListener('load', startCategoryModule, { once: true });
            } else if (document.getElementById('datatable_category')) {
                window.AppToast('error', 'کتابخانهٔ لازم برای نمایش دسته‌بندی‌ها بارگذاری نشد.');
            }
            return;
        }
        $(function () { initializeCategoryModule($); });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', startCategoryModule, { once: true });
    } else {
        startCategoryModule();
    }
})(window, document);
