using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ttlaixe.Businesses;
using Ttlaixe.DTO.request;
using Ttlaixe.DTO.response;
using Ttlaixe.Models;

namespace Ttlaixe.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NguoiLxesController : ControllerBase
    {
        private readonly INguoiLxesBusinesses _business;

        public NguoiLxesController(INguoiLxesBusinesses business)
        {
            _business = business;
        }

        [HttpGet("danh-sach-hoc-vien/{maKH}")]
        public async Task<List<NguoiLxCoBanResponse>> GetThongTinCoBanByKhoaHocAsync(string maKH)
        {
            return await _business.GetThongTinCoBanByKhoaHocAsync(maKH);
        }

        /// <summary>Lấy học viên thiếu ít nhất một điểm tốt nghiệp theo khóa.</summary>
        [HttpGet("chua-hoan-thanh-tot-nghiep/{maKH}")]
        public async Task<IActionResult> GetChuaHoanThanhTotNghiep(string maKH, [FromQuery] string hangGplx = null)
        {
            return Ok(await _business.GetChuaHoanThanhTotNghiepAsync(maKH, hangGplx));
        }

        /// <summary>Lấy các khóa còn học viên thiếu ít nhất một điểm tốt nghiệp.</summary>
        [HttpPost("khoa-hoc-chua-hoan-thanh-tot-nghiep")]
        public async Task<IActionResult> GetKhoaHocChuaHoanThanhTotNghiep(
            [FromBody] KhoaHocChuaHoanThanhTotNghiepRequest request)
        {
            if (request == null) return BadRequest("Vui lòng nhập bộ lọc.");
            if (request.TuNgay.HasValue && request.DenNgay.HasValue && request.TuNgay.Value.Date > request.DenNgay.Value.Date)
                return BadRequest("Từ ngày phải nhỏ hơn hoặc bằng đến ngày.");
            if (request.DenNgay?.Date == DateTime.MaxValue.Date || request.NgayThi?.Date >= DateTime.MaxValue.Date.AddDays(-1))
                return BadRequest("Ngày lọc vượt giới hạn hỗ trợ.");
            return Ok(await _business.GetKhoaHocChuaHoanThanhTotNghiepAsync(request.TuNgay, request.DenNgay, request.NgayThi, request.HangGplx));
        }

        [HttpGet("danh-sach-hoc-vien-sat-hach/{MaSatHach}")]
        public async Task<List<NguoiLxThiResponse>> GetThongTinThiSinhCoTheThiAsync(string MaSatHach)
        {
            return await _business.GetDanhSachSatHach(MaSatHach);
        }

        [HttpGet("thong-tin-nguoi-lai-xe/{maDK}")]
        public async Task<NguoiLxResponse> GetThongTinNguoiLx(string maDK)
        {
            return await _business.GetThongTinNguoiLx(maDK);
        }

        [HttpPost]
        [Authorize]
        [Consumes("multipart/form-data")]
        public async Task CreateAsync([FromForm] NguoiLxCreateRequest request)
        {
            await _business.CreateAsync(request);
        }

        [HttpPut]
        [Authorize]
        [Consumes("multipart/form-data")]
        public async Task<bool> UpdateAsync([FromForm] NguoiLxResponse request)
        {
            return await _business.UpdateAsync(request);
        }

        [HttpPost("upload-hinh-the/{maDk}")]
        [Authorize]
        public async Task Upload(IFormFile file, string maDk)
        {
            await _business.UpdateHinhThe(file, maDk);
        }

        // POST: /api/BaoCao1/upload-xml
        // form-data: file = (xml)
        [Authorize]
        [HttpPost("upload-xml")]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task UploadXmlAsync(IFormFile file)
        {
            await _business.UpdateMaBcByMaDksAsync(file);
        }     
    }
}
