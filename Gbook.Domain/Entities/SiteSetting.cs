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
        public string? SupportPhoneNumber { get; set; }

        [MaxLength(150)]
        public string? DeveloperName { get; set; }

        [MaxLength(50)]
        public string? StoreVersion { get; set; }

        [MaxLength(500)]
        public string? StoreLogoPath { get; set; }

        [MaxLength(500)]
        public string? EnamadImagePath { get; set; }

        [MaxLength(500)]
        public string? SamandehiImagePath { get; set; }

        [MaxLength(500)]
        public string? FestivalImagePath { get; set; }
    }
}
