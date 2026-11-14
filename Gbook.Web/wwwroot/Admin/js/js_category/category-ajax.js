var categoryDataTable;
var token = $('input[name="__RequestVerificationToken"]').val();

$(document).ready(function () {
    // پیکربندی پیش‌فرض Toastr
    toastr.options = {
        "debug": false,
        "closeButton": false,
        "newestOnTop": false,
        "progressBar": false,
        "positionClass": "toastr-top-center",
        "preventDuplicates": false,
        "showDuration": "600",
        "hideDuration": "2200",
        "timeOut": "2200",
        "extendedTimeOut": "2200",
        "showEasing": "swing",
        "hideEasing": "linear",
        "showMethod": "fadeIn",
        "hideMethod": "fadeOut"
    };

    loadCategoriesDataTable();
    // فراخوانی تابع جدید برای دریافت و نمایش تعداد زباله‌دان در لود اولیه
    refreshTrashBadgeFromServer();

    // جستجوی متنی
    $('#categoriesSearch').on('keyup', function () {
        const spinner = document.querySelector('.search-spinner');
        if (spinner) spinner.classList.remove('d-none');

        categoryDataTable.search($(this).val()).draw();

        setTimeout(() => { if (spinner) spinner.classList.add('d-none'); }, 200);
    });

    // دکمه رفرش
    $('#kt_refresh_datatable').on('click', function () {
        categoryDataTable.ajax.reload(null, false);
        toastr.success('لیست دسته‌بندی‌ها بروزرسانی شد.');
    });

    // ثبت فیلتر سفارشی برای دیتاتیبل (فیلتر بر اساس دسته والد)
    $.fn.dataTable.ext.search.push(function (settings, data, dataIndex, rowData) {
        var selectedParent = $('#parentCategoryFilter').val();
        if (!selectedParent) return true;

        // مشخص کردن والد اصلی هر ردیف
        var parentName = rowData.depth === 0 ? rowData.name : rowData.rootCategoryName;
        return parentName === selectedParent;
    });

    // رویداد تغییر فیلتر دسته والد
    $('#parentCategoryFilter').on('change', function () {
        categoryDataTable.draw();
    });

    // اصلاح رفتار aria-hidden در مودال‌های بوت‌استرپ
    fixModalAriaHidden('kt_modal_trash');
    fixModalAriaHidden('mainModal');
});

