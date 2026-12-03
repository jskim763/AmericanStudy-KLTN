
using AmericanStudy.Web.Models.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AmericanStudy.Web.Services;

// Quy tac T2:
// Tai khoan bi khoa boi quan tri vien
// khong duoc phep dang nhap.
public class AppSignInManager : SignInManager<NguoiDung>
{
    public AppSignInManager(
        UserManager<NguoiDung> userManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<NguoiDung> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        ILogger<SignInManager<NguoiDung>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<NguoiDung> confirmation)
        : base(
            userManager,
            contextAccessor,
            claimsFactory,
            optionsAccessor,
            logger,
            schemes,
            confirmation)
    {
    }

    public override async Task<bool> CanSignInAsync(NguoiDung user)
    {
        // Chan tai khoan bi khoa nghiep vu
        if (user.TrangThai != TrangThaiTaiKhoan.Active)
        {
            return false;
        }

        // Tiep tuc kiem tra cac dieu kien Identity
        return await base.CanSignInAsync(user);
    }
}
