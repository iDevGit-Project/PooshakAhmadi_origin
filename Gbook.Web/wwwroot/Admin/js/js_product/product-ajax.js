"use strict";

// تعریف تنظیمات سفارشی Toastr در یک متغیر تا مستقیماً در توابع اعمال شود (تضمین اجرای تنظیمات)
var myToastrOptions = {
    "closeButton": false,
    "debug": false,
    "newestOnTop": true,
    "progressBar": true,
    "positionClass": "toast-top-center", // برای راست‌چین بودن قالب
    "preventDuplicates": false,
    "onclick": null,
    "showDuration": "300",
    "hideDuration": "1000",
    "timeOut": "1500",
    "extendedTimeOut": "1000",
    "showEasing": "swing",
    "hideEasing": "linear",
    "showMethod": "fadeIn",
    "hideMethod": "fadeOut",
    "rtl": true
};

// مقداردهی سراسری به عنوان پشتیبان
toastr.options = myToastrOptions;

var table;

// مقداردهی دیتاتیبل
function initDataTable() {
    table = $('#datatable_product').DataTable({
        "destroy": true,
        "ordering": false,
        "scrollCollapse": true,
        "paging": true,
        "info": true,
        "pageLength": 5,
        "lengthMenu": [5, 10, 25, 50, 100],
        "language": { "url": "/Admin/assets/js/datatables/fa.json" }
    });

    // راه اندازی مجدد منوهای مترونیک و Tooltipها پس از رندر جدول
    if (typeof KTMenu !== 'undefined') {
        KTMenu.createInstances();
    }
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
}

// بارگذاری مجدد جدول
function reloadTable() {
    $('#table-loader').fadeIn(100);
    $.get(productAjaxConfig.loadTableUrl, function (data) {
        $('#table-container').html(data);
        initDataTable();
        $('#table-loader').fadeOut(100);
    }).fail(function () {
        $('#table-loader').fadeOut(100);
        toastr.error("خطا در دریافت اطلاعات جدول.", "خطا", myToastrOptions);
    });
}

// باز کردن مودال فرم (ایجاد / ویرایش)
function loadProductModal(url) {
    $('#table-loader').fadeIn(100);
    $.get(url, function (data) {

        // شناسه دقیقاً مطابق با کدهای HTML شما تنظیم شد
        $('#modal-product-content').html(data);

        $('#kt_modal_product').modal('show');
        $('#table-loader').fadeOut(100);

        // Re-init کردن Select2 برای کارکرد صحیح درون مودال
        $('[data-control="select2"]').select2({
            dropdownParent: $('#kt_modal_product')
        });

        // فعال‌سازی مجدد اعتبارسنجی سمت کلاینت (Validation) روی فرم جدید
        var form = $('#modal-product-content').find('form');
        if (form.length > 0 && typeof $.validator !== 'undefined') {
            $.validator.unobtrusive.parse(form);
        }

    }).fail(function () {
        $('#table-loader').fadeOut(100);
        toastr.error("خطا در بارگذاری اطلاعات فرم.", "خطا", myToastrOptions);
    });
}

// ارسال فرم با Ajax و پشتیبانی از آپلود فایل
function submitProductForm(formId, btnId) {
    var form = $('#' + formId)[0];

    // اعتبارسنجی سمت کلاینت (در صورت استفاده از jQuery Validation)
    if (typeof $(form).valid === "function" && !$(form).valid()) {
        return false; // اگر فرم معتبر نباشد، ارسال متوقف می‌شود
    }

    var formData = new FormData(form);
    var btn = $('#' + btnId);

    // فعال‌سازی حالت لودینگ روی دکمه
    btn.attr("data-kt-indicator", "on").prop("disabled", true);

    $.ajax({
        url: form.action,
        type: 'POST',
        data: formData,
        processData: false,
        contentType: false,
        success: function (response) {
            btn.removeAttr("data-kt-indicator").prop("disabled", false);

            if (response.success) {
                $('#kt_modal_product').modal('hide');
                toastr.success(response.message, "عملیات موفق", myToastrOptions);

                // در صورت داشتن لینک ریدایرکت (مانند مرحله بعد از ایجاد کالا که ثبت ویژگی‌هاست)
                if (response.redirectUrl) {
                    setTimeout(function () {
                        window.location.href = response.redirectUrl;
                    }, 1500);
                } else {
                    reloadTable();
                }
            } else {
                if (response.errors && response.errors.length > 0) {
                    let errHtml = response.errors.join("<br>");
                    toastr.error(errHtml, "خطا در اعتبارسنجی", myToastrOptions);
                } else {
                    toastr.error(response.message, "خطا", myToastrOptions);
                }
            }
        },
        error: function () {
            btn.removeAttr("data-kt-indicator").prop("disabled", false);
            toastr.error("خطا در برقراری ارتباط با سرور.", "خطای سیستمی", myToastrOptions);
        }
    });
}

