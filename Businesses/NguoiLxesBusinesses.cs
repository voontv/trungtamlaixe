using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Ttlaixe.AutoConfig;
using Ttlaixe.DTO.request;
using Ttlaixe.Models;
using Ttlaixe.Providers;
using Ttlaixe.LibsStartup;
using Ttlaixe.DTO.response;
using Ttlaixe.Exceptions;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Xml;
using System.Text.Json;
namespace Ttlaixe.Businesses
{
    [ImplementBy(typeof(NguoiLxesBusinesses))]
    public interface INguoiLxesBusinesses
    {
        Task<string> CreateAsync(NguoiLxCreateRequest request);

        Task<bool> UpdateAsync(NguoiLxResponse rq);

        Task<List<NguoiLxCoBanResponse>> GetThongTinCoBanByKhoaHocAsync(string maKhoaHoc);

        Task<List<HocVienChuaHoanThanhTotNghiepResponse>> GetChuaHoanThanhTotNghiepAsync(string maKhoaHoc, string hangGplx);

        Task<List<KhoaHocChuaHoanThanhTotNghiepResponse>> GetKhoaHocChuaHoanThanhTotNghiepAsync(DateTime? tuNgay, DateTime? denNgay, DateTime? ngayThi, string hangGplx);

        Task<List<NguoiLxThiResponse>> GetDanhSachSatHach(string MaSatHach);

        Task<NguoiLxResponse> GetThongTinNguoiLx(string maDk);

        Task UpdateHinhThe(IFormFile file, string maDk);

        Task UpdateMaBcByMaDksAsync(IFormFile file);
    }

    public class NguoiLxesBusinesses : INguoiLxesBusinesses
    {
        public async Task<List<KhoaHocChuaHoanThanhTotNghiepResponse>> GetKhoaHocChuaHoanThanhTotNghiepAsync(DateTime? tuNgay, DateTime? denNgay, DateTime? ngayThi, string hangGplx)
        {
            var tu = tuNgay?.Date;
            var den = denNgay?.Date.AddDays(1);
            var gioiHanThi = ngayThi?.Date.AddDays(2);
            hangGplx = string.IsNullOrWhiteSpace(hangGplx) ? null : hangGplx.Trim();
            var query = from hs in _context.NguoiLxHoSos.AsNoTracking()
                        join nl in _context.NguoiLxes.AsNoTracking() on hs.MaDk equals nl.MaDk
                        join kh in _context.KhoaHocs.AsNoTracking() on hs.MaKhoaHoc equals kh.MaKh
                        where hs.TrangThai == true
                            && (hs.DiemKqlyThuyet == null || hs.DiemKqmoPhong == null
                                || hs.DiemKqhinh == null || hs.DiemKqtienLui == null || hs.DiemKqthucHanh == null)
                            && (tu == null || kh.NgayBg >= tu)
                            && (den == null || kh.NgayBg < den)
                            && (gioiHanThi == null || kh.NgayBg < gioiHanThi)
                            && (hangGplx == null || hs.HangGplx == hangGplx)
                        group hs by new { kh.MaKh, kh.TenKh, kh.HangDt, kh.NgayBg } into g
                        orderby g.Key.NgayBg descending, g.Key.MaKh
                        select new KhoaHocChuaHoanThanhTotNghiepResponse
                        {
                            MaKhoaHoc = g.Key.MaKh,
                            TenKhoaHoc = g.Key.TenKh,
                            HangDaoTao = g.Key.HangDt,
                            NgayBeGiang = g.Key.NgayBg,
                            SoHocVien = g.Count()
                        };
            var khoaHocs = await query.ToListAsync();
            if (khoaHocs.Count == 0) return khoaHocs;

            // Query by chunks to stay below SQL Server's parameter limit.
            var hocViens = new List<HocVienChuaHoanThanhTotNghiepResponse>();
            for (var i = 0; i < khoaHocs.Count; i += 500)
            {
                var maKhoaHocs = khoaHocs.Skip(i).Take(500).Select(x => x.MaKhoaHoc).ToList();
                hocViens.AddRange(await QueryHocVienChuaHoanThanhTotNghiep(maKhoaHocs, hangGplx).ToListAsync());
            }
            var theoKhoa = hocViens.ToLookup(x => x.MaKhoaHoc, StringComparer.OrdinalIgnoreCase);
            foreach (var khoa in khoaHocs)
            {
                khoa.HocViens = theoKhoa[khoa.MaKhoaHoc].ToList();
                for (var i = 0; i < khoa.HocViens.Count; i++) khoa.HocViens[i].Stt = i + 1;
                khoa.SoHocVien = khoa.HocViens.Count;
            }
            return khoaHocs;
        }

