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
using BCrypt.Net;

namespace QuanLyQuanCaPhe.Forms
{
    public partial class frmDangNhap : Form
    {
        private QLCPDbContext context = new QLCPDbContext();
        
        public TaiKhoan LoggedInAccount { get; private set; }

        public frmDangNhap()
        {
            InitializeComponent();
        }

        private void frmDangNhap_Load(object sender, EventArgs e)
        {
            try
            {
                if (context.TaiKhoan.Count() == 0)
                {
                    var adminAcc = new TaiKhoan
                    {
                        TenDangNhap = "admin",
                        MatKhauHash = BCrypt.Net.BCrypt.HashPassword("admin"),
                        Role = "Admin",
                        CreatedAt = DateTime.Now
                    };
                    context.TaiKhoan.Add(adminAcc);
                    context.SaveChanges();
                    MessageBox.Show("Khởi tạo tài khoản hạt giống thành công!\nUser: admin\nPass: admin", "System Auto-Seed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối CSDL: " + ex.Message);
            }
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUserName.Text.Trim();
            string password = txtPassWord.Text;

            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Vui lòng nhập tên đăng nhập!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtUserName.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassWord.Focus();
                return;
            }

            try
            {
                var acc = context.TaiKhoan.SingleOrDefault(t => t.TenDangNhap == username);

                if (acc == null)
                {
                    MessageBox.Show("Tên đăng nhập không tồn tại!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtUserName.Focus();
                    return;
                }

                // Verify Hash
                if (BCrypt.Net.BCrypt.Verify(password, acc.MatKhauHash))
                {
                    LoggedInAccount = acc;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Mật khẩu không chính xác!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtPassWord.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message);
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void txtPassWord_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnLogin_Click(sender, e);
            }
        }

        private void chkShowMK_CheckedChanged(object sender, EventArgs e)
        {
            txtPassWord.UseSystemPasswordChar = !chkShowMK.Checked;
        }

    }
}