using Microsoft.EntityFrameworkCore;
using QuanLyQuanCaPhe.Data;

namespace QuanLyQuanCaPhe.Services
{
    public class HoaDonService
    {
        private readonly QLCPDbContext _context;

        public HoaDonService()
        {
            _context = new QLCPDbContext();
        }

        // Lấy danh sách hóa đơn
        public List<HoaDon.DanhSachHoaDon> GetDanhSachHoaDon()
        {
            return _context.HoaDon
                .Select(h => new HoaDon.DanhSachHoaDon
                {
                    MaHD = h.MaHD,
                    NgayLap = h.NgayLap,
                    TenKH = h.KhachHang != null ? h.KhachHang.TenKH : "Khách lẻ",
                    TenNV = h.NhanVien.HoTen,
                    TenBan = h.Ban.TenBan,
                    TongTien = h.TongTien,
                    TrangThai = h.TrangThai
                })
                .ToList();
        }

        // Xóa hóa đơn
        public bool DeleteHoaDon(string maHD, out string message)
        {
            using var transaction = _context.Database.BeginTransaction();

            try
            {
                var hoaDon = _context.HoaDon
                    .Include(h => h.ChiTietHoaDon)
                    .FirstOrDefault(h => h.MaHD == maHD);

                if (hoaDon == null)
                {
                    message = "Không tìm thấy hóa đơn";
                    return false;
                }

                // Xóa inventory liên quan 
                var movements = _context.InventoryMovements
                    .Where(m => m.RefMaHD == maHD)
                    .ToList();

                _context.InventoryMovements.RemoveRange(movements);

                _context.HoaDon.Remove(hoaDon);

                _context.SaveChanges();
                transaction.Commit();

                message = "Xóa thành công";
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                var innerMsg = ex.InnerException?.InnerException?.Message 
                    ?? ex.InnerException?.Message 
                    ?? ex.Message;
                message = "Lỗi xóa hóa đơn: " + innerMsg;
                return false;
            }
        }

        /// <summary>
        /// Hủy hóa đơn thông minh: Xóa HD, Chi tiết, IM và Reset bàn về Trống
        /// </summary>
        public bool HuyHoaDon(string maHD, int idBan, out string message)
        {
            using var transaction = _context.Database.BeginTransaction();

            try
            {
                var hoaDon = _context.HoaDon
                    .Include(h => h.ChiTietHoaDon)
                    .FirstOrDefault(h => h.MaHD == maHD);

                if (hoaDon == null)
                {
                    message = "Không tìm thấy hóa đơn cần hủy";
                    return false;
                }

                // 1. Xóa inventory liên quan 
                var movements = _context.InventoryMovements
                    .Where(m => m.RefMaHD == maHD)
                    .ToList();
                _context.InventoryMovements.RemoveRange(movements);

                // 2. Xóa hóa đơn (CTHD sẽ tự động bị xóa nếu cấu hình Cascade hoặc manual)
                _context.HoaDon.Remove(hoaDon);

                // 3. Reset bàn về Trống
                var ban = _context.Ban.Find(idBan);
                if (ban != null)
                {
                    ban.TrangThai = "Trống";
                }

                _context.SaveChanges();
                transaction.Commit();

                message = "Hủy hóa đơn và giải phóng bàn thành công";
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                var innerMsg = ex.InnerException?.InnerException?.Message 
                    ?? ex.InnerException?.Message 
                    ?? ex.Message;
                message = "Lỗi khi hủy hóa đơn: " + innerMsg;
                return false;
            }
        }



        /// <summary>
        /// Sinh mã hóa đơn unique, tối đa 8 ký tự: HD + HHmmss
        /// Nếu trùng → thử lại với random suffix
        /// </summary>
        private string GenerateMaHD()
        {
            string maHD = "HD" + DateTime.Now.ToString("HHmmss"); // 8 ký tự
            
            // Nếu trùng (hiếm khi xảy ra), thêm suffix
            if (_context.HoaDon.Any(h => h.MaHD == maHD))
            {
                var rnd = new Random();
                maHD = "HD" + DateTime.Now.ToString("HHmm") + rnd.Next(10, 99).ToString(); // vẫn 8 ký tự
            }
            
            return maHD;
        }

        public bool CreateHoaDonTam(
        int idBan,
        string maNV,
        string maKH,
        List<ChiTietHoaDon> cart,
        decimal giamGia,
        out string maHD,
        out string message)
        {
            using var transaction = _context.Database.BeginTransaction();

            try
            {
                if (cart == null || cart.Count == 0)
                {
                    message = "Giỏ hàng rỗng";
                    maHD = null;
                    return false;
                }

                maHD = GenerateMaHD();

                decimal tongTien = cart.Sum(x => x.ThanhTien ?? 0);

                var hoaDon = new HoaDon
                {
                    MaHD = maHD,
                    NgayLap = DateTime.Now,
                    MaNV = maNV,
                    MaKH = string.IsNullOrEmpty(maKH) ? null : maKH,
                    TongTien = tongTien,
                    GiamGia = giamGia,
                    idBan = idBan,
                    TrangThai = "Đang phục vụ"
                };

                _context.HoaDon.Add(hoaDon);

                // Insert chi tiết
                foreach (var it in cart)
                {
                    _context.ChiTietHoaDon.Add(new ChiTietHoaDon
                    {
                        MaHD = maHD,
                        MaSP = it.MaSP,
                        SoLuong = it.SoLuong,
                        DonGia = it.DonGia,
                        ThanhTien = it.SoLuong * it.DonGia
                    });
                }

                // Update bàn
                var ban = _context.Ban.Find(idBan);
                if (ban != null)
                {
                    ban.TrangThai = "Có người";
                }

                _context.SaveChanges();
                transaction.Commit();

                message = "Lưu hóa đơn thành công";
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                // Đào sâu vào InnerException để lấy lỗi gốc từ SQL Server
                var innerMsg = ex.InnerException?.InnerException?.Message 
                    ?? ex.InnerException?.Message 
                    ?? ex.Message;
                message = $"Lỗi CreateHoaDonTam:\n{innerMsg}";
                maHD = null;
                return false;
            }
        }

