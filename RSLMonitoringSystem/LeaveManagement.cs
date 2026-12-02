using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RSLMonitoringSystem
{
    public partial class LeaveManagement : Form
    {
        private int _selectedLeaveID = -1;

        public LeaveManagement()
        {
            InitializeComponent();
        }

        private void LeaveManagement_Load(object sender, EventArgs e)
        {
            RoundCirleLabel();
            changeColorStatus();

            // Leave type items
            cmbLeaveType.Items.AddRange(new object[] {
                "Sick Leave", "Vacation Leave", "Emergency Leave", "Others"
            });
            cmbLeaveType.SelectedIndex = 0;

            // Auto-calculate days when dates change
            dtpDateFrom.ValueChanged += (s, ev) => CalculateDays();
            dtpDateTo.ValueChanged += (s, ev) => CalculateDays();

            // Remarks is admin-only — regular users shouldn't type here
            txtRemarks.ReadOnly = true;
            txtRemarks.BackColor = Color.FromArgb(255, 255, 224); // light yellow

            LoadEmployeesIntoComboBox();
            LoadLeaveRecords();
            CalculateDays();
        }

        //------------- Cover label with rounded box -------------------
        private void RoundCirleLabel()
        {
            Utils.MakeRoundedBadge(lblAdminOnly,
            Color.FromArgb(224, 224, 224),  // background — light grey
            Color.FromArgb(180, 180, 180),  // border — medium grey
            Color.FromArgb(85, 85, 85)      // text — dark grey
            );
        }

        // ─── LOAD EMPLOYEES INTO COMBOBOX ────────────────────────────────────
        private void LoadEmployeesIntoComboBox()
        {
            using (SqlConnection con = DB.Open())
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT EmployeeID, LastName + ', ' + FirstName AS FullName " +
                    "FROM employeetab ORDER BY LastName", con);

                DataTable dt = new DataTable();
                da.Fill(dt);

                // Add a blank row at the top so the field can be left empty
                DataRow blank = dt.NewRow();
                blank["EmployeeID"] = DBNull.Value;
                blank["FullName"] = "(Select Employee)";
                dt.Rows.InsertAt(blank, 0);

                cmbLeaveEmployee.DataSource = dt;
                cmbLeaveEmployee.DisplayMember = "FullName";
                cmbLeaveEmployee.ValueMember = "EmployeeID";
            }
        }

        // ─── AUTO-CALCULATE NUMBER OF DAYS ───────────────────────────────────
        private void CalculateDays()
        {
            int days = (dtpDateTo.Value.Date - dtpDateFrom.Value.Date).Days + 1;
            txtNumberDays.Text = days > 0 ? days.ToString() : "0";
        }

        // ─── LOAD LEAVE RECORDS INTO GRID ────────────────────────────────────
        private void LoadLeaveRecords()
        {
            using (SqlConnection con = DB.Open())
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT l.LeaveID, e.LastName + ', ' + e.FirstName AS EmployeeName, " +
                    "l.LeaveType, l.DateFrom, l.DateTo, l.NumberOfDays, " +
                    "l.Reason, l.Status, l.Remarks, l.DateFiled " +
                    "FROM leavetab l " +
                    "JOIN employeetab e ON l.EmployeeID = e.EmployeeID " +
                    "ORDER BY l.DateFiled DESC", con);

                DataTable dt = new DataTable();
                da.Fill(dt);
                dgLeaveRecords.DataSource = dt;

                // Rename headers
                dgLeaveRecords.Columns["LeaveID"].HeaderText = "ID";
                dgLeaveRecords.Columns["EmployeeName"].HeaderText = "Employee";
                dgLeaveRecords.Columns["LeaveType"].HeaderText = "Leave Type";
                dgLeaveRecords.Columns["DateFrom"].HeaderText = "Date From";
                dgLeaveRecords.Columns["DateTo"].HeaderText = "Date To";
                dgLeaveRecords.Columns["NumberOfDays"].HeaderText = "Days";
                dgLeaveRecords.Columns["DateFiled"].HeaderText = "Date Filed";

                // Format dates
                dgLeaveRecords.Columns["DateFrom"].DefaultCellStyle.Format = "MM/dd/yyyy";
                dgLeaveRecords.Columns["DateTo"].DefaultCellStyle.Format = "MM/dd/yyyy";
                dgLeaveRecords.Columns["DateFiled"].DefaultCellStyle.Format = "MM/dd/yyyy";

                // Hide columns not needed in the grid
                dgLeaveRecords.Columns["Reason"].Visible = false;
                dgLeaveRecords.Columns["Remarks"].Visible = false;
                dgLeaveRecords.Columns["LeaveID"].Visible = false;

                dgLeaveRecords.Columns["LeaveID"].Width = 40;
                dgLeaveRecords.Columns["NumberOfDays"].Width = 45;
                dgLeaveRecords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgLeaveRecords.Columns["LeaveID"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dgLeaveRecords.Columns["NumberOfDays"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;

                dgLeaveRecords.ColumnHeadersDefaultCellStyle.BackColor = Color.Red;
                dgLeaveRecords.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                dgLeaveRecords.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft Sans Serif", 9f, FontStyle.Bold);
                dgLeaveRecords.EnableHeadersVisualStyles = false;  // required or the style won't apply
                dgLeaveRecords.ReadOnly = true;
                dgLeaveRecords.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgLeaveRecords.AllowUserToAddRows = false;
                dgLeaveRecords.ClearSelection();
            }
        }

        // ─── CLICK ROW → AUTO-FILL FIELDS ────────────────────────────────────
        private void dgLeaveRecords_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dgLeaveRecords.Rows[e.RowIndex];
            if (row.Cells["LeaveID"].Value == null) return;

            _selectedLeaveID = Convert.ToInt32(row.Cells["LeaveID"].Value);

            // Fill fields from selected row
            cmbLeaveType.Text = row.Cells["LeaveType"].Value.ToString();
            dtpDateFrom.Value = Convert.ToDateTime(row.Cells["DateFrom"].Value);
            dtpDateTo.Value = Convert.ToDateTime(row.Cells["DateTo"].Value);
            txtReason.Text = row.Cells["Reason"].Value?.ToString() ?? "";
            txtRemarks.Text = row.Cells["Remarks"].Value?.ToString() ?? "";
            txtRemarks.ReadOnly = false; // admin can now edit remarks

            // Set employee in combobox
            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT EmployeeID FROM leavetab WHERE LeaveID = @id", con);
                cmd.Parameters.AddWithValue("@id", _selectedLeaveID);
                object result = cmd.ExecuteScalar();
                if (result != null)
                    cmbLeaveEmployee.SelectedValue = Convert.ToInt32(result);
            }
        }

        // ─── SAVE ─────────────────────────────────────────────────────────────
        private void btnSave_Click(object sender, EventArgs e)
        {
            if (cmbLeaveEmployee.SelectedValue == null || cmbLeaveEmployee.SelectedValue == DBNull.Value)
            {
                MessageBox.Show("Please select an employee.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (dtpDateTo.Value.Date < dtpDateFrom.Value.Date)
            {
                MessageBox.Show("Date To cannot be earlier than Date From.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO leavetab (EmployeeID, LeaveType, DateFrom, DateTo, " +
                    "NumberOfDays, Reason, Status, DateFiled) " +
                    "VALUES (@empID, @type, @from, @to, @days, @reason, 'Pending', GETDATE())", con);

                cmd.Parameters.AddWithValue("@empID", Convert.ToInt32(cmbLeaveEmployee.SelectedValue));
                cmd.Parameters.AddWithValue("@type", cmbLeaveType.Text);
                cmd.Parameters.AddWithValue("@from", dtpDateFrom.Value.Date);
                cmd.Parameters.AddWithValue("@to", dtpDateTo.Value.Date);
                cmd.Parameters.AddWithValue("@days", int.Parse(txtNumberDays.Text));
                cmd.Parameters.AddWithValue("@reason", txtReason.Text.Trim());

                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("Leave request filed successfully!", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearFields();
            LoadLeaveRecords();
        }

        // ─── APPROVE ──────────────────────────────────────────────────────────
        private void btnApprove_Click(object sender, EventArgs e)
        {
            if (_selectedLeaveID == -1)
            {
                MessageBox.Show("Please select a leave record first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            UpdateStatus("Approved");
        }

        // ─── REJECT ───────────────────────────────────────────────────────────
        private void btnReject_Click(object sender, EventArgs e)
        {
            if (_selectedLeaveID == -1)
            {
                MessageBox.Show("Please select a leave record first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            UpdateStatus("Rejected");
        }

        // ─── CANCEL ───────────────────────────────────────────────────────────
        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (_selectedLeaveID == -1)
            {
                MessageBox.Show("Please select a leave record first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            UpdateStatus("Cancelled");
        }

        // ─── DELETE ───────────────────────────────────────────────────────────
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedLeaveID == -1)
            {
                MessageBox.Show("Please select a leave record to delete.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to delete this leave record?",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlCommand cmd = new SqlCommand(
                        "DELETE FROM leavetab WHERE LeaveID = @id", con);
                    cmd.Parameters.AddWithValue("@id", _selectedLeaveID);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Leave record deleted.", "Deleted",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadLeaveRecords();
            }
        }

        // ─── UPDATE STATUS HELPER ─────────────────────────────────────────────
        private void UpdateStatus(string status)
        {
            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "UPDATE leavetab SET Status = @status, Remarks = @remarks " +
                    "WHERE LeaveID = @id", con);
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@remarks", txtRemarks.Text.Trim());
                cmd.Parameters.AddWithValue("@id", _selectedLeaveID);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show($"Leave {status}!", "Done",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearFields();
            LoadLeaveRecords();
        }

        // ─── NEW / CLEAR ──────────────────────────────────────────────────────
        private void btnNew_Click(object sender, EventArgs e)
        {
            ClearFields();
        }

        private void ClearFields()
        {
            _selectedLeaveID = -1;
            cmbLeaveType.SelectedIndex = 0;
            dtpDateFrom.Value = DateTime.Today;
            dtpDateTo.Value = DateTime.Today;
            txtReason.Text = string.Empty;
            txtRemarks.Text = string.Empty;
            txtRemarks.ReadOnly = true;
            CalculateDays();
            dgLeaveRecords.ClearSelection();

            if (cmbLeaveEmployee.Items.Count > 0)
                cmbLeaveEmployee.SelectedIndex = 0;
        }

        private void changeColorStatus()
        {
            dgLeaveRecords.DataBindingComplete += (s, ep) =>
            {
                foreach (DataGridViewRow row in dgLeaveRecords.Rows)
                {
                    if (row.Cells["Status"].Value == null) continue;

                    string status = row.Cells["Status"].Value.ToString();

                    switch (status)
                    {
                        case "Pending":
                            row.Cells["Status"].Style.BackColor = Color.FromArgb(255, 243, 205); // light yellow
                            row.Cells["Status"].Style.ForeColor = Color.FromArgb(133, 77, 14);   // dark orange
                            break;
                        case "Approved":
                            row.Cells["Status"].Style.BackColor = Color.FromArgb(209, 231, 221); // light green
                            row.Cells["Status"].Style.ForeColor = Color.FromArgb(20, 83, 45);    // dark green
                            break;
                        case "Rejected":
                            row.Cells["Status"].Style.BackColor = Color.FromArgb(248, 215, 218); // light red
                            row.Cells["Status"].Style.ForeColor = Color.FromArgb(114, 28, 36);   // dark red
                            break;
                        case "Cancelled":
                            row.Cells["Status"].Style.BackColor = Color.FromArgb(225, 225, 225); // light grey
                            row.Cells["Status"].Style.ForeColor = Color.FromArgb(80, 80, 80);    // dark grey
                            break;
                    }
                }
            };
        }

        
    }
}
