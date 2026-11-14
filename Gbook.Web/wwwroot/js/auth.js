let userMobile = '';
const apiUrl = '/api/auth';

async function sendOtp() {
    const mobileInput = document.getElementById('mobile-input').value.trim();
    const errorSpan = document.getElementById('mobile-error');
    const btn = document.getElementById('btn-send-otp');

    // اعتبارسنجی اولیه فرانت‌اند
    if (!/^09[0-9]{9}$/.test(mobileInput)) {
        errorSpan.innerText = "شماره موبایل معتبر نیست (مثال: 09123456789)";
        errorSpan.style.display = "block";
        return;
    }

    errorSpan.style.display = "none";
    btn.disabled = true;
    btn.innerText = "در حال ارسال...";

    try {
        const response = await fetch(`${apiUrl}/send-otp`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ mobile: mobileInput })
        });

        if (response.ok) {
            // رفتن به مرحله بعد
            userMobile = mobileInput;
            document.getElementById('lbl-user-mobile').innerText = userMobile;
            document.getElementById('step-mobile').style.display = 'none';
            document.getElementById('step-otp').style.display = 'block';
        } else {
            const errData = await response.json();
            errorSpan.innerText = errData.message || "خطایی در ارسال کد رخ داد.";
            errorSpan.style.display = "block";
        }
    } catch (error) {
        errorSpan.innerText = "خطا در ارتباط با سرور.";
        errorSpan.style.display = "block";
    } finally {
        btn.disabled = false;
        btn.innerText = "دریافت کد تایید";
    }
}

async function verifyOtp() {
    const otpInput = document.getElementById('otp-input').value.trim();
    const errorSpan = document.getElementById('otp-error');
    const btn = document.getElementById('btn-verify-otp');

    if (!otpInput) {
        errorSpan.innerText = "لطفا کد را وارد کنید.";
        errorSpan.style.display = "block";
        return;
    }

    errorSpan.style.display = "none";
    btn.disabled = true;
    btn.innerText = "در حال بررسی...";

    try {
        const response = await fetch(`${apiUrl}/verify-otp`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ mobile: userMobile, code: otpInput })
        });

        if (response.ok) {
            const data = await response.json();

            // ذخیره توکن‌ها در مرورگر (Local Storage)
            localStorage.setItem('accessToken', data.accessToken);
            localStorage.setItem('refreshToken', data.refreshToken);

            // انتقال کاربر به پنل یا صفحه اصلی
            window.location.href = '/dashboard';
        } else {
            const errData = await response.json();
            errorSpan.innerText = errData.message || "کد وارد شده اشتباه است.";
            errorSpan.style.display = "block";
        }
    } catch (error) {
        errorSpan.innerText = "خطا در ارتباط با سرور.";
        errorSpan.style.display = "block";
    } finally {
        btn.disabled = false;
        btn.innerText = "ورود به سایت";
    }
}

function backToMobileStep() {
    document.getElementById('step-otp').style.display = 'none';
    document.getElementById('step-mobile').style.display = 'block';
    document.getElementById('otp-input').value = '';
    document.getElementById('otp-error').style.display = 'none';
}
