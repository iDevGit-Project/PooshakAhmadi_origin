"use strict";

var KTPasswordReset = function () {
    var form;
    var submitButton;

    // خواندن پارامتر از URL
    const getUrlParameter = function (name) {
        name = name.replace(/[\[]/, '\\[').replace(/[\]]/, '\\]');
        var regex = new RegExp('[\\?&]' + name + '=([^&#]*)');
        var results = regex.exec(location.search);
        return results === null ? '' : decodeURIComponent(results[1].replace(/\+/g, ' '));
    };

    var handleForm = function () {
        submitButton.addEventListener('click', function (e) {
            e.preventDefault();

            var token = document.getElementById('Token').value;
            var newPassword = document.getElementById('NewPassword').value;
            var confirmPassword = document.getElementById('ConfirmPassword').value;
            var phoneNumber = document.getElementById('PhoneNumber').value;

            // اعتبارسنجی ساده در سمت کلاینت
            if (!token || !newPassword || !confirmPassword) {
                Swal.fire({
                    text: "لطفا تمام فیلدها را پر کنید.",
                    icon: "warning",
                    buttonsStyling: false,
                    confirmButtonText: "باشه",
                    customClass: {
                        confirmButton: "btn btn-primary"
                    }
                });
                return;
            }

            if (newPassword !== confirmPassword) {
                Swal.fire({
                    text: "رمز عبور و تکرار آن با هم مطابقت ندارند.",
                    icon: "error",
                    buttonsStyling: false,
                    confirmButtonText: "باشه",
                    customClass: {
                        confirmButton: "btn btn-primary"
                    }
                });
                return;
            }

            // فعال کردن انیمیشن دکمه
            submitButton.setAttribute('data-kt-indicator', 'on');
            submitButton.disabled = true;

            // ارسال درخواست به API
            $.ajax({
                url: '/api/Auth/reset-password',
                type: 'POST',
                contentType: 'application/json',
                data: JSON.stringify({
                    username: phoneNumber, // ارسال موبایل به عنوان نام کاربری
                    token: token,
                    newPassword: newPassword
                }),
                success: function (response) {
                    submitButton.removeAttribute('data-kt-indicator');
                    submitButton.disabled = false;

                    Swal.fire({
                        text: "رمز عبور شما با موفقیت تغییر کرد.",
                        icon: "success",
                        buttonsStyling: false,
                        confirmButtonText: "ورود به پنل",
                        customClass: {
                            confirmButton: "btn btn-primary"
                        }
                    }).then(function (result) {
                        if (result.isConfirmed) {
                            window.location.href = '/Account/SignIn';
                        }
                    });
                },
                error: function (xhr) {
                    submitButton.removeAttribute('data-kt-indicator');
                    submitButton.disabled = false;

                    let errorMessage = "خطایی در تغییر رمز عبور رخ داد. لطفا کد تایید را بررسی کنید.";
                    if (xhr.responseJSON && xhr.responseJSON.message) {
                        errorMessage = xhr.responseJSON.message;
                    }

                    Swal.fire({
                        text: errorMessage,
                        icon: "error",
                        buttonsStyling: false,
                        confirmButtonText: "متوجه شدم",
                        customClass: {
                            confirmButton: "btn btn-primary"
                        }
                    });
                }
            });
        });
    };

    return {
        init: function () {
            form = document.querySelector('#kt_new_password_form');
            submitButton = document.querySelector('#kt_new_password_submit');

            if (form) {
                // قرار دادن شماره موبایل در فیلد مخفی هنگام لود صفحه
                var phoneFromUrl = getUrlParameter('phone');
                if (phoneFromUrl) {
                    document.getElementById('PhoneNumber').value = phoneFromUrl;
                } else {
                    Swal.fire({
                        text: "شماره موبایل یافت نشد. لطفا ابتدا درخواست بازیابی را ثبت کنید.",
                        icon: "warning",
                        buttonsStyling: false,
                        confirmButtonText: "بازگشت",
                        customClass: {
                            confirmButton: "btn btn-primary"
                        }
                    }).then(function () {
                        window.location.href = '/Account/ForgotPassword';
                    });
                }

                handleForm();
            }
        }
    };
}();

// اجرای اسکریپت پس از لود شدن کامل صفحه
KTUtil.onDOMContentLoaded(function () {
    KTPasswordReset.init();
});
