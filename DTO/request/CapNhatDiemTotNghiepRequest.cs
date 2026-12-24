using System.Collections.Generic;

namespace Ttlaixe.DTO.request
{
    public class CapNhatDiemTotNghiepRequest
    {
        public List<DiemTotNghiepHocVien> HocViens { get; set; }
    }

    public class DiemTotNghiepHocVien
    {
        public string MaDk { get; set; }
        public string MaKhoaHoc { get; set; }
        public double? DiemLyThuyet { get; set; }
        public double? DiemMoPhong { get; set; }
        public double? DiemTrongHinh { get; set; }
        public double? DiemChuChi { get; set; }
        public double? DiemTrenDuong { get; set; }
        public double? DatSoGio { get; set; }
        public double? DatSoKm { get; set; }
        public double? GioThucHanhHinh { get; set; }
        public double? KmThucHanhHinh { get; set; }
    }
}
