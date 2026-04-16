using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using QuanLyQuanCaPhe.Data;

namespace QuanLyQuanCaPhe.Forms
{
    public partial class frmCongThuc : Form
    {
        QLCPDbContext context = new QLCPDbContext();
        string maSP = "";

        // In-memory cache for high-performance realtime search
        private List<NguyenLieuItem> _allNguyenLieu = new List<NguyenLieuItem>();

        // Label to display the selected ingredient's unit
        private Label lblDonVi;

        public frmCongThuc()
        {
            InitializeComponent();
        }

        private void frmCongThuc_Load(object sender, EventArgs e)
        {
            dtgvSanPham.AutoGenerateColumns = false;
            dtgvCongThuc.AutoGenerateColumns = false;

            SetupLayout();
            LoadSanPham();
            CacheNguyenLieu();
            LoadNguyenLieu();
        }

        // ==================== CACHE & LOAD ====================

        /// <summary>
        /// Load all NguyenLieu into memory once. All subsequent searches filter this list
        /// instead of hitting the database, giving zero-lag realtime search.
        /// </summary>
        void CacheNguyenLieu()
        {
            _allNguyenLieu = context.NguyenLieu
                .Include(nl => nl.DonVi)
                .Select(nl => new NguyenLieuItem
                {
                    MaNL = nl.MaNL,
                    TenNL = nl.TenNL ?? "",
                    TenDonVi = nl.DonVi != null ? nl.DonVi.TenDonVi : ""
                })
                .ToList();
        }

        void LoadNguyenLieu()
        {
            cboNguyenLieu.DataSource = _allNguyenLieu.ToList();
            cboNguyenLieu.ValueMember = "MaNL";
            cboNguyenLieu.DisplayMember = "TenNL";
        }

        void LoadSanPham()
        {
            dtgvSanPham.DataSource = context.SanPham
                .Include(sp => sp.LoaiSanPham)
                .Select(sp => new
                {
                    sp.MaSP,
                    sp.TenSP,
                    TenLoaiSP = sp.LoaiSanPham.TenLoai,
                    sp.DonGia,
                    sp.TrangThai
                })
                .ToList();
        }

        void LoadCongThuc()
        {
            var rawData = context.CongThuc
                .Include(ct => ct.NguyenLieu)
                .ThenInclude(nl => nl.DonVi)
                .Where(ct => ct.MaSP == maSP)
                .ToList();

            var data = rawData.Select(ct => 
            {
                string recipeUnit = ct.NguyenLieu?.DonVi?.TenDonVi ?? "";
                return new
                {
                    ct.MaSP,
                    ct.MaNL,
                    TenNguyenLieu = ct.NguyenLieu?.TenNL ?? "",
                    SoLuong = Math.Round(ct.SoLuong, 3), // Giữ hiển thị số thập phân gọn gàng
                    DonVi = recipeUnit
                };
            }).ToList();

            dtgvCongThuc.DataSource = data;
        }

        // Code hardcode xử lý chuyển đổi đơn vị đã được lược bỏ vì đã tích hợp mô hình Dual UOM trên DB.

        // ==================== LAYOUT ====================

        private void SetupLayout()
        {
            this.WindowState = FormWindowState.Maximized;

            // ----- HEADER -----
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 80;

            lblTitle.AutoSize = true;
            pnlHeader.Resize += (s, e) =>
            {
                lblTitle.Left = (pnlHeader.Width - lblTitle.Width) / 2;
                lblTitle.Top = (pnlHeader.Height - lblTitle.Height) / 2;
            };

            // ----- MENU -----
            pnlMenu.Dock = DockStyle.Top;
            pnlMenu.Height = 60;

            // ----- PANEL SẢN PHẨM -----
            pnlSanPham.Dock = DockStyle.Left;
            pnlSanPham.Width = 500;

            dtgvSanPham.Dock = DockStyle.Fill;

            // ----- PANEL CÔNG THỨC -----
            pnlCongThuc.Dock = DockStyle.Fill;

            // THÊM PANEL DƯỚI ĐỂ CHỨA INPUT
            Panel pnlInput = new Panel();
            pnlInput.Dock = DockStyle.Bottom;
            pnlInput.Height = 130;
            pnlInput.BackColor = Color.White;

            pnlCongThuc.Controls.Add(pnlInput);
            pnlInput.BringToFront();

            // DTGV PHẦN TRÊN
            dtgvCongThuc.Dock = DockStyle.Fill;

            // ----- CĂN LAYOUT INPUT -----
            SetupInputLayout(pnlInput);
        }