// ==========================================
// 1. راه‌اندازی DataTables با Ajax
// ==========================================
function loadCategoriesDataTable() {
    categoryDataTable = $('#datatable_category').DataTable({
        "ajax": {
            "url": "/Administrator/Category/LoadCategories",
            "type": "GET",
            "datatype": "json",
            "dataSrc": function (json) {
                return json.data || [];
            }
        },
        "columns": [
            {
                "data": null,
                "class": "text-start",
                "render": function (data, type, row, meta) {
                    return meta.row + meta.settings._iDisplayStart + 1;
                },
                "width": "5%"
            },
            {
                "data": "name",
                "class": "text-start",
                "render": function (data, type, row) {
                    let indent = "&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;".repeat(row.depth);
                    let icon = row.depth > 0 ? "↳ " : "";

                    let nameHtml = `<span class="${row.depth === 0 ? 'FFA text-primary' : 'text-dark'}">${icon} ${data}</span>`;

                    let badgeHtml = row.depth === 0
                        ? `<span class="fw-semibold badge badge-light-success ms-2">دسته اصلی</span>`
                        : `<small class="text-primary ms-1" style="font-size: 1.0rem;">(زیردسته: ${row.rootCategoryName})</small>`;

                    return indent + nameHtml + badgeHtml;
                },
                "width": "40%"
            },
            {
                "data": "slug",
                "class": "text-center FEN",
                "width": "20%"
            },
            {
                "data": "isActive",
                "class": "text-center",
                "render": function (data) {
                    return data
                        ? `<span class="badge badge-light-success">فعال</span>`
                        : `<span class="badge badge-light-danger">غیرفعال</span>`;
                },
                "width": "15%"
            },
            {
                "data": "id",
                "class": "text-end align-middle",
                "render": function (data, type, row) {
                    let editUrl = `/Administrator/Category/Edit/${data}`;
                    return `
                    <div class="card-toolbar text-end">
                        <button class="btn-icon btn btn-outline btn-sm btn-outline-solid btn-outline-gray btn-active-light-primary" data-kt-menu-trigger="click" data-kt-menu-placement="bottom-end">
                            <i class="ki-outline ki-dots-vertical"></i>
                        </button>
                        <div class="menu menu-sub menu-sub-dropdown menu-column menu-rounded menu-gray-600 menu-state-bg-light-primary fw-semibold w-175px py-4" data-kt-menu="true">
                            <div class="menu-item px-3">
                                <a href="javascript:void(0)" onclick="toggleStatus(${data}, ${row.isActive}, ${row.hasChildren}, '${row.name}')" class="menu-link px-3">
                                تغییر وضعیت
                                </a>
                            </div>
                            <div class="menu-item px-3">
                                <a href="javascript:void(0)" onclick="loadModal('${editUrl}')" class="menu-link px-3">
                                   ویرایش
                                </a>
                            </div>
                            <!-- گزینه انتقال به زباله‌دان (استایل لایت-قرمز به همراه آیکون) -->
                            <div class="menu-item px-3 my-1">
                                <a href="javascript:void(0)" class="menu-link px-3 text-danger bg-light-danger menu-item-delete" onclick="confirmDelete(${data}, '${row.name}', ${row.hasChildren})">
                                    <i class="ki-outline ki-trash text-danger fs-4 me-2"></i>
                                    انتقال به زباله‌دان
                                </a>
                            </div>  
                        </div>
                    </div>
                    `;
                },
                "width": "15%"
            }
        ],
        "destroy": true,
        "ordering": false,
        "scrollCollapse": true,
        "paging": true,
        "info": true,
        "pageLength": 5,
        "lengthMenu": [5, 10, 25, 50, 100],
        "language": {
            "url": "\\Admin\\assets\\js\\datatables\\fa.json",
            "lengthMenu": "نمایش _MENU_ رکورد در صفحه",
            "emptyTable": "هیچ دسته‌بندی یافت نشد."
        },
        "drawCallback": function (settings) {
            KTMenu.createInstances(); // رندر مجدد منوهای سه‌نقطه مترونیک
        }
    });
}

// ==========================================
// 2. مدیریت فرم‌ها و مودال اصلی (Add / Edit)
// ==========================================
function loadModal(url) {
    $.get(url, function (data) {
        $('#modalContent').html(data);
        $('#mainModal').modal('show');
    }).fail(function () {
        toastr.error('خطا در دریافت اطلاعات از سرور!');
    });
}

$(document).on('submit', 'form.ajax-form', function (e) {
    e.preventDefault();
    var form = $(this);
    var btn = form.find('button[type="submit"]');
    var originalText = btn.html();

    if (!form.valid()) return false;

    btn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm align-middle ms-2"></span> در حال ثبت...');

    $.ajax({
        url: form.attr('action'),
        type: form.attr('method') || 'POST',
        data: form.serialize(),
        success: function (response) {
            btn.prop('disabled', false).html(originalText);
            if (response.success) {
                document.activeElement.blur();
                $('#mainModal').modal('hide');
                toastr.success(response.message);
                categoryDataTable.ajax.reload(null, false);
            } else {
                toastr.error(response.message);
            }
        },
        error: function () {
            btn.prop('disabled', false).html(originalText);
            toastr.error("مشکلی در ارتباط با سرور پیش آمد.");
        }
    });
});

