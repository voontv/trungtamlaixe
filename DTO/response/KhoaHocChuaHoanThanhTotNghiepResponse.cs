using System;
using System.Collections.Generic;

namespace Ttlaixe.DTO.response
{
    public class KhoaHocChuaHoanThanhTotNghiepResponse
    {
        public string MaKhoaHoc { get; set; }
        public string TenKhoaHoc { get; set; }
        public string HangDaoTao { get; set; }
        public DateTime? NgayBeGiang { get; set; }
        public int SoHocVien { get; set; }
        public List<HocVienChuaHoanThanhTotNghiepResponse> HocViens { get; set; } = new List<HocVienChuaHoanThanhTotNghiepResponse>();
    }
}
