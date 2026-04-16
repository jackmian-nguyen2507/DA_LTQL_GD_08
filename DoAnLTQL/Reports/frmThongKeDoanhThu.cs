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
    public partial class frmThongKeDoanhThu : Form
    {
        QLCPDbContext context = new QLCPDbContext();
        QLCPDataSet.ThongKeDoanhThuDataTable doanhThuDataTable = new QLCPDataSet.ThongKeDoanhThuDataTable();

        // ReportViewer khởi tạo bằng code
        private ReportViewer reportViewer;

        public frmThongKeDoanhThu()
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

            // Hiển thị dạng trang in (giống MS Word/PDF), giữ nguyên kích thước gốc 100%
            reportViewer.ZoomMode = ZoomMode.Percent;
            reportViewer.ZoomPercent = 100;
            reportViewer.SetDisplayMode(DisplayMode.PrintLayout);
        }

        private void frmThongKeDoanhThu_Load(object sender, EventArgs e)
        {
            InitReportViewer();
            LoadReportData(null, null);
        }

        public void LoadReportData(DateTime? tuNgay, DateTime? denNgay)
        {
            var query = context.HoaDon
                .Include(h => h.KhachHang)
                .Include(h => h.NhanVien)
                .Where(h => h.TrangThai == "Đã thanh toán" || h.TrangThai == "Hoàn thành")
                .AsQueryable();

            if (tuNgay.HasValue && denNgay.HasValue)
            {
                // Lọc từ đầu ngày tuNgay đến cuối ngày denNgay
                DateTime start = tuNgay.Value.Date;
                DateTime end = denNgay.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(h => h.NgayLap >= start && h.NgayLap <= end);
            }

            var data = query.Select(h => new
            {
                MaHD = h.MaHD,
                NgayLap = h.NgayLap,
                TenKH = h.KhachHang != null ? h.KhachHang.TenKH : "Khách vãng lai",
                TenNV = h.NhanVien != null ? h.NhanVien.HoTen : "",
                TongTien = h.TongTien,
                GiamGia = h.GiamGia
            }).ToList();

            doanhThuDataTable.Clear();
            foreach (var item in data)
            {
                doanhThuDataTable.AddThongKeDoanhThuRow(
                    item.MaHD, item.NgayLap ?? DateTime.Now, item.TenKH, item.TenNV, item.TongTien ?? 0m, item.GiamGia ?? 0m
                );
            }

            ReportDataSource rds = new ReportDataSource("ThongKeDoanhThu", (DataTable)doanhThuDataTable);
            reportViewer.LocalReport.DataSources.Clear();
            reportViewer.LocalReport.DataSources.Add(rds);

            string reportPath = Path.Combine(Application.StartupPath, "Reports", "rptThongKeDoanhThu.rdlc");
            if (!File.Exists(reportPath))
                reportPath = Path.Combine(Directory.GetParent(Application.StartupPath).Parent.Parent.FullName, "Reports", "rptThongKeDoanhThu.rdlc");

            reportViewer.LocalReport.ReportPath = reportPath;

            // Tham số thời gian
            string moTa = (tuNgay.HasValue && denNgay.HasValue)
                ? $"Từ ngày: {tuNgay.Value:dd/MM/yyyy} - Đến ngày: {denNgay.Value:dd/MM/yyyy}"
                : "(Tất cả thời gian)";
            ReportParameter p = new ReportParameter("MoTaKetQuaHienThi", moTa);
            reportViewer.LocalReport.SetParameters(p);

            reportViewer.RefreshReport();
        }

        // --- SỰ KIỆN GÁN CHO DESIGNER ---

        public void BtnLocKetQua_Click(object sender, EventArgs e)
        {
            if (dtpTuNgay != null && dtpDenNgay != null)
            {
                LoadReportData(dtpTuNgay.Value, dtpDenNgay.Value);
            }
        }


        public void BtnHienTatCa_Click(object sender, EventArgs e)
        {
            LoadReportData(null, null);
        }
    }
}