        private void SetupInputLayout(Panel pnlInput)
        {
            int left = 20;
            int top = 10;
            int spacing = 10;

            // Label tìm NL
            label4.Parent = pnlInput;
            label4.Left = left;
            label4.Top = top;

            // Textbox tìm NL
            txtTimNL.Parent = pnlInput;
            txtTimNL.Left = left;
            txtTimNL.Top = label4.Bottom + 5;
            txtTimNL.Width = 350;

            // Combobox NL
            cboNguyenLieu.Parent = pnlInput;
            cboNguyenLieu.Left = left;
            cboNguyenLieu.Top = txtTimNL.Bottom + 5;
            cboNguyenLieu.Width = 350;

            // Label số lượng
            lblSoLuong.Parent = pnlInput;
            lblSoLuong.Left = txtTimNL.Right + 40;
            lblSoLuong.Top = txtTimNL.Top + 5;

            // txt số lượng
            txtSoLuong.Parent = pnlInput;
            txtSoLuong.Left = lblSoLuong.Left;
            txtSoLuong.Top = cboNguyenLieu.Top;
            txtSoLuong.Width = 120;

            // Label đơn vị (auto-display based on selected ingredient)
            lblDonVi = new Label();
            lblDonVi.Parent = pnlInput;
            lblDonVi.Left = txtSoLuong.Right + 5;
            lblDonVi.Top = txtSoLuong.Top + 5;
            lblDonVi.Width = 80;
            lblDonVi.AutoSize = false;
            lblDonVi.Font = new Font("Segoe UI", 11, FontStyle.Italic);
            lblDonVi.ForeColor = Color.FromArgb(92, 58, 46);
            lblDonVi.Text = "";

            // Nút thêm — vị trí cố định, không phụ thuộc lblDonVi
            btnThemCapNhat.Parent = pnlInput;
            btnThemCapNhat.Left = txtSoLuong.Right + 90;
            btnThemCapNhat.Top = txtSoLuong.Top - 5;
            btnThemCapNhat.Width = 160;

            // Nút xóa
            btnXoa.Parent = pnlInput;
            btnXoa.Left = btnThemCapNhat.Right + 20;
            btnXoa.Top = btnThemCapNhat.Top;
            btnXoa.Width = 120;

            // Wire up the combo selection change to auto-show unit
            cboNguyenLieu.SelectedIndexChanged += CboNguyenLieu_SelectedIndexChanged;
        }

        // ==================== EVENT HANDLERS ====================

        private void btnQuayLai_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void dtgvSanPham_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dtgvSanPham.CurrentRow == null) return;

            // Lấy MaSP và TenSP từ grid sản phẩm
            maSP = dtgvSanPham.CurrentRow.Cells[0].Value?.ToString() ?? "";
            string tenSP = dtgvSanPham.CurrentRow.Cells[1].Value?.ToString() ?? "";
            string tenLoai = dtgvSanPham.CurrentRow.Cells[2].Value?.ToString() ?? "";

            // Cập nhật tiêu đề công thức
            lblTieuDeCT.Text = $"Công thức cho [{tenSP}]";

            // Nghiệp vụ: Nếu loại sản phẩm là Bánh, cảnh báo vì không có công thức
            if (tenLoai.Contains("Bánh", StringComparison.OrdinalIgnoreCase))
            {
                lblTieuDeCT.Text = $"[{tenSP}] — Sản phẩm mua sẵn, không cần công thức";
                dtgvCongThuc.DataSource = null;
                return;
            }

