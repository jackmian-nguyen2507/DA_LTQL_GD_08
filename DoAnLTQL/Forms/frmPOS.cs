using QuanLyQuanCaPhe.Data;
using QuanLyQuanCaPhe.Services;
using Microsoft.EntityFrameworkCore;

namespace QuanLyQuanCaPhe.Forms
{
    public partial class frmPOS : Form
    {
        private QLCPDbContext context = new QLCPDbContext();
        private HoaDonService _hoaDonService = new HoaDonService();

        private List<ChiTietHoaDon> cart = new List<ChiTietHoaDon>();
        private Dictionary<string, Image> _imageCache = new Dictionary<string, Image>();

        private int _idBan;
        private string _tenBan;
        private string _trangThai;
        private string _maHD;
        private string _maNV;

        private int _selectedMaLoai = 0; // 0 = Tất cả

        // Khách hàng đã chọn
        private string _maKH = null;
        private string _tenKH = "Vãn Lai";

        public frmPOS(int idBan, string tenBan, string trangThai, string maNV)
        {
            InitializeComponent();

            _idBan = idBan;
            _tenBan = tenBan;
            _trangThai = trangThai ?? "Trống";
            _maNV = maNV;

            lblTenBan.Text = $"BÀN: {_tenBan}";

            SetupListView();
            LoadCategories();
            LoadMenu();

            if (_trangThai != "Trống")
            {
                LoadCartFromDB();
                btnLuuHoaDon.Text = "THANH TOÁN";
            }
        }

