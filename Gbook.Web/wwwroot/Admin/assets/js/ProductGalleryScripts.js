// متد افزودن تصویر
function addImage() {
    // رفع مشکل فوکوس روی المان‌های مخفی برای Swal
    if (document.activeElement) {
        document.activeElement.blur();
    }

    var productId = $('#hiddenProductId').val();
    var fileInput = $('#imageFileInput')[0];

    if (fileInput.files.length === 0) {
        if (Swal.isLoading()) Swal.close(); window.AppToast("warning", 'لطفاً یک تصویر را انتخاب کنید.');
        return;
    }

    var formData = new FormData();
    formData.append('productId', productId);
    formData.append('imageFile', fileInput.files[0]);

    // نمایش وضعیت در حال پردازش
    Swal.fire({
        title: 'در حال آپلود...',
        text: 'لطفاً منتظر بمانید',
        allowOutsideClick: false,
        allowEscapeKey: false,
        didOpen: () => {
            Swal.showLoading();
        }
    });

    $.ajax({
        url: '/Administrator/ProductGallery/AddImage', // مسیر با در نظر گرفتن Area
        type: 'POST',
        data: formData,
        contentType: false,
        processData: false,
        success: function (response) {
            if (response.success) {
                Swal.close(); window.AppToast("success", 'تصویر با موفقیت اضافه شد.', { onClose: () => location.reload() });
            } else {
                if (Swal.isLoading()) Swal.close(); window.AppToast("error", response.message || 'خطایی در آپلود تصویر رخ داد.');
            }
        },
        error: function () {
            if (Swal.isLoading()) Swal.close(); window.AppToast("error", 'ارتباط با سرور برقرار نشد.');
        }
    });
}

// متد حذف تصویر
function deleteImage(id) {
    if (document.activeElement) {
        document.activeElement.blur();
    }

    Swal.fire({
        title: 'آیا از حذف این تصویر مطمئن هستید؟',
        text: "این عملیات قابل بازگشت نیست!",
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#d33',
        cancelButtonColor: '#3085d6',
        confirmButtonText: 'بله، حذف کن!',
        cancelButtonText: 'انصراف'
    }).then((result) => {
        if (result.isConfirmed) {

            Swal.fire({
                title: 'در حال حذف...',
                allowOutsideClick: false,
                didOpen: () => {
                    Swal.showLoading();
                }
            });

            $.ajax({
                url: '/Administrator/ProductGallery/DeleteImage/' + id, // در صورت روتینگ پیش‌فرض اینگونه است، در غیر این صورت id را دیتا ارسال کنید
                type: 'POST',
                data: { id: id }, // ارسال آیدی از طریق بدنه به عنوان احتیاط
                success: function (response) {
                    if (response.success) {
                        if (Swal.isLoading()) Swal.close(); window.AppToast("success", 'تصویر با موفقیت حذف گردید.');

                        // حذف کارت تصویر از DOM با انیمیشن
                        $('#imageCard-' + id).fadeOut(400, function () {
                            $(this).remove();

                            // بررسی اینکه آیا گالری خالی شده است
                            if ($('.gallery-item').length === 0) {
                                $('#galleryContainer').html('<div class="col-12 text-center" id="emptyGalleryMsg"><p class="text-muted font-weight-bold font-size-lg">هیچ تصویری برای این محصول ثبت نشده است.</p></div>');
                            }
                        });

                    } else {
                        if (Swal.isLoading()) Swal.close(); window.AppToast("error", 'امکان حذف این تصویر وجود ندارد.');
                    }
                },
                error: function () {
                    if (Swal.isLoading()) Swal.close(); window.AppToast("error", 'مشکلی در ارتباط با سرور پیش آمد.');
                }
            });
        }
    });
}
