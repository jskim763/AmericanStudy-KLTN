using System;
using System.Collections.Generic;

namespace AmericanStudy.Web.ViewModels;

// UC4 dot 1: lich buoi - diem danh hang loat - NV Dao Tao chot.
// Du lieu bieu mau khong tu mang thong tin phan quyen: phai truy van lai tu database.
public sealed class Uc4BuoiItemVm
{
    public long Id { get; set; }
    public string MaLop { get; set; } = "";
    public string ChuongTrinh { get; set; } = "";
    public string TrinhDo { get; set; } = "";
    public string KyNang { get; set; } = "";
    public string? BaiHoc { get; set; }
    public string LoaiBuoi { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public long LopHocId { get; set; }
    public long KyNangId { get; set; }
    public string TenGvThucTe { get; set; } = "";
    public string TenTaThucTe { get; set; } = "";
    public bool DuocDiemDanh { get; set; }
    // Chung cho UC4 / FR53: cac quyen doc lap, khong phai enum loai tru.
    public Uc4QuyenBuoiVm Quyen { get; set; } = new();
    public bool DaQuaGioKetThuc { get; set; }
}

public sealed class Uc4DanhSachVm
{
    public bool LaStaff { get; set; }
    public DateOnly TuNgay { get; set; }
    public DateOnly DenNgay { get; set; }
    public List<Uc4BuoiItemVm> BuoiHocs { get; set; } = new();
}

public sealed class Uc4DiemDanhDongVm
{
    public long HocVienId { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Loai { get; set; } = "";
    public bool? CoMat { get; set; }
    public string? NhanXet { get; set; }
    public decimal? DiemLamBai { get; set; }
}

public sealed class Uc4DiemDanhVm
{
    public long BuoiHocId { get; set; }
    public string? GhiChuBuoi { get; set; }
    // Chi dung khi NV Dao Tao nhap thay; duoc xac minh o Service.
    public string? LyDoNhapThay { get; set; }
    public List<Uc4DiemDanhDongVm> DanhSach { get; set; } = new();
}

public sealed class Uc4ChiTietVm
{
    public Uc4BuoiItemVm Buoi { get; set; } = new();
    public Uc4DiemDanhVm DiemDanh { get; set; } = new();
    public bool LaStaff { get; set; }
    public bool CoQuyenDiemDanh { get; set; }
    public Uc4QuyenBuoiVm Quyen { get; set; } = new();
    public bool DaQuaGioKetThuc { get; set; }
    public int LuotKhongHopLe { get; set; }
    public string? GhiChuBuoi { get; set; }
    public DateTime? ThoiDiemChot { get; set; }
}

// Quy dinh BR17 v2: quyen chot va nhap thay co the dong thoi cung dung.
// Ket qua chi la viewmodel, POST bat buoc re-check role + quyen trong transaction.
public sealed class Uc4QuyenBuoiVm
{
    public bool DuocXem { get; set; }
    public bool DuocGhiNhan { get; set; }
    public bool DuocNhapThay { get; set; }
    public bool DuocChot { get; set; }
    public bool DuocSuaSauChot { get; set; }
}
