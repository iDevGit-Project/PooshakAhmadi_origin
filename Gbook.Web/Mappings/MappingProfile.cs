using AutoMapper;
using Gbook.Domain.Entities;
using Gbook.Web.Areas.Administrator.Models;

namespace Gbook.Web.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // نگاشت Product به ProductViewModel
            CreateMap<Product, ProductListViewModel>()
                // استخراج نام دسته‌بندی از رابطه Navigation Property
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category != null ? src.Category.Title : "بدون دسته‌بندی"));

            // نگاشت Entity به ViewModel برای لیست
            CreateMap<Category, CategoryListViewModel>()
                .ForMember(dest => dest.ParentCategoryName, opt => opt.MapFrom(src => src.ParentCategory != null ? src.ParentCategory.Name : "دسته اصلی"));

            // نگاشت فرم ایجاد/ویرایش به Entity و برعکس
            // ==========================================
            // Category -> CategoryFormViewModel
            // ==========================================

            CreateMap<Category, CategoryFormViewModel>();


            // ==========================================
            // CategoryFormViewModel -> Category
            // ==========================================

            CreateMap<CategoryFormViewModel, Category>()
                .ForMember(
                    dest => dest.Title,
                    opt => opt.MapFrom(src => src.Name)
                );
        }
    }
}
