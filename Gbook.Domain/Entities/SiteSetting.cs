using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Domain.Entities
{
    public class SiteSetting : BaseEntity
    {
        [MaxLength(20)]
#nullable enable annotations
        public string? SupportPhoneNumber { get; set; }
#nullable restore annotations

        [MaxLength(150)]
#nullable enable annotations
        public string? DeveloperName { get; set; }
#nullable restore annotations

        [MaxLength(50)]
#nullable enable annotations
        public string? StoreVersion { get; set; }
#nullable restore annotations

        [MaxLength(500)]
#nullable enable annotations
        public string? StoreLogoPath { get; set; }
#nullable restore annotations

        [MaxLength(500)]
#nullable enable annotations
        public string? EnamadImagePath { get; set; }
#nullable restore annotations

        [MaxLength(500)]
#nullable enable annotations
        public string? SamandehiImagePath { get; set; }
#nullable restore annotations

        [MaxLength(500)]
#nullable enable annotations
        public string? FestivalImagePath { get; set; }
#nullable restore annotations
    }
}
