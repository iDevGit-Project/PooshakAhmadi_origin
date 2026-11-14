// loader.js
function showLoader() {
    const loadingEl = document.createElement("div");
    document.body.prepend(loadingEl);
    loadingEl.classList.add("page-loader");
    loadingEl.classList.add("flex-column");
    loadingEl.classList.add("bg-dark");
    loadingEl.classList.add("bg-opacity-75");
    loadingEl.innerHTML = `
        <span class="spinner-border text-primary" role="status"></span>
        <span class="text-gray-100 fs-7 mt-5">در حال بروزرسانی ...</span>`;
    KTApp.showPageLoading();
}

function hideLoader() {
    KTApp.hidePageLoading();
    const loader = document.querySelector('.page-loader');
    if (loader) {
        loader.remove();
    }
}

//========================================================================================
//// app.js - سیستم مدیریت اطلاع‌رسانی (Notification Service)
//class NotificationService {
//    static showLoading(message = "در حال پردازش...") {
//        const loadingEl = document.createElement("div");
//        document.body.prepend(loadingEl);
//        loadingEl.classList.add("page-loader");
//        loadingEl.classList.add("flex-column");
//        loadingEl.classList.add("bg-dark");
//        loadingEl.classList.add("bg-opacity-75");
//        loadingEl.innerHTML = `
//            <span class="spinner-border text-primary" role="status"></span>
//            <span class="text-gray-100 fs-7 mt-5">${message}</span>`;
//        KTApp.showPageLoading();
//        return loadingEl;
//    }

//    static hideLoading(loadingEl) {
//        setTimeout(() => {
//            KTApp.hidePageLoading();
//            loadingEl.remove();
//        }, 1000);
//    }

//    static showSuccess(message, title = "موفقیت") {
//        toastr.options = {
//            "positionClass": "toast-top-center",
//            "timeOut": "3000",
//            "extendedTimeOut": "2000",
//            "showEasing": "swing",
//            "hideEasing": "linear",
//            "showMethod": "fadeIn",
//            "hideMethod": "fadeOut"
//        };
//        toastr.success(message, title);
//    }

//    static showError(message, title = "خطا") {
//        toastr.options = {
//            "positionClass": "toast-top-center",
//            "timeOut": "5000",
//            "extendedTimeOut": "2000",
//            "showEasing": "swing",
//            "hideEasing": "linear",
//            "showMethod": "fadeIn",
//            "hideMethod": "fadeOut"
//        };
//        toastr.error(message, title);
//    }

//    static showInfo(message, title = "اطلاعات") {
//        toastr.options = {
//            "positionClass": "toast-top-center",
//            "timeOut": "3000",
//            "extendedTimeOut": "2000"
//        };
//        toastr.info(message, title);
//    }

//    static showWarning(message, title = "هشدار") {
//        toastr.options = {
//            "positionClass": "toast-top-center",
//            "timeOut": "4000",
//            "extendedTimeOut": "2000"
//        };
//        toastr.warning(message, title);
//    }
//}

//// سیستم مدیریت Ajax Request با اطلاع‌رسانی
//class AjaxService {
//    static async post(url, data, showLoading = true) {
//        if (showLoading) {
//            const loadingEl = NotificationService.showLoading("در حال ثبت اطلاعات...");
//        }

//        try {
//            const response = await fetch(url, {
//                method: 'POST',
//                headers: {
//                    'Content-Type': 'application/json',
//                    'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
//                },
//                body: JSON.stringify(data)
//            });

//            const result = await response.json();

//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }

//            if (result.success) {
//                NotificationService.showSuccess(result.message || "عملیات با موفقیت انجام شد.");
//                return result;
//            } else {
//                NotificationService.showError(result.message || "خطا در انجام عملیات.");
//                return result;
//            }
//        } catch (error) {
//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }
//            NotificationService.showError("خطا در برقراری ارتباط با سرور.");
//            console.error("Ajax Error:", error);
//        }
//    }

//    static async get(url, showLoading = true) {
//        if (showLoading) {
//            const loadingEl = NotificationService.showLoading("در حال بارگذاری اطلاعات...");
//        }

//        try {
//            const response = await fetch(url, {
//                method: 'GET',
//                headers: {
//                    'Content-Type': 'application/json'
//                }
//            });

//            const result = await response.json();

//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }

//            return result;
//        } catch (error) {
//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }
//            NotificationService.showError("خطا در بارگذاری اطلاعات.");
//            console.error("Ajax Error:", error);
//        }
//    }

//    static async put(url, data, showLoading = true) {
//        if (showLoading) {
//            const loadingEl = NotificationService.showLoading("در حال به‌روزرسانی اطلاعات...");
//        }

//        try {
//            const response = await fetch(url, {
//                method: 'PUT',
//                headers: {
//                    'Content-Type': 'application/json',
//                    'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
//                },
//                body: JSON.stringify(data)
//            });

//            const result = await response.json();

//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }

//            if (result.success) {
//                NotificationService.showSuccess(result.message || "اطلاعات با موفقیت به‌روزرسانی شد.");
//                return result;
//            } else {
//                NotificationService.showError(result.message || "خطا در به‌روزرسانی اطلاعات.");
//                return result;
//            }
//        } catch (error) {
//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }
//            NotificationService.showError("خطا در انجام عملیات.");
//            console.error("Ajax Error:", error);
//        }
//    }

//    static async delete(url, showLoading = true) {
//        if (showLoading) {
//            const loadingEl = NotificationService.showLoading("در حال حذف اطلاعات...");
//        }

//        try {
//            const response = await fetch(url, {
//                method: 'DELETE',
//                headers: {
//                    'Content-Type': 'application/json',
//                    'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').val()
//                }
//            });

//            const result = await response.json();

//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }

//            if (result.success) {
//                NotificationService.showSuccess(result.message || "اطلاعات با موفقیت حذف شد.");
//                return result;
//            } else {
//                NotificationService.showError(result.message || "خطا در حذف اطلاعات.");
//                return result;
//            }
//        } catch (error) {
//            if (showLoading) {
//                NotificationService.hideLoading(loadingEl);
//            }
//            NotificationService.showError("خطا در انجام عملیات حذف.");
//            console.error("Ajax Error:", error);
//        }
//    }
//}
