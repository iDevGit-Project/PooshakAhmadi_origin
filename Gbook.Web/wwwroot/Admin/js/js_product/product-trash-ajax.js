$(document).ready(function () {

    // اجرای تابع لود اولیه جدول
    loadTrashTable();

    // ==========================================
    // تابع بارگذاری جدول زباله‌دان با Ajax
    // ==========================================
    function loadTrashTable() {
        $.ajax({
            url: '/Administrator/Product/LoadTrashTable', // مسیر دقیق اکشن (در صورت نیاز نام Area را تغییر دهید)
            type: 'GET',
            success: function (result) {
                // جایگذاری خروجی پارشیال ویو درون کانتینر
                $('#table-container').html(result);

                // اگر از پلاگین DataTables استفاده می‌کنید، اینجا آن را مقداردهی کنید:
                if ($.fn.DataTable) {
                    $('#trashDataTable').DataTable({
                        language: {
                            url: '//cdn.datatables.net/plug-ins/1.13.4/i18n/fa.json' // فارسی‌سازی دیتا‌تیبل
                        },
                        responsive: true,
                        destroy: true // برای جلوگیری از خطای مقداردهی مجدد
                    });
                }
            },
            error: function () {
                $('#table-container').html('<div class="alert alert-danger">در بارگذاری اطلاعات خطایی رخ داد.</div>');
            }
        });
    }

    // ==========================================
    // دریافت توکن امنیتی (Anti-Forgery Token)
    // ==========================================
    function getAntiForgeryToken() {
        return $('#antiForgeryForm input[name="__RequestVerificationToken"]').val();
    }

    // ==========================================
    // عملیات بازیابی (Restore) محصول
    // ==========================================
    $(document).on('click', '.btn-restore', function () {
        var productId = $(this).data('id');

        Swal.fire({
            title: 'آیا از بازیابی این محصول اطمینان دارید؟',
            text: "این محصول به لیست اصلی محصولات بازخواهد گشت.",
            icon: 'question',
            showCancelButton: true,
            confirmButtonColor: '#28a745',
            cancelButtonColor: '#6c757d',
            confirmButtonText: 'بله، بازیابی شود',
            cancelButtonText: 'انصراف'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: '/Administrator/Product/Restore/' + productId,
                    type: 'POST',
                    headers: {
                        "RequestVerificationToken": getAntiForgeryToken()
                    },
                    success: function (response) {
                        if (response.success) {
                            Swal.fire('موفقیت آمیز!', response.message, 'success');
                            loadTrashTable(); // رفرش جدول
                        } else {
                            Swal.fire('خطا!', response.message, 'error');
                        }
                    },
                    error: function () {
                        Swal.fire('خطا!', 'خطایی در ارتباط با سرور رخ داد.', 'error');
                    }
                });
            }
        });
    });

    // ==========================================
    // عملیات حذف دائمی (Hard Delete) محصول
    // ==========================================
    $(document).on('click', '.btn-hard-delete', function () {
        var productId = $(this).data('id');

        Swal.fire({
            title: 'اخطار: حذف دائمی!',
            text: "آیا از حذف دائمی این محصول اطمینان دارید؟ این عملیات غیرقابل بازگشت است و تمام فایل‌ها و تصاویر مرتبط حذف خواهند شد!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#6c757d',
            confirmButtonText: 'بله، برای همیشه حذف شود',
            cancelButtonText: 'انصراف'
        }).then((result) => {
            if (result.isConfirmed) {
                $.ajax({
                    url: '/Administrator/Product/HardDelete/' + productId,
                    type: 'POST',
                    headers: {
                        "RequestVerificationToken": getAntiForgeryToken()
                    },
                    success: function (response) {
                        if (response.success) {
                            Swal.fire('حذف شد!', response.message, 'success');
                            loadTrashTable(); // رفرش جدول
                        } else {
                            Swal.fire('خطا!', response.message, 'error');
                        }
                    },
                    error: function () {
                        Swal.fire('خطا!', 'امکان حذف دائمی وجود ندارد. ممکن است این محصول وابستگی‌های دیگری (مانند فاکتور خرید) در سیستم داشته باشد.', 'error');
                    }
                });
            }
        });
    });

});
