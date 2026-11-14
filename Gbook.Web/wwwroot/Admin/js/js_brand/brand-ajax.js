// تنظیمات سراسری Toastr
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

var brandDataTable;

$(document).ready(function () {
    loadBrands();

    // جستجوی متنی با افکت اسپینر توکار
    $('#brandsSearch').on('keyup', function () {
        const spinner = document.querySelector('.search-spinner');
        if (spinner) spinner.classList.remove('d-none');

        if (brandDataTable) {
            brandDataTable.search($(this).val()).draw();
        }
    });

    // عملکرد دکمه بروزرسانی جدول
    $('#kt_refresh_datatable').on('click', function () {
        if (brandDataTable) {
            brandDataTable.ajax.reload(null, false);
            toastr.success('لیست برندها بروزرسانی شد.');
        }
    });
});

// 1. تابع لود کردن داده‌های جدول با استفاده از DataTables
function loadBrands() {
    brandDataTable = $('#datatable_brands').DataTable({
        "ajax": {
            "url": "/Administrator/Brand/LoadBrands",
            "type": "GET",
            "datatype": "json",
            "dataSrc": function (json) {
                var data = json.data ? json.data : json;
                $('#total-brands-count').text(data && data.length > 0 ? data.length : 0);
                return data || [];
            },
            "error": function (err) {
                console.error("خطا در دریافت اطلاعات جدول:", err);
            }
        },
        "columns": [
            {
                "data": "title",
                "class": "text-start feature-title fs-6 ",
            },
            {
                // بج های وضعیت (Status Badges)
                "data": "isActive",
                "class": "text-center align-middle",
                "render": function (data, type, row) {
                    if (data) {
                        return `<span class="badge bg-light-success text-success">فعال</span>`;
                    } else {
                        return `<span class="badge bg-light-danger text-danger">غیرفعال</span>`;
                    }
                }
            },
            {
                // منوی عملیات سه نقطه (Dropdown Actions)
                "data": "id",
                "class": "text-end align-middle",
                "render": function (data, type, row) {
                    const editUrl = `/Administrator/Brand/AddOrEdit/${data}`;
                    const toggleUrl = `/Administrator/Brand/ToggleStatus/${data}`;

                    // ارسال ID و Title به تابع حذف به جای URL مستقیم
                    return `
                    <div class="card-toolbar text-end">
                        <button class="btn-icon btn btn-outline btn-sm btn-outline-solid btn-outline-gray btn-active-light-primary" data-kt-menu-trigger="click" data-kt-menu-placement="bottom-end">
                            <i class="ki-outline ki-dots-vertical fs-3"></i>
                        </button>
                        <div class="menu menu-sub menu-sub-dropdown menu-column menu-rounded menu-gray-600 menu-state-bg-light-primary fw-semibold w-175px py-4" data-kt-menu="true">
                            <div class="menu-item px-3">
                                <a href="javascript:void(0)" class="menu-link px-3" onclick="toggleStatus('${toggleUrl}')">
                                    تغییر وضعیت 
                                </a>
                            </div>
                            <div class="menu-item px-3">
                                <a href="javascript:void(0)" class="menu-link px-3" onclick="showInPopup('${editUrl}', 'ویرایش برند')">
                                    ویرایش
                                </a>
                            </div>
                            <!-- گزینه انتقال به زباله‌دان (استایل لایت-قرمز به همراه آیکون) -->
                            <div class="menu-item px-3 my-1">
                                <a href="javascript:void(0)" class="menu-link px-3 text-danger bg-light-danger menu-item-delete" onclick="deleteBrand(${data}, '${row.title}')">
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
            "url": "/Admin/assets/js/datatables/fa.json",
            "lengthMenu": "نمایش _MENU_ رکورد در صفحه",
            "emptyTable": "هیچ برندی یافت نشد."
        },
        "drawCallback": function (settings) {
            // فعال‌سازی مجدد منوهای مترونیک بعد از هر بار لود جدول
            if (typeof KTMenu !== 'undefined') {
                KTMenu.createInstances();
            }

            // مخفی کردن اسپینر سرچ در صورت اتمام لود
            const spinner = document.querySelector('.search-spinner');
            if (spinner) spinner.classList.add('d-none');
        }
    });
}

// 2. تابع باز کردن Modal فرم ها
function showInPopup(url, title) {
    $.ajax({
        type: 'GET',
        url: url,
        success: function (res) {
            $('#form-modal .modal-body').html(res);
            $('#form-modal').modal('show');
        },
        error: function (err) {
            toastr.error("خطا در بارگذاری فرم.");
        }
    });
}

// 3. تابع ارسال فرم (Submit) با Ajax 
// تابع ارسال فرم (Submit) با Ajax 
function jQueryAjaxPost(event, form) { // 1. اضافه شدن event به ورودی‌ها
    try {
        // 2. جلوگیری از سابمیت پیش‌فرض فرم
        event.preventDefault();

        // 3. اعتبارسنجی سمت کلاینت (در صورت استفاده از jQuery Validation)
        if ($(form).valid && !$(form).valid()) {
            return false;
        }

        var submitButton = $(form).find('button[type="submit"]');
        var originalButtonText = submitButton.html();
        submitButton.prop("disabled", true);
        submitButton.html('<span class="spinner-border spinner-border-sm align-middle ms-2"></span> در حال ثبت...');

        // 4. حذف setTimeout برای جلوگیری از کندی مصنوعی سیستم
        $.ajax({
            type: 'POST',
            url: form.action,
            data: new FormData(form),
            contentType: false,
            processData: false,
            success: function (res) {
                if (res.success) {
                    if (document.activeElement) {
                        document.activeElement.blur();
                    }

                    $('#form-modal').modal('hide');
                    toastr.success(res.message);

                    // رفرش کردن دیتا تیبل
                    if (typeof brandDataTable !== 'undefined') {
                        brandDataTable.ajax.reload(null, false);
                    }
                } else {
                    toastr.error(res.message);
                }
            },
            error: function (err) {
                // نمایش جزئیات خطا در کنسول برای دیباگ بهتر
                console.error("Server/Network Error:", err);
                toastr.error("خطای سیستمی رخ داد. لطفا تب Network را بررسی کنید.");
            },
            complete: function () {
                submitButton.prop("disabled", false);
                submitButton.html(originalButtonText);
            }
        });

    } catch (e) {
        console.error("Ajax Post Error: ", e);
    }

    return false;
}

// 4. تابع تغییر وضعیت (بهینه‌شده برای منوی کشویی)
function toggleStatus(url) {
    $.ajax({
        type: 'POST',
        url: url,
        success: function (res) {
            if (res.success) {
                toastr.success(res.message);
                brandDataTable.ajax.reload(null, false);
            } else {
                toastr.error(res.message);
                brandDataTable.ajax.reload(null, false);
            }
        },
        error: function () {
            toastr.error('ارتباط با سرور برقرار نشد.');
            brandDataTable.ajax.reload(null, false);
        }
    });
}

// 5. تابع انتقال به زباله دان (Soft Delete)
function deleteBrand(id, title) {
    Swal.fire({
        title: "انتقال به زباله‌دان؟",
        text: `آیا از انتقال برند "${title}" به زباله‌دان اطمینان دارید؟`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: "بله، منتقل شود!",
        cancelButtonText: "انصراف",
        customClass: { confirmButton: "btn btn-danger", cancelButton: "btn btn-light" }
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                url: '/Administrator/Brand/Delete',
                type: 'POST',
                data: { id: id, __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val() },
                success: function (res) {
                    if (res.success) {
                        toastr.success(res.message);
                        brandDataTable.ajax.reload(null, false); // رفرش جدول اصلی

                        // فراخوانی تابع دریافت تعداد از سرور
                        refreshTrashBadgeFromServer();
                    } else {
                        toastr.error(res.message);
                    }
                },
                error: function () {
                    toastr.error("خطا در ارتباط با سرور");
                }
            });
        }
    });
}

// 6. تابع باز کردن مودال زباله‌دان
function openTrashModal() {
    $('#kt_modal_trash').modal('show');
    loadTrashData();
}

// 7. لود اطلاعات زباله‌دان به صورت Ajax
function loadTrashData() {
    var tbody = $('#trash_table_body');
    tbody.html('<tr><td colspan="2" class="text-center"><div class="spinner-border text-primary" role="status"></div></td></tr>');

    $.ajax({
        url: '/Administrator/Brand/GetDeletedBrands',
        type: 'GET',
        success: function (data) {
            tbody.empty();
            if (data.length === 0) {
                tbody.append('<tr><td colspan="2" class="text-center text-muted py-5">زباله‌دان خالی است.</td></tr>');
            } else {
                $.each(data, function (index, item) {
                    tbody.append(`
                        <tr id="trash-row-${item.id}">
                            <td>${item.title}</td>
                            <td class="text-end">
                                <button onclick="restoreBrand(${item.id}, '${item.title}')" class="btn btn-sm btn-light-primary">
                                    <i class="fa fa-recycle"></i> بازیابی محصول
                                </button>
                            </td>
                        </tr>
                    `);
                });
            }
        },
        error: function () {
            tbody.empty();
            tbody.append('<tr><td colspan="2" class="text-center text-danger py-5">خطا در دریافت اطلاعات زباله‌دان.</td></tr>');
        }
    });
}

// 8. تابع بازیابی رکورد از زباله‌دان
function restoreBrand(id, title) {
    $.ajax({
        url: '/Administrator/Brand/Restore',
        type: 'POST',
        data: { id: id, __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val() },
        success: function (response) {
            if (response.success) {
                toastr.success(response.message);

                // حذف سطر از جدول داخل مودال زباله‌دان
                $('#trash-row-' + id).fadeOut(300, function () { $(this).remove(); });

                // رفرش جدول اصلی
                if (typeof brandDataTable !== 'undefined') {
                    brandDataTable.ajax.reload(null, false);
                }

                // فراخوانی تابع دریافت تعداد از سرور
                refreshTrashBadgeFromServer();

            } else {
                toastr.error(response.message);
            }
        },
        error: function () {
            toastr.error("خطا در ارتباط با سرور");
        }
    });
}

// 9. تابع جدید: دریافت زنده تعداد زباله‌دان از سرور
function refreshTrashBadgeFromServer() {
    $.ajax({
        url: '/Administrator/Brand/GetDeletedCount',
        type: 'GET',
        success: function (res) {
            // آپدیت کردن مستقیم متن Badge با عددی که از دیتابیس آمده است
            $('#trash-badge').text(res.count);
        },
        error: function () {
            console.error("خطا در دریافت تعداد به‌روز زباله‌دان از سرور.");
        }
    });
}