// ==========================================
// 3. عملیات تغییر وضعیت و حذف
// ==========================================
function toggleStatus(id, isActive, hasChildren, categoryName) {
    let isCurrentlyActive = (isActive === true || isActive === 'true');
    let actionTitle = isCurrentlyActive ? "غیرفعال کردن" : "فعال کردن";
    let targetStatus = isCurrentlyActive ? "غیرفعال" : "فعال";
    let confirmColor = isCurrentlyActive ? '#d33' : '#28a745';
    let mainMessage = `آیا از <b>${targetStatus} کردن</b> دسته‌بندی <b>«${categoryName}»</b> اطمینان دارید؟`;

    let warningHtml = isCurrentlyActive && (hasChildren === true || hasChildren === 'true') ?
        `<div style='background-color:#fff3cd; color:#856404; border:1px solid #ffeeba; padding:10px; border-radius:5px; margin-top:15px; font-size: 0.9em; text-align: right;'>
            <strong>هشدار مهم:</strong><br/> این دسته‌بندی دارای زیرمجموعه است. با غیرفعال کردن آن، <u>تمامی زیردسته‌های مرتبط</u> نیز غیرفعال خواهند شد!
        </div>` : "";

    Swal.fire({
        title: actionTitle,
        html: mainMessage + warningHtml,
        icon: isCurrentlyActive ? 'warning' : 'question',
        showCancelButton: true,
        confirmButtonColor: confirmColor,
        cancelButtonColor: '#6c757d',
        confirmButtonText: `بله، ${targetStatus} شود`,
        cancelButtonText: 'انصراف'
    }).then((result) => {
        if (result.isConfirmed) {
            $.post('/Administrator/Category/ToggleStatus', { id: id, __RequestVerificationToken: token }, function (response) {
                if (response.success) {
                    toastr.success(response.message);
                    categoryDataTable.ajax.reload(null, false);
                } else {
                    toastr.error(response.message);
                }
            }).fail(function () { toastr.error('مشکلی در ارتباط با سرور پیش آمد.'); });
        }
    });
}

function confirmDelete(id, name, hasChildren) {
    const hasChildNodes = (hasChildren === true || hasChildren === 'true');

    if (hasChildNodes) {
        $.get(`/Administrator/Category/GetCategoriesForTransfer?excludeId=${id}`, function (categories) {
            let optionsHtml = '<option value="">-- انتخاب دسته‌بندی جایگزین --</option>';
            categories.forEach(function (cat) { optionsHtml += `<option value="${cat.id}">${cat.name}</option>`; });

            Swal.fire({
                title: `حذف دسته‌بندی "${name}"`,
                html: `
                    <p class="text-danger fw-bold mb-3">این دسته‌بندی دارای زیردسته است. لطفاً تکلیف زیردسته‌ها را مشخص کنید:</p>
                    <div class="form-group text-start">
                        <label>انتخاب والد جدید:</label>
                        <select id="swal-new-parent" class="form-control mb-2">${optionsHtml}</select>
                        <div class="form-check mt-2">
                            <input class="form-check-input" type="checkbox" id="swal-move-root">
                            <label class="form-check-label" for="swal-move-root">یا تبدیل زیردسته‌ها به دسته اصلی</label>
                        </div>
                    </div>
                `,
                icon: 'warning',
                showCancelButton: true,
                confirmButtonColor: '#d33',
                cancelButtonColor: '#3085d6',
                confirmButtonText: 'تأیید و انتقال به لیست بازیابی',
                cancelButtonText: 'انصراف',
                preConfirm: () => {
                    const newParentId = document.getElementById('swal-new-parent').value;
                    const moveToRoot = document.getElementById('swal-move-root').checked;
                    if (!moveToRoot && !newParentId) {
                        Swal.showValidationMessage('باید یک والد جدید انتخاب کنید یا گزینه تبدیل به دسته اصلی را تیک بزنید.');
                        return false;
                    }
                    return { newParentId: newParentId, moveToRoot: moveToRoot };
                }
            }).then((result) => {
                if (result.isConfirmed) { executeDeleteAjax(id, result.value.newParentId, result.value.moveToRoot); }
            });
        }).fail(function () { toastr.error('خطا در دریافت لیست دسته‌بندی‌ها.'); });
    } else {
        Swal.fire({
            title: 'انتقال به لیست بازیابی؟',
            text: `دسته‌بندی "${name}" حذف خواهد شد.`,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'بله، حذف کن',
            cancelButtonText: 'انصراف'
        }).then((result) => {
            if (result.isConfirmed) { executeDeleteAjax(id, null, false); }
        });
    }
}

