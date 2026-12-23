using System;

namespace Ttlaixe.DTO.request
{
    public class KhoaHocChuaHoanThanhTotNghiepRequest
    {
        public DateTime? TuNgay { get; set; }
        public DateTime? DenNgay { get; set; }
        public DateTime? NgayThi { get; set; }
        public string HangGplx { get; set; }
    }
}
