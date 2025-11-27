using REM_System.Data;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace REM_System.Forms
{
    public partial class LoginForm : Form
    {
        // 🔥 These MUST match the Designer control names
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Label lblStatus;
        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblUsername;
        private Label lblPassword;
        private Button btnLogin;
        private Button btnRegister;

        public LoginForm()
        {
            InitializeComponent();

            txtPassword.UseSystemPasswordChar = true;
        }

        private void OnRegisterClick(object sender, EventArgs e)
        {
            using (var reg = new RegisterForm())
            {
                var result = reg.ShowDialog();   // ✅ MUST BE ShowDialog() ONLY — NO PARAMETER!

                if (result == DialogResult.OK)
                {
                    txtUsername.Text = reg.RegisteredUsername;
                    lblStatus.ForeColor = Color.Green;
                    lblStatus.Text = "Registration successful. You can now login.";
                }
            }
        }

        private void OnLoginClick(object sender, EventArgs e)
        {
            var username = txtUsername.Text.Trim();
            var password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text = "Please enter username and password.";
                return;
            }

            try
            {
                var repo = new UserRepository();

                if (repo.ValidateCredentials(username, password, out var role, out var userId))
                {
                    System.Diagnostics.Debug.WriteLine($"LOGINFORM ROLE = {role}");

                    Hide();

                    if (role == "Admin")
                    {
                        using (var admin = new AdminDashboardForm(username))
                            admin.ShowDialog(this);
                    }
                    else if (role == "Seller")
                    {
                        using (var seller = new SellerDashboardForm(userId, username))
                            seller.ShowDialog(this);
                    }
                    else if (role == "Buyer")
                    {
                        using (var buyer = new BuyerDashboardForm(username, userId))
                            buyer.ShowDialog(this);
                    }
                    else
                    {
                        using (var main = new LoginForm())
                        {
                            main.Text = $"REM System - {username} ({role})";
                            main.StartPosition = FormStartPosition.CenterScreen;
                            main.ShowDialog(this);
                        }
                    }

                    Show();
                }
                else
                {
                    lblStatus.ForeColor = Color.Firebrick;
                    lblStatus.Text = "Invalid username or password.";
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text = "Error: " + ex.Message;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = true; // Hide password by default
            picTogglePassword.Image = Properties.Resources.show;

        }
        private bool isPasswordVisible = false;

        private void picTogglePassword_Click_1(object sender, EventArgs e)
        {
            isPasswordVisible = !isPasswordVisible;

            if (isPasswordVisible)
            {
                // Show password
                txtPassword.UseSystemPasswordChar = false;
                picTogglePassword.Image = Properties.Resources.hide;
            }
            else
            {
                // Hide password
                txtPassword.UseSystemPasswordChar = true;
                picTogglePassword.Image = Properties.Resources.show;
            }
        }
    }
}
