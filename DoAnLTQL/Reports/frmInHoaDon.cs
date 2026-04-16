using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Reporting.WinForms;
using QuanLyQuanCaPhe.Data;

namespace QuanLyQuanCaPhe.Reports
{
    public partial class frmInHoaDon : Form
    {
        private string _maHoaDon;
        private QLCPDbContext context = new QLCPDbContext();
        private ReportViewer reportViewer;

        public frmInHoaDon(string maHoaDon)
        {
            _maHoaDon = maHoaDon;
            InitializeComponent();
            InitReportViewer();
        }

        private void InitReportViewer()
        {
            reportViewer = new ReportViewer();
            reportViewer.Dock = DockStyle.Fill;
            this.Controls.Add(reportViewer);
        }

        private void frmInHoaDon_Load(object sender, EventArgs e)
        {
            try
            {
                // 1. Lấy thông tin Hóa đơn
                var hoaDon = context.HoaDon
                    .Include(h => h.KhachHang)
                    .Include(h => h.NhanVien)
                    .FirstOrDefault(h => h.MaHD == _maHoaDon);

                if (hoaDon == null)
                {
                    MessageBox.Show("Không tìm thấy dữ liệu hóa đơn!");
                    return;
                }

                // 2. Lấy chi tiết hóa đơn
                var chiTiet = context.ChiTietHoaDon
                    .Include(c => c.SanPham)
                    .Where(c => c.MaHD == _maHoaDon)
                    .Select(c => new {
                        MaSP = c.MaSP,
                        TenSP = c.SanPham.TenSP,
                        SoLuong = c.SoLuong,
                        DonGia = (decimal)c.DonGia,
                        ThanhTien = (decimal)(c.SoLuong * c.DonGia)
                    }).ToList();

                // 3. Cấu hình ReportViewer - Sử dụng List trực tiếp thay cho DataTable của DataSet
                reportViewer.LocalReport.DataSources.Clear();
                reportViewer.LocalReport.DataSources.Add(new ReportDataSource("ChiTietHoaDonReport", chiTiet));

                string reportPath = Path.Combine(Application.StartupPath, "Reports", "rptInHoaDon.rdlc");
                if (!File.Exists(reportPath))
                    reportPath = Path.Combine(Directory.GetParent(Application.StartupPath).Parent.Parent.FullName, "Reports", "rptInHoaDon.rdlc");
                
                reportViewer.LocalReport.ReportPath = reportPath;

                // 4. Truyền tham số
                ReportParameter[] p = new ReportParameter[] {
                    new ReportParameter("QuanCaPhe_Ten", "Quán Cà Phê Platinum"),
                    new ReportParameter("QuanCaPhe_DiaChi", "TP. Long Xuyên, An Giang"),
                    new ReportParameter("NgayLap", hoaDon.NgayLap?.ToString("dd/MM/yyyy HH:mm") ?? DateTime.Now.ToString("dd/MM/yyyy HH:mm")),
                    new ReportParameter("TenKH", hoaDon.KhachHang != null ? hoaDon.KhachHang.TenKH : "Khách vãng lai"),
                    new ReportParameter("TenNV", hoaDon.NhanVien != null ? hoaDon.NhanVien.HoTen : "Hệ thống"),
                    new ReportParameter("TongTien", (hoaDon.TongTien ?? 0).ToString()),
                    new ReportParameter("GiamGia", (hoaDon.GiamGia ?? 0).ToString())
                };
                reportViewer.LocalReport.SetParameters(p);

                reportViewer.RefreshReport();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi in hóa đơn: " + ex.Message);
            }
        }
    }

    partial class frmInHoaDon {
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }
        private void InitializeComponent() {
            this.SuspendLayout();
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(400, 600);
            this.Name = "frmInHoaDon";
            this.Text = "In Hóa Đơn";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Load += new System.EventHandler(this.frmInHoaDon_Load);
            this.ResumeLayout(false);
        }
    }
}
