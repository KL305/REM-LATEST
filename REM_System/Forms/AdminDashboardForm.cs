using REM_System.Data;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace REM_System.Forms
{
    public partial class AdminDashboardForm : Form
    {
        private TabControl tabControl;
        private DataGridView dgvUsers;
        private DataGridView dgvProperties;
        private Button btnRefreshUsers;
        private Button btnAddUser;
        private Button btnEditUser;
        private Button btnDeleteUser;
        private Button btnRefreshProperties;
        private Button btnAddProperty;
        private Button btnEditProperty;
        private Button btnDeleteProperty;
        private Button btnLogout;
        private Label lblWelcome;
        private Label lblUsersStatus;
        private Label lblPropertiesStatus;
        private TabPage tabUsers;
        private TabPage tabProperties;
        private readonly string _username;
        private UserRepository _userRepo;
        private PropertyRepository _propertyRepo;

        public AdminDashboardForm(string username)
        {
            this.WindowState = FormWindowState.Maximized;
            _username = username;

            InitializeComponent();

            dgvProperties.CellClick += dgvProperties_CellClick;

            dgvUsers.CellContentClick += (s, e) =>
            {
                if (e.ColumnIndex == dgvUsers.Columns["colSelect"].Index && e.RowIndex >= 0)
                {
                    dgvUsers.CommitEdit(DataGridViewDataErrorContexts.Commit);

                    // AUTO-SELECT THE ROW so GetSelectedUser works
                    dgvUsers.Rows[e.RowIndex].Selected = true;
                }
            };

            Text = $"Admin Dashboard - {_username}";
            lblWelcome.Text = $"Welcome, {_username}! System Administration";
            btnLogout.Click += (s, e) => DialogResult = DialogResult.OK;
            btnRefreshUsers.Click += (s, e) => LoadUsers();
            btnRefreshProperties.Click += (s, e) => LoadProperties();
            btnDelete.Click += OnResetUsersClick;
            btnDeleteAllProperties.Click += OnResetPropertiesClick;
            btnSearchProperties.Click += (s, e) => LoadProperties();
            /*btnSearchUsers.Click += (s, e) => LoadProperties();*/

            this.Load += (s, e) =>
            {
                _userRepo = new UserRepository();
                _propertyRepo = new PropertyRepository();

            };
            dgvUsers.CellContentClick += (s, e) =>
            {
                if (e.ColumnIndex == dgvUsers.Columns["colSelect"].Index && e.RowIndex >= 0)
                {
                    dgvUsers.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };

            // Delay loading data
            this.Shown += (s, e) =>
            {
                this.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        LoadUsers();
                        LoadProperties();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error loading data in AdminDashboardForm: {ex.Message}");
                        MessageBox.Show($"Error loading dashboard data: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }));
            };
        }
        private void LoadUsers()
        {
            try
            {
                if (_userRepo == null)
                    _userRepo = new UserRepository();

                var allUsers = _userRepo.GetAllUsers() ?? new List<UserViewModel>();
                var users = allUsers;

                var userData = users.Select(u => new
                {
                    u.UserId,
                    u.Username,
                    u.Email,
                    u.UserRole
                }).ToList();

                dgvUsers.DataSource = null;
                dgvUsers.DataSource = userData;

                // ADD CHECKBOX COLUMN FIRST
                AddCheckboxColumn();

                // GRID EDIT RULES
                dgvUsers.ReadOnly = false;
                foreach (DataGridViewColumn col in dgvUsers.Columns)
                {
                    col.ReadOnly = col.Name != "colSelect"; // only checkbox editable
                }

                // checkbox style
                if (dgvUsers.Columns.Contains("colSelect"))
                {
                    var c = dgvUsers.Columns["colSelect"];
                    c.Width = 35;
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }

                dgvUsers.RowTemplate.Height = 28;

                // checkbox must work with clicking
                dgvUsers.SelectionMode = DataGridViewSelectionMode.CellSelect;
                dgvUsers.MultiSelect = false;

                lblUsersStatus.Text = $"👥 Total Users: {users.Count}";
                lblUsersStatus.ForeColor = Color.Green;

                ConfigureUserColumns();

                /*var usersSearch = _userRepo.GetAllUsers();
                if (txtSearchUsers != null && !string.IsNullOrWhiteSpace(txtSearchUsers.Text))
                {
                    var userSearchTerm = txtSearchUsers.Text.Trim().ToLower();
                    usersSearch = users.Where(u =>
                        (u.Username ?? string.Empty).ToLower().Contains(userSearchTerm) ||
                        (u.Email ?? string.Empty).ToLower().Contains(userSearchTerm) ||
                        (u.UserRole ?? string.Empty).ToLower().Contains(userSearchTerm)
                    ).ToList();
                }*/
            }
            catch (Exception ex)
            {
                lblUsersStatus.Text = $"Error loading users: {ex.Message}";
                lblUsersStatus.ForeColor = Color.Firebrick;
            }
        }

        private void AddCheckboxColumn()
        {
            if (dgvUsers.Columns.Contains("colSelect"))
                return;

            var col = new DataGridViewCheckBoxColumn
            {
                Name = "colSelect",
                HeaderText = "",
                Width = 35,
                ReadOnly = false,
                TrueValue = true,
                FalseValue = false
            };

            dgvUsers.Columns.Insert(0, col);

            dgvUsers.AllowUserToResizeRows = false;
            dgvUsers.EnableHeadersVisualStyles = false;
        }





        private void LoadProperties()
        {
            try
            {
                if (_propertyRepo == null)
                {
                    _propertyRepo = new PropertyRepository();
                }

                if (dgvProperties == null || lblPropertiesStatus == null)
                {
                    System.Diagnostics.Debug.WriteLine("LoadProperties: Controls not initialized in AdminDashboardForm");
                    return;
                }

                // Ensure we're on the UI thread
                if (dgvProperties.InvokeRequired)
                {
                    dgvProperties.Invoke(new Action(LoadProperties));
                    return;
                }



                // Search all properties with seller names
                var properties = _propertyRepo.GetAllPropertiesWithSeller();

                if (txtSearchProperties != null && !string.IsNullOrWhiteSpace(txtSearchProperties.Text))
                {
                    var propertiesSearchTerm = txtSearchProperties.Text.Trim().ToLower();
                    properties = properties.Where(p =>
                        (p.Title ?? string.Empty).ToLower().Contains(propertiesSearchTerm) ||
                        (p.Description ?? string.Empty).ToLower().Contains(propertiesSearchTerm) ||
                        (p.Address ?? string.Empty).ToLower().Contains(propertiesSearchTerm) ||
                        (p.PropertyType ?? string.Empty).ToLower().Contains(propertiesSearchTerm) ||
                        (p.SellerName ?? string.Empty).ToLower().Contains(propertiesSearchTerm) ||
                        (p.Price.ToString().Contains(propertiesSearchTerm)) ||
                        (p.Bedrooms?.ToString() ?? string.Empty).Contains(propertiesSearchTerm) ||
                        (p.Bathrooms?.ToString() ?? string.Empty).Contains(propertiesSearchTerm) ||
                        (p.Area?.ToString() ?? string.Empty).Contains(propertiesSearchTerm)
                    ).ToList();
                }

                if (properties == null)
                {
                    properties = new List<PropertyViewModel>();
                }

                if (properties.Count > 0)
                {
                    try
                    {
                        var propertyData = properties.Select(p => new
                        {
                            p.PropertyId,
                            p.Title,
                            p.SellerName,
                            Description = p.Description ?? string.Empty,
                            p.PropertyType,
                            Address = p.Address ?? string.Empty,
                            Price = p.Price.ToString("C"),
                            Bedrooms = p.Bedrooms?.ToString() ?? "N/A",
                            Bathrooms = p.Bathrooms?.ToString() ?? "N/A",
                            Area = p.Area?.ToString("N2") ?? "N/A",
                            p.Status,
                            CreatedDate = p.CreatedDate.ToString("yyyy-MM-dd"),
                            Photo = LoadThumbnail(p.ImagePath),
                            p.ImagePath
                        }).ToList();

                        dgvProperties.DataSource = null;
                        dgvProperties.DataSource = propertyData;

                        // Configure columns after data binding
                        DataGridViewBindingCompleteEventHandler bindingCompleteHandler = null;
                        bindingCompleteHandler = (s, e) =>
                        {
                            dgvProperties.DataBindingComplete -= bindingCompleteHandler;
                            try
                            {
                                ConfigurePropertyColumns();
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Error configuring property columns: {ex.Message}");
                            }
                        };
                        dgvProperties.DataBindingComplete += bindingCompleteHandler;

                        // Try to configure immediately as fallback
                        try
                        {
                            ConfigurePropertyColumns();
                        }
                        catch
                        {
                            // Will be configured on DataBindingComplete event
                        }

                        lblPropertiesStatus.Text = $"🏠︎ Total Properties: {properties.Count}";
                        lblPropertiesStatus.ForeColor = Color.Green;
                    }
                    catch (Exception ex)
                    {
                        lblPropertiesStatus.Text = $"Error displaying properties: {ex.Message}";
                        lblPropertiesStatus.ForeColor = Color.Firebrick;
                        System.Diagnostics.Debug.WriteLine($"Error in LoadProperties display: {ex.Message}");
                    }
                }
                else
                {
                    dgvProperties.DataSource = null;
                    dgvProperties.Rows.Clear();
                    lblPropertiesStatus.Text = "No properties found.";
                    lblPropertiesStatus.ForeColor = Color.Blue;
                }
            }
            catch (SqlException sqlEx)
            {
                if (sqlEx.Number == 208) // Invalid object name
                {
                    dgvProperties.DataSource = null;
                    dgvProperties.Rows.Clear();
                    lblPropertiesStatus.Text = "Properties table not found. Please run the database setup script first.";
                    lblPropertiesStatus.ForeColor = Color.Firebrick;
                }
                else
                {
                    lblPropertiesStatus.Text = $"Database error: {sqlEx.Message}";
                    lblPropertiesStatus.ForeColor = Color.Firebrick;
                }
            }
            catch (Exception ex)
            {
                lblPropertiesStatus.Text = $"Error loading properties: {ex.Message}";
                lblPropertiesStatus.ForeColor = Color.Firebrick;
                System.Diagnostics.Debug.WriteLine($"Error in LoadProperties: {ex.Message}");
            }
        }

        private void ConfigureUserColumns()
        {
            try
            {
                if (dgvUsers == null || dgvUsers.Columns == null || dgvUsers.Columns.Count == 0)
                    return;

                if (dgvUsers.InvokeRequired)
                {
                    dgvUsers.Invoke(new Action(ConfigureUserColumns));
                    return;
                }

                // Use safer column access
                var userIdCol = dgvUsers.Columns.Contains("UserId") ? dgvUsers.Columns["UserId"] : null;
                if (userIdCol != null)
                    userIdCol.Visible = false;

                var usernameCol = dgvUsers.Columns.Contains("Username") ? dgvUsers.Columns["Username"] : null;
                if (usernameCol != null)
                {
                    usernameCol.HeaderText = "Username";
                    usernameCol.Width = 200;
                }

                var emailCol = dgvUsers.Columns.Contains("Email") ? dgvUsers.Columns["Email"] : null;
                if (emailCol != null)
                {
                    emailCol.HeaderText = "Email";
                    emailCol.Width = 300;
                }

                var userRoleCol = dgvUsers.Columns.Contains("UserRole") ? dgvUsers.Columns["UserRole"] : null;
                if (userRoleCol != null)
                {
                    userRoleCol.HeaderText = "Role";
                    userRoleCol.Width = 150;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in ConfigureUserColumns: {ex.Message}");
            }
            var photoCol = dgvProperties.Columns.Contains("Photo") ? dgvProperties.Columns["Photo"]: null;
            if (photoCol != null)
            {
                photoCol.HeaderText = "Photo";
                photoCol.Width = 80;
                if (photoCol is DataGridViewImageColumn imgCol)
                    imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
            }

            var imageCol = dgvProperties.Columns.Contains("ImagePath")? dgvProperties.Columns["ImagePath"]: null;
            if (imageCol != null)
                imageCol.Visible = false;
        }
       
        private void ConfigurePropertyColumns()
        {
            try
            {
                if (dgvProperties == null || dgvProperties.Columns == null || dgvProperties.Columns.Count == 0)
                    return;

                if (dgvProperties.InvokeRequired)
                {
                    dgvProperties.Invoke(new Action(ConfigurePropertyColumns));
                    return;
                }

                // Use safer column access
                var propertyIdCol = dgvProperties.Columns.Contains("PropertyId") ? dgvProperties.Columns["PropertyId"] : null;
                if (propertyIdCol != null)
                    propertyIdCol.Visible = false;

                var titleCol = dgvProperties.Columns.Contains("Title") ? dgvProperties.Columns["Title"] : null;
                if (titleCol != null)
                {
                    titleCol.HeaderText = "Title";
                    titleCol.Width = 200;
                }

                var sellerNameCol = dgvProperties.Columns.Contains("SellerName") ? dgvProperties.Columns["SellerName"] : null;
                if (sellerNameCol != null)
                {
                    sellerNameCol.HeaderText = "Seller";
                    sellerNameCol.Width = 150;
                }

                var descriptionCol = dgvProperties.Columns.Contains("Description") ? dgvProperties.Columns["Description"] : null;
                if (descriptionCol != null)
                {
                    descriptionCol.HeaderText = "Description";
                    descriptionCol.Width = 200;
                }

                var propertyTypeCol = dgvProperties.Columns.Contains("PropertyType") ? dgvProperties.Columns["PropertyType"] : null;
                if (propertyTypeCol != null)
                {
                    propertyTypeCol.HeaderText = "Type";
                    propertyTypeCol.Width = 100;
                }

                var addressCol = dgvProperties.Columns.Contains("Address") ? dgvProperties.Columns["Address"] : null;
                if (addressCol != null)
                {
                    addressCol.HeaderText = "Address";
                    addressCol.Width = 200;
                }

                var priceCol = dgvProperties.Columns.Contains("Price") ? dgvProperties.Columns["Price"] : null;
                if (priceCol != null)
                {
                    priceCol.HeaderText = "Price";
                    priceCol.Width = 120;
                }

                var bedroomsCol = dgvProperties.Columns.Contains("Bedrooms") ? dgvProperties.Columns["Bedrooms"] : null;
                if (bedroomsCol != null)
                {
                    bedroomsCol.HeaderText = "Bedrooms";
                    bedroomsCol.Width = 80;
                }

                var bathroomsCol = dgvProperties.Columns.Contains("Bathrooms") ? dgvProperties.Columns["Bathrooms"] : null;
                if (bathroomsCol != null)
                {
                    bathroomsCol.HeaderText = "Bathrooms";
                    bathroomsCol.Width = 80;
                }

                var areaCol = dgvProperties.Columns.Contains("Area") ? dgvProperties.Columns["Area"] : null;
                if (areaCol != null)
                {
                    areaCol.HeaderText = "Area";
                    areaCol.Width = 100;
                }

                var statusCol = dgvProperties.Columns.Contains("Status") ? dgvProperties.Columns["Status"] : null;
                if (statusCol != null)
                {
                    statusCol.HeaderText = "Status";
                    statusCol.Width = 100;
                }

                var createdDateCol = dgvProperties.Columns.Contains("CreatedDate") ? dgvProperties.Columns["CreatedDate"] : null;
                if (createdDateCol != null)
                {
                    createdDateCol.HeaderText = "Created Date";
                    createdDateCol.Width = 120;
                }
                if (dgvProperties.Columns.Contains("ImagePath"))
                {
                    dgvProperties.Columns["ImagePath"].Visible = false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in ConfigurePropertyColumns: {ex.Message}");
            }
        }

        private UserViewModel GetSelectedUser()
        {
            // Check if a row is selected normally
            if (dgvUsers.SelectedRows.Count > 0)
            {
                var row = dgvUsers.SelectedRows[0];
                return _userRepo.GetUserById(Convert.ToInt32(row.Cells["UserId"].Value));
            }

            // Check if checkbox is checked
            foreach (DataGridViewRow row in dgvUsers.Rows)
            {
                if (row.Cells["colSelect"].Value != null &&
                    Convert.ToBoolean(row.Cells["colSelect"].Value))
                {
                    return _userRepo.GetUserById(Convert.ToInt32(row.Cells["UserId"].Value));
                }
            }

            return null;
        }

        private PropertyViewModel GetSelectedProperty()
        {
            if (dgvProperties.SelectedRows.Count == 0)
                return null;

            var selectedRow = dgvProperties.SelectedRows[0];
            if (selectedRow.DataBoundItem == null)
                return null;

            try
            {
                var propertyId = Convert.ToInt32(selectedRow.Cells["PropertyId"].Value);
                var property = _propertyRepo.GetPropertyById(propertyId);
                if (property == null)
                    return null;

                // Get seller name
                var user = _userRepo.GetUserById(property.SellerId);
                return new PropertyViewModel
                {
                    PropertyId = property.PropertyId,
                    SellerId = property.SellerId,
                    SellerName = user?.Username ?? "Unknown",
                    Title = property.Title,
                    Description = property.Description,
                    PropertyType = property.PropertyType,
                    Address = property.Address,
                    Price = property.Price,
                    Bedrooms = property.Bedrooms,
                    Bathrooms = property.Bathrooms,
                    Area = property.Area,
                    Status = property.Status,
                    CreatedDate = property.CreatedDate,
                    ModifiedDate = property.ModifiedDate
                };
            }
            catch
            {
                return null;
            }
        }
        private void OnAddUserClick(object sender, EventArgs e)
        {
            using (var form = new UserForm())
            {
                if (form.ShowDialog(this) == DialogResult.OK && form.UserSaved)
                {
                    LoadUsers();
                    lblUsersStatus.Text = "User added successfully!";
                    lblUsersStatus.ForeColor = Color.Green;
                }
            }
        }
        private void OnEditUserClick(object sender, EventArgs e)
        {
            //Count selected checkboxes
            int checkedCount = 0;
            int selectedUserId = 0;

            foreach (DataGridViewRow row in dgvUsers.Rows)
            {
                if (row.Cells["colSelect"].Value != null &&
                    Convert.ToBoolean(row.Cells["colSelect"].Value) == true)
                {
                    checkedCount++;
                    selectedUserId = Convert.ToInt32(row.Cells["UserId"].Value);
                }
            }

            // If more than one → STOP
            if (checkedCount > 1)
            {
                MessageBox.Show(
                    "Please select ONLY ONE user to edit.",
                    "Too Many Selected",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            //If exactly 1 checkbox → edit THAT user
            if (checkedCount == 1)
            {
                var user = _userRepo.GetUserById(selectedUserId);

                using (var form = new UserForm(user))
                {
                    if (form.ShowDialog(this) == DialogResult.OK && form.UserSaved)
                    {
                        LoadUsers();
                        lblUsersStatus.Text = "User updated successfully!";
                        lblUsersStatus.ForeColor = Color.Green;
                    }
                }

                return;
            }

            // If zero checkbox → fallback to row selection
            var fallbackUser = GetSelectedUser();
            if (fallbackUser == null)
            {
                MessageBox.Show("Please select a user to edit.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var form = new UserForm(fallbackUser))
            {
                if (form.ShowDialog(this) == DialogResult.OK && form.UserSaved)
                {
                    LoadUsers();
                    lblUsersStatus.Text = "User updated successfully!";
                    lblUsersStatus.ForeColor = Color.Green;
                }
            }
        }
        private void OnDeleteUserClick(object sender, EventArgs e)
        {
            // 1. MULTI-DELETE via Checkboxes
            var selectedIds = new List<int>();

            foreach (DataGridViewRow row in dgvUsers.Rows)
            {
                if (row.Cells["colSelect"].Value != null &&
                    Convert.ToBoolean(row.Cells["colSelect"].Value) == true)
                {
                    string role = row.Cells["UserRole"].Value.ToString();
                    int id = Convert.ToInt32(row.Cells["UserId"].Value);

                    if (role == "Admin")
                    {
                        MessageBox.Show("Admin accounts cannot be deleted.", "Not Allowed",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    selectedIds.Add(id);
                }
            }

            if (selectedIds.Count > 0)
            {
                // MULTI DELETE CONFIRM
                var result = MessageBox.Show(
                    $"Delete {selectedIds.Count} selected users?",
                    "Confirm Delete",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    foreach (int id in selectedIds)
                        _userRepo.DeleteUser(id);

                    LoadUsers();
                    lblUsersStatus.Text = "Selected users deleted successfully!";
                    lblUsersStatus.ForeColor = Color.Green;
                }

                return;
            }
            var user = GetSelectedUser();
            if (user == null)
            {
                MessageBox.Show("Please select a user to delete.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (user.UserRole == "Admin")
            {
                MessageBox.Show("Admin accounts cannot be deleted.",
                    "Operation Not Allowed",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Are you sure you want to delete '{user.Username}'?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                try
                {
                    if (_userRepo.DeleteUser(user.UserId))
                    {
                        LoadUsers();
                        lblUsersStatus.Text = "User deleted successfully!";
                        lblUsersStatus.ForeColor = Color.Green;
                    }
                    else
                    {
                        lblUsersStatus.Text = "Failed to delete user.";
                        lblUsersStatus.ForeColor = Color.Firebrick;
                    }
                }
                catch (Exception ex)
                {
                    lblUsersStatus.Text = $"Error deleting user: {ex.Message}";
                    lblUsersStatus.ForeColor = Color.Firebrick;
                }
            }
        }
        private void OnResetUsersClick(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to delete ALL users except the first? This action cannot be undone.",
                "Confirm Reset",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    if (_userRepo.DeleteAllUsersExceptFirst())
                    {
                        LoadUsers();
                        lblUsersStatus.Text = "All users deleted successfully!";
                        lblUsersStatus.ForeColor = Color.Green;
                    }
                    else
                    {
                        lblUsersStatus.Text = "Failed to delete users.";
                        lblUsersStatus.ForeColor = Color.Firebrick;
                    }
                }
                catch (Exception ex)
                {
                    lblUsersStatus.Text = $"Error deleting users: {ex.Message}";
                    lblUsersStatus.ForeColor = Color.Firebrick;
                }
            }
        }
        private void OnAddPropertyClick(object sender, EventArgs e)
        {
            // Get first seller ID for default (admin mode)
            var sellers = _userRepo.GetAllUsers().Where(u => u.UserRole == "Seller").ToList();
            if (sellers.Count == 0)
            {
                MessageBox.Show("No sellers found. Please create a seller account first.", "No Sellers", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var form = new AddPropertyForm(sellers[0].UserId, null, true))
            {
                if (form.ShowDialog(this) == DialogResult.OK && form.PropertyAdded)
                {
                    LoadProperties();
                    lblPropertiesStatus.Text = "Property added successfully!";
                    lblPropertiesStatus.ForeColor = Color.Green;
                }
            }
        }

        private void OnEditPropertyClick(object sender, EventArgs e)
        {

            var propertyViewModel = GetSelectedProperty();
            if (propertyViewModel == null)
            {
                MessageBox.Show("Please select a property to edit.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Get the full property object from the repository
            var property = _propertyRepo.GetPropertyById(propertyViewModel.PropertyId);
            if (property == null)
            {
                MessageBox.Show("Property not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Pass the property to AddPropertyForm for editing, isAdminMode = true
            using (var form = new AddPropertyForm(property.SellerId, property, true))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    LoadProperties();
                    lblPropertiesStatus.Text = "Property updated successfully!";
                    lblPropertiesStatus.ForeColor = Color.Green;
                }
            }
        }
        private void OnDeletePropertyClick(object sender, EventArgs e)
        {
            var propertyViewModel = GetSelectedProperty();
            if (propertyViewModel == null)
            {
                MessageBox.Show("Please select a property to delete.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete property '{propertyViewModel.Title}'?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    if (_propertyRepo.DeleteProperty(propertyViewModel.PropertyId))
                    {
                        LoadProperties();
                        lblPropertiesStatus.Text = "Property deleted successfully!";
                        lblPropertiesStatus.ForeColor = Color.Green;
                    }
                    else
                    {
                        lblPropertiesStatus.Text = "Failed to delete property.";
                        lblPropertiesStatus.ForeColor = Color.Firebrick;
                    }
                }
                catch (Exception ex)
                {
                    lblPropertiesStatus.Text = $"Error deleting property: {ex.Message}";
                    lblPropertiesStatus.ForeColor = Color.Firebrick;
                }
            }
        }
        private void OnResetPropertiesClick(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to delete ALL properties? This action cannot be undone.",
                "Confirm Reset",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    if (_propertyRepo.DeleteAllProperties())
                    {
                        LoadProperties();
                        lblPropertiesStatus.Text = "All properties deleted successfully!";
                        lblPropertiesStatus.ForeColor = Color.Green;
                    }
                    else
                    {
                        lblPropertiesStatus.Text = "Failed to delete properties.";
                        lblPropertiesStatus.ForeColor = Color.Firebrick;
                    }
                }
                catch (Exception ex)
                {
                    lblPropertiesStatus.Text = $"Error deleting all properties: {ex.Message}";
                    lblPropertiesStatus.ForeColor = Color.Firebrick;
                }
            }
        }
        private Image LoadThumbnail(string imagePath)
        {
            try
            {
                if (!string.IsNullOrEmpty(imagePath))
                {
                    string fullPath = Path.Combine(Application.StartupPath, imagePath);
                    if (File.Exists(fullPath))
                    {
                        using (var img = Image.FromFile(fullPath))
                        {
                            return new Bitmap(img, new Size(80, 60));
                        }
                    }
                }
                Bitmap bmp = new Bitmap(80, 60);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.LightGray);
                    using (Font f = new Font("Arial", 8))
                    {
                        var rect = new RectangleF(0, 0, 80, 60);
                        var sf = new StringFormat
                        {
                            Alignment = StringAlignment.Center,
                            LineAlignment = StringAlignment.Center
                        };
                        g.DrawString("No Photo", f, Brushes.Black, rect, sf);
                    }
                }
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        private void ShowFullImage(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
            {
                MessageBox.Show("No image for this property.", "Image", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string fullPath = Path.Combine(Application.StartupPath, imagePath);
            if (!File.Exists(fullPath))
            {
                MessageBox.Show("Image file not found:\n" + fullPath, "Image", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var frm = new Form())
            {
                frm.Text = "Property Image";
                frm.StartPosition = FormStartPosition.CenterParent;
                frm.Size = new Size(800, 600);

                var pb = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = Image.FromFile(fullPath)
                };

                frm.Controls.Add(pb);
                frm.ShowDialog(this);
            }
        }
        private void dgvProperties_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            var grid = (DataGridView)sender;
            if (grid.Columns[e.ColumnIndex].Name == "Photo")
            {
                var row = grid.Rows[e.RowIndex];
                string imagePath = row.Cells["ImagePath"].Value as string;
                ShowFullImage(imagePath);
            }
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}