function executeDeleteAjax(id, newParentId, moveToRoot) {
    $.ajax({
        url: '/Administrator/Category/Delete',
        type: 'POST',
        data: { id: id, newParentId: newParentId, moveToRoot: moveToRoot, __RequestVerificationToken: token },
        success: function (response) {
            if (response.success) {
                toastr.success(response.message);
                categoryDataTable.ajax.reload(null, false);
                // فراخوانی تابع جدید برای آپدیت زنده تعداد
                refreshTrashBadgeFromServer();
            } else {
                toastr.error(response.message);
            }
        },
        error: function () { toastr.error('خطایی در ارتباط با سرور رخ داد.'); }
    });
}

// ==========================================
// 4. عملیات بازگردانی اطلاعات (Trash)
// ==========================================
function openTrashModal() {
    $('#kt_modal_trash').modal('show');
    loadTrashData();
}

function loadTrashData() {
    var tbody = $('#trash_table_body');
    // استفاده از استایل py-4 برای فاصله بهتر در حالت لودینگ
    tbody.html('<tr><td colspan="3" class="text-center py-4"><div class="spinner-border text-primary" role="status"></div></td></tr>');

    $.ajax({
        url: '/Administrator/Category/GetDeletedCategories',
        type: 'GET',
        success: function (data) {
            tbody.empty();
            if (data.length === 0) {
                tbody.append('<tr><td colspan="3" class="text-center text-muted py-4">هیچ دسته‌بندی حذف شده‌ای یافت نشد.</td></tr>');
            } else {
                $.each(data, function (index, item) {
                    var parentName = item.parentTitle ? item.parentTitle : 'ندارد';
                    var row = `
                        <tr id="trash-row-${item.id}">
                            <td class="text-center fs-6">${item.title}</td>
                            <td class="text-center fs-6">${parentName}</td>
                            <td class="text-center">
                                <!-- استایل دکمه دقیقاً مشابه بخش محصول شده و فقط تابع restoreCategory را صدا می‌زند -->
                                <button onclick="restoreCategory(${item.id})" class="btn btn-sm btn-light-success btn-restore m-1" title="بازیابی دسته‌بندی">
                                    <i class="fa fa-recycle"></i> بازیابی دسته‌بندی
                                </button>
                            </td>
                        </tr>`;
                    tbody.append(row);
                });
            }
        },
        error: function () { tbody.html('<tr><td colspan="3" class="text-center text-danger py-4">خطا در دریافت اطلاعات.</td></tr>'); }
    });
}

// تابع میانی حذف شد تا بدون هیچ تاییدیه‌ای مستقیما ریکوئست ارسال شود
function restoreCategory(id) {
    executeRestoreAjax(id, null, false);
}

function restoreCategory(id, name) {
    Swal.fire({
        title: "بازیابی اطلاعات دسته‌بندی؟",
        text: "پس از بازیابی اطلاعات، این دسته در لیست اصلی نمایش داده می‌شود.",
        icon: "question",
        showCancelButton: true,
        confirmButtonText: "بله، بازیابی شود",
        cancelButtonText: "انصراف",
        customClass: { confirmButton: "btn btn-success", cancelButton: "btn btn-light" }
    }).then((result) => {
        if (result.isConfirmed) { executeRestoreAjax(id, null, false, name); }
    });
}

