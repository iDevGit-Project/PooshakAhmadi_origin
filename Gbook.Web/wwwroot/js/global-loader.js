// =========================================================================
// 1. توابع سراسری (Global Functions)
// =========================================================================

window.showGlobalLoader = function (title, subtitle) {
    const overlay = document.getElementById("redirect-overlay");
    const titleEl = document.getElementById("global-loader-title");
    const subtitleEl = document.getElementById("global-loader-subtitle");

    if (overlay) {
        if (title && titleEl) titleEl.innerText = title;
        if (subtitle && subtitleEl) subtitleEl.innerText = subtitle;

        overlay.style.display = "flex";
        setTimeout(() => { overlay.style.opacity = "1"; }, 10);
    }
};

window.hideGlobalLoader = function () {
    const overlay = document.getElementById("redirect-overlay");
    if (overlay) {
        overlay.style.opacity = "0";
        setTimeout(() => { overlay.style.display = "none"; }, 400);
    }
};

window.showGlobalError = function (title, message) {
    window.hideGlobalLoader();

    const errorOverlay = document.getElementById("global-error-overlay");
    const titleEl = document.getElementById("global-error-title");
    const messageEl = document.getElementById("global-error-subtitle");

    if (errorOverlay) {
        if (title && titleEl) titleEl.innerText = title;
        if (message && messageEl) messageEl.innerText = message;

        errorOverlay.style.display = "flex";
        setTimeout(() => { errorOverlay.style.opacity = "1"; }, 10);
    }
};

window.hideGlobalError = function () {
    const errorOverlay = document.getElementById("global-error-overlay");
    if (errorOverlay) {
        errorOverlay.style.opacity = "0";
        setTimeout(() => { errorOverlay.style.display = "none"; }, 400);
    }
};

// =========================================================================
// 2. مدیریت خودکار رویدادها (فقط برای لینک‌ها و خطاها)
// =========================================================================
document.addEventListener("DOMContentLoaded", function () {

    // الف) مدیریت کلیک روی دکمه "متوجه شدم" در باکس خطا
    const closeErrorBtn = document.getElementById("close-global-error");
    if (closeErrorBtn) {
        closeErrorBtn.addEventListener("click", function (e) {
            e.preventDefault();
            window.hideGlobalError();
        });
    }

    // ب) مدیریت کلیک روی تمام لینک‌ها
    document.addEventListener("click", function (e) {
        const target = e.target.closest("a");
        if (!target) return;

        const href = target.getAttribute("href");
        const targetAttr = target.getAttribute("target");

        // استثنائات لودر: در این شرایط لودر نمایش داده نمی‌شود
        if (
            !href || href.startsWith("#") || href.startsWith("javascript:") ||
            targetAttr === "_blank" || target.classList.contains("no-loader") ||
            target.classList.contains("ajax-link") ||
            e.ctrlKey || e.shiftKey || e.metaKey || e.button === 1
        ) {
            return;
        }

        e.preventDefault();

        const customText = target.getAttribute("data-loader-text") || "لطفاً منتظر بمانید...";
        window.showGlobalLoader(customText, "درخواست شما در حال پردازش است.");

        setTimeout(() => {
            window.location.href = href;
        }, 900);
    });

    // ج) مخفی کردن لودر هنگام بازگشت به صفحه با دکمه Back مرورگر
    window.addEventListener("pageshow", function (event) {
        if (event.persisted || (window.performance && window.performance.navigation.type === 2)) {
            window.hideGlobalLoader();
        }
    });
});

//// =========================================================================
//// 1. توابع سراسری (Global Functions)
//// این توابع به window متصل شده‌اند تا در تمام صفحات (مثل درخواست‌های Ajax) قابل دسترسی باشند
//// =========================================================================

//window.showGlobalLoader = function (title, subtitle) {
//    const overlay = document.getElementById("redirect-overlay");
//    const titleEl = document.getElementById("global-loader-title");
//    const subtitleEl = document.getElementById("global-loader-subtitle");

