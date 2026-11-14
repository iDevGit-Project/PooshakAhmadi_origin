// loader.js
function showPageLoader(message = "سیستم در حال اجرای درخواست شما...") {
    // ایجاد عنصر loader
    const loadingEl = document.createElement("div");
    loadingEl.id = "page-loader";
    loadingEl.classList.add("page-loader");
    loadingEl.classList.add("flex-column");
    loadingEl.classList.add("bg-dark");
    loadingEl.classList.add("bg-opacity-75");
    loadingEl.innerHTML = `
        <span class="spinner-border text-light-primary" role="status"></span>
        <span class="text-gray-100 fs-5 mt-5">${message}</span>`;
    document.body.prepend(loadingEl);
    KTApp.showPageLoading();

    // تضمین نمایش حداقل 5 میلی ثانیه
    setTimeout(() => {
        // اینجا loader همچنان نمایش داده می‌شود
    }, 5);
}

function navigateWithLoader(url, message = "سیستم در حال اجرای درخواست شما...") {
    showPageLoader(message);
    setTimeout(() => {
        window.location.href = url;
    }, 1500);
}

function hidePageLoader() {
    KTApp.hidePageLoading();
    const loader = document.getElementById("page-loader");
    if (loader) {
        loader.remove();
    }
}