            // Load công thức
            LoadCongThuc();
        }

        private void dtgvCongThuc_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dtgvCongThuc.CurrentRow == null) return;

            string maNL = dtgvCongThuc.CurrentRow.Cells["MaNL"].Value?.ToString() ?? "";
            decimal soLuong = Convert.ToDecimal(dtgvCongThuc.CurrentRow.Cells["SoLuong"].Value);

            cboNguyenLieu.SelectedValue = maNL;
            // SoLuong in grid is already in recipe units (gram/ml), show as-is
            txtSoLuong.Text = soLuong.ToString();
        }

        /// <summary>
        /// Realtime search: Filters the in-memory cached list instead of querying DB.
        /// This gives instant response with zero lag, even for very large ingredient lists.
        /// </summary>
        private void txtTimNL_TextChanged(object sender, EventArgs e)
        {
            string keyword = txtTimNL.Text.Trim().ToLower();

            List<NguyenLieuItem> filtered;

            if (string.IsNullOrEmpty(keyword))
            {
                filtered = _allNguyenLieu.ToList();
            }
            else
            {
                filtered = _allNguyenLieu
                    .Where(nl => nl.TenNL.ToLower().Contains(keyword))
                    .ToList();
            }

            cboNguyenLieu.DataSource = filtered;
            cboNguyenLieu.ValueMember = "MaNL";
            cboNguyenLieu.DisplayMember = "TenNL";
        }

        /// <summary>
        /// Logic hiển thị gợi ý đơn vị chuẩn cấu hình trong database.
        /// </summary>
        private void CboNguyenLieu_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cboNguyenLieu.SelectedItem is NguyenLieuItem selected)
            {
                lblDonVi.Text = $"({selected.TenDonVi})";
            }
            else
            {
                lblDonVi.Text = "";
            }
        }

        private void btnThemCapNhat_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(maSP))
            {
                MessageBox.Show("Vui lòng chọn sản phẩm trước!");
                return;
            }

            if (cboNguyenLieu.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn nguyên liệu!");
                return;
            }

            decimal soLuongInput;

            if (!decimal.TryParse(txtSoLuong.Text, out soLuongInput) || soLuongInput <= 0)
            {
                MessageBox.Show("Số lượng không hợp lệ!");
                return;
            }

            string maNL = cboNguyenLieu.SelectedValue.ToString();

            // Sử dụng trực tiếp giá trị chuẩn
            decimal soLuongDB = soLuongInput;

            // AddOrUpdate
            var ct = context.CongThuc
                .FirstOrDefault(x => x.MaSP == maSP && x.MaNL == maNL);

            if (ct != null)
            {
                // UPDATE
                ct.SoLuong = soLuongDB;
            }
            else
            {
                // INSERT
                CongThuc newCT = new CongThuc
                {
                    MaSP = maSP,
                    MaNL = maNL,
                    SoLuong = soLuongDB
                };

                context.CongThuc.Add(newCT);
            }

            context.SaveChanges();

            LoadCongThuc();

            MessageBox.Show("Lưu công thức thành công!");
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {

            if (dtgvCongThuc.CurrentRow == null) return;

            string maNL = dtgvCongThuc.CurrentRow.Cells["MaNL"].Value.ToString();

            var ct = context.CongThuc
                .FirstOrDefault(x => x.MaSP == maSP && x.MaNL == maNL);

            if (ct != null)
            {
                context.CongThuc.Remove(ct);
                context.SaveChanges();
            }

            LoadCongThuc();
        }

        // ==================== HELPER CLASS ====================

        private class NguyenLieuItem
        {
            public string MaNL { get; set; } = "";
            public string TenNL { get; set; } = "";
            public string TenDonVi { get; set; } = "";
        }
    }
}
