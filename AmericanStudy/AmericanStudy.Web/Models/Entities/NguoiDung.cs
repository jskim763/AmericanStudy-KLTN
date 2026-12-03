
using System;
using Microsoft.AspNetCore.Identity;

namespace AmericanStudy.Web.Models.Entities
{
    public static class TrangThaiTaiKhoan
    {
        public const string Active = "active";
        public const string Locked = "locked";
    }

    public class NguoiDung : IdentityUser<long>
    {
        public string TrangThai { get; set; }
            = TrangThaiTaiKhoan.Active;

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
