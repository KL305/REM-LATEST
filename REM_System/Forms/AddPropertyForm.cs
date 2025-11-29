using REM_System.Data;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;

namespace REM_System.Forms
{
    public partial class AddPropertyForm : Form
    {
        private TextBox txtTitle;
        private TextBox txtDescription;
        private ComboBox cmbPropertyType;
        private TextBox txtAddress;
        private NumericUpDown numPrice;
        private NumericUpDown numBedrooms;
        private NumericUpDown numBathrooms;
        private NumericUpDown numArea;
        private ComboBox cmbStatus;
        private Button btnSave;
        private Button btnCancel;
        private Label lblStatus;
        private Label lblTitle;
        private Label lblSeller;
        private Label lblPropertyTitle;
        private Label lblPropertyType;
        private Label lblDescription;
        private Label lblAddress;
        private Label lblPrice;
        private Label lblBedrooms;
        private Label lblBathrooms;
        private Label lblArea;
        private Label lblStatusLabel;
        private ComboBox cmbSeller;

        private readonly bool _isAdminMode;
        private readonly int _currentSellerId;
        private Property _editingProperty;
        private string _imagePath;
        private readonly bool _isEditMode;

        public bool PropertyAdded { get; private set; } = false;

        public AddPropertyForm(int sellerId, Property property = null, bool isAdminMode = false)
        {
            InitializeComponent();
            _isAdminMode = isAdminMode;
            _currentSellerId = sellerId;
            _editingProperty = property;

            if (_isAdminMode)
            {
                // Admin: show and populate seller ComboBox
                cmbSeller.Visible = true;
                cmbSeller.Enabled = true;
                var sellers = new UserRepository().GetAllUsers().Where(u => u.UserRole == "Seller").ToList();
                cmbSeller.DataSource = sellers;
                cmbSeller.DisplayMember = "Username";
                cmbSeller.ValueMember = "UserId";
                if (property != null)
                    cmbSeller.SelectedValue = property.SellerId;
            }
            else
            {
                // Seller: hide ComboBox, always use their own ID
                cmbSeller.Visible = false;
                cmbSeller.Enabled = false;
            }

            // If editing, load property data into fields
            if (_editingProperty != null)
            {
                lblTitle.Text = "Edit Property";
                btnSave.Text = "Update Property";
                txtTitle.Text = _editingProperty.Title;
                txtDescription.Text = _editingProperty.Description;
                cmbPropertyType.Text = _editingProperty.PropertyType;
                txtAddress.Text = _editingProperty.Address;
                numPrice.Value = _editingProperty.Price;
                numBedrooms.Value = _editingProperty.Bedrooms ?? 0;
                numBathrooms.Value = _editingProperty.Bathrooms ?? 0;
                numArea.Value = _editingProperty.Area ?? 0;
                cmbStatus.Text = _editingProperty.Status;
                // Set seller selection if admin
                if (_isAdminMode)
                    cmbSeller.SelectedValue = _editingProperty.SellerId;

                // Status options for editing
                cmbStatus.Items.Clear();
                cmbStatus.Items.AddRange(new[] { "Available", "Sold", "Pending" });
                cmbStatus.Enabled = true;
                if (property != null && !string.IsNullOrEmpty(property.Status))
                    cmbStatus.SelectedItem = property.Status;
                else
                    cmbStatus.SelectedItem = "Available";
            }
            else
            {
                lblTitle.Text = "Add New Property";
                btnSave.Text = "Add Property";
                // Default status for new property
                cmbStatus.Items.Clear();
                cmbStatus.Items.Add("Available");
                cmbStatus.SelectedItem = "Available";
                cmbStatus.Enabled = false;
            }
        }
        private void LoadSellers()
        {
            try
            {
                var userRepo = new UserRepository();
                var allUsers = userRepo.GetAllUsers();
                var sellers = allUsers.Where(u => u.UserRole == "Seller").ToList();

                cmbSeller.Items.Clear();
                foreach (var seller in sellers)
                {
                    cmbSeller.Items.Add(new { SellerId = seller.UserId, SellerName = seller.Username });
                }

                if (cmbSeller.Items.Count > 0)
                {
                    cmbSeller.DisplayMember = "SellerName";
                    cmbSeller.ValueMember = "SellerId";
                    cmbSeller.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading sellers: {ex.Message}");
            }
        }

        private void LoadPropertyData(Property property)
        {
            txtTitle.Text = property.Title;
            cmbPropertyType.SelectedItem = property.PropertyType;
            txtDescription.Text = property.Description;
            txtAddress.Text = property.Address;
            numPrice.Value = property.Price;
            numBedrooms.Value = property.Bedrooms ?? 0;
            numBathrooms.Value = property.Bathrooms ?? 0;
            numArea.Value = property.Area ?? 0;
            cmbStatus.SelectedItem = property.Status;

            _imagePath = property.ImagePath;

            if (!string.IsNullOrEmpty(_imagePath))
            {
                string fullPath = Path.Combine(Application.StartupPath, _imagePath);
                if (File.Exists(fullPath))
                {
                    pictureBoxImage.ImageLocation = fullPath;
                }
                else
                {
                    pictureBoxImage.Image = null;
                }
            }
            else
            {
                pictureBoxImage.Image = null;
            }

            if (_isAdminMode && cmbSeller.Items.Count > 0)
            {
                // Find and select the seller
                for (int i = 0; i < cmbSeller.Items.Count; i++)
                {
                    dynamic item = cmbSeller.Items[i];
                    if (item.SellerId == property.SellerId)
                    {
                        cmbSeller.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            var title = txtTitle.Text.Trim();
            var propertyType = Convert.ToString(cmbPropertyType.SelectedItem);
            var price = numPrice.Value;

            if (string.IsNullOrWhiteSpace(title))
            {
                lblStatus.Text = "Please enter a title.";
                return;
            }

            if (price <= 0)
            {
                lblStatus.Text = "Please enter a valid price.";
                return;
            }

            int sellerId = _isAdminMode
                ? (int)cmbSeller.SelectedValue
                : _currentSellerId;

            try
            {
                var repo = new PropertyRepository();
                Property property;

                if (_editingProperty != null)
                {
                    // UPDATE
                    property = _editingProperty;
                    property.SellerId = sellerId;
                    property.Title = title;
                    property.Description = txtDescription.Text.Trim();
                    property.PropertyType = propertyType;
                    property.Address = txtAddress.Text.Trim();
                    property.Price = price;
                    property.Bedrooms = numBedrooms.Value > 0 ? (int?)numBedrooms.Value : null;
                    property.Bathrooms = numBathrooms.Value > 0 ? (int?)numBathrooms.Value : null;
                    property.Area = numArea.Value > 0 ? (decimal?)numArea.Value : null;
                    property.Status = Convert.ToString(cmbStatus.SelectedItem);
                    property.ImagePath = _imagePath; // << save image path

                    bool success;
                    if (_isAdminMode)
                    {
                        success = repo.UpdatePropertyAdmin(property);
                    }
                    else
                    {
                        success = repo.UpdateProperty(property);
                    }

                    if (success)
                    {
                        PropertyAdded = true;
                        DialogResult = DialogResult.OK;
                    }
                    else
                    {
                        lblStatus.Text = "Failed to update property.";
                    }
                }
                else
                {
                    // CREATE
                    property = new Property
                    {
                        SellerId = sellerId,
                        Title = title,
                        Description = txtDescription.Text.Trim(),
                        PropertyType = propertyType,
                        Address = txtAddress.Text.Trim(),
                        Price = price,
                        Bedrooms = numBedrooms.Value > 0 ? (int?)numBedrooms.Value : null,
                        Bathrooms = numBathrooms.Value > 0 ? (int?)numBathrooms.Value : null,
                        Area = numArea.Value > 0 ? (decimal?)numArea.Value : null,
                        Status = cmbStatus.SelectedItem != null
                            ? Convert.ToString(cmbStatus.SelectedItem)
                            : "Available",
                        ImagePath = _imagePath // << save image path
                    };

                    var propertyId = repo.CreateProperty(property);
                    if (propertyId > 0)
                    {
                        PropertyAdded = true;
                        DialogResult = DialogResult.OK;
                    }
                    else
                    {
                        lblStatus.Text = "Failed to add property.";
                    }
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Error: {ex.Message}";
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }

        private void cmbStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
        }

        private void AddPropertyForm_Load(object sender, EventArgs e)
        {
        }

        private void btnBrowseImage_Click_1(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string sourcePath = ofd.FileName;
                    string ext = Path.GetExtension(sourcePath);
                    string fileName = "prop_" + Guid.NewGuid() + ext;

                    string folder = Path.Combine(Application.StartupPath, "images");
                    Directory.CreateDirectory(folder);

                    string destPath = Path.Combine(folder, fileName);
                    File.Copy(sourcePath, destPath, true);

                    _imagePath = Path.Combine("images", fileName);

                    pictureBoxImage.ImageLocation = destPath;
                }
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            int sellerId = _isAdminMode
                ? (int)cmbSeller.SelectedValue
                : _currentSellerId;

            var property = new Property
            {
                PropertyId = _editingProperty?.PropertyId ?? 0, // Use existing ID if editing
                SellerId = sellerId,
                Title = txtTitle.Text.Trim(),
                Description = txtDescription.Text.Trim(),
                PropertyType = cmbPropertyType.Text.Trim(),
                Address = txtAddress.Text.Trim(),
                Price = decimal.TryParse(numPrice.Text, out var price) ? price : 0,
                Bedrooms = int.TryParse(numBedrooms.Text, out var bedrooms) ? bedrooms : (int?)null,
                Bathrooms = int.TryParse(numBathrooms.Text, out var bathrooms) ? bathrooms : (int?)null,
                Area = decimal.TryParse(numArea.Text, out var area) ? area : (decimal?)null,
                Status = cmbStatus.SelectedItem?.ToString() ?? "Available",
            };

            var repo = new PropertyRepository();
            bool success;
            if (_editingProperty != null)
                success = repo.UpdatePropertyAdmin(property); // Update existing property
            else
                success = repo.CreateProperty(property) > 0;  // Add new property

            if (success)
            {
                DialogResult = DialogResult.OK;
            }
            else
            {
                MessageBox.Show("Failed to save property.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
