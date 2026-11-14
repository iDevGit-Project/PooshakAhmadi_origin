@inject Gbook.Web.Helpers.PersianDateTimeConvert convertdate
@using Gbook.Web.Areas.Administrator.Models
@model ProductGalleryViewModel
@{
    ViewData["Title"] = "گالری تصاویر محصول: " + Model.ProductName;
}

<div class="card card-flush">
    <!--begin::Card header-->
    <div class="card-header pt-8">
        <div class="card-title">
            <!--begin::Search-->
            <div class="d-flex align-items-center position-relative my-1">
                <i class="ki-duotone ki-magnifier fs-1 position-absolute ms-6"><span class="path1"></span><span class="path2"></span></i>
                <input type="text" data-kt-filemanager-table-filter="search" class="form-control form-control-solid w-250px ps-15" placeholder="جستجوی تصویر..." />
            </div>
            <!--end::Search-->
        </div>

        <div class="card-toolbar">
            <!--begin::Toolbar-->
            <div class="d-flex justify-content-end" data-kt-filemanager-table-toolbar="base">
                <span class="badge badge-light-primary fw-bold fs-6 me-3 align-self-center">
                    @(Model.GalleryImages != null ? Model.GalleryImages.Count() : 0) تصویر
                </span>
                <!--begin::Add file-->
                <button type="button" class="btn btn-primary" data-bs-toggle="modal" data-bs-target="#kt_modal_upload">
                    <i class="ki-duotone ki-file-up fs-2"><span class="path1"></span><span class="path2"></span></i> آپلود فایل
                </button>
                <!--end::Add file-->
            </div>
            <!--end::Toolbar-->

            <!--begin::Group actions-->
            <div class="d-flex justify-content-end align-items-center d-none" data-kt-filemanager-table-toolbar="selected">
                <div class="fw-bold me-5">
                    <span class="me-2" data-kt-filemanager-table-select="selected_count">0</span> مورد انتخاب شده
                </div>
                <button type="button" class="btn btn-danger" data-kt-filemanager-table-select="delete_selected">
                    حذف انتخاب شده
                </button>
            </div>
            <!--end::Group actions-->
        </div>
    </div>
    <!--end::Card header-->

    <!--begin::Card body-->
    <div class="card-body">
        <!--begin::Table-->
        <table id="kt_file_manager_list" data-kt-filemanager-table="blank" class="table align-middle table-row-dashed fs-6 gy-5">
            <thead>
                <tr class="text-start text-gray-400 fw-bold fs-7 text-uppercase gs-0">
                    <th class="w-10px pe-2">
                        <div class="form-check form-check-sm form-check-custom form-check-solid me-3">
                            <input class="form-check-input" type="checkbox" data-kt-check="true" id="checkAll" />
                        </div>
                    </th>
                    <th class="min-w-250px">نام فایل / تصویر</th>
                    <th class="min-w-100px text-center">تصویر اصلی</th>
                    <th class="min-w-100px text-center">ترتیب نمایش</th>
                    <th class="min-w-100px">حجم</th>
                    <th class="min-w-125px">تاریخ ثبت</th>
                    <th class="w-125px text-end">عملیات</th>
                </tr>
            </thead>
            <tbody class="fw-semibold text-gray-600">
                @if (Model.GalleryImages != null && Model.GalleryImages.Any())
                {
                    foreach (var item in Model.GalleryImages)
                    {
                        <tr>
                            <td>
                                <div class="form-check form-check-sm form-check-custom form-check-solid">
                                    <input class="form-check-input row-checkbox" type="checkbox" value="@item.Id" />
                                </div>
                            </td>
                            <td>
                                <div class="d-flex align-items-center">
                                    <span class="icon-wrapper bg-light rounded me-4" style="width: 40px; height: 40px; display: flex; align-items: center; justify-content: center; overflow: hidden;">
                                        <img src="@item.ImageUrl" alt="@item.ImageName" style="max-width: 100%; max-height: 100%; object-fit: cover;" />
                                    </span>
                                    <a href="@item.ImageUrl" target="_blank" class="text-gray-800 text-hover-primary">@item.ImageName</a>
                                </div>
                            </td>
                            <td class="text-center">
                                @if (item.IsMain)
                                {
                                    <span class="badge badge-light-success fw-bold px-4 py-2">بله</span>
                                }
                                else
                                {
                                    <span class="badge badge-light-secondary fw-bold px-4 py-2">خیر</span>
                                }
                            </td>
                            <td class="text-center">
                                <span class="badge badge-square badge-light-primary fw-bold fs-7">@item.DisplayOrder</span>
                            </td>
                            <td>
                                @(string.IsNullOrEmpty(item.FileSize) ? "-" : item.FileSize)
                            </td>
                            <td>
                                @convertdate.ConvertDateMiladiToShamsi(item.CreatedAt, "yyyy/MM/dd")
                            </td>
                            <td class="text-end" data-kt-filemanager-table="action_dropdown">
                                <div class="m-0">
                                    <button class="btn btn-sm btn-icon btn-light btn-active-light-primary" data-kt-menu-trigger="click" data-kt-menu-placement="bottom-end">
                                        <i class="ki-duotone ki-dots-square fs-5 m-0"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span></i>
                                    </button>
                                    <div class="menu menu-sub menu-sub-dropdown menu-column menu-rounded menu-gray-600 menu-state-bg-light-primary fw-semibold fs-7 w-150px py-4" data-kt-menu="true">
                                        <div class="menu-item px-3">
                                            <a href="javascript:void(0)" class="menu-link px-3" onclick="setMainImage(@item.Id)">تنظیم کـاور</a>
                                        </div>
                                        <div class="menu-item px-3">
                                            <a href="@item.ImageUrl" download class="menu-link px-3">دانلود</a>
                                        </div>
                                        <div class="menu-item px-3">
                                            <a href="javascript:void(0)" class="menu-link text-danger px-3" data-kt-filemanager-table-filter="delete_row" data-id="@item.Id">حذف</a>
                                        </div>
                                    </div>
                                </div>
                            </td>
                        </tr>
                    }
                }
            </tbody>
        </table>
        <!--end::Table-->
    </div>
    <!--end::Card body-->