        public bool ThanhToanHoaDon(int idBan, List<ChiTietHoaDon> cart, decimal giamGia, out string message)
        {
            using var transaction = _context.Database.BeginTransaction();

            try
            {
                var hoaDon = _context.HoaDon
                    .FirstOrDefault(h => h.idBan == idBan && h.TrangThai == "Đang phục vụ");

                if (hoaDon == null)
                {
                    message = "Không tìm thấy hóa đơn";
                    return false;
                }

                // XÓA CHI TIẾT CŨ
                var oldDetails = _context.ChiTietHoaDon
                    .Where(ct => ct.MaHD == hoaDon.MaHD);
                _context.ChiTietHoaDon.RemoveRange(oldDetails);

                // INSERT LẠI TỪ CART
                foreach (var item in cart)
                {
                    _context.ChiTietHoaDon.Add(new ChiTietHoaDon
                    {
                        MaHD = hoaDon.MaHD,
                        MaSP = item.MaSP,
                        SoLuong = item.SoLuong,
                        DonGia = item.DonGia,
                        ThanhTien = item.SoLuong * item.DonGia
                    });
                }

                // TÍNH TIỀN
                decimal tongTien = cart.Sum(x => (x.SoLuong * x.DonGia));

                hoaDon.TongTien = tongTien;
                hoaDon.GiamGia = giamGia;
                hoaDon.TrangThai = "Đã thanh toán";

                // Cộng điểm tích lũy cho khách hàng (mỗi 10.000đ = 1 điểm)
                if (!string.IsNullOrEmpty(hoaDon.MaKH))
                {
                    var kh = _context.KhachHang.Find(hoaDon.MaKH);
                    if (kh != null)
                    {
                        decimal thucTra = Math.Max(0, tongTien - giamGia);
                        int diemCong = (int)(thucTra / 10000m);
                        kh.DiemTichLuy = (kh.DiemTichLuy ?? 0) + diemCong;

                        // Nếu dùng điểm giảm giá → trừ điểm đã dùng
                        if (giamGia > 0)
                        {
                            int diemDaDung = (int)(giamGia / 5000m);
                            kh.DiemTichLuy = Math.Max(0, (kh.DiemTichLuy ?? 0) - diemDaDung);
                        }
                    }
                }

                // ========== TRỪ KHO TỰ ĐỘNG THEO CÔNG THỨC ==========
                // Duyệt từng sản phẩm trong giỏ hàng
                foreach (var item in cart)
                {
                    // Truy xuất công thức pha chế cho sản phẩm này
                    var congThucList = _context.CongThuc
                        .Where(ct => ct.MaSP == item.MaSP)
                        .ToList();

                    // Nếu sản phẩm không có công thức (VD: Bánh mua sẵn) → bỏ qua
                    if (congThucList.Count == 0) continue;

                    foreach (var ct in congThucList)
                    {
                        // Tính lượng nguyên liệu tiêu hao = định lượng công thức × số ly bán
                        decimal tieuHao = ct.SoLuong * item.SoLuong;

                        // Trừ tồn kho
                        var nguyenLieu = _context.NguyenLieu.Find(ct.MaNL);
                        if (nguyenLieu != null)
                        {
                            nguyenLieu.SoLuongTon = (nguyenLieu.SoLuongTon ?? 0) - tieuHao;
                        }

                        // Ghi log xuất kho
                        _context.InventoryMovements.Add(new InventoryMovements
                        {
                            MaNL = ct.MaNL,
                            ChangeQty = -tieuHao,  // Số âm = xuất kho
                            MovementType = "Xuất (Bán hàng)",
                            RefMaHD = hoaDon.MaHD,
                            CreatedAt = DateTime.Now
                        });
                    }
                }

                // Update bàn
                var ban = _context.Ban.Find(idBan);
                if (ban != null)
                {
                    ban.TrangThai = "Trống";
                }

                _context.SaveChanges();
                transaction.Commit();

                message = "Thanh toán thành công";
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                var innerMsg = ex.InnerException?.InnerException?.Message 
                    ?? ex.InnerException?.Message 
                    ?? ex.Message;
                message = $"Lỗi ThanhToan:\n{innerMsg}";
                return false;
            }
        }

        public List<ChiTietHoaDon> GetCartByBan(int idBan)
        {
            var hoaDon = _context.HoaDon
                .FirstOrDefault(h => h.idBan == idBan && h.TrangThai == "Đang phục vụ");

            if (hoaDon == null) return new List<ChiTietHoaDon>();

            return _context.ChiTietHoaDon
                .Where(ct => ct.MaHD == hoaDon.MaHD)
                .ToList();
        }
    }
}