let brandManager;

$(document).ready(function () {
    brandManager = new MetronicCrudManager({
        entityName: 'برند',
        tableSelector: '#datatable_brands',
        hasFiles: true, // چون برند عکس دارد، FormData فعال می‌شود
        urls: {
            list: '/Administrator/Brands/LoadBrands',
            delete: '/Administrator/Brands/Delete',
            toggleStatus: '/Administrator/Brands/ToggleStatus'
        },
        columns: [
            { data: "title", title: "عنوان برند" },
            {
                data: "image",
                title: "تصویر",
                render: function (data) {
                    return `<img src="${data}" class="w-50px rounded" />`;
                }
            },
            {
                data: "isActive",
                title: "وضعیت",
                render: function (data, type, row) {
                    let checked = data ? 'checked' : '';
                    return `<div class="form-check form-switch">
                                <input class="form-check-input" type="checkbox" ${checked} 
                                onclick="brandManager.toggleStatus(${row.id})">
                            </div>`;
                }
            },
            {
                data: "id",
                title: "عملیات",
                render: function (data) {
                    return `
                        <button onclick="brandManager.showModal('/Administrator/Brands/Edit/${data}', 'ویرایش برند')" class="btn btn-sm btn-light-primary">ویرایش</button>
                        <button onclick="brandManager.deleteRecord(${data})" class="btn btn-sm btn-light-danger">حذف</button>
                    `;
                }
            }
        ]
    });
});

// این توابع برای دکمه‌های داخل HTML (مثل دکمه افزودن جدید و سابمیت فرم) استفاده می‌شوند
function showBrandModal() {
    brandManager.showModal('/Administrator/Brands/Create', 'افزودن برند جدید');
}

function submitBrandForm(btn) {
    brandManager.submitForm(btn);
}