//    if (overlay) {
//        if (title && titleEl) titleEl.innerText = title;
//        if (subtitle && subtitleEl) subtitleEl.innerText = subtitle;

//        overlay.style.display = "flex";
//        setTimeout(() => { overlay.style.opacity = "1"; }, 10);
//    }
//};

//window.hideGlobalLoader = function () {
//    const overlay = document.getElementById("redirect-overlay");
//    if (overlay) {
//        overlay.style.opacity = "0";
//        setTimeout(() => { overlay.style.display = "none"; }, 400);
//    }
//};

//window.showGlobalError = function (title, message) {
//    // ابتدا لودر را مخفی می‌کنیم که با باکس خطا تداخل نداشته باشد
//    window.hideGlobalLoader();

//    const errorOverlay = document.getElementById("global-error-overlay");
//    const titleEl = document.getElementById("global-error-title");
//    const messageEl = document.getElementById("global-error-subtitle");

//    if (errorOverlay) {
//        if (title && titleEl) titleEl.innerText = title;
//        if (message && messageEl) messageEl.innerText = message;

//        errorOverlay.style.display = "flex";
//        setTimeout(() => { errorOverlay.style.opacity = "1"; }, 10);
//    }
//};

//window.hideGlobalError = function () {
//    const errorOverlay = document.getElementById("global-error-overlay");
//    if (errorOverlay) {
//        errorOverlay.style.opacity = "0";
//        setTimeout(() => { errorOverlay.style.display = "none"; }, 400);
//    }
//};

//// =========================================================================
//// 2. مدیریت خودکار رویدادها (لینک‌ها، فرم‌ها و دکمه‌های خطا)
//// =========================================================================
//document.addEventListener("DOMContentLoaded", function () {

//    // الف) مدیریت کلیک روی دکمه "متوجه شدم" در باکس خطا
//    const closeErrorBtn = document.getElementById("close-global-error");
//    if (closeErrorBtn) {
//        closeErrorBtn.addEventListener("click", function (e) {
//            e.preventDefault();
//            window.hideGlobalError();
//        });
//    }

//    // ب) مدیریت کلیک روی تمام لینک‌ها (تگ‌های a) با استفاده از Event Delegation
//    document.addEventListener("click", function (e) {
//        const target = e.target.closest("a");
//        if (!target) return;

//        const href = target.getAttribute("href");
//        const targetAttr = target.getAttribute("target");

//        // استثنائات لودر: در این شرایط لودر نمایش داده نمی‌شود
//        if (
//            !href || href.startsWith("#") || href.startsWith("javascript:") ||
//            targetAttr === "_blank" || target.classList.contains("no-loader") ||
//            target.classList.contains("ajax-link") ||
//            e.ctrlKey || e.shiftKey || e.metaKey || e.button === 1
//        ) {
//            return;
//        }

//        e.preventDefault();

//        const customText = target.getAttribute("data-loader-text") || "لطفاً منتظر بمانید...";
//        window.showGlobalLoader(customText, "درخواست شما در حال پردازش است.");

//        // هدایت کاربر پس از نمایش انیمیشن
//        setTimeout(() => {
//            window.location.href = href;
//        }, 900);
//    });

//    // ج) مدیریت ارسال فرم‌های عادی (غیر Ajax)
//    document.addEventListener("submit", function (e) {
//        const form = e.target;
//        if (form.classList.contains("no-loader") || form.getAttribute("target") === "_blank") {
//            return;
//        }
//        window.showGlobalLoader("در حال پردازش اطلاعات...", "لطفاً شکیبا باشید");
//    });

//    // د) مخفی کردن لودر هنگام بازگشت به صفحه با دکمه Back مرورگر (BFCache)
//    window.addEventListener("pageshow", function (event) {
//        if (event.persisted || (window.performance && window.performance.navigation.type === 2)) {
//            window.hideGlobalLoader();
//        }
//    });
//});