        public async Task<List<HocVienChuaHoanThanhTotNghiepResponse>> GetChuaHoanThanhTotNghiepAsync(string maKhoaHoc, string hangGplx)
        {
            hangGplx = string.IsNullOrWhiteSpace(hangGplx) ? null : hangGplx.Trim();
            var result = await QueryHocVienChuaHoanThanhTotNghiep(new List<string> { maKhoaHoc }, hangGplx).ToListAsync();
            for (var i = 0; i < result.Count; i++)
                result[i].Stt = i + 1;
            return result;
        }

        private IQueryable<HocVienChuaHoanThanhTotNghiepResponse> QueryHocVienChuaHoanThanhTotNghiep(List<string> maKhoaHocs, string hangGplx)
        {
            return from hs in _context.NguoiLxHoSos.AsNoTracking()
                          join nl in _context.NguoiLxes.AsNoTracking() on hs.MaDk equals nl.MaDk
                          join kh in _context.KhoaHocs.AsNoTracking() on hs.MaKhoaHoc equals kh.MaKh into courses
                          from kh in courses.DefaultIfEmpty()
                          join dv in _context.DmDvhcs.AsNoTracking()
                              on new { MaDvhc = nl.NoiCtMaDvhc, MaDvql = nl.NoiCtMaDvql }
                              equals new { dv.MaDvhc, dv.MaDvql } into locations
                          from dv in locations.DefaultIfEmpty()
                          where hs.TrangThai == true && maKhoaHocs.Contains(hs.MaKhoaHoc)
                              && (hangGplx == null || hs.HangGplx == hangGplx)
                              && (hs.DiemKqlyThuyet == null || hs.DiemKqmoPhong == null
                                  || hs.DiemKqhinh == null || hs.DiemKqtienLui == null || hs.DiemKqthucHanh == null)
                          orderby nl.TenNlx, nl.HoDemNlx, hs.MaDk
                          select new HocVienChuaHoanThanhTotNghiepResponse
                          {
                              MaDk = hs.MaDk, HoVaTen = nl.HoVaTen, NgaySinh = nl.NgaySinh,
                              HoDem = nl.HoDemNlx, Ten = nl.TenNlx, SoCccd = nl.SoCmt,
                              DiaChiCuTru = nl.NoiCt, NoiCuTru = dv == null ? null : dv.TenDayDu,
                              GhiChu = hs.GhiChu,
                              MaKhoaHoc = hs.MaKhoaHoc, TenKhoaHoc = kh == null ? null : kh.TenKh,
                              HangDaoTao = hs.HangDaoTao, HangGplx = hs.HangGplx
                          };
        }

