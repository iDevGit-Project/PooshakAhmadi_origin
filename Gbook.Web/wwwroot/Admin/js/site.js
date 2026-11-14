// تابع سراسری برای آپدیت زنده تعداد زباله‌دان
function updateTrashBadgeCount(changeAmount) {
    let badge = document.getElementById('trash-badge');

    if (badge) {
        let count = parseInt(badge.innerText) || 0;
        let newCount = count + changeAmount;

        if (newCount > 0) {
            badge.innerText = newCount;
            badge.classList.remove('d-none'); // نمایش Badge در صورتی که مخفی بوده
        } else {
            badge.innerText = 0;
            badge.classList.add('d-none');    // مخفی کردن Badge وقتی صفر شد
        }
    }
}
