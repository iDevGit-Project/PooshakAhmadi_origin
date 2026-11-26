/* PooshakAhmadi-Shop | Category management | D.13.3.4
 * Compatible with existing Controller URLs, DataTables, Metronic and Bootstrap jQuery modal bridge.
 * Uses Toastr for notifications; Bootstrap for confirmations; no SweetAlert2 dialogs.
 */
'use strict';

var categoryDataTable = null;
var categoryAction = null;
var categoryTrashWasOpen = false;
var categoryRestoreNeedsNewParent = false;

function categoryEscape(value) {
    return $('<div>').text(value == null ? '' : String(value)).html();
}

function categoryToast(type, message) {
    // The current page already uses Toastr. Do not guess an undocumented AppFeedback API.
    const text = String(message || 'خطایی رخ داده است.');
    if (window.toastr && typeof toastr[type] === 'function') {
        toastr[type](text);
    } else {
        console[type === 'error' ? 'error' : 'log'](text);
    }
}

function categoryToken() {
    return $('input[name="__RequestVerificationToken"]').first().val() ||
        $('meta[name="request-verification-token"]').attr('content') || '';
}

function categoryPost(url, data, onSuccess) {
    const token = categoryToken();
    if (!token) {
        categoryToast('error', 'توکن امنیتی فرم یافت نشد. صفحه را مجدداً بارگذاری کنید.');
        return;
    }
    $.ajax({
        url: url,
        type: 'POST',
        data: $.extend({}, data, { __RequestVerificationToken: token }),
        success: onSuccess,
        error: function (xhr) {
            if (xhr.status === 400) {
                categoryToast('error', 'درخواست نامعتبر است یا توکن امنیتی منقضی شده است. صفحه را تازه‌سازی کنید.');
            } else if (xhr.status === 401 || xhr.status === 403) {
                categoryToast('error', 'مجوز انجام این عملیات را ندارید یا نشست شما پایان یافته است.');
            } else {
                categoryToast('error', 'ارتباط با سرور برقرار نشد.');
            }
            categorySetActionBusy(false);
        }
    });
}

function categoryReload() {
    if (categoryDataTable) categoryDataTable.ajax.reload(null, false);
    refreshTrashBadgeFromServer();
}

$(document).ready(function () {
    if (window.toastr) {
        toastr.options = $.extend({}, toastr.options, {
            closeButton: false,
            newestOnTop: true,
            progressBar: false,
            positionClass: 'toast-top-center',
            preventDuplicates: true,
            timeOut: 3500,
            extendedTimeOut: 1500,
            escapeHtml: true
        });
    }

    loadCategoriesDataTable();
    refreshTrashBadgeFromServer();
    categoryCreateActionModal();

    $('#categoriesSearch').on('input', function () {
        const spinner = document.querySelector('.search-spinner');
        if (spinner) spinner.classList.remove('d-none');
        if (categoryDataTable) categoryDataTable.search(this.value).draw();
        setTimeout(function () { if (spinner) spinner.classList.add('d-none'); }, 200);
    });

    $('#kt_refresh_datatable').on('click', function () {
        categoryReload();
        categoryToast('success', 'فهرست دسته‌بندی‌ها به‌روزرسانی شد.');
    });

    $.fn.dataTable.ext.search.push(function (settings, data, dataIndex, rowData) {
        // Do not interfere with unrelated DataTables on the page.
        if (!settings.nTable || settings.nTable.id !== 'datatable_category') return true;
        const selectedParent = $('#parentCategoryFilter').val();
        if (!selectedParent) return true;
        if (!rowData) return true;
        const parentName = rowData.depth === 0 ? rowData.name : rowData.rootCategoryName;
        return parentName === selectedParent;
    });

    $('#parentCategoryFilter').on('change', function () {
        if (categoryDataTable) categoryDataTable.draw();
    });

    fixModalAriaHidden('kt_modal_trash');
    fixModalAriaHidden('mainModal');
    fixModalAriaHidden('category_action_modal');

    $(document).on('click', '#category-action-submit', function () {
        if (!categoryAction) return;
        let parentId = null;
        let moveRoot = false;
        if (categoryAction.needsTransfer) {
            parentId = $('#category-action-parent').val() || null;
            moveRoot = $('#category-action-root').prop('checked');
            if ((parentId && moveRoot) || (!parentId && !moveRoot)) {
                categoryToast('warning', 'یک والد معتبر انتخاب کنید یا گزینه دسته اصلی را فعال کنید.');
                return;
            }
        }
        categorySetActionBusy(true);
        if (categoryAction.kind === 'delete') {
            executeDeleteAjax(categoryAction.id, parentId, moveRoot);
        } else if (categoryAction.kind === 'restore') {
            executeRestoreAjax(categoryAction.id, parentId, moveRoot, categoryAction.name);
        } else if (categoryAction.kind === 'toggle') {
            executeToggleStatusAjax(categoryAction.id);
        }
    });

    $(document).on('change', '#category-action-root', function () {
        $('#category-action-parent').prop('disabled', this.checked).val('');
    });
});