        // ================= DANH MỤC =================
        private void LoadCategories()
        {
            flpCategories.Controls.Clear();

            // Nút "Tất cả"
            Button btnAll = new Button
            {
                Text = "TẤT CẢ",
                Width = 100,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(76, 54, 43),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            btnAll.Click += (s, e) => {
                _selectedMaLoai = 0;
                LoadMenu();
            };
            flpCategories.Controls.Add(btnAll);

            var listLoai = context.LoaiSanPham.ToList();
            foreach (var loai in listLoai)
            {
                Button btn = new Button
                {
                    Text = loai.TenLoai.ToUpper(),
                    Width = 100,
                    Height = 40,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.White,
                    ForeColor = Color.FromArgb(76, 54, 43),
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Tag = loai.MaLoai
                };
                btn.Click += (s, e) => {
                    _selectedMaLoai = (int)btn.Tag;
                    LoadMenu();
                };
                flpCategories.Controls.Add(btn);
            }
        }

        // ================= MENU =================
        private void LoadMenu()
        {
            tlpMenu.Controls.Clear();
            tlpMenu.RowStyles.Clear();
            tlpMenu.RowCount = 0;

            var query = context.SanPham.AsQueryable();
            if (_selectedMaLoai != 0)
            {
                query = query.Where(x => x.MaLoai == _selectedMaLoai);
            }

            var listSP = query.ToList();

            int col = 0, row = 0;

            foreach (var sp in listSP)
            {
                if (col == 0)
                {
                    tlpMenu.RowCount++;
                    tlpMenu.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
                }

                Button btn = new Button();
                btn.Height = 140;
                btn.Width = 180;
                btn.Dock = DockStyle.Fill;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderColor = Color.FromArgb(224, 224, 224);
                btn.BackColor = Color.White;
                btn.Tag = sp;

                // Load ảnh nếu có
                Image img = GetProductImage(sp.ImagePath);
                if (img != null)
                {
                    btn.Image = img;
                    btn.ImageAlign = ContentAlignment.TopCenter;
                    btn.TextImageRelation = TextImageRelation.ImageAboveText;
                    btn.Text = $"{sp.TenSP}\n{sp.DonGia:#,0}đ";
                }
                else
                {
                    btn.Text = $"{sp.TenSP}\n{sp.DonGia:#,0}đ";
                    btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                }

                btn.Click += (s, e) => AddToCart(sp);

                tlpMenu.Controls.Add(btn, col, row);

                col++;
                if (col >= 3)
                {
                    col = 0;
                    row++;
                }
            }
        }

        private Image GetProductImage(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (_imageCache.ContainsKey(path)) return _imageCache[path];

            try
            {
                string fullPath = Path.Combine(Application.StartupPath, "Images", path);
                if (File.Exists(fullPath))
                {
                    using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
                    {
                        Image img = Image.FromStream(stream);
                        // Resize ảnh để vừa nút (ví dụ 100x100)
                        Bitmap bmp = new Bitmap(img, new Size(100, 100));
                        _imageCache[path] = bmp;
                        return bmp;
                    }
                }
            }
            catch { }
            return null;
        }

        // ================= CART =================
        private void SetupListView()
        {
            lstGioHang.View = View.Details;
            lstGioHang.FullRowSelect = true;
            lstGioHang.GridLines = true;

            lstGioHang.Columns.Clear();
            lstGioHang.Columns.Add("Mã SP", 80);
            lstGioHang.Columns.Add("Tên SP", 150);
            lstGioHang.Columns.Add("SL", 50);
            lstGioHang.Columns.Add("Đơn Giá", 100);
            lstGioHang.Columns.Add("Thành Tiền", 120);
        }

        private void RefreshCart()
        {
            lstGioHang.Items.Clear();

            foreach (var it in cart)
            {
                var sp = context.SanPham.Find(it.MaSP);

                ListViewItem lvi = new ListViewItem(it.MaSP);
                lvi.SubItems.Add(sp?.TenSP ?? "");
                lvi.SubItems.Add(it.SoLuong.ToString());
                lvi.SubItems.Add(it.DonGia.ToString("#,0"));
                lvi.SubItems.Add((it.ThanhTien ?? 0).ToString("#,0"));

                lstGioHang.Items.Add(lvi);
            }

            UpdateTotals();
        }

        private void AddToCart(SanPham sp)
        {
            var exist = cart.FirstOrDefault(x => x.MaSP == sp.MaSP);

            if (exist != null)
            {
                exist.SoLuong++;
                exist.ThanhTien = exist.SoLuong * exist.DonGia;
            }
            else
            {
                cart.Add(new ChiTietHoaDon
                {
                    MaSP = sp.MaSP,
                    SoLuong = 1,
                    DonGia = sp.DonGia,
                    ThanhTien = sp.DonGia
                });
            }

            RefreshCart();
        }

        private void LoadCartFromDB()
        {
            // Sử dụng Eager Loading để lấy toàn bộ thông tin Hóa đơn, Chi tiết và Khách hàng trong 1 lần query
            var hoaDon = context.HoaDon
                .Include(h => h.ChiTietHoaDon)
                    .ThenInclude(ct => ct.SanPham)
                .Include(h => h.KhachHang)
                .FirstOrDefault(h => h.idBan == _idBan && h.TrangThai == "Đang phục vụ");

            if (hoaDon != null)
            {
                _maHD = hoaDon.MaHD;

                // Load khách hàng nếu có
                if (hoaDon.KhachHang != null)
                {
                    _maKH = hoaDon.KhachHang.MaKH;
                    _tenKH = hoaDon.KhachHang.TenKH ?? "Khách hàng";
                    lblTenKhach.Text = $"Khách: {_tenKH}";
                    txtDiemTichLuy.Text = (hoaDon.KhachHang.DiemTichLuy ?? 0).ToString();
                }

                // Gán giỏ hàng từ chi tiết hóa đơn trong DB
                cart = hoaDon.ChiTietHoaDon.ToList();

                // FIX: Đảm bảo ThanhTien luôn được tính toán lại từ SL * Đơn giá khi load từ DB
                // Tránh trường hợp dữ liệu cũ trong DB bị NULL hoặc bằng 0
                foreach (var item in cart)
                {
                    item.ThanhTien = item.SoLuong * item.DonGia;
                }

                // KHÔI PHỤC TRẠNG THÁI DÙNG ĐIỂM
                if (hoaDon.GiamGia > 0)
                {
                    // Tính ngược lại số điểm đã dùng từ số tiền giảm giá (1 điểm = 5000đ)
                    int diemDung = (int)((hoaDon.GiamGia ?? 0) / 5000m);
                    txtDiemTichLuy.Text = diemDung.ToString();
                    chkSuDungDiem.Checked = true;
                }
                else
                {
                    chkSuDungDiem.Checked = false;
                }
                
                // Cập nhật giao diện
                RefreshCart();
            }
        }

        // ================= TOTAL =================
        private void UpdateTotals()
        {
            decimal tong = cart.Sum(x => x.ThanhTien ?? 0);
            txtTongCong.Text = tong.ToString("#,0");

            int diem = 0;
            int.TryParse(txtDiemTichLuy.Text, out diem);

            decimal giamGia = chkSuDungDiem.Checked ? diem * 5000m : 0;
                
            txtDiemGiamGia.Text = giamGia.ToString("#,0");

            decimal khachTra = Math.Max(0, tong - giamGia);
            txtKhachCanTra.Text = khachTra.ToString("#,0");
        }

        private void chkSuDungDiem_CheckedChanged(object sender, EventArgs e)
        {
            UpdateTotals();
        }

        // ================= CHỌN KHÁCH HÀNG =================
        private void btnChonKhach_Click(object sender, EventArgs e)
        {
            // Hiển thị form tìm khách hàng
            using (Form frmTimKhach = new Form())
            {
                frmTimKhach.Text = "Chọn Khách Hàng";
                frmTimKhach.Size = new Size(500, 400);
                frmTimKhach.StartPosition = FormStartPosition.CenterParent;

                TextBox txtTim = new TextBox
                {
                    Dock = DockStyle.Top,
                    Font = new Font("Segoe UI", 12),
                    PlaceholderText = "Gõ tên hoặc SĐT để tìm..."
                };

                DataGridView dgv = new DataGridView
                {
                    Dock = DockStyle.Fill,
                    AutoGenerateColumns = false,
                    AllowUserToAddRows = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    ReadOnly = true,
                    Font = new Font("Segoe UI", 10)
                };

                dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaKH", HeaderText = "Mã KH", DataPropertyName = "MaKH", Width = 80 });
                dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "TenKH", HeaderText = "Tên KH", DataPropertyName = "TenKH", Width = 150 });
                dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "SDT", HeaderText = "SĐT", DataPropertyName = "SDT", Width = 120 });
                dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "DiemTichLuy", HeaderText = "Điểm", DataPropertyName = "DiemTichLuy", Width = 70 });

                var allKH = context.KhachHang.ToList();
                dgv.DataSource = allKH;

                txtTim.TextChanged += (s2, e2) =>
                {
                    string kw = txtTim.Text.Trim().ToLower();
                    dgv.DataSource = allKH
                        .Where(k => (k.TenKH ?? "").ToLower().Contains(kw) || (k.SDT ?? "").Contains(kw))
                        .ToList();
                };

                dgv.CellDoubleClick += (s2, e2) =>
                {
                    if (e2.RowIndex < 0) return;
                    var selected = dgv.Rows[e2.RowIndex].DataBoundItem as KhachHang;
                    if (selected != null)
                    {
                        _maKH = selected.MaKH;
                        _tenKH = selected.TenKH ?? "Khách hàng";
                        lblTenKhach.Text = $"Khách: {_tenKH}";
                        txtDiemTichLuy.Text = (selected.DiemTichLuy ?? 0).ToString();
                        UpdateTotals();
                        frmTimKhach.DialogResult = DialogResult.OK;
                    }
                };

                // Nút Khách Vãn Lai
                Button btnVanLai = new Button
                {
                    Text = "Khách Vãn Lai",
                    Dock = DockStyle.Bottom,
                    Height = 35,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    BackColor = Color.FromArgb(255, 224, 192)
                };
                btnVanLai.Click += (s2, e2) =>
                {
                    _maKH = null;
                    _tenKH = "Vãn Lai";
                    lblTenKhach.Text = "Khách: [Vãn Lai]";
                    txtDiemTichLuy.Text = "0";
                    chkSuDungDiem.Checked = false;
                    UpdateTotals();
                    frmTimKhach.DialogResult = DialogResult.OK;
                };

                frmTimKhach.Controls.Add(dgv);
                frmTimKhach.Controls.Add(txtTim);
                frmTimKhach.Controls.Add(btnVanLai);

                frmTimKhach.ShowDialog();
            }
        }

        // ================= CART MANAGEMENT =================
        private void lstGioHang_KeyDown(object sender, KeyEventArgs e)
        {
            if (lstGioHang.SelectedItems.Count == 0) return;

            string maSP = lstGioHang.SelectedItems[0].Text;
            var item = cart.FirstOrDefault(x => x.MaSP == maSP);
            if (item == null) return;

            if (e.KeyCode == Keys.Delete)
            {
                // Xóa hẳn món khỏi giỏ
                cart.Remove(item);
                RefreshCart();
            }
            else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus)
            {
                // Giảm 1
                item.SoLuong--;
                if (item.SoLuong <= 0)
                    cart.Remove(item);
                else
                    item.ThanhTien = item.SoLuong * item.DonGia;

                RefreshCart();
            }
            else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus)
            {
                // Tăng 1
                item.SoLuong++;
                item.ThanhTien = item.SoLuong * item.DonGia;
                RefreshCart();
            }
        }

        private void lstGioHang_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            // Double-click để xóa món khỏi giỏ hàng
            if (lstGioHang.SelectedItems.Count == 0) return;

            string maSP = lstGioHang.SelectedItems[0].Text;
            string tenSP = lstGioHang.SelectedItems[0].SubItems[1].Text;

            if (MessageBox.Show($"Xóa [{tenSP}] khỏi giỏ hàng?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                var item = cart.FirstOrDefault(x => x.MaSP == maSP);
                if (item != null)
                {
                    cart.Remove(item);
                    RefreshCart();
                }
            }
        }

        // ================= BUTTON =================

         private void btnLuuHoaDon_Click(object sender, EventArgs e)
        {
            if (cart.Count == 0)
            {
                MessageBox.Show("Giỏ hàng rỗng");
                return;
            }

            string message;

            if (_trangThai == "Trống")
            {
                // Tính giảm giá (nếu có chọn khách + tick dùng điểm) trước khi lưu
                decimal giamGiaSave = 0;
                if (chkSuDungDiem.Checked)
                {
                    int.TryParse(txtDiemTichLuy.Text, out int diem);
                    giamGiaSave = diem * 5000m;
                }

                bool ok = _hoaDonService.CreateHoaDonTam(
                    _idBan,
                    _maNV,
                    _maKH,
                    cart,
                    giamGiaSave,
                    out _maHD,
                    out message
                );

                MessageBox.Show(message);

                if (ok)
                {
                    _trangThai = "Có người";
                    btnLuuHoaDon.Text = "THANH TOÁN";

                    // ✅ FIX: Đảm bảo UI không bị reset về 0 sau khi lưu
                    // 1. Tính toán lại ThanhTien cho chắc chắn (tránh EF stale data)
                    foreach (var item in cart)
                    {
                        item.ThanhTien = item.SoLuong * item.DonGia;
                    }

                    // 2. Refresh lại hiển thị giỏ hàng và tính lại các label tổng tiền
                    RefreshCart();

                    // 3. Giữ lại thông tin khách hàng trên UI
                    lblTenKhach.Text = $"Khách: {_tenKH}";
                }
            }
            else
            {
                // Tính giảm giá từ điểm
                decimal giamGia = 0;
                if (chkSuDungDiem.Checked)
                {
                    int diem = 0;
                    int.TryParse(txtDiemTichLuy.Text, out diem);
                    giamGia = diem * 5000m;
                }

                bool ok = _hoaDonService.ThanhToanHoaDon(
                    _idBan,
                    cart,
                    giamGia,
                    out message
                );

                MessageBox.Show(message);

                if (ok)
                {
                    // Chuyển sang chế độ "Hóa đơn hoàn tất" — giữ nguyên mọi thông tin
                    EnterReceiptMode();
                }
            }
            
        }

        /// <summary>
        /// Chuyển form sang chế độ xem hóa đơn sau khi thanh toán thành công.
        /// Giữ nguyên giỏ hàng, tổng tiền, giảm giá, thông tin khách hàng.
        /// Khóa toàn bộ thao tác, chỉ cho phép đóng form.
        /// </summary>
        private void EnterReceiptMode()
        {
            // Khóa menu sản phẩm
            pnlChonMon.Enabled = false;

            // Khóa các nút thao tác
            btnLuuHoaDon.Enabled = false;
            btnTamTinh.Enabled = false;
            btnHuyBo.Enabled = false;
            btnChonKhach.Enabled = false;
            chkSuDungDiem.Enabled = false;

            // Khóa giỏ hàng (không cho sửa)
            lstGioHang.Enabled = false;

            // Cập nhật giao diện để báo hiệu đã thanh toán
            btnLuuHoaDon.Text = "✓ ĐÃ THANH TOÁN";
            btnLuuHoaDon.BackColor = Color.FromArgb(200, 255, 200);
            btnLuuHoaDon.ForeColor = Color.DarkGreen;

            lblTenBan.Text = $"BÀN: {_tenBan} — ĐÃ THANH TOÁN";

            // Nút quay lại đổi thành đóng form
            btnquayLai.Text = "ĐÓNG";
            btnquayLai.BackColor = Color.FromArgb(76, 54, 43);
            btnquayLai.ForeColor = Color.White;
        }

        private void btnTamTinh_Click(object sender, EventArgs e)
        {
            if (cart.Count == 0)
            {
                MessageBox.Show("Giỏ hàng rỗng");
                return;
            }

            // Nếu bàn đang trống → tạo hóa đơn tạm
            if (_trangThai == "Trống")
            {
                // Tính giảm giá (nếu có chọn khách + tick dùng điểm) trước khi lưu tạm tính
                decimal giamGiaTam = 0;
                if (chkSuDungDiem.Checked)
                {
                    int.TryParse(txtDiemTichLuy.Text, out int diem);
                    giamGiaTam = diem * 5000m;
                }

                string message;
                bool ok = _hoaDonService.CreateHoaDonTam(
                    _idBan,
                    _maNV,
                    _maKH,
                    cart,
                    giamGiaTam,
                    out _maHD,
                    out message
                );

                MessageBox.Show(message);

                if (ok)
                {
                    _trangThai = "Có người";
                    btnLuuHoaDon.Text = "THANH TOÁN";
                }
            }
            else
            {
                MessageBox.Show("Hóa đơn đã được lưu tạm.\nBạn có thể rời bàn và quay lại sau.", "Tạm Tính", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            this.Close();
        }

        private void btnHuyBo_Click(object sender, EventArgs e)
        {
            if (cart.Count == 0)
            {
                // Nếu giỏ hàng trống mà bàn đang có người (trường hợp hiếm) -> vẫn cho phép hủy bàn
                if (_trangThai == "Trống") return;
            }

            // Tình huống 1: Hủy giỏ hàng cục bộ (Chưa lưu DB)
            if (_trangThai == "Trống" || string.IsNullOrEmpty(_maHD))
            {
                if (MessageBox.Show("Hủy giỏ hàng hiện tại?", "Xác nhận", 
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    cart.Clear();
                    RefreshCart();
                    _maKH = null;
                    _tenKH = "Vãn Lai";
                    lblTenKhach.Text = "Khách: [Vãn Lai]";
                    txtDiemTichLuy.Text = "0";
                }
                return;
            }

            // Tình huống 2: Hủy hóa đơn đã lưu vào DB (Đã lưu tạm)
            if (MessageBox.Show("Hóa đơn này đã được lưu vào hệ thống.\nBạn có chắc chắn muốn HỦY TOÀN BỘ và giải phóng bàn?", 
                "CẢNH BÁO HỦY HÓA ĐƠN",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                string msg;
                bool ok = _hoaDonService.HuyHoaDon(_maHD, _idBan, out msg);
                
                if (ok)
                {
                    MessageBox.Show(msg, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    cart.Clear();
                    this.Close(); // Đóng form để MainMenu refresh
                }
                else
                {
                    MessageBox.Show(msg, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnquayLai_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}