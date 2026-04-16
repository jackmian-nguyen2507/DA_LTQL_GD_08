using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLyQuanCaPhe.Data;

namespace QuanLyQuanCaPhe.Forms
{
    public partial class frmDieuChinhNguyenLieu : Form
    {
        QLCPDbContext context = new QLCPDbContext();
        string maNL = "";


        public frmDieuChinhNguyenLieu(string maNL)
        {
            InitializeComponent();
            this.maNL = maNL;
        }
        public frmDieuChinhNguyenLieu()
        {
            InitializeComponent();
        }

        private void frmDieuChinhNguyenLieu_Load(object sender, EventArgs e)
        {
            LoadNguyenLieu();

            radNhap.Checked = true;
            numSoLuong.Minimum = 1;
        }

        void LoadNguyenLieu()
        {
            var nl = context.NguyenLieu.Find(maNL);

            if (nl != null)
            {
                lblTenNguyenLieu.Text = nl.TenNL;
                lblSoLuongTon.Text = "" + (nl.SoLuongTon ?? 0).ToString();
            }
        }

        private void btnLuu_Click(object sender, EventArgs e)
        {
            string maNL = this.maNL;
            var nl = context.NguyenLieu.Find(maNL);

            nl.SoLuongTon = nl.SoLuongTon ?? 0;

            decimal tiLe = nl.TiLeQuyDoi > 0 ? nl.TiLeQuyDoi : 1;
            decimal soLuongGoc = numSoLuong.Value;
            decimal soLuongQuyDoi = soLuongGoc * tiLe;

            if (radXuat.Checked && nl.SoLuongTon < soLuongQuyDoi)
            {
                MessageBox.Show("Không đủ số lượng tồn! Kho hiện tại: " + Math.Round(nl.SoLuongTon.Value, 2));
                return;
            }

            if (radNhap.Checked)
                nl.SoLuongTon += soLuongQuyDoi;
            else
                nl.SoLuongTon -= soLuongQuyDoi;

            InventoryMovements mv = new InventoryMovements
            {
                MaNL = maNL,
                ChangeQty = radNhap.Checked ? soLuongQuyDoi : -soLuongQuyDoi,
                MovementType = radNhap.Checked ? "Nhap (Dual UOM)" : "Xuat (Dual UOM)",
                CreatedAt = DateTime.Now
            };

            context.InventoryMovements.Add(mv);

            context.SaveChanges();

            MessageBox.Show("Thao tác kho thành công!");
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnDong_Click(object sender, EventArgs e)
        {
            this.Close();
        }

    }
}
