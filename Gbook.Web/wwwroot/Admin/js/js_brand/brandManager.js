var BrandManager = {
    apiBaseUrl: '/Administrator/Brand/', // آدرس API کنترلر

    loadTable: function () {
        $.ajax({
            url: this.apiBaseUrl + 'LoadBrandsJson',
            method: 'GET',
            dataType: 'json',
            success: function (data) {
                // فرض بر این است که data آرایه ای از اشیاء برند است و شامل brand.id, brand.title, brand.description, brand.logoImageName, brand.isDeleted می باشد.
                const tableHtml = BrandManager.renderTable(data);
                $('#brandTableContainer').html(tableHtml); // فرض بر این است که جدول شما درون div ای با این ID قرار دارد
                BrandManager.attachBrandEventListeners();
                console.log("جدول برندها با موفقیت بارگذاری و event listener ها ضمیمه شدند.");
            },
            error: function (xhr) {
                $('#brandTableContainer').html('<p class="text-danger">خطا در بارگذاری جدول.</p>');
                console.error("Error loading brands: ", xhr);
            }
        });
    },

    renderTable: function (brands) {
        // اگر لیست برندها خالی یا null بود
        if (!brands || brands.length === 0) {
            return `
                <table class="table table-bordered table-hover" id="brandTable">
                    <thead>
                        <tr>
                            <th>#</th>
                            <th>عنوان</th>
                            <th>توضیحات</th>
                            <th>لوگو</th>
                            <th>عملیات</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td colspan="5" class="text-center">هیچ برندی یافت نشد.</td>
                        </tr>
                    </tbody>
                </table>
            `;
        }

        let tableRowsHtml = '';
        brands.forEach((brand, index) => {
            // اگر brand.isDeleted درست بود، کلاس و استایل مربوط به غیرفعال بودن را اعمال کن
            const rowClass = brand.isDeleted ? "table-secondary text-muted" : "";
            const displayLogo = brand.logoImageName ?
                `<img src="/Admin/images/brands/${brand.logoImageName}" alt="Logo" style="width: 50px; height: 50px;" />` :
                '<span>بدون لوگو</span>';

            // شرط نمایش دکمه ها بر اساس وضعیت isDeleted
            const actionButtons = brand.isDeleted ?
                // اگر غیرفعال است، دکمه فعال سازی مجدد را نمایش بده
                `<button class="btn btn-sm btn-success restoreBtn" data-id="${brand.id}">فعال‌سازی مجدد</button>` :
                // اگر فعال است، دکمه های ویرایش و حذف را نمایش بده
                `<button class="btn btn-sm btn-info editBtn" data-id="${brand.id}">ویرایش</button>
                 <button class="btn btn-sm btn-danger deleteBtn" data-id="${brand.id}">حذف</button>`;

            tableRowsHtml += `
                <tr id="brandRow_${brand.id}" class="${rowClass}">
                    <td>${index + 1}</td>
                    <td>${brand.title}</td>
                    <td>${brand.description || ''}</td>
                    <td>${displayLogo}</td>
                    <td>${actionButtons}</td>
                </tr>
            `;
        });

        const fullTableHtml = `
            <table class="table table-bordered table-hover" id="brandTable">
                <thead>
                    <tr>
                        <th>#</th>
                        <th>عنوان</th>
                        <th>توضیحات</th>
                        <th>لوگو</th>
                        <th>عملیات</th>
                    </tr>
                </thead>
                <tbody>
                    ${tableRowsHtml}
                </tbody>
            </table>
        `;

        return fullTableHtml;
    },

    attachBrandEventListeners: function () {
        // این تابع همانند قبل باقی می‌ماند تا Event Delegation را برای دکمه‌های ویرایش، حذف و فعال‌سازی مجدد مدیریت کند.
        const tableBody = $('#brandTable tbody');
        if (!tableBody.length) return;

        tableBody.off('click'); // جلوگیری از اتصال چندباره listener ها

        tableBody.on('click', (event) => {
            const target = $(event.target);

            if (target.hasClass('editBtn')) {
                const id = target.data('id');
                BrandManager.editBrand(id);
                return;
            }

            if (target.hasClass('deleteBtn')) {
                const id = target.data('id');
                BrandManager.deleteBrand(id);
                return;
            }

            if (target.hasClass('restoreBtn')) {
                const id = target.data('id');
                BrandManager.restoreBrand(id);
                return;
            }
        });
        console.log("Event delegation برای جدول برندها فعال شد.");
    },

    editBrand: function (id) {
        $.ajax({
            url: BrandManager.apiBaseUrl + 'Edit/' + id,
            method: 'GET',
            success: function (response) {
                $('#modalTitle').text('ویرایش برند');
                $('#modalBody').html(response); // فرض بر این است که response شامل HTML فرم ویرایش است
                $('#brandModal').modal('show');

                // اطمینان از وجود فرم و attach کردن listener
                const editForm = $('#brandModalForm'); // فرض بر این است که فرم شما ID 'brandModalForm' را دارد
                if (editForm.length) {
                    editForm.off('submit').on('submit', function (e) {
                        e.preventDefault();
                        BrandManager.submitEditForm($(this));
                    });
                    console.log(`Event listener برای فرم ویرایش (${editForm.attr('id')}) ضمیمه شد.`);
                } else {
                    console.error("فرم ویرایش با ID 'brandModalForm' یافت نشد!");
                }
            },
            error: function (xhr) {
                Swal.fire({
                    title: 'خطا',
                    html: 'خطا در بارگذاری فرم ویرایش.',
                    icon: 'error',
                    showConfirmButton: true,
                    confirmButtonText: 'بستن'
                });
                console.error("Error loading edit modal: ", xhr);
            }
        });
    },

    submitEditForm: function (form) {
        const formData = new FormData(form[0]);
        const editButton = $('#brandModal #saveBrandBtn'); // فرض بر این است که دکمه ذخیره در مودال ID 'saveBrandBtn' دارد

        editButton.prop('disabled', true).text('در حال ذخیره...');

        $.ajax({
            url: BrandManager.apiBaseUrl + 'Edit',
            method: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (response) {
                if (response.success) {
                    $('#brandModal').modal('hide');
                    BrandManager.loadTable();
                    Swal.fire('موفقیت!', response.message || 'برند با موفقیت ویرایش شد.', 'success');
                } else {
                    const errors = response.errors ? response.errors.join('<br>') : (response.message || "خطای ناشناخته");
                    Swal.fire('خطا!', errors, 'error');
                }
            },
            error: function (xhr) {
                let errorMessage = "خطای ناشناخته در سرور.";
                if (xhr.responseJSON && xhr.responseJSON.message) {
                    errorMessage = xhr.responseJSON.message;
                } else if (xhr.responseText) {
                    try {
                        const errorData = JSON.parse(xhr.responseText);
                        if (errorData.message) errorMessage = errorData.message;
                    } catch (e) { errorMessage = xhr.responseText.substring(0, 200); }
                }
                Swal.fire('خطا!', errorMessage, 'error');
                console.error("Error submitting edit form: ", xhr);
            },
            complete: function () {
                editButton.prop('disabled', false).text('ذخیره');
            }
        });
    },

    deleteBrand: function (id) {
        Swal.fire({
            title: 'آیا از حذف این برند مطمئن هستید؟',
            text: "این عملیات قابل بازگشت نخواهد بود!",
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#d33',
            cancelButtonColor: '#3085d6',
            confirmButtonText: 'بله، حذف کن!',
            cancelButtonText: 'لغو'
        }).then((result) => {
            if (result.isConfirmed) {
                console.log(`شروع حذف برند با آیدی: ${id}`);
                $.ajax({
                    url: BrandManager.apiBaseUrl + 'Delete/' + id, // URL و متد را با Controller خودتان چک کنید
                    method: 'POST', // یا DELETE, PUT
                    success: function (response) {
                        if (response.success) {
                            Swal.fire('حذف شد!', response.message || 'برند با موفقیت حذف شد.', 'success');
                            BrandManager.loadTable();
                        } else {
                            Swal.fire('خطا!', response.message || 'خطا در حذف برند.', 'error');
                        }
                    },
                    error: function (xhr) {
                        let errorMessage = "خطای ناشناخته در سرور.";
                        if (xhr.responseJSON && xhr.responseJSON.message) {
                            errorMessage = xhr.responseJSON.message;
                        } else if (xhr.responseText) {
                            try {
                                const errorData = JSON.parse(xhr.responseText);
                                if (errorData.message) errorMessage = errorData.message;
                            } catch (e) { errorMessage = xhr.responseText.substring(0, 200); }
                        }
                        Swal.fire('خطا!', `خطا در حذف برند: ${errorMessage}`, 'error');
                        console.error("Error deleting brand: ", xhr);
                    }
                });
            }
        });
    },

    restoreBrand: function (id) {
        Swal.fire({
            title: 'آیا از فعال‌سازی مجدد این برند مطمئن هستید؟',
            icon: 'question',
            showCancelButton: true,
            confirmButtonColor: '#3085d6',
            cancelButtonColor: '#d33',
            confirmButtonText: 'بله، فعال‌سازی کن!',
            cancelButtonText: 'لغو'
        }).then((result) => {
            if (result.isConfirmed) {
                console.log(`شروع فعال‌سازی مجدد برند با آیدی: ${id}`);
                $.ajax({
                    url: BrandManager.apiBaseUrl + 'Restore/' + id, // URL و متد را با Controller خودتان چک کنید
                    method: 'POST', // یا PUT
                    success: function (response) {
                        if (response.success) {
                            Swal.fire('فعال شد!', response.message || 'برند با موفقیت فعال شد.', 'success');
                            BrandManager.loadTable();
                        } else {
                            Swal.fire('خطا!', response.message || 'خطا در فعال‌سازی برند.', 'error');
                        }
                    },
                    error: function (xhr) {
                        let errorMessage = "خطای ناشناخته در سرور.";
                        if (xhr.responseJSON && xhr.responseJSON.message) {
                            errorMessage = xhr.responseJSON.message;
                        } else if (xhr.responseText) {
                            try {
                                const errorData = JSON.JSON.parse(xhr.responseText); // Corrected typo here
                                if (errorData.message) errorMessage = errorData.message;
                            } catch (e) { errorMessage = xhr.responseText.substring(0, 200); }
                        }
                        Swal.fire('خطا!', `خطا در فعال‌سازی برند: ${errorMessage}`, 'error');
                        console.error("Error restoring brand: ", xhr);
                    }
                });
            }
        });
    },

    // توابع مربوط به ایجاد برند (Create) - بدون تغییر
    openCreateModal: function () {
        $.ajax({
            url: this.apiBaseUrl + 'Create',
            method: 'GET',
            success: function (response) {
                $('#modalTitle').text('ایجاد برند');
                $('#modalBody').html(response);
                $('#brandModal').modal('show');
                $('#brandModalForm').off('submit').on('submit', function (e) {
                    e.preventDefault();
                    BrandManager.submitCreateForm($(this));
                });
            },
            error: function (xhr) {
                console.error("Error opening create modal: ", xhr);
                alert("خطا در باز کردن فرم ایجاد.");
            }
        });
    },

    submitCreateForm: function (form) {
        const formData = new FormData(form[0]);
        const saveButton = $('#brandModal #saveBrandBtn');

        saveButton.prop('disabled', true).text('در حال ذخیره...');

        $.ajax({
            url: BrandManager.apiBaseUrl + 'Create',
            method: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (response) {
                if (response.success) {
                    $('#brandModal').modal('hide');
                    BrandManager.loadTable();
                    Swal.fire('موفقیت!', response.message || 'برند با موفقیت ایجاد شد.', 'success');
                } else {
                    const errors = response.errors ? response.errors.join('<br>') : (response.message || "خطای ناشناخته");
                    Swal.fire('خطا!', errors, 'error');
                }
            },
            error: function (xhr) {
                let errorMessage = "خطای ناشناخته در سرور.";
                if (xhr.responseJSON && xhr.responseJSON.errors) {
                    errorMessage = xhr.responseJSON.errors.join('<br>');
                } else if (xhr.responseText) {
                    try {
                        const errorData = JSON.parse(xhr.responseText);
                        if (errorData.message) errorMessage = errorData.message;
                    } catch (e) { errorMessage = xhr.responseText.substring(0, 200); }
                }
                Swal.fire('خطا!', errorMessage, 'error');
                console.error("Error submitting create form: ", xhr);
            },
            complete: function () {
                saveButton.prop('disabled', false).text('ذخیره');
            }
        });
    }
};

$(document).ready(function () {
    BrandManager.loadTable();

    $('#createBrandBtn').on('click', function () {
        BrandManager.openCreateModal();
    });
});
