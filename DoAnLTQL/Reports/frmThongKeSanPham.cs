using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Reporting.WinForms;
using QuanLyQuanCaPhe.Data;

namespace QuanLyQuanCaPhe.Reports
{
    public partial class frmThongKeSanPham : Form
    {
        QLCPDbContext context = new QLCPDbContext();
        QLCPDataSet.DanhSachSanPhamDataTable danhSachSanPhamDataTable = new QLCPDataSet.DanhSachSanPhamDataTable();
        
        // ReportViewer khởi tạo bằng code
        private ReportViewer reportViewer;

        public frmThongKeSanPham()
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
        }

        private void InitReportViewer()
        {
            reportViewer = new ReportViewer();
            reportViewer.Dock = DockStyle.Fill;
            this.Controls.Add(reportViewer);

            // Đưa ReportViewer ra sau để tôn trọng phần diện tích của pnlFilter (Dock Top)
            reportViewer.SendToBack();

            // Thiết lập chế độ hiển thị chuyên nghiệp
            reportViewer.ZoomMode = ZoomMode.Percent;
            reportViewer.ZoomPercent = 100;
            reportViewer.SetDisplayMode(DisplayMode.PrintLayout);
        }

        private void frmThongKeSanPham_Load(object sender, EventArgs e)
        {
            InitReportViewer();

            try
            {
                var loaiSP = context.LoaiSanPham.ToList();
                if (cboLoaiSanPham != null)
                {
                    cboLoaiSanPham.DataSource = loaiSP;
                    cboLoaiSanPham.DisplayMember = "TenLoai";
                    cboLoaiSanPham.ValueMember = "MaLoai";
                    cboLoaiSanPham.SelectedIndex = -1;
                }
            }
            catch { }

            LoadReportData(null, null);
        }

        public void LoadReportData(int? maLoai, string tenLoai)
        {
            var query = context.SanPham.Include(r => r.LoaiSanPham).AsQueryable();

            if (maLoai.HasValue)
            {
                query = query.Where(r => r.MaLoai == maLoai.Value);
            }

            var data = query.Select(r => new {
                MaSP = r.MaSP,
                TenSP = r.TenSP,
                TenLoai = r.LoaiSanPham.TenLoai,
                DonGia = r.DonGia,
                TrangThai = r.TrangThai
            }).ToList();

            danhSachSanPhamDataTable.Clear();
            foreach (var item in data)
            {
                danhSachSanPhamDataTable.AddDanhSachSanPhamRow(
                    item.MaSP, item.TenSP, item.TenLoai, item.DonGia, item.TrangThai
                );
            }

            ReportDataSource rds = new ReportDataSource("DanhSachSanPham", (DataTable)danhSachSanPhamDataTable);
            reportViewer.LocalReport.DataSources.Clear();
            reportViewer.LocalReport.DataSources.Add(rds);

            string reportPath = Path.Combine(Application.StartupPath, "Reports", "rptThongKeSanPham.rdlc");
            if (!File.Exists(reportPath))
                reportPath = Path.Combine(Directory.GetParent(Application.StartupPath).Parent.Parent.FullName, "Reports", "rptThongKeSanPham.rdlc");
            
            reportViewer.LocalReport.ReportPath = reportPath;

            string moTa = string.IsNullOrEmpty(tenLoai) ? "(Tất cả sản phẩm)" : $"(Sản phẩm thuộc loại: {tenLoai})";
            ReportParameter p = new ReportParameter("MoTaKetQuaHienThi", moTa);
            reportViewer.LocalReport.SetParameters(p);

            reportViewer.RefreshReport();
        }

        // --- SỰ KIỆN ---

        public void BtnLocKetQua_Click(object sender, EventArgs e)
        {
            if (cboLoaiSanPham != null && cboLoaiSanPham.SelectedValue != null)
            {
                int maLoai = (int)cboLoaiSanPham.SelectedValue;
                string tenLoai = cboLoaiSanPham.Text;
                LoadReportData(maLoai, tenLoai);
            }
        }

        public void BtnHienTatCa_Click(object sender, EventArgs e)
        {
            if (cboLoaiSanPham != null) cboLoaiSanPham.SelectedIndex = -1;
            LoadReportData(null, null);
        }
    }
}
