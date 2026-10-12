using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Spectra.Models;
using Spectra.Models.Authorize;

namespace Spectra.Controllers
{
    [EnableCors("AddCors")]
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SeriStockController : ControllerBase
    {
        private readonly AppDBContext _context;
        public SeriStockController(AppDBContext context) { _context = context; }

        // Nhập 1 dải seri vào kho
        [HttpPost("ImportRange")]
        [BinaryAuthorize("SeriProduct", ActionType.Them)]
        public async Task<IActionResult> ImportRange([FromBody] SeriStockImportDto dto)
        {
            if (dto == null || dto.ProductId <= 0)
                return BadRequest(new { message = "Vui lòng chọn sản phẩm." });

            var m = Regex.Match(dto.Range?.Trim() ?? "", @"^(.+?)(\d{5})~(\d{5})$");
            if (!m.Success)
                return BadRequest(new { message = "Dải seri không đúng định dạng. Ví dụ: VNS2260900001~00024" });

            var prefix = m.Groups[1].Value;
            var from = int.Parse(m.Groups[2].Value);
            var to = int.Parse(m.Groups[3].Value);
            if (to < from || to - from + 1 > 2000)
                return BadRequest(new { message = "Dải không hợp lệ hoặc quá lớn (tối đa 2000)." });

            var serials = Enumerable.Range(from, to - from + 1)
                                    .Select(i => prefix + i.ToString("D5"))
                                    .ToList();

            // Seri đã có trong kho
            var inStock = await _context.SeriStocks
                .AsNoTracking()
                .Where(x => serials.Contains(x.ProductSeri))
                .Select(x => x.ProductSeri)
                .ToListAsync();

            // Seri đã gán cho đại lý
            var inProduct = await _context.SeriProducts
                .AsNoTracking()
                .Where(x => serials.Contains(x.ProductSeri))
                .Select(x => x.ProductSeri)
                .ToListAsync();

            var stockSet = new HashSet<string>(inStock, StringComparer.OrdinalIgnoreCase);
            var productSet = new HashSet<string>(inProduct, StringComparer.OrdinalIgnoreCase);

            var toAdd = serials.Where(s => !stockSet.Contains(s) && !productSet.Contains(s)).ToList();
            var skipped = serials.Where(s => stockSet.Contains(s) || productSet.Contains(s)).ToList();

            if (!toAdd.Any())
                return BadRequest(new
                {
                    message = "Tất cả seri trong dải đều đã tồn tại, không có seri nào được thêm.",
                    skipped = skipped.Count,
                    skippedSerials = skipped.Take(50)
                });

            var now = DateTime.Now;
            var items = toAdd.Select(s => new SeriStock
            {
                ProductSeri = s,
                ProductId = dto.ProductId,
                ImportDate = dto.ImportDate,
                BatchNote = dto.BatchNote,
                CreatedDate = now
            });

            try
            {
                await _context.SeriStocks.AddRangeAsync(items);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Có người khác vừa nhập trùng seri giữa lúc kiểm tra và lúc lưu (unique index chặn)
                return Conflict(new { message = "Có seri vừa được nhập bởi người khác. Vui lòng thử lại." });
            }

            return Ok(new
            {
                message = skipped.Any()
                    ? $"Đã thêm {toAdd.Count} seri, bỏ qua {skipped.Count} seri trùng."
                    : $"Đã thêm {toAdd.Count} seri vào kho.",
                total = toAdd.Count,
                skipped = skipped.Count,
                skippedInStock = skipped.Count(s => stockSet.Contains(s)),
                skippedInProduct = skipped.Count(s => !stockSet.Contains(s) && productSet.Contains(s)),
                skippedSerials = skipped.Take(50)
            });
        }

        // Seri còn trống (chưa gán cho đại lý) của 1 sản phẩm
        [HttpGet("Available")]
        [BinaryAuthorize("SeriProduct", ActionType.Them)]
        public async Task<IActionResult> Available([FromQuery] int productId)
        {
            var used = _context.SeriProducts.Select(x => x.ProductSeri);

            var list = await _context.SeriStocks
                .AsNoTracking()
                .Where(x => x.ProductId == productId && !used.Contains(x.ProductSeri))
                .OrderBy(x => x.ProductSeri)
                .Select(x => new { x.ProductSeri, x.ImportDate, x.BatchNote })
                .ToListAsync();

            return Ok(list);
        }

        // Danh sách kho (để quản lý)
        [HttpGet]
        [BinaryAuthorize("SeriProduct", ActionType.Xem)]
        public async Task<IActionResult> GetAll([FromQuery] int? productId)
        {
            var q = _context.SeriStocks.AsNoTracking().Include(x => x.Product).AsQueryable();
            if (productId > 0) q = q.Where(x => x.ProductId == productId);

            return Ok(await q.OrderByDescending(x => x.Id)
                .Select(x => new {
                    x.Id,
                    x.ProductSeri,
                    x.ProductId,
                    ProductName = x.Product.Name,
                    x.ImportDate,
                    x.BatchNote
                }).ToListAsync());
        }

        // Xóa 1 dòng kho (chỉ khi chưa gán đại lý)
        [HttpDelete("{id}")]
        [BinaryAuthorize("SeriProduct", ActionType.Xoa)]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.SeriStocks.FindAsync(id);
            if (item == null) return NotFound();

            if (await _context.SeriProducts.AnyAsync(x => x.ProductSeri == item.ProductSeri))
                return BadRequest(new { message = "Seri đã gán cho đại lý, không thể xóa." });

            _context.SeriStocks.Remove(item);
            await _context.SaveChangesAsync();
            return Ok();
        }
    }
}