function loadCategoriesDataTable() {
    categoryDataTable = $('#datatable_category').DataTable({
        ajax: {
            url: '/Administrator/Category/LoadCategories',
            type: 'GET',
            dataSrc: function (json) { return json && Array.isArray(json.data) ? json.data : []; },
            error: function () { categoryToast('error', 'بارگذاری دسته‌بندی‌ها ناموفق بود.'); }
        },
        columns: [
            {
                data: null, className: 'text-start', width: '5%',
                render: function (data, type, row, meta) {
                    return meta.row + meta.settings._iDisplayStart + 1;
                }
            },
            {
                data: 'name', className: 'text-start', width: '40%',
                render: function (data, type, row) {
                    if (type !== 'display') return data || '';
                    const depth = Math.min(10, Math.max(0, Number(row.depth) || 0));
                    const indent = '&nbsp;&nbsp;&nbsp;&nbsp;'.repeat(depth);
                    const name = categoryEscape(data);
                    const rootName = categoryEscape(row.rootCategoryName);
                    const badge = depth === 0
                        ? '<span class="fw-semibold badge badge-light-success ms-2">دسته اصلی</span>'
                        : '<small class="text-primary ms-1">(زیردسته: ' + rootName + ')</small>';
                    return indent + '<span class="' + (depth === 0 ? 'text-primary fw-semibold' : 'text-dark') + '">' +
                        (depth > 0 ? '↳ ' : '') + name + '</span>' + badge;
                }
            },
            {
                data: 'slug', className: 'text-center FEN', width: '20%',
                render: function (data, type) {
                    return type === 'display' ? categoryEscape(data) : (data || '');
                }
            },
            {
                data: 'isActive', className: 'text-center', width: '15%',
                render: function (data, type) {
                    if (type !== 'display') return data;
                    return data
                        ? '<span class="badge badge-light-success">فعال</span>'
                        : '<span class="badge badge-light-danger">غیرفعال</span>';
                }
            },
            {
                data: 'id', className: 'text-end align-middle', width: '15%',
                render: function (data, type, row) {
                    if (type !== 'display') return data;
                    const id = Number(data);
                    if (!Number.isInteger(id) || id <= 0) return '';
                    const name = categoryEscape(row.name);
                    const hasChildren = !!row.hasChildren;
                    const active = !!row.isActive;
                    return '<div class="card-toolbar text-end">' +
                        '<button class="btn-icon btn btn-outline btn-sm btn-outline-solid btn-outline-gray btn-active-light-primary" data-kt-menu-trigger="click" data-kt-menu-placement="bottom-end" type="button"><i class="ki-outline ki-dots-vertical"></i></button>' +
                        '<div class="menu menu-sub menu-sub-dropdown menu-column menu-rounded menu-gray-600 menu-state-bg-light-primary fw-semibold w-175px py-4" data-kt-menu="true">' +
                        '<div class="menu-item px-3"><a href="#" class="menu-link px-3 category-toggle" data-id="' + id + '" data-active="' + active + '" data-children="' + hasChildren + '">تغییر وضعیت</a></div>' +
                        '<div class="menu-item px-3"><a href="#" class="menu-link px-3 category-edit" data-id="' + id + '">ویرایش</a></div>' +
                        '<div class="menu-item px-3 my-1"><a href="#" class="menu-link px-3 text-danger bg-light-danger menu-item-delete category-delete" data-id="' + id + '" data-children="' + hasChildren + '"><i class="ki-outline ki-trash text-danger fs-4 me-2"></i>انتقال به زباله‌دان</a></div>' +
                        '</div></div>';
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
        drawCallback: function () {
            if (window.KTMenu && typeof KTMenu.createInstances === 'function') {
                KTMenu.createInstances();
            }
        }
    });

    // Delegated events survive every DataTable redraw.
    $('#datatable_category').on('click', '.category-edit', function (event) {
        event.preventDefault();
        loadModal('/Administrator/Category/Edit/' + Number($(this).data('id')));
    }).on('click', '.category-delete', function (event) {
        event.preventDefault();
        const row = categoryDataTable.row($(this).closest('tr')).data();
        confirmDelete(Number($(this).data('id')), row ? row.name : '', $(this).data('children'));
    }).on('click', '.category-toggle', function (event) {
        event.preventDefault();
        const row = categoryDataTable.row($(this).closest('tr')).data();
        toggleStatus(Number($(this).data('id')), $(this).data('active'), $(this).data('children'), row ? row.name : '');
    });
}

function loadModal(url) {
    $.get(url, function (html) {
        // Endpoint returns a trusted Razor partial; keep pre-existing partial-view workflow.
        $('#modalContent').html(html);
        const $form = $('#modalContent').find('form.ajax-form');
        if ($form.length && $.validator && $.validator.unobtrusive) {
            $form.removeData('validator').removeData('unobtrusiveValidation');
            $.validator.unobtrusive.parse($form);
        }
        $('#mainModal').modal('show');
    }).fail(function () {
        categoryToast('error', 'خطا در دریافت فرم از سرور.');
    });
}

$(document).on('submit', 'form.ajax-form', function (event) {
    event.preventDefault();
    const $form = $(this);
    if ($.fn.valid && !$form.valid()) return false;
    const $button = $form.find('button[type="submit"]');
    const oldHtml = $button.html();
    if (!$form.find('input[name="__RequestVerificationToken"]').length && !categoryToken()) {
        categoryToast('error', 'توکن امنیتی فرم یافت نشد.');
        return false;
    }
    const formData = $form.serializeArray();
    if (!formData.some(x => x.name === '__RequestVerificationToken')) {
        formData.push({ name: '__RequestVerificationToken', value: categoryToken() });
    }
    $button.prop('disabled', true).html('<span class="spinner-border spinner-border-sm align-middle ms-2"></span> در حال ثبت...');
    $.ajax({
        url: $form.attr('action'), type: ($form.attr('method') || 'POST').toUpperCase(), data: $.param(formData),
        success: function (response) {
            if (response && response.success) {
                $('#mainModal').modal('hide');
                categoryToast('success', response.message || 'عملیات با موفقیت انجام شد.');
                categoryReload();
            } else {
                categoryToast('error', response && response.message || 'ثبت اطلاعات ناموفق بود.');
            }
        },
        error: function (xhr) {
            categoryToast('error', xhr.status === 400 ? 'درخواست نامعتبر است یا توکن امنیتی منقضی شده است.' : 'ارتباط با سرور برقرار نشد.');
        },
        complete: function () { $button.prop('disabled', false).html(oldHtml); }
    });
    return false;
});

function categoryCreateActionModal() {
    if ($('#category_action_modal').length) return;
    $('body').append(
        '<div class="modal fade" id="category_action_modal" tabindex="-1" aria-labelledby="category-action-title" aria-hidden="true">' +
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
    $('#category_action_modal').on('hidden.bs.modal', function () {
        if (categoryTrashWasOpen && !categoryRestoreNeedsNewParent) {
            categoryTrashWasOpen = false;
            $('#kt_modal_trash').modal('show');
            loadTrashData();
        }
    });
}

function categorySetActionBusy(busy) {
    const $btn = $('#category-action-submit');
    $btn.prop('disabled', !!busy).text(busy ? 'در حال پردازش...' : (categoryAction && categoryAction.confirmText || 'تأیید'));
}

function categoryShowAction(options) {
    categoryAction = options;
    $('#category-action-title').text(options.title || 'تأیید عملیات');
    $('#category-action-description').text(options.description || '');
    $('#category-action-root').prop('checked', false);
    $('#category-action-parent').val('').prop('disabled', false);
    $('#category-action-transfer').toggleClass('d-none', !options.needsTransfer);
    $('#category-action-submit').removeClass('btn-danger btn-success btn-warning btn-primary')
        .addClass(options.kind === 'delete' ? 'btn-danger' : (options.kind === 'restore' ? 'btn-success' : 'btn-primary'));
    categorySetActionBusy(false);
    // Bootstrap does not support two simultaneously open modals reliably.
    const $trash = $('#kt_modal_trash');
    if ($trash.hasClass('show')) {
        categoryTrashWasOpen = true;
        $trash.one('hidden.bs.modal', function () {
            $('#category_action_modal').modal('show');
        });
        $trash.modal('hide');
    } else {
        $('#category_action_modal').modal('show');
    }
}

function categoryFetchTransferOptions(excludeId, callback) {
    $.get('/Administrator/Category/GetCategoriesForTransfer', { excludeId: excludeId })
        .done(function (categories) {
            if (!Array.isArray(categories)) {
                categoryToast('error', 'پاسخ فهرست دسته‌بندی‌ها معتبر نیست.');
                return;
            }
            const $select = $('#category-action-parent').empty().append(
                $('<option>').val('').text('— انتخاب دسته‌بندی جایگزین —')
            );
            categories.forEach(function (item) {
                $select.append($('<option>').val(item.id).text(item.name));
            });
            callback();
        })
        .fail(function () { categoryToast('error', 'دریافت دسته‌بندی‌های مقصد ناموفق بود.'); });
}

function toggleStatus(id, isActive, hasChildren, categoryName) {
    const active = isActive === true || isActive === 'true';
    categoryShowAction({
        kind: 'toggle', id: id, name: categoryName, needsTransfer: false,
        title: active ? 'غیرفعال‌سازی دسته‌بندی' : 'فعال‌سازی دسته‌بندی',
        description: (active ? 'دسته‌بندی «' + categoryName + '» غیرفعال شود؟' : 'دسته‌بندی «' + categoryName + '» فعال شود؟') +
            (active && (hasChildren === true || hasChildren === 'true') ? ' با غیرفعال‌سازی این دسته‌بندی، زیردسته‌های فعال آن نیز غیرفعال می‌شوند.' : ''),
        confirmText: active ? 'غیرفعال شود' : 'فعال شود'
    });
}

function executeToggleStatusAjax(id) {
    categoryPost('/Administrator/Category/ToggleStatus', { id: id }, function (response) {
        categorySetActionBusy(false);
        if (response && response.success) {
            $('#category_action_modal').modal('hide');
            categoryToast('success', response.message);
            categoryReload();
        } else {
            categoryToast('error', response && response.message || 'تغییر وضعیت انجام نشد.');
        }
    });
}

function confirmDelete(id, name, hasChildren) {
    const needsTransfer = hasChildren === true || hasChildren === 'true';
    const action = {
        kind: 'delete', id: id, name: name, needsTransfer: needsTransfer,
        title: 'انتقال دسته‌بندی به زباله‌دان',
        description: needsTransfer
            ? 'دسته‌بندی «' + name + '» دارای زیردسته است. مقصد زیردسته‌ها را تعیین کنید.'
            : 'دسته‌بندی «' + name + '» به زباله‌دان منتقل شود؟',
        confirmText: 'تأیید انتقال'
    };
    if (needsTransfer) {
        categoryFetchTransferOptions(id, function () { categoryShowAction(action); });
    } else {
        categoryShowAction(action);
    }
}

function executeDeleteAjax(id, newParentId, moveToRoot) {
    categoryPost('/Administrator/Category/Delete', {
        id: id, newParentId: newParentId || '', moveToRoot: !!moveToRoot
    }, function (response) {
        categorySetActionBusy(false);
        if (response && response.success) {
            $('#category_action_modal').modal('hide');
            categoryToast('success', response.message);
            categoryReload();
        } else {
            categoryToast('error', response && response.message || 'حذف دسته‌بندی انجام نشد.');
        }
    });
}

function openTrashModal() {
    $('#kt_modal_trash').modal('show');
    loadTrashData();
}

function loadTrashData() {
    const $tbody = $('#trash_table_body');
    $tbody.html('<tr><td colspan="3" class="text-center py-4"><div class="spinner-border text-primary" role="status"></div></td></tr>');
    $.get('/Administrator/Category/GetDeletedCategories')
        .done(function (items) {
            $tbody.empty();
            if (!Array.isArray(items) || items.length === 0) {
                $tbody.append('<tr><td colspan="3" class="text-center text-muted py-4">هیچ دسته‌بندی حذف‌شده‌ای یافت نشد.</td></tr>');
                return;
            }
            items.forEach(function (item) {
                const $row = $('<tr>').attr('id', 'trash-row-' + Number(item.id));
                $('<td>').addClass('text-center fs-6').text(item.title || '').appendTo($row);
                $('<td>').addClass('text-center fs-6').text(item.parentTitle || 'ندارد').appendTo($row);
                const $action = $('<td>').addClass('text-center').appendTo($row);
                $('<button>').attr('type', 'button')
                    .addClass('btn btn-sm btn-light-success btn-restore m-1')
                    .attr('title', 'بازیابی دسته‌بندی')
                    .text('بازیابی دسته‌بندی')
                    .on('click', function () { restoreCategory(Number(item.id), item.title || ''); })
                    .appendTo($action);
                $tbody.append($row);
            });
        })
        .fail(function () {
            $tbody.html('<tr><td colspan="3" class="text-center text-danger py-4">خطا در دریافت اطلاعات.</td></tr>');
            categoryToast('error', 'دریافت زباله‌دان ناموفق بود.');
        });
}

function restoreCategory(id, name) {
    categoryShowAction({
        kind: 'restore', id: id, name: name || '', needsTransfer: false,
        title: 'بازیابی دسته‌بندی',
        description: 'دسته‌بندی «' + (name || '') + '» بازیابی و به فهرست اصلی بازگردانده شود؟',
        confirmText: 'بازیابی شود'
    });
}

function executeRestoreAjax(id, newParentId, moveToRoot, name) {
    categoryPost('/Administrator/Category/Restore', {
        id: id, newParentId: newParentId || '', moveToRoot: !!moveToRoot
    }, function (response) {
        categorySetActionBusy(false);
        if (response && response.success) {
            $('#category_action_modal').modal('hide');
            categoryToast('success', response.message || 'دسته‌بندی بازیابی شد.');
            loadTrashData();
            categoryReload();
        } else if (response && response.requiresNewParent) {
            categoryRestoreNeedsNewParent = true;
            $('#category_action_modal').modal('hide');
            categoryToast('warning', response.message || 'والد جدید لازم است.');
            // Wait for bootstrap modal to finish hiding before reopening.
            $('#category_action_modal').one('hidden.bs.modal', function () {
                categoryRestoreNeedsNewParent = false;
                promptForNewParentOnRestore(id, name || (categoryAction && categoryAction.name) || '');
            });
        } else {
            categoryToast('error', response && response.message || 'بازیابی انجام نشد.');
        }
    });
}

function promptForNewParentOnRestore(id, name) {
    categoryFetchTransferOptions(id, function () {
        categoryShowAction({
            kind: 'restore', id: id, name: name, needsTransfer: true,
            title: 'انتخاب والد جدید برای بازیابی',
            description: 'والد قبلی «' + name + '» معتبر یا فعال نیست. یک دسته‌بندی معتبر انتخاب کنید یا آن را به دسته اصلی منتقل کنید.',
            confirmText: 'تأیید بازیابی'
        });
    });
}

function fixModalAriaHidden(modalId) {
    const modalEl = document.getElementById(modalId);
    if (!modalEl) return;
    modalEl.addEventListener('shown.bs.modal', function () { this.removeAttribute('aria-hidden'); });
    modalEl.addEventListener('hidden.bs.modal', function () { this.setAttribute('aria-hidden', 'true'); });
}

function refreshTrashBadgeFromServer() {
    $.get('/Administrator/Category/GetDeletedCount')
        .done(function (response) {
            $('#deleted-count-badge').text(response && Number.isFinite(Number(response.count)) ? response.count : 0);
        })
        .fail(function () { console.warn('تعداد دسته‌بندی‌های زباله‌دان دریافت نشد.'); });
}