</div>

<!--begin:: Modal - Upload File-- >
<div class="modal fade" id="kt_modal_upload" tabindex="-1" aria-hidden="true">
    <div class="modal-dialog modal-dialog-centered mw-650px">
        <div class="modal-content">
            <form id="uploadForm" class="form" enctype="multipart/form-data">
                <div class="modal-header">
                    <h2 class="fw-bold">آپلود تصاویر جدید</h2>
                    <div class="btn btn-icon btn-sm btn-active-icon-primary" data-bs-dismiss="modal">
                        <i class="ki-duotone ki-cross fs-1"><span class="path1"></span><span class="path2"></span></i>
                    </div>
                </div>
                <div class="modal-body pt-10 pb-15 px-lg-17">
                    <!-- شناسه محصول به صورت مخفی ارسال می‌شود -->
                    <input type="hidden" name="productId" value="@Model.ProductId" />
                    <div class="form-group">
                        <label class="form-label required">انتخاب فایل‌ها</label>
                        <input type="file" name="files" id="fileUploadInput" class="form-control form-control-solid" multiple required />
                        <div class="form-text text-muted mt-3">
                            فرمت‌های مجاز: png, jpg, jpeg. می‌توانید چند فایل را همزمان انتخاب کنید.
                        </div>
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-light" data-bs-dismiss="modal">انصراف</button>
                    <button type="submit" id="btnUploadSubmit" class="btn btn-primary">
                        <span class="indicator-label">آپلود</span>
                        <span class="indicator-progress">
                            لطفا صبر کنید...
                            <span class="spinner-border spinner-border-sm align-middle ms-2"></span>
                        </span>
                    </button>
                </div>
            </form>
        </div>
    </div>