        private readonly GplxCsdtContext _context;
        private readonly ITokenGenerator _tokenGenerator;
        private readonly IAuthenInfo _authenInfo;
        private readonly IImageGplxService _imageService;
        private static readonly log4net.ILog log
            = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        public NguoiLxesBusinesses(
    GplxCsdtContext context,
    IImageGplxService imageService)
        {
            _context = context;
            _imageService = imageService;
        }
        public async Task<string> CreateAsync(NguoiLxCreateRequest rq)
        {
            var file = rq.File;
            var now = DateTime.Now;
            //var logged = _authenInfo.Get();
            //var actor = await _Tkcontext.UserTkns.FindAsync(logged.UserName);

            //if (!actor.QuyenAdmin && !actor.QuyenNhapLieu)
            //    throw new BadRequestException("Bạn không có quyền thực hiện tính năng này.");

            if (await ExistsSoCmtInKhoaHocAsync(rq.MaCsdt, rq.MaKhoaHoc, rq.SoCmt))
                throw new BadRequestException("Số CMT này đã tồn tại trong khóa học này.");

            var maDonVi = await _context.QthtThamSoHts
            .Where(x => x.TenTs == "MA_CSDT")
            .Select(x => x.GiaTriTs)
            .FirstOrDefaultAsync();

            var maDonViSoGTVT = await _context.QthtThamSoHts
            .Where(x => x.TenTs == "MA_SO_GTVT")
            .Select(x => x.GiaTriTs)
            .FirstOrDefaultAsync();

            string maDk;
            int retry = 0;

            while (true)
            {
                retry++;
                if (retry > 5)
                    throw new BadRequestException("Không thể sinh MaDK duy nhất, vui lòng thử lại.");

                maDk = $"{rq.MaCsdt}-{DateTime.Now:yyyyMMdd-HHmmss}";

                if (await _context.NguoiLxes.AnyAsync(x => x.MaDk == maDk))
                {
                    await Task.Delay(1100);
                    continue;
                }

                var nguoi = new NguoiLx();
                rq.Patch(nguoi);
                nguoi.MaDk = maDk;
                nguoi.DonViNhanHso = rq.MaCsdt;
                nguoi.HoVaTen = $"{nguoi.HoDemNlx} {nguoi.TenNlx}";
                nguoi.HoVaTenIn = nguoi.HoVaTen;
                nguoi.NoiCt = "";
                nguoi.NoiTt = "";
                // NoiCtMaDvhc lấy từ body qua rq.Patch(nguoi)
                nguoi.NoiCtMaDvql = maDonViSoGTVT;
                var lastSoHoSo = await _context.NguoiLxHoSos
                    .Where(x => x.MaCsdt == rq.MaCsdt && x.MaKhoaHoc == rq.MaKhoaHoc)
                    .OrderByDescending(x => x.SoHoSo)
                    .Select(x => x.SoHoSo)
                    .FirstOrDefaultAsync();

                int nextSoHoSoNumber = 1;
                if (!string.IsNullOrEmpty(lastSoHoSo) && int.TryParse(lastSoHoSo, out var parsed))
                    nextSoHoSoNumber = parsed + 1;

                var soHoSo = nextSoHoSoNumber.ToString("D3");

                var maLoaiHs = await GetMaLoaiHsByKhoaHocAsync(rq.MaKhoaHoc);

                var maHeThongCap = nguoi.MaQuocTich != "VNM" ? "CM_EN" : "CM_VN";

                var hoSo = new NguoiLxHoSo
                {
                    MaCsdt = rq.MaCsdt,
                    MaSoGtvt = maDonViSoGTVT,
                    MaDvnhanHso = rq.MaCsdt,
                    NgayNhanHso = now,
                    MaLoaiHs = maLoaiHs,
                    TtXuLy = "01",
                    ChonInGplx = 2,
                    GiayCnsk = true,
                    TransferFlag = 0,
                    //HosoDvcc4 = 0,
                    TrangThai = true,
                    MaHtcap = maHeThongCap,
                    NgayTao = now,
                    NgaySua = now
                };

                rq.Patch(hoSo);
                hoSo.MaDk = maDk;
                hoSo.SoHoSo = soHoSo;

                if (rq.GiayTos != null)
                {
                    var giayTos = JsonSerializer.Deserialize<List<NguoiLxhsCreateRequest>>(rq.GiayTos);

                    foreach (var gt in giayTos)
                    {
                        var existed = await _context.NguoiLxhsGiayTos
                            .FirstOrDefaultAsync(x => x.MaDk == maDk && x.MaGt == gt.MaGt);
                        
                        if (existed == null)
                        {
                            var item = new NguoiLxhsGiayTo
                            {
                                MaGt = gt.MaGt,
                                MaDk = maDk,
                                SoHoSo = soHoSo,
                                TenGt = gt.TenGt,
                                TrangThai = true
                            };

                            _context.NguoiLxhsGiayTos.Add(item);
                        }
                        else
                        {
                            existed.TenGt = gt.TenGt;
                            existed.SoHoSo = soHoSo;
                            existed.TrangThai = true;
                        }
                    }
                }

                _context.NguoiLxes.Add(nguoi);
                _context.NguoiLxHoSos.Add(hoSo);

                try
                {
                    await _context.SaveChangesAsync();

                    // ===== XỬ LÝ ẢNH QUA SERVICE =====
                    if (file != null && file.Length > 0)
                    {
                        hoSo.DuongDanAnh = await _imageService
                            .SaveAsync(file, nguoi.MaDk, nguoi.SoCmt);

                        await _context.SaveChangesAsync();
                    }
                }
                catch (DbUpdateException ex) when (IsDuplicateKey(ex))
                {
                    _context.ChangeTracker.Clear();
                    await Task.Delay(1100);
                    continue;
                }

                return nguoi.MaDk;
            }
        }

