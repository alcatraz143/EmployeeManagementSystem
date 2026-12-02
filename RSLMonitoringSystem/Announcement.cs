using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RSLMonitoringSystem
{
    public partial class Announcement : Form
    {
        private int _selectedAnnouncementID = -1;
        private bool _photoChanged = false;
        private Image _defaultPhoto;  // holds the default image set in the Designer

        // Holds the full table so Search can filter without re-querying the DB
        DataTable dtAnnouncements = new DataTable();

        public Announcement()
        {
            InitializeComponent();
        }

        private void Announcement_Load(object sender, EventArgs e)
        {
            txtTitle.TextChanged += Utils.AutoCapitalize;

            //pbAnnouncementPhoto.SizeMode = PictureBoxSizeMode.Zoom;  // prevents image distortion
            _defaultPhoto = pbAnnouncementPhoto.Image;  // save the Designer image before anything overwrites it
            pbAnnouncementPhoto.SizeMode = PictureBoxSizeMode.Zoom;
            pbAnnouncementPhoto.BackColor = SystemColors.Control;

            dtpExpiry.MinDate = DateTime.Today;  // can't pick a past expiry date

            LoadAnnouncements();
        }

        // ─── LOAD GRID ───────────────────────────────────────────────────────
        private void LoadAnnouncements()
        {
            using (SqlConnection con = DB.Open())
            {
                // Pinned announcements float to the top, then sorted by newest
                SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT AnnouncementID, Title, Content, ExpiryDate, " +
                    "IsPinned, DatePosted " +
                    "FROM announcementtab " +
                    "ORDER BY IsPinned DESC, DatePosted DESC", con);

                dtAnnouncements.Clear();
                da.Fill(dtAnnouncements);
                dgAnnouncement.DataSource = dtAnnouncements;

                // Rename column headers
                dgAnnouncement.Columns["AnnouncementID"].HeaderText = "ID";
                dgAnnouncement.Columns["ExpiryDate"].HeaderText = "Expiry Date";
                dgAnnouncement.Columns["IsPinned"].HeaderText = "Pinned";
                dgAnnouncement.Columns["DatePosted"].HeaderText = "Date Posted";

                // Format date columns
                dgAnnouncement.Columns["ExpiryDate"].DefaultCellStyle.Format = "MM/dd/yyyy";
                dgAnnouncement.Columns["DatePosted"].DefaultCellStyle.Format = "MM/dd/yyyy";

                // Hide columns not needed in the grid
                dgAnnouncement.Columns["AnnouncementID"].Visible = false;
                dgAnnouncement.Columns["Content"].Visible = false;

                dgAnnouncement.ColumnHeadersDefaultCellStyle.BackColor = Color.Red;
                dgAnnouncement.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                dgAnnouncement.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft Sans Serif", 9f, FontStyle.Bold);
                dgAnnouncement.EnableHeadersVisualStyles = false;  // required or the style won't apply
                dgAnnouncement.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgAnnouncement.ReadOnly = true;
                dgAnnouncement.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgAnnouncement.AllowUserToAddRows = false;
                dgAnnouncement.AllowUserToDeleteRows = false;
                dgAnnouncement.ClearSelection();
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            string keyword = txtSearch.Text.Trim().Replace("'", "''");  // escape single quotes for RowFilter

            DataView dv = dtAnnouncements.DefaultView;

            if (string.IsNullOrWhiteSpace(keyword))
                dv.RowFilter = string.Empty;
            else
                dv.RowFilter = string.Format("Title LIKE '%{0}%' OR Content LIKE '%{0}%'", keyword);

            dgAnnouncement.DataSource = dv;
        }

        // ─── CLICKING A ROW AUTO-FILLS THE FIELDS ────────────────────────────
        private void dgAnnouncement_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dgAnnouncement.Rows[e.RowIndex];

            // Guard: skip if the row has no valid AnnouncementID (e.g. empty grid)
            if (row.Cells["AnnouncementID"].Value == null ||
                row.Cells["AnnouncementID"].Value == DBNull.Value) return;

            _selectedAnnouncementID = Convert.ToInt32(row.Cells["AnnouncementID"].Value);

            txtTitle.Text = row.Cells["Title"].Value.ToString();
            txtContent.Text = row.Cells["Content"].Value.ToString();
            chkPinned.Checked = Convert.ToBoolean(row.Cells["IsPinned"].Value);

            if (row.Cells["ExpiryDate"].Value != null && row.Cells["ExpiryDate"].Value != DBNull.Value)
            {
                DateTime expiry = Convert.ToDateTime(row.Cells["ExpiryDate"].Value);
                dtpExpiry.Value = expiry < DateTime.Today ? DateTime.Today : expiry;  // clamp old dates to today
            }

            // Load photo separately — avoids pulling binary data on every grid refresh
            LoadPhotoFromDB(_selectedAnnouncementID);
            _photoChanged = false;
        }

        private void LoadPhotoFromDB(int announcementID)
        {
            pbAnnouncementPhoto.Image = _defaultPhoto;

            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT Photo FROM announcementtab WHERE AnnouncementID = @id", con);
                cmd.Parameters.AddWithValue("@id", announcementID);

                object result = cmd.ExecuteScalar();

                if (result != null && result != DBNull.Value)
                {
                    byte[] photoBytes = (byte[])result;
                    using (MemoryStream ms = new MemoryStream(photoBytes))
                    {
                        pbAnnouncementPhoto.Image = Image.FromStream(ms);
                    }
                }
            }
        }

        // ─── PHOTO ───────────────────────────────────────────────────────────
        private void btnBrowsePhoto_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
                ofd.Title = "Select Announcement Photo";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    pbAnnouncementPhoto.Image = Image.FromFile(ofd.FileName);
                    _photoChanged = true;
                }
            }
        }

        private void btnRemovePhoto_Click(object sender, EventArgs e)
        {
            pbAnnouncementPhoto.Image = _defaultPhoto; 
            _photoChanged = true;
        }

        private byte[] GetPhotoBytes()
        {
            if (pbAnnouncementPhoto.Image == null)
                return null;

            try
            {
                using (Bitmap bmp = new Bitmap(pbAnnouncementPhoto.Image))
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Jpeg);
                    return ms.ToArray();
                }
            }
            catch
            {
                return null;
            }
        }

        //clear all fields
        private void ClearFields()
        {
            _selectedAnnouncementID = -1;
            _photoChanged = false;

            txtTitle.Text = string.Empty;
            txtContent.Text = string.Empty;
            dtpExpiry.Value = DateTime.Today;
            chkPinned.Checked = false;
            pbAnnouncementPhoto.Image = _defaultPhoto;

            dgAnnouncement.ClearSelection();
        }

        private void btnNew_Click(object sender, EventArgs e)
        {
            ClearFields();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Please enter a Title.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtContent.Text))
            {
                MessageBox.Show("Please enter the Content.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO announcementtab (Title, Content, ExpiryDate, IsPinned, Photo, DatePosted) " +
                    "VALUES (@title, @content, @expiry, @pinned, @photo, GETDATE())", con);

                cmd.Parameters.AddWithValue("@title", txtTitle.Text.Trim());
                cmd.Parameters.AddWithValue("@content", txtContent.Text.Trim());
                cmd.Parameters.AddWithValue("@expiry", dtpExpiry.Value.Date);
                cmd.Parameters.AddWithValue("@pinned", chkPinned.Checked);

                // Photo allows NULL if no photo was selected
                byte[] photoBytes = GetPhotoBytes();
                SqlParameter photoParam = new SqlParameter("@photo", SqlDbType.VarBinary, -1);
                photoParam.Value = (photoBytes != null) ? (object)photoBytes : DBNull.Value;
                cmd.Parameters.Add(photoParam);

                try
                {
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Announcement saved successfully!", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ClearFields();
                    LoadAnnouncements();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Database Error: " + ex.Message, "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }



        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (_selectedAnnouncementID == -1)
            {
                MessageBox.Show("Please select an announcement from the list first.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Please enter a Title.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtContent.Text))
            {
                MessageBox.Show("Please enter the Content.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "UPDATE announcementtab SET " +
                    "Title = @title, Content = @content, ExpiryDate = @expiry, " +
                    "IsPinned = @pinned, Photo = @photo " +
                    "WHERE AnnouncementID = @id", con);

                cmd.Parameters.AddWithValue("@title", txtTitle.Text.Trim());
                cmd.Parameters.AddWithValue("@content", txtContent.Text.Trim());
                cmd.Parameters.AddWithValue("@expiry", dtpExpiry.Value.Date);
                cmd.Parameters.AddWithValue("@pinned", chkPinned.Checked);
                cmd.Parameters.AddWithValue("@id", _selectedAnnouncementID);

                byte[] photoBytes = GetPhotoBytes();
                SqlParameter photoParam = new SqlParameter("@photo", SqlDbType.VarBinary, -1);
                photoParam.Value = (photoBytes != null) ? (object)photoBytes : DBNull.Value;
                cmd.Parameters.Add(photoParam);

                try
                {
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Announcement updated successfully!", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    _photoChanged = false;
                    ClearFields();
                    LoadAnnouncements();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Database Error: " + ex.Message, "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }



        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedAnnouncementID == -1)
            {
                MessageBox.Show("Please select an announcement to delete.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to delete this announcement?",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlCommand cmd = new SqlCommand(
                        "DELETE FROM announcementtab WHERE AnnouncementID = @id", con);
                    cmd.Parameters.AddWithValue("@id", _selectedAnnouncementID);

                    try
                    {
                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Announcement deleted.", "Deleted",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        ClearFields();
                        LoadAnnouncements();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Database Error: " + ex.Message, "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        
    }
}