</div>
<!--end:: Modal - Upload File-- >

    @section AdminProductGalleryScripts {
    <script src="~/Admin/assets/plugins/custom/datatables/datatables.bundle.js"></script>
    <script src="~/admin/lib/sweetalert2/sweetalert2.all.min.js"></script>
    <script>
        "use strict";

        var KTAppFileManager = function () {
            var table;
            var datatable;

            var initTable = function () {
                table = document.querySelector('#kt_file_manager_list');
                if (!table) return;

                datatable = $(table).DataTable({
                    "destroy": true,
                    "ordering": true,
                    "scrollCollapse": true,
                    "paging": true,
                    "info": true,
                    "pageLength": 5,
                    "lengthMenu": [5, 10, 25, 50, 100],
                    "language": {
                        "url": "/Admin/assets/js/datatables/fa.json",
                        "lengthMenu": "نمایش _MENU_ رکورد در صفحه"
                    },
                    'columnDefs': [
                        { orderable: false, targets: 0 }, // Checkbox
                        { orderable: false, targets: 6 }  // Actions
                    ]
                });

                const filterSearch = document.querySelector('[data-kt-filemanager-table-filter="search"]');
                if (filterSearch) {
                    filterSearch.addEventListener('keyup', function (e) {
                        datatable.search(e.target.value).draw();
                    });
                }
            };

            var initBulkActions = function () {
                const toolbarBase = document.querySelector('[data-kt-filemanager-table-toolbar="base"]');
                const toolbarSelected = document.querySelector('[data-kt-filemanager-table-toolbar="selected"]');
                const selectedCount = document.querySelector('[data-kt-filemanager-table-select="selected_count"]');
                const deleteSelected = document.querySelector('[data-kt-filemanager-table-select="delete_selected"]');
                const checkAll = document.querySelector('#checkAll');

                const updateToolbar = () => {
                    const checkedCheckboxes = document.querySelectorAll('#kt_file_manager_list tbody .row-checkbox:checked');
                    let count = checkedCheckboxes.length;

                    if (count > 0) {
                        selectedCount.innerHTML = count;
                        toolbarBase.classList.add('d-none');
                        toolbarSelected.classList.remove('d-none');
                    } else {
                        toolbarBase.classList.remove('d-none');
                        toolbarSelected.classList.add('d-none');
                        if (checkAll) checkAll.checked = false;
                    }
                };

                if (checkAll) {
                    checkAll.addEventListener('change', function (e) {
                        const allCheckboxes = document.querySelectorAll('#kt_file_manager_list tbody .row-checkbox');
                        allCheckboxes.forEach(c => c.checked = e.target.checked);
                        updateToolbar();
                    });
                }

                $(document).on('change', '#kt_file_manager_list tbody .row-checkbox', updateToolbar);

                if (datatable) {
                    datatable.on('draw', function () {
                        if (checkAll) checkAll.checked = false;
                        updateToolbar();
                    });
                }

                if (deleteSelected) {
                    deleteSelected.addEventListener('click', function () {
                        const selectedIds = Array.from(document.querySelectorAll('#kt_file_manager_list tbody .row-checkbox:checked')).map(cb => parseInt(cb.value));

                        Swal.fire({
                            text: "آیا از حذف " + selectedIds.length + " تصویر انتخاب شده اطمینان دارید؟",
                            icon: "warning",
                            showCancelButton: true,
                            buttonsStyling: false,
                            confirmButtonText: "بله، حذف کن",
                            cancelButtonText: "خیر، لغو",
                            customClass: {
                                confirmButton: "btn fw-bold btn-danger",
                                cancelButton: "btn fw-bold btn-active-light-primary"
                            }
                        }).then(function (result) {
                            if (result.value) {
                                $.ajax({
                                    url: '@Url.Action("DeleteSelectedImages", "ProductGallery", new { area = "Administrator" })',
                                    type: 'POST',
                                    contentType: 'application/json',
                                    data: JSON.stringify(selectedIds),
                                    success: function (response) {
                                        if (response.success) {
                                            toastr.success(response.message);
                                            setTimeout(() => location.reload(), 1000);
                                        } else {
                                            toastr.error(response.message || "خطایی در حذف رخ داد.");
                                        }
                                    }
                                });
                            }
                        });
                    });
                }
            };
            
            // --- تابع جدید برای مدیریت آپلود فایل با فرم استاندارد ---
            var initFileUpload = function() {
                const form = document.getElementById('uploadForm');
                const submitButton = document.getElementById('btnUploadSubmit');

                form.addEventListener('submit', function(e) {
                    e.preventDefault(); // جلوگیری از ارسال عادی فرم

                    // فعال کردن حالت لودینگ دکمه
                    submitButton.setAttribute('data-kt-indicator', 'on');
                    submitButton.disabled = true;

                    var formData = new FormData(form);

                    $.ajax({
                        url: '@Url.Action("AddImage", "ProductGallery", new { Area = "Administrator" })',
                        type: 'POST',
                        data: formData,
                        processData: false,  // این دو مورد برای ارسال فایل ضروری هستند
                        contentType: false,  //
                        success: function(response) {
                            if (response.success) {
                                toastr.success(response.message);
                                $('#kt_modal_upload').modal('hide');
                                setTimeout(() => location.reload(), 1000); // رفرش صفحه برای نمایش تصاویر جدید
                            } else {
                                toastr.error(response.message || "خطایی در آپلود فایل رخ داد.");
                            }
                        },
                        error: function() {
                            toastr.error("خطای ارتباط با سرور. لطفاً دوباره تلاش کنید.");
                        },
                        complete: function() {
                            // غیرفعال کردن حالت لودینگ در هر صورت
                            submitButton.removeAttribute('data-kt-indicator');
                            submitButton.disabled = false;
                        }
                    });
                });

                // ریست کردن فرم هنگام بسته شدن مودال
                $('#kt_modal_upload').on('hidden.bs.modal', function () {
                    form.reset();
                });
            };

            return {
                init: function () {
                    initTable();
                    initBulkActions();
                    initFileUpload(); // <-- فراخوانی تابع جدید آپلود
                }
            };
        }();

        $(document).ready(function () {
            KTAppFileManager.init();
        });

        // تابع حذف تکی (بدون تغییر)
        $(document).on('click', '[data-kt-filemanager-table-filter="delete_row"]', function (e) {
            e.preventDefault();
            const id = $(this).data('id');

            Swal.fire({
                text: "آیا از حذف این تصویر اطمینان دارید؟",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "بله، حذف شود",
                cancelButtonText: "لغو",
                customClass: {
                    confirmButton: "btn btn-danger",
                    cancelButton: "btn btn-light"
                }
            }).then(function (result) {
                if (result.isConfirmed) {
                    $.ajax({
                        url: '@Url.Action("DeleteImage", "ProductGallery", new { area = "Administrator" })',
                        type: 'POST',
                        data: { id: id },
                        success: function (response) {
                            if (response.success || response.status === "Success") {
                                toastr.success(response.message);
                                setTimeout(() => location.reload(), 1000);
                            } else {
                                toastr.error(response.message || "خطا در حذف تصویر.");
                            }
                        }
                    });
                }
            });
        });
        
        // تابع تنظیم کاور اصلی (این تابع در کدهای شما نبود اما بهتر است اینجا باشد)
        function setMainImage(id) {
            Swal.fire({
                text: "آیا این تصویر به عنوان کاور اصلی محصول تنظیم شود؟",
                icon: "info",
                showCancelButton: true,
                confirmButtonText: "بله، تنظیم کن",
                cancelButtonText: "لغو",
                 customClass: {
                    confirmButton: "btn btn-primary",
                    cancelButton: "btn btn-light"
                }
            }).then(function(result) {
                if (result.isConfirmed) {
                     $.ajax({
                        url: '@Url.Action("SetMainImage", "ProductGallery", new { area = "Administrator" })',
                        type: 'POST',
                        data: { id: id, productId: @Model.ProductId },
                        success: function (response) {
                            if (response.success) {
                                toastr.success(response.message);
                                setTimeout(() => location.reload(), 500);
                            } else {
                                toastr.error(response.message || "خطا در انجام عملیات.");
                            }
                        }
                    });
                }
            });
        }
    </script>
}