// حذف محصول (انتقال به زباله‌دان - Soft Delete)
function confirmDelete(id) {
    Swal.fire({
        title: 'آیا از حذف این محصول اطمینان دارید؟',
        text: "این محصول به زباله‌دان منتقل خواهد شد.",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'بله، حذف شود',
        cancelButtonText: 'انصراف'
    }).then((result) => {
        if (result.isConfirmed) {
            $('#table-loader').fadeIn(100);

            $.ajax({
                url: productAjaxConfig.deleteUrl,
                type: 'POST',
                data: {
                    id: id,
                    __RequestVerificationToken: productAjaxConfig.antiForgeryToken
                },
                success: function (response) {
                    if (response.success) {
                        toastr.success(response.message, "حذف موفق", myToastrOptions);
                        reloadTable();
                        updateDeletedCount(); // آپدیت شدن بَج پس از حذف
                    } else {
                        $('#table-loader').fadeOut(100);
                        Swal.fire('خطا!', response.message, 'error');
                    }
                },
                error: function () {
                    $('#table-loader').fadeOut(100);
                    toastr.error("خطای سرور هنگام حذف.", "خطا", myToastrOptions);
                }
            });
        }
    });
}

// تغییر وضعیت (فعال/غیرفعال)
function toggleStatus(id, element) {
    var isChecked = $(element).is(':checked');
    // غیرفعال کردن موقت سوییچ تا دریافت پاسخ
    $(element).prop('disabled', true);

    $.ajax({
        url: productAjaxConfig.toggleStatusUrl,
        type: 'POST',
        data: {
            id: id,
            __RequestVerificationToken: productAjaxConfig.antiForgeryToken
        },
        success: function (response) {
            $(element).prop('disabled', false); // فعالسازی مجدد سوییچ

            if (response.success) {
                toastr.success(response.message, "موفق", myToastrOptions);
            } else {
                $(element).prop('checked', !isChecked); // بازگرداندن وضعیت سوییچ به قبل در صورت خطا
                toastr.error(response.message, "خطا", myToastrOptions);
            }
        },
        error: function () {
            $(element).prop('disabled', false);
            $(element).prop('checked', !isChecked);
            toastr.error("ارتباط با سرور برقرار نشد.", "خطا", myToastrOptions);
        }
    });
}

// ==========================================
// بخش توابع و عملیات زباله‌دان (Trash)
// ==========================================

// آپدیت کردن بَج تعداد کالاهای حذف شده
function updateDeletedCount() {
    var url = productAjaxConfig.getDeletedCountUrl || '/Administrator/Product/GetDeletedCount';
    $.ajax({
        url: url,
        type: 'GET',
        success: function (data) {
            var badge = $('#deleted-count-badge');
            // طبق استاندارد: نمایش تعداد حتی اگر صفر باشد
            badge.text(data.count).removeClass('d-none');
        }
    });
}

// باز کردن مودال زباله‌دان
function openTrashModal() {
    $('#trashModal').modal('show');
    loadTrashData();
}

