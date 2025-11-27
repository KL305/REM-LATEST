using REM_System.Data;
using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace REM_System.Forms
{
    public partial class RegisterForm : Form
    {
        // Controls required by your logic
        private TextBox txtUsername;
        private TextBox txtEmail;
        private TextBox txtPassword;
        private TextBox txtConfirm;
        private ComboBox cmbRole;
        private Button btnSubmit;
        private Button btnCancel;
        private Label lblStatus;
        private Label lblTitle;
        private Label lblUsername;
        private Label lblEmail;
        private Label lblPassword;
        private Label lblConfirm;
        private Label lblRole;

        public string RegisteredUsername { get; private set; } = string.Empty;

        public RegisterForm()
        {
            InitializeComponent();

            // Make sure events are hooked up
            btnSubmit.Click += OnSubmitClick;
            btnCancel.Click += BtnCancel_Click;
            // Ensure password fields are masked
            txtPassword.UseSystemPasswordChar = true;
            txtConfirm.UseSystemPasswordChar = true;
        }

        private void OnSubmitClick(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;
            string confirm = txtConfirm.Text;
            string role = Convert.ToString(cmbRole.SelectedItem) ?? "User";

            lblStatus.ForeColor = Color.Firebrick;

            // Basic validation
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                lblStatus.Text = "Please fill in all required fields.";
                return;
            }

            if (!IsValidEmail(email))
            {
                lblStatus.Text = "Please enter a valid email address.";
                return;
            }

            if (password.Length < 6)
            {
                lblStatus.Text = "Password must be at least 6 characters.";
                return;
            }

            if (!string.Equals(password, confirm, StringComparison.Ordinal))
            {
                lblStatus.Text = "Passwords do not match.";
                return;
            }

            try
            {
                var repo = new UserRepository();

                if (repo.UsernameExists(username))
                {
                    lblStatus.Text = "Username already exists.";
                    return;
                }

                if (repo.EmailExists(email))
                {
                    lblStatus.Text = "Email already exists.";
                    return;
                }

                int userId = repo.CreateUser(username, password, email, role);

                if (userId > 0)
                {
                    // ✅ Success flow
                    RegisteredUsername = username;

                    MessageBox.Show(
                        "Registration successful.\nYou can now login.",
                        "Success",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );

                    // VERY IMPORTANT:
                    this.DialogResult = DialogResult.OK;  // tells LoginForm we’re done
                    this.Close();                         // actually closes the window
                    return;
                }

                lblStatus.Text = "Registration failed.";
            }
            catch (SqlException ex)
            {
                lblStatus.Text = $"Database error: {ex.Message}";
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Error: {ex.Message}";
            }
        }
        private void BtnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                return Regex.IsMatch(
                    email,
                    @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                    RegexOptions.IgnoreCase
                );
            }
            catch
            {
                return false;
            }
        }
        private void RegisterForm_Load(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = true;
            txtConfirm.UseSystemPasswordChar = true;

            picTogglePass.Image = Properties.Resources.show;
            picToggleConfirmPass.Image = Properties.Resources.show;
        }
        private bool passVisible = false;
        private void picTogglePass_Click_1(object sender, EventArgs e)
        {
            passVisible = !passVisible;

            if (passVisible)
            {
                txtPassword.UseSystemPasswordChar = false;
                picTogglePass.Image = Properties.Resources.hide;
            }
            else
            {
                txtPassword.UseSystemPasswordChar = true;
                picTogglePass.Image = Properties.Resources.show;
            }
        }

        private bool confirmVisible = false;
        private void picToggleConfirmPass_Click(object sender, EventArgs e)
        {
            confirmVisible = !confirmVisible;

            if (confirmVisible)
            {
                txtConfirm.UseSystemPasswordChar = false;
                picToggleConfirmPass.Image = Properties.Resources.hide;
            }
            else
            {
                txtConfirm.UseSystemPasswordChar = true;
                picToggleConfirmPass.Image = Properties.Resources.show;
            }
        }

    }
}
