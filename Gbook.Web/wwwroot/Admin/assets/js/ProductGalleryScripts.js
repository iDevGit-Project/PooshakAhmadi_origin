// متد افزودن تصویر
function addImage() {
    // رفع مشکل فوکوس روی المان‌های مخفی برای Swal
    if (document.activeElement) {
        document.activeElement.blur();
    }

    var productId = $('#hiddenProductId').val();
    var fileInput = $('#imageFileInput')[0];

    if (fileInput.files.length === 0) {
        Swal.fire({
            icon: 'warning',
            title: 'هشدار',
            text: 'لطفاً یک تصویر را انتخاب کنید.',
            confirmButtonText: 'متوجه شدم'
        });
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
                Swal.fire({
                    icon: 'success',
                    title: 'موفقیت‌آمیز',
                    text: 'تصویر با موفقیت اضافه شد.',
                    confirmButtonText: 'باشه'
                }).then((result) => {
                    // چون اطلاعات عکس جدید برگشت داده نشده، صفحه را رفرش می‌کنیم تا گرید آپدیت شود
                    location.reload();
                });
            } else {
                Swal.fire({
                    icon: 'error',
                    title: 'خطا',
                    text: response.message || 'خطایی در آپلود تصویر رخ داد.',
                    confirmButtonText: 'بستن'
                });
            }
        },
        error: function () {
            Swal.fire({
                icon: 'error',
                title: 'خطای سرور',
                text: 'ارتباط با سرور برقرار نشد.',
                confirmButtonText: 'بستن'
            });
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
                        Swal.fire({
                            icon: 'success',
                            title: 'حذف شد!',
                            text: 'تصویر با موفقیت حذف گردید.',
                            timer: 1500,
                            showConfirmButton: false
                        });

                        // حذف کارت تصویر از DOM با انیمیشن
                        $('#imageCard-' + id).fadeOut(400, function () {
                            $(this).remove();

                            // بررسی اینکه آیا گالری خالی شده است
                            if ($('.gallery-item').length === 0) {
                                $('#galleryContainer').html('<div class="col-12 text-center" id="emptyGalleryMsg"><p class="text-muted font-weight-bold font-size-lg">هیچ تصویری برای این محصول ثبت نشده است.</p></div>');
                            }
                        });

                    } else {
                        Swal.fire({
                            icon: 'error',
                            title: 'خطا',
                            text: 'امکان حذف این تصویر وجود ندارد.',
                            confirmButtonText: 'بستن'
                        });
                    }
                },
                error: function () {
                    Swal.fire({
                        icon: 'error',
                        title: 'خطای سرور',
                        text: 'مشکلی در ارتباط با سرور پیش آمد.',
                        confirmButtonText: 'بستن'
                    });
                }
            });
        }
    });
}