        private static bool IsDuplicateKey(DbUpdateException ex)
        {
            var msg = ex.GetBaseException().Message;
            return msg.Contains("PRIMARY KEY", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("UNIQUE KEY", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("duplicate", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<int> GetMaLoaiHsByKhoaHocAsync(string maKhoaHoc)
        {
            if (string.IsNullOrWhiteSpace(maKhoaHoc))
                throw new BadRequestException("Mã khóa học không được để trống.");

            var khoaHoc = await _context.KhoaHocs
                .AsNoTracking()
                .Where(x => x.MaKh == maKhoaHoc)
                .Select(x => new
                {
                    x.HangDt,
                    x.HangGplx
                })
                .FirstOrDefaultAsync();

            if (khoaHoc == null)
                throw new BadRequestException($"Không tìm thấy khóa học {maKhoaHoc}.");

            // Logic dùng chung cho ô tô và mô tô theo dữ liệu khóa học:
            // HangDT có dấu '-' => loại 3; còn lại HangGPLX có 'A' => loại 1; còn lại => loại 2.
            if (!string.IsNullOrWhiteSpace(khoaHoc.HangDt) && khoaHoc.HangDt.Contains("-"))
                return 3;

            if (!string.IsNullOrWhiteSpace(khoaHoc.HangGplx)
                && khoaHoc.HangGplx.Contains("A", StringComparison.OrdinalIgnoreCase))
                return 1;

            return 2;
        }

        public async Task<bool> UpdateAsync(NguoiLxResponse rq)
        {
            var file = rq.File;
            var now = DateTime.Now;

            //var logged = _authenInfo.Get();
            //var actor = await _Tkcontext.UserTkns.FindAsync(logged.UserName);

            //if (!actor.QuyenAdmin && !actor.QuyenNhapLieu)
            //    throw new BadRequestException("Bạn không có quyền thực hiện tính năng này.");

            if (string.IsNullOrWhiteSpace(rq.MaDk))
                throw new Exception("MaDk không được để trống khi cập nhật");

            var maDk = rq.MaDk;

            var nguoi = await _context.NguoiLxes
                .FirstOrDefaultAsync(x => x.MaDk == maDk);

            if (nguoi == null)
                throw new Exception($"Không tìm thấy người lái với MaDK = {maDk}");

            var hoSo = await _context.NguoiLxHoSos
                .FirstOrDefaultAsync(x => x.MaDk == maDk);

            if (hoSo == null)
                throw new Exception($"Không tìm thấy hồ sơ với MaDK = {maDk}");

            var blockStatuses = new[] { "05", "11", "12", "13" };

            if (!string.IsNullOrEmpty(hoSo.TtXuLy)
                && blockStatuses.Contains(hoSo.TtXuLy))
            {
                throw new Exception(
                    $"Không được phép chỉnh sửa hồ sơ khi TT_XuLy = {hoSo.TtXuLy}");
            }

            var maQuocTichHienTai = nguoi.MaQuocTich;

            // ===== PATCH =====
            rq.Patch(nguoi);
            rq.Patch(hoSo);

            nguoi.TrangThai = nguoi.TrangThai ?? true;
            nguoi.NgaySua = now;

            // Nếu body update không truyền quốc tịch thì giữ giá trị đang có;
            // chỉ dùng VNM khi cả body và dữ liệu hiện tại đều rỗng.
            nguoi.MaQuocTich = string.IsNullOrWhiteSpace(rq.MaQuocTich)
                ? (string.IsNullOrWhiteSpace(maQuocTichHienTai) ? "VNM" : maQuocTichHienTai)
                : rq.MaQuocTich;

            // Đồng bộ lại họ tên đầy đủ sau khi HoDemNLX/TenNLX được cập nhật.
            nguoi.HoVaTen = $"{nguoi.HoDemNlx} {nguoi.TenNlx}".Trim();
            nguoi.HoVaTenIn = nguoi.HoVaTen;

            // ===== MA LOAI HS =====
            hoSo.MaLoaiHs = await GetMaLoaiHsByKhoaHocAsync(hoSo.MaKhoaHoc);
            hoSo.NgaySua = now;

            // Create đã không cho trùng CMT trong cùng CSDT + khóa học;
            // Update cũng giữ đúng cùng một quy tắc, nhưng loại trừ chính hồ sơ đang sửa.
            if (!string.IsNullOrWhiteSpace(nguoi.SoCmt)
                && !string.IsNullOrWhiteSpace(hoSo.MaCsdt)
                && !string.IsNullOrWhiteSpace(hoSo.MaKhoaHoc))
            {
                var existsSoCmt = await (
                    from h in _context.NguoiLxHoSos
                    join n in _context.NguoiLxes on h.MaDk equals n.MaDk
                    where h.MaDk != maDk
                          && h.MaCsdt == hoSo.MaCsdt
                          && h.MaKhoaHoc == hoSo.MaKhoaHoc
                          && n.SoCmt == nguoi.SoCmt
                    select n
                ).AnyAsync();

                if (existsSoCmt)
                    throw new BadRequestException("Số CMT này đã tồn tại trong khóa học này.");
            }

            var soHoSo = hoSo.SoHoSo;

            // ===== CAP NHAT GIAY TO =====
            // null: body không cập nhật giấy tờ -> giữ nguyên dữ liệu cũ.
            // []: body chủ động gửi danh sách rỗng -> xóa toàn bộ giấy tờ hiện tại.
            // có dữ liệu: thay danh sách cũ bằng danh sách mới.
            if (rq.GiayTos != null)
            {
                var oldGiayTos = await _context.NguoiLxhsGiayTos
                    .Where(x => x.MaDk == maDk && x.SoHoSo == soHoSo)
                    .ToListAsync();

                _context.NguoiLxhsGiayTos.RemoveRange(oldGiayTos);

                foreach (var gt in rq.GiayTos)
                {
                    _context.NguoiLxhsGiayTos.Add(new NguoiLxhsGiayTo
                    {
                        MaGt = gt.MaGt,
                        MaDk = maDk,
                        SoHoSo = soHoSo,
                        TenGt = gt.TenGt,
                        TrangThai = true
                    });
                }
            }

            if (file != null && file.Length > 0)
            {
                hoSo.DuongDanAnh = await _imageService
                    .SaveAsync(file, nguoi.MaDk, nguoi.SoCmt);

                if (string.IsNullOrEmpty(hoSo.TtXuLy)
                    || hoSo.TtXuLy == "01")
                {
                    hoSo.TtXuLy = "03";
                }
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                var errorMessage = ex.Message;
                var innerMessage = ex.InnerException?.Message;

                Console.WriteLine("=== UPDATE ERROR ===");
                Console.WriteLine(errorMessage);

                if (ex.InnerException != null)
                {
                    Console.WriteLine("=== INNER ERROR ===");
                    Console.WriteLine(innerMessage);
                }

                throw new BadRequestException(
                    $"Lỗi cập nhật: {errorMessage} - {innerMessage}"
                );
            }

            return true;
        }

        public async Task<bool> ExistsSoCmtInKhoaHocAsync(string maCSDT, string maKhoaHoc, string soCmt)
        {
            return await (
                from h in _context.NguoiLxHoSos
                join n in _context.NguoiLxes
                    on h.MaDk equals n.MaDk
                where h.MaCsdt == maCSDT
                      && h.MaKhoaHoc == maKhoaHoc
                      && n.SoCmt == soCmt
                select n
            ).AnyAsync();
        }

        public async Task<NguoiLxResponse> GetThongTinNguoiLx(string maDk)
        {
            var nguoiLxHoSo = await _context.NguoiLxHoSos.FindAsync(maDk);
            var nguoiLx = await _context.NguoiLxes.FindAsync(maDk);
            var nguoiLxGiayTo = await _context.NguoiLxhsGiayTos.Where(x => x.MaDk == maDk).ToListAsync();
            var path = nguoiLxHoSo.DuongDanAnh;

            var nguoiLxRes = new NguoiLxResponse();
            nguoiLxHoSo.Patch(nguoiLxRes);

            nguoiLxRes.ImageUrl = string.IsNullOrEmpty(path)
                            ? null
                            : $"{Constants.ApiPublicImage}?path={Uri.EscapeDataString(path)}";
            nguoiLx.Patch(nguoiLxRes);
            var giayTo = new List<NguoiLxhsCreateRequest>();
            nguoiLxGiayTo.Patch(giayTo);
            nguoiLxRes.GiayTos = giayTo;
            return nguoiLxRes;
        }

        public async Task<List<NguoiLxCoBanResponse>> GetThongTinCoBanByKhoaHocAsync(string maKhoaHoc)
        {
            var raw = await (
                from h in _context.NguoiLxHoSos
                join n in _context.NguoiLxes on h.MaDk equals n.MaDk
                join dvNoiTT in _context.DmDvhcs
                    on n.NoiTtMaDvhc equals dvNoiTT.MaDvhc into dvNoiTTJoin
                from dvNoiTT in dvNoiTTJoin.DefaultIfEmpty()
                join dvNoiCT in _context.DmDvhcs
                    on n.NoiCtMaDvhc equals dvNoiCT.MaDvhc into dvNoiCTJoin
                from dvNoiCT in dvNoiCTJoin.DefaultIfEmpty()
                where h.MaKhoaHoc == maKhoaHoc
                      && h.TransferFlag != 1
                select new
                {
                    h.MaDk,
                    h.MaKhoaHoc,
                    h.MaCsdt,
                    n.HoVaTen,
                    n.HoDemNlx,
                    n.TenNlx,
                    n.MaQuocTich,
                    n.SoCmt,
                    n.NgaySinh,
                    n.GioiTinh,
                    NoiThuongTru = dvNoiTT != null ? dvNoiTT.TenDayDu : "",
                    NoiCuTru = dvNoiCT != null ? dvNoiCT.TenDayDu : "",
                    h.NgayNhanHso,
                    h.DuongDanAnh
                })
                .ToListAsync();   // ❗ chạy SQL tới đây thôi

            var result = raw
                .GroupBy(x => new
                {
                    x.MaDk,
                    x.MaKhoaHoc,
                    x.MaCsdt,
                    x.HoVaTen,
                    x.SoCmt,
                    x.NgaySinh,
                    x.GioiTinh
                })
                .Select(g =>
                {
                    var path = g.Select(x => x.DuongDanAnh).FirstOrDefault();

                    return new NguoiLxCoBanResponse
                    {
                        MaDk = g.Key.MaDk,
                        MaKhoaHoc = g.Key.MaKhoaHoc,
                        MaCsdt = g.Key.MaCsdt,
                        HoVaTen = g.Key.HoVaTen,
                        SoCmt = g.Key.SoCmt,
                        NgaySinh = g.Key.NgaySinh,
                        GioiTinh = g.Key.GioiTinh,
                        NoiThuongTru = g.Select(x => x.NoiThuongTru).FirstOrDefault(),
                        NoiCuTru = g.Select(x => x.NoiCuTru).FirstOrDefault(),
                        NgayNhanHso = g.Select(x => x.NgayNhanHso).Min(),
                        ImageUrl = string.IsNullOrEmpty(path)
                            ? null
                            : $"{Constants.ApiPublicImage}?path={Uri.EscapeDataString(path)}"
                    };
                })
                .ToList();

            return result;
        }


        public async Task<List<string>> GetMaShatHach()
        {
            var result = await _context.NguoiLxHoSos
                    .Where(x => !string.IsNullOrEmpty(x.MaKySh))
                    .GroupBy(x => x.MaKySh)
                    // chỉ giữ những MaKySh mà KHÔNG có bất kỳ dòng nào KetQuaSh != null
                    .Where(g => !g.Any(r => r.KetQuaSh != null))   // KetQuaSh: đổi theo đúng tên property
                    .Select(g => g.Key)
                    .ToListAsync();

            return result;
        }

        public async Task<List<NguoiLxThiResponse>> GetDanhSachSatHach(string MaSatHach)
        {
            // 1. Chuẩn hóa DM_DVHC: mỗi MaDvhc chỉ còn 1 dòng
            var dvhcChuan =
                from dv in _context.DmDvhcs.AsNoTracking()
                group dv by dv.MaDvhc into g
                select new
                {
                    MaDvhc = g.Key,
                    TenDayDu = g.Min(x => x.TenDayDu)  // hoặc Max, hoặc Min theo Id... tùy bạn
                };

            // 2. Lọc trước trên bảng hồ sơ
            var coTheThiHoSos =
                from h in _context.NguoiLxHoSos.AsNoTracking()
                where h.MaKySh == MaSatHach
                select new
                {
                    h.MaDk,
                    h.MaKhoaHoc,
                    h.MaCsdt,
                    h.NgayNhanHso
                };

            // 3. Join với các bảng khác + DM_DVHC chuẩn
            var query =
                from h in coTheThiHoSos
                join n in _context.NguoiLxes.AsNoTracking()
                    on h.MaDk equals n.MaDk
                join kh in _context.KhoaHocs.AsNoTracking()
                    on h.MaKhoaHoc equals kh.MaKh
                // nơi thường trú
                join dvNoiTT in dvhcChuan
                    on n.NoiTtMaDvhc equals dvNoiTT.MaDvhc into dvNoiTTJoin
                from dvNoiTT in dvNoiTTJoin.DefaultIfEmpty()
                    // nơi cư trú
                join dvNoiCT in dvhcChuan
                    on n.NoiCtMaDvhc equals dvNoiCT.MaDvhc into dvNoiCTJoin
                from dvNoiCT in dvNoiCTJoin.DefaultIfEmpty()
                select new NguoiLxThiResponse
                {
                    MaDk = h.MaDk,
                    MaKhoaHoc = h.MaKhoaHoc,
                    MaCsdt = h.MaCsdt,
                    HoVaTen = n.HoVaTen,
                    SoCmt = n.SoCmt,
                    NgaySinh = n.NgaySinh,
                    GioiTinh = n.GioiTinh,
                    NoiThuongTru = dvNoiTT != null ? dvNoiTT.TenDayDu : "",
                    NoiCuTru = dvNoiCT != null ? dvNoiCT.TenDayDu : "",
                    NgayNhanHso = h.NgayNhanHso,
                    TenKh = kh.TenKh
                };

            // 4. Không cần GroupBy nữa, vì mỗi MaDvhc đã chỉ còn 1 bản ghi
            var result = await query.ToListAsync();

            return result;
        }



        public async Task UpdateHinhThe(IFormFile file, string maDk)
        {
            var hoSo = await _context.NguoiLxHoSos
                .FirstOrDefaultAsync(x => x.MaDk == maDk);

            if (hoSo == null)
                throw new BadRequestException("Không tìm thấy thông tin người học lái xe.");

            if (file == null || file.Length == 0)
                throw new BadRequestException("File ảnh không hợp lệ.");

            var blockStatuses = new[] { "05", "11", "12", "13" };
            if (!string.IsNullOrEmpty(hoSo.TtXuLy)
                && blockStatuses.Contains(hoSo.TtXuLy))
            {
                throw new BadRequestException(
                    $"Không được phép chỉnh sửa hình thẻ khi TT_XuLy = {hoSo.TtXuLy}");
            }

            hoSo.DuongDanAnh = await _imageService
                .SaveAsync(file, maDk, maDk);

            // Đồng nhất với UpdateAsync: chỉ chuyển hồ sơ mới/01 sang 03,
            // không ép các trạng thái hợp lệ khác quay về 03.
            if (string.IsNullOrEmpty(hoSo.TtXuLy) || hoSo.TtXuLy == "01")
                hoSo.TtXuLy = "03";

            await _context.SaveChangesAsync();
        }

        public async Task UpdateMaBcByMaDksAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                throw new BadRequestException("Vui lòng chọn file XML.");

            var ext = Path.GetExtension(file.FileName);
            if (!string.Equals(ext, ".xml", StringComparison.OrdinalIgnoreCase))
                throw new BadRequestException("Chỉ cho phép upload file .xml.");

            DanhSachBc1 group;
            await using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms);
                ms.Position = 0;

                try
                {
                    group = Utils.DeserializeBaoCao1(ms);
                }
                catch (InvalidOperationException ex)
                {
                    throw new BadRequestException($"XML không đúng schema / không đọc được. Chi tiết: {ex.Message}");
                }
                catch (XmlException ex)
                {
                    throw new BadRequestException($"XML bị lỗi cú pháp. Chi tiết: {ex.Message}");
                }
            }

            if (string.IsNullOrWhiteSpace(group.MaBci))
                throw new BadRequestException("MA_BCI không tồn tại trong XML.");

            if (group.MaDks == null || group.MaDks.Count == 0)
                throw new BadRequestException("Không có MA_DK nào trong XML.");

            if (group == null) throw new ArgumentNullException(nameof(group));
            if (string.IsNullOrWhiteSpace(group.MaBci)) throw new BadRequestException("MaBci is required.");
            if (group.MaDks == null || group.MaDks.Count == 0) throw new BadRequestException("Không có học viên nào trong xml.");

            // Chuẩn hoá + loại trùng + bỏ rỗng
            var maDks = group.MaDks
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (maDks.Count == 0)
                throw new BadRequestException("Danh sách MaDks rỗng sau khi chuẩn hoá.");

            // ========== 1) VALIDATE TRƯỚC (gặp lỗi -> throw) ==========
            // để tránh query IN quá dài, chia chunk
            const int chunkSize = 500;
            var existed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < maDks.Count; i += chunkSize)
            {
                var chunk = maDks.Skip(i).Take(chunkSize).ToList();

                var found = await _context.NguoiLxHoSos
                    .Where(x => chunk.Contains(x.MaDk))
                    .Select(x => x.MaDk)
                    .ToListAsync();

                foreach (var f in found) existed.Add(f);
            }

            var notFound = maDks.Where(x => !existed.Contains(x)).ToList();
            if (notFound.Count > 0)
            {
                // tránh trả message quá dài
                var preview = string.Join(", ", notFound.Take(50));
                var suffix = notFound.Count > 50 ? $" ... (+{notFound.Count - 50} mã khác)" : "";
                throw new BadRequestException($"Có {notFound.Count} mã MA_DK không tồn tại: {preview}{suffix}");
            }

            // ========== 2) UPDATE BULK (nhanh) ==========
            // EF Core 7+:
            for (int i = 0; i < maDks.Count; i += chunkSize)
            {
                var chunk = maDks.Skip(i).Take(chunkSize).ToList();

                await _context.NguoiLxHoSos
                    .Where(x => chunk.Contains(x.MaDk))
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.MaBc1, group.MaBci)
                    );
            }
        }

    }
}
