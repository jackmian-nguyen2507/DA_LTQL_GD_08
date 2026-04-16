namespace QuanLyQuanCaPhe.Reports
{
    partial class frmThongKeSanPham
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            pnlFilter = new Panel();
            btnHienTatCa = new Button();
            btnLocKetQua = new Button();
            cboLoaiSanPham = new ComboBox();
            lblLoaiSanPham = new Label();
            pnlFilter.SuspendLayout();
            SuspendLayout();
            // 
            // pnlFilter
            // 
            pnlFilter.Controls.Add(btnHienTatCa);
            pnlFilter.Controls.Add(btnLocKetQua);
            pnlFilter.Controls.Add(cboLoaiSanPham);
            pnlFilter.Controls.Add(lblLoaiSanPham);
            pnlFilter.Dock = DockStyle.Top;
            pnlFilter.Location = new Point(0, 0);
            pnlFilter.Name = "pnlFilter";
            pnlFilter.Size = new Size(900, 70);
            pnlFilter.TabIndex = 0;
            // 
            // btnHienTatCa
            // 
            btnHienTatCa.Location = new Point(472, 18);
            btnHienTatCa.Name = "btnHienTatCa";
            btnHienTatCa.Size = new Size(100, 30);
            btnHienTatCa.TabIndex = 3;
            btnHienTatCa.Text = "Hiện tất cả";
            btnHienTatCa.UseVisualStyleBackColor = true;
            btnHienTatCa.Click += BtnHienTatCa_Click;
            // 
            // btnLocKetQua
            // 
            btnLocKetQua.Location = new Point(362, 18);
            btnLocKetQua.Name = "btnLocKetQua";
            btnLocKetQua.Size = new Size(100, 30);
            btnLocKetQua.TabIndex = 2;
            btnLocKetQua.Text = "Lọc kết quả";
            btnLocKetQua.UseVisualStyleBackColor = true;
            btnLocKetQua.Click += BtnLocKetQua_Click;
            // 
            // cboLoaiSanPham
            // 
            cboLoaiSanPham.FormattingEnabled = true;
            cboLoaiSanPham.Location = new Point(116, 23);
            cboLoaiSanPham.Name = "cboLoaiSanPham";
            cboLoaiSanPham.Size = new Size(200, 23);
            cboLoaiSanPham.TabIndex = 1;
            // 
            // lblLoaiSanPham
            // 
            lblLoaiSanPham.AutoSize = true;
            lblLoaiSanPham.Location = new Point(20, 26);
            lblLoaiSanPham.Name = "lblLoaiSanPham";
            lblLoaiSanPham.Size = new Size(90, 15);
            lblLoaiSanPham.TabIndex = 0;
            lblLoaiSanPham.Text = "Loại sản phẩm :";
            // 
            // frmThongKeSanPham
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(900, 600);
            Controls.Add(pnlFilter);
            Name = "frmThongKeSanPham";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Thống kê sản phẩm";
            Load += frmThongKeSanPham_Load;
            pnlFilter.ResumeLayout(false);
            pnlFilter.PerformLayout();
            ResumeLayout(false);

        }

        private System.Windows.Forms.Panel pnlFilter;
        private System.Windows.Forms.ComboBox cboLoaiSanPham;
        private System.Windows.Forms.Label lblLoaiSanPham;
        private System.Windows.Forms.Button btnHienTatCa;
        private System.Windows.Forms.Button btnLocKetQua;
    }
}
