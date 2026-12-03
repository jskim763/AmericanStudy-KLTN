using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AmericanStudy.Web.ViewModels;

// BR16: one explicit staff decision per currently enrolled student of a BR08-confirmed class.
// All options and missing lessons are computed again by the server before a write.
public static class P4NhanhXuLy
{
    public const string DuBai = "du";
    public const string LenVaBu = "a";
    public const string OTrinhDoCu = "b";
}

public sealed class P4LopDichBr16Vm
{
    public long LopHocId { get; set; }
    public string MaLop { get; set; } = "";
    public string TenTrinhDo { get; set; } = "";
    public string HinhThucLoai { get; set; } = "";
    public DateOnly NgayVao { get; set; }
    public int SiSoLucVao { get; set; }
    public int SucChua { get; set; }
    public int BuoiChuaChot { get; set; }
    public List<string> LyDoKhongDat { get; set; } = new();
    public bool DuDieuKien => LyDoKhongDat.Count == 0;
}

public sealed class P4XuLyHocVienVm
{
    public long LopCuId { get; set; }
    public string MaLopCu { get; set; } = "";
    public long ThanhVienLopCuId { get; set; }
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public long TrinhDoCuId { get; set; }
    public string TenTrinhDoCu { get; set; } = "";
    public long TrinhDoMoiId { get; set; }
    public string TenTrinhDoMoi { get; set; } = "";
    public DateOnly NgayXuLy { get; set; }
    public DateOnly NgayXacNhanBr08 { get; set; }
    public bool Du15BaiMoiKyNang { get; set; }
    public bool CoDuLieuBatThuong { get; set; }
    public int SoBaiThieu { get; set; }
    public List<P4BaiChuaHocVm> BaiConThieu { get; set; } = new();
    public List<P4TienDoKyNangHocVienVm> KyNangs { get; set; } = new();
    public List<P4LopDichBr16Vm> LopTrinhDoMoi { get; set; } = new();
    public List<P4LopDichBr16Vm> LopTrinhDoCu { get; set; } = new();
    public bool DaCoLopMoiTuP6 { get; set; }
    public List<string> LyDoTamDung { get; set; } = new();
    public bool DuocXuLy => LyDoTamDung.Count == 0;
    public string ChuKyDoiChieu { get; set; } = "";
}

public sealed class P4QuyetDinhHocVienVm
{
    [Range(1, long.MaxValue)] public long LopCuId { get; set; }
    [Range(1, long.MaxValue)] public long HocVienId { get; set; }
    [Range(1, long.MaxValue)] public long ThanhVienLopCuId { get; set; }
    [Required, StringLength(2)] public string Nhanh { get; set; } = "";
    public long? LopDichId { get; set; }
    [Required] public DateOnly NgayXuLy { get; set; }
    [Required, StringLength(64, MinimumLength = 64)] public string ChuKyDoiChieu { get; set; } = "";
    public bool XacNhanDaChotDanhSach { get; set; }
    public bool XacNhanLichRanhVaHopDong { get; set; }
    public bool XacNhanBaiConThieu { get; set; }
    public bool XacNhanChoXepLop { get; set; }
    [StringLength(300)] public string? GhiChu { get; set; }
}