function executeRestoreAjax(id, newParentId, moveToRoot) {
    $.ajax({
        url: '/Administrator/Category/Restore',
        type: 'POST',
        data: { id: id, newParentId: newParentId, moveToRoot: moveToRoot, __RequestVerificationToken: token },
        success: function (response) {
            if (response.success) {
                // فقط نمایش پیام Toastr برای موفقیت
                toastr.success(response.message || "اطلاعات با موفقیت بازیابی شد.");

                // افکت حذف سطر از جدول و رفرش شدن جداول
                $('#trash-row-' + id).fadeOut(300, function () {
                    $(this).remove();
                    if ($('#trash_table_body tr').length === 0) {
                        $('#trash_table_body').append('<tr><td colspan="3" class="text-center text-muted py-4">هیچ دسته‌بندی حذف شده‌ای یافت نشد.</td></tr>');
                    }
                });

                categoryDataTable.ajax.reload(null, false);
                refreshTrashBadgeFromServer();
            } else if (response.requiresNewParent) {
                // اگر در بک‌اند نیازمند تعیین والد جدید هستید، چون Swal حذف شده با Toastr اخطار می‌دهیم:
                toastr.warning("دسته والد این آیتم حذف شده است. لطفاً ابتدا دسته والد را بازیابی کنید یا مسیر آن را ویرایش نمایید.");
            } else {
                // پیام خطای سمت سرور با Toastr
                toastr.error(response.message || "خطا در بازیابی اطلاعات.");
            }
        },
        error: function () {
            // خطای ارتباط با سرور
            toastr.error("خطایی در ارتباط با سرور رخ داد.");
        }
    });
}

function promptForNewParentOnRestore(id, name) {
    $.get(`/Administrator/Category/GetCategoriesForTransfer?excludeId=${id}`, function (categories) {
        let optionsHtml = '<option value="">-- انتخاب دسته‌بندی والد جدید --</option>';
        categories.forEach(function (cat) { optionsHtml += `<option value="${cat.id}">${cat.name}</option>`; });

        Swal.fire({
            title: `بازیابی اطلاعات نیازمند تغییر والد`,
            html: `
                <div class="alert alert-warning text-start mb-4 px-3 py-2 border-warning">
                    <strong>توجه:</strong> دسته والدِ "${name}" در لیست بازیابی قرار دارد. برای بازیابی اطلاعات، باید والد جدیدی تعیین کنید یا آن را تبدیل به دسته اصلی کنید.
                </div>
                <div class="form-group text-start">
                    <label class="fw-bold mb-2 text-dark">انتخاب والد جدید:</label>
                    <select id="swal-restore-new-parent" class="form-select form-select-sm mb-3">${optionsHtml}</select>
                    <div class="form-check mt-3">
                        <input class="form-check-input" type="checkbox" id="swal-restore-move-root">
                        <label class="form-check-label text-dark fw-bold" for="swal-restore-move-root">یا تبدیل به دسته اصلی</label>
                    </div>
                </div>
            `,
            icon: 'info',
            showCancelButton: true,
            confirmButtonColor: '#198754',
            cancelButtonColor: '#6c757d',
            confirmButtonText: 'تأیید نهایی و بازیابی اطلاعات',
            cancelButtonText: 'انصراف',
            preConfirm: () => {
                const newParentId = document.getElementById('swal-restore-new-parent').value;
                const moveToRoot = document.getElementById('swal-restore-move-root').checked;
                if (!moveToRoot && !newParentId) {
                    Swal.showValidationMessage('یک والد انتخاب کنید یا گزینه دسته اصلی را تیک بزنید.');
                    return false;
                }
                return { newParentId: newParentId, moveToRoot: moveToRoot };
            }
        }).then((result) => {
            if (result.isConfirmed) { executeRestoreAjax(id, result.value.newParentId, result.value.moveToRoot, name); }
        });
    });
}

function fixModalAriaHidden(modalId) {
    const modalEl = document.getElementById(modalId);
    if (modalEl) {
        modalEl.addEventListener('shown.bs.modal', function () { this.removeAttribute('aria-hidden'); });
        modalEl.addEventListener('hidden.bs.modal', function () { this.setAttribute('aria-hidden', 'true'); });
    }
}

// ==========================================
// 5. بروزرسانی Badge تعداد زباله‌دان
// ==========================================
function refreshTrashBadgeFromServer() {
    $.ajax({
        url: '/Administrator/Category/GetDeletedCount',
        type: 'GET',
        success: function (response) {
            var badge = $('#deleted-count-badge');
            // همیشه مقدار دریافت شده نمایش داده می‌شود، حتی اگر صفر باشد
            badge.text(response.count);
        },
        error: function () {
            console.error('خطا در دریافت تعداد رکوردهای زباله‌دان.');
        }
    });
}