using System.ComponentModel.DataAnnotations;

namespace Gbook.Web.Areas.Administrator.Models
{
    // ==========================================
    // D.14.9-A.2.3.2.1
    // Slider Form Model Validation
    // ==========================================

    public class SliderFormViewModel : IValidatableObject
    {
        // ======================================
        // 1. Slider Identifier
        // ======================================

        [Range(
            0,
            int.MaxValue,
            ErrorMessage = "شناسه اسلایدر معتبر نیست."
        )]
        public int Id { get; set; }


        // ======================================
        // 2. Slider Image
        // ======================================

        [Display(Name = "تصویر اسلایدر")]
#nullable enable annotations
        public IFormFile? ImageFile { get; set; }
#nullable restore annotations


        // ======================================
        // 3. Current Image - Display Only
        // ======================================

        // IMPORTANT:
        //
        // This property is used only for displaying
        // the current image in the edit form.
        //
        // Never use this value as a trusted file
        // path for deletion or database updates.

#nullable enable annotations
        public string? CurrentImageUrl { get; set; }
#nullable restore annotations


        // ======================================
        // 4. Destination URL
        // ======================================

        [Display(Name = "لینک مقصد")]

        [Url(
            ErrorMessage = "{0} وارد شده معتبر نیست."
        )]

#nullable enable annotations
        public string? LinkUrl { get; set; }
#nullable restore annotations


        // ======================================
        // 5. Display Order
        // ======================================

        [Display(Name = "ترتیب نمایش")]

        [Required(
            ErrorMessage = "لطفاً {0} را وارد کنید."
        )]

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "مقدار {0} باید بزرگ‌تر از صفر باشد."
        )]

        public int SortOrder { get; set; }


        // ======================================
        // 6. Publication Status
        // ======================================

        [Display(Name = "وضعیت فعالیت")]
        public bool IsActive { get; set; } = true;


        // ==========================================
        // 7. Custom Model Validation
        // ==========================================

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            // --------------------------------------
            // 7.1. Required Image For New Slider
            // --------------------------------------

            if (Id == 0 && ImageFile == null)
            {
                yield return new ValidationResult(

                    "لطفاً تصویر اسلایدر را انتخاب کنید.",

                    new[] { nameof(ImageFile) }

                );
            }


            // --------------------------------------
            // 7.2. Reject Empty Uploaded Files
            // --------------------------------------

            if (ImageFile != null && ImageFile.Length <= 0)
            {
                yield return new ValidationResult(

                    "فایل تصویر انتخاب‌شده خالی یا نامعتبر است.",

                    new[] { nameof(ImageFile) }

                );
            }


            // --------------------------------------
            // 7.3. Validate Destination URL
            // --------------------------------------

            if (!string.IsNullOrWhiteSpace(LinkUrl))
            {
                bool isValidUrl = Uri.TryCreate(

                    LinkUrl.Trim(),

                    UriKind.Absolute,

                    out var destinationUri

                );

                if (!isValidUrl ||
                    destinationUri == null ||
                    (
                        destinationUri.Scheme != Uri.UriSchemeHttp &&
                        destinationUri.Scheme != Uri.UriSchemeHttps
                    ))
                {
                    yield return new ValidationResult(

                        "لینک مقصد باید یک آدرس معتبر با پروتکل HTTP یا HTTPS باشد.",

                        new[] { nameof(LinkUrl) }

                    );
                }
            }
        }
    }
}
