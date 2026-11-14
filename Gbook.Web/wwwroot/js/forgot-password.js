"use strict";

var KTPasswordReset = function () {
    var form;
    var submitButton;

    var handleForm = function () {
        submitButton.addEventListener('click', function (e) {
            e.preventDefault();

            // فرض بر این است که آیدی فیلد موبایل PhoneNumber است
            var phoneNumber = document.getElementById('PhoneNumber').value;

            if (!phoneNumber) {
                Swal.fire({
                    text: "لطفا شماره موبایل خود را وارد کنید.",
                    icon: "warning",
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

            // ارسال درخواست به API مرحله اول (ForgotPassword)
            $.ajax({
                url: '/api/Auth/ForgotPassword', // مسیر صحیح برای مرحله اول
                type: 'POST',
                contentType: 'application/json',
                data: JSON.stringify({
                    username: phoneNumber
                }),
                success: function (response) {
                    submitButton.removeAttribute('data-kt-indicator');
                    submitButton.disabled = false;

                    Swal.fire({
                        text: "کد تایید با موفقیت برای شما ارسال شد.",
                        icon: "success",
                        buttonsStyling: false,
                        confirmButtonText: "مرحله بعد",
                        customClass: {
                            confirmButton: "btn btn-primary"
                        }
                    }).then(function (result) {
                        if (result.isConfirmed) {
                            // هدایت کاربر به صفحه تغییر رمز (مرحله دوم) به همراه شماره موبایل
                            window.location.href = '/Account/ResetPassword?phone=' + encodeURIComponent(phoneNumber);
                        }
                    });
                },
                error: function (xhr) {
                    submitButton.removeAttribute('data-kt-indicator');
                    submitButton.disabled = false;

                    let errorMessage = "خطایی رخ داد. لطفا شماره موبایل را بررسی کنید.";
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
            form = document.querySelector('#kt_password_reset_form');
            submitButton = document.querySelector('#kt_password_reset_submit');

            if (form) {
                handleForm();
            }
        }
    };
}();

KTUtil.onDOMContentLoaded(function () {
    KTPasswordReset.init();
});
