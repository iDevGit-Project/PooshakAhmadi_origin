class MetronicCrudManager {
    constructor(options) {
        // تنظیمات پیش‌فرض که با تنظیمات ورودی شما ترکیب می‌شوند
        this.options = $.extend(true, {
            entityName: 'آیتم',
            tableSelector: '#dataTable',
            modalSelector: '#mainModal',
            formSelector: '#mainForm',
            searchInputSelector: '#customSearchInput',
            hasFiles: false, // اگر فرم عکس/فایل دارد true شود
            urls: {
                list: '',
                create: '',
                edit: '',
                delete: '',
                toggleStatus: ''
            },
            columns: [], // ستون‌های دیتاتیبل
            customFilters: null, // برای فیلترهای اختصاصی مثل والد
            onModalLoaded: null // تابعی که بعد از باز شدن مودال اجرا می‌شود (مثلا برای select2)
        }, options);

        this.dataTable = null;
        this.init();
    }

    init() {
        this.initDataTable();
        this.bindEvents();
    }

    // مقداردهی DataTables با روش کاملا بهینه Ajax
    initDataTable() {
        const self = this;
        this.dataTable = $(this.options.tableSelector).DataTable({
            responsive: true,
            processing: true,
            serverSide: false, // اگر داده‌ها خیلی زیاد است این را true کنید و سمت سرور هندل کنید
            ajax: {
                url: self.options.urls.list,
                type: 'GET',
                datatype: 'json',
                dataSrc: function (json) {
                    return json.data || json; // بسته به ساختار خروجی API شما
                }
            },
            columns: self.options.columns,
            language: { url: '/assets/i18n/Persian.json' }, // مسیر فایل ترجمه مترونیک
            order: [[0, 'desc']],
            drawCallback: function () {
                // فعال‌سازی Tooltipهای مترونیک بعد از هر بار رفرش جدول
                //KTApp.initCustomTooltips();
            }
        });

        // جستجوی سفارشی مترونیک
        $(this.options.searchInputSelector).on('keyup', function () {
            self.dataTable.search($(this).val()).draw();
        });

        // اعمال فیلترهای سفارشی (مثل فیلتر دسته‌بندی والد)
        if (typeof this.options.customFilters === 'function') {
            this.options.customFilters(this.dataTable);
        }
    }

    // باز کردن مودال برای ایجاد یا ویرایش
    showModal(url, title) {
        const self = this;
        $.get(url, function (data) {
            $(self.options.modalSelector + ' .modal-content').html(data);
            $(self.options.modalSelector).modal('show');
            $(self.options.modalSelector + ' .modal-title').text(title);

            // اگر نیاز به مقداردهی پلاگین‌ها (مثل Select2) داخل مودال هست
            if (self.options.onModalLoaded) self.options.onModalLoaded();
        }).fail(function () {
            toastr.error('خطا در بارگذاری اطلاعات.');
        });
    }

    // ارسال فرم (پشتیبانی از فایل و حالت عادی)
    submitForm(buttonElement) {
        const self = this;
        const form = $(this.options.formSelector)[0];

        // اعتبارسنجی فرم قبل از ارسال
        if (!$(form).valid()) return false;

        const btn = $(buttonElement);
        btn.attr('data-kt-indicator', 'on').prop('disabled', true); // لودر دکمه مترونیک

        // تشخیص نیاز به ارسال فایل
        const formData = this.options.hasFiles ? new FormData(form) : $(form).serialize();
        const contentType = this.options.hasFiles ? false : 'application/x-www-form-urlencoded; charset=UTF-8';
        const processData = !this.options.hasFiles;

        $.ajax({
            type: "POST",
            url: form.action,
            data: formData,
            contentType: contentType,
            processData: processData,
            headers: { 'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val() },
            success: function (res) {
                if (res.isValid) {
                    $(self.options.modalSelector).modal('hide');
                    self.dataTable.ajax.reload(null, false); // رفرش بهینه جدول
                    toastr.success(res.message || 'عملیات با موفقیت انجام شد.');
                } else {
                    toastr.error(res.message || 'خطایی رخ داده است.');
                }
            },
            error: function () {
                toastr.error('خطا در ارتباط با سرور.');
            },
            complete: function () {
                btn.removeAttr('data-kt-indicator').prop('disabled', false);
            }
        });
        return false;
    }

    // تغییر وضعیت با هشدار هوشمند
    toggleStatus(id, hasChildren = false) {
        const self = this;
        let textMsg = `آیا از تغییر وضعیت این ${this.options.entityName} مطمئن هستید؟`;
        if (hasChildren) {
            textMsg = `این ${this.options.entityName} دارای زیرمجموعه است. تغییر وضعیت آن روی زیرمجموعه‌ها نیز تاثیر می‌گذارد!`;
        }

        Swal.fire({
            title: 'تایید عملیات',
            text: textMsg,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#3085d6',
            cancelButtonColor: '#d33',
            confirmButtonText: 'بله، تغییر بده',
            cancelButtonText: 'انصراف'
        }).then((result) => {
            if (result.isConfirmed) {
                $.post(self.options.urls.toggleStatus, { id: id }, function (res) {
                    if (res.success) {
                        self.dataTable.ajax.reload(null, false);
                        toastr.success(res.message);
                    } else {
                        toastr.error(res.message);
                    }
                });
            }
        });
    }

    // حذف با هشدار
    deleteRecord(id, customPrompt = null) {
        const self = this;

        // اگر منطق حذف پیچیده‌ای (مثل انتخاب والد جدید) مد نظر است، می‌توان customPrompt پاس داد
        if (customPrompt && typeof customPrompt === 'function') {
            customPrompt(id, self);
            return;
        }

        Swal.fire({
            title: `حذف ${this.options.entityName}`,
            text: `آیا از حذف این ${this.options.entityName} مطمئن هستید؟`,
            icon: 'error',
            showCancelButton: true,
            confirmButtonText: 'بله، حذف کن',
            cancelButtonText: 'انصراف'
        }).then((result) => {
            if (result.isConfirmed) {
                $.post(self.options.urls.delete, { id: id }, function (res) {
                    if (res.success) {
                        self.dataTable.ajax.reload(null, false);
                        toastr.success(res.message);
                    } else {
                        toastr.error(res.message);
                    }
                });
            }
        });
    }

    bindEvents() {
        // در صورت نیاز به بایند کردن رویدادهای سراسری دیگر
    }
}