function loadTrashData() {
    // فرض بر این است که بدنه مودال شما کلاس modal-body دارد
    var modalBody = $('#trashModal .modal-body');

    // نمایش لودینگ
    modalBody.html('<div class="text-center py-5"><div class="spinner-border text-primary" role="status"></div><div class="mt-3 text-muted">در حال بارگذاری لیست زباله‌دان...</div></div>');

    // فراخوانی اکشن Partial View به جای JSON
    var url = '/Administrator/Product/LoadTrashTable';

    $.ajax({
        url: url,
        type: 'GET',
        success: function (response) {
            // جایگزین کردن کل محتوای لودینگ با جدول آماده‌ای که از سرور آمده است
            modalBody.html(response);
        },
        error: function (xhr) {
            console.error("خطا:", xhr);
            modalBody.html('<div class="text-center text-danger py-5"><i class="fa fa-times-circle fs-2x mb-3"></i><br>خطا در دریافت اطلاعات. لطفا دسترسی‌ها را بررسی کنید.</div>');
        }
    });
}

// عملیات بازیابی (Restore) بدون نیاز به تاییدیه Swal
function restoreProduct(id) {
    var url = productAjaxConfig.restoreUrl || '/Administrator/Product/Restore';

    $.ajax({
        url: url,
        type: 'POST',
        data: {
            id: id,
            __RequestVerificationToken: productAjaxConfig.antiForgeryToken
        },
        success: function (response) {
            if (response.success === true) {
                // ۱. نمایش پیام موفقیت (با پاس دادن مستقیم تنظیمات)
                toastr.success(
                    response.message || "محصول با موفقیت بازیابی شد.",
                    "عملیات موفق",
                    myToastrOptions
                );

                // ۲. محو کردن سطر برای تجربه کاربری بهتر (قبل از بسته شدن مودال)
                $('#trash-row-' + id).fadeOut(300, function () {
                    $(this).remove(); // حذف کامل از DOM پس از محو شدن
                });

                // ۳. به‌روزرسانی جدول اصلی و شمارنده
                if (typeof reloadTable === "function") reloadTable();
                if (typeof updateDeletedCount === "function") updateDeletedCount();

                // ۴. بستن مودال زباله‌دان با یک تاخیر بسیار کوتاه برای دیده شدن انیمیشن
                setTimeout(function () {
                    $('#trashModal').modal('hide');
                }, 300);

            } else {
                // نمایش پیام خطا با تنظیمات سفارشی
                toastr.error(
                    response.message || "خطایی در بازیابی محصول رخ داد.",
                    "خطا در عملیات",
                    myToastrOptions
                );
            }
        },

        error: function () {
            toastr.error("خطا در برقراری ارتباط با سرور.", "خطا", myToastrOptions);
        }
    });
}

// عملیات حذف دائمی (Hard Delete) از داخل مودال زباله‌دان
$(document).on('click', '.btn-hard-delete', function () {
    var productId = $(this).data('id');
    var url = (productAjaxConfig.hardDeleteUrl || '/Administrator/Product/HardDelete/') + productId;

    Swal.fire({
        title: 'حذف دائمی!',
        text: "آیا اطمینان دارید؟ این عملیات به هیچ وجه قابل بازگشت نیست!",
        icon: 'error',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#6c757d',
        confirmButtonText: 'حذف برای همیشه',
        cancelButtonText: 'انصراف'
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                url: url,
                type: 'POST',
                data: { __RequestVerificationToken: productAjaxConfig.antiForgeryToken },
                success: function (response) {
                    if (response.success) {
                        toastr.success(response.message, "حذف دائمی موفق", myToastrOptions);
                        loadTrashData();        // به‌روزرسانی جدول داخل مودال
                        updateDeletedCount();   // به‌روزرسانی بَج
                    } else {
                        Swal.fire('خطا', response.message, 'error');
                    }
                },
                error: function () {
                    toastr.error("خطا در ارتباط با سرور.", "خطا", myToastrOptions);
                }
            });
        }
    });
});

// ==========================================
// رویدادهای هنگام لود صفحه
// ==========================================
$(document).ready(function () {
    initDataTable();
    updateDeletedCount(); // لود اولیه تعداد آیتم‌های زباله‌دان

    // جستجوی دیتاتیبل
    $('#ProductSearch').on('keyup', function () {
        if (table) {
            table.search($(this).val()).draw();
        }
    });

    // دکمه رفرش
    $('#kt_refresh_datatable').on('click', function () {
        reloadTable();
    });
});