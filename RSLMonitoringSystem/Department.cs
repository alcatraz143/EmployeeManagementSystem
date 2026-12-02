using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RSLMonitoringSystem
{
    public partial class Department : Form
    {
        private int _selectedDepartmentID = -1;

        public Department()
        {
            InitializeComponent();
        }

        private void Department_Load(object sender, EventArgs e)
        {
            txtDepartment.TextChanged += Utils.AutoCapitalize;

            LoadEmployeesIntoComboBox();
            LoadDepartments();
        }

        // ─── FILL HEAD COMBOBOX FROM EMPLOYEES ───────────────────────────────
        private void LoadEmployeesIntoComboBox()
        {
            // We want to SHOW the employee's full name but STORE their ID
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
                blank["FullName"] = "(None)";
                dt.Rows.InsertAt(blank, 0);

                cmbHeadOfDepartment.DataSource = dt;
                cmbHeadOfDepartment.DisplayMember = "FullName";   // what the user sees
                cmbHeadOfDepartment.ValueMember = "EmployeeID"; // what gets saved to DB
                cmbHeadOfDepartment.SelectedIndex = 0;
            }
        }

        // ─── LOAD GRID ───────────────────────────────────────────────────────
        private void LoadDepartments()
        {
            using (SqlConnection con = DB.Open())
            {
                // Join to get the head's name instead of just the ID
                SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT d.DepartmentID, d.DepartmentName, " +
                    "ISNULL(e.LastName + ', ' + e.FirstName, '(None)') AS HeadName " +
                    "FROM departmenttab d " +
                    "LEFT JOIN employeetab e ON d.HeadEmployeeID = e.EmployeeID " +
                    "ORDER BY d.DepartmentName", con);

                DataTable dt = new DataTable();
                da.Fill(dt);
                dgDepartmentList.DataSource = dt;

                // Rename column headers
                dgDepartmentList.Columns["DepartmentID"].HeaderText = "ID";
                dgDepartmentList.Columns["DepartmentName"].HeaderText = "Department Name";
                dgDepartmentList.Columns["HeadName"].HeaderText = "Head of Department";

                // Hide columns not needed in the grid
                dgDepartmentList.Columns["DepartmentID"].Visible = false;

                dgDepartmentList.Columns["DepartmentID"].Width = 50;

                dgDepartmentList.ColumnHeadersDefaultCellStyle.BackColor = Color.Red;
                dgDepartmentList.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                dgDepartmentList.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft Sans Serif", 9f, FontStyle.Bold);
                dgDepartmentList.EnableHeadersVisualStyles = false;  // required or the style won't apply
                dgDepartmentList.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgDepartmentList.ReadOnly = true;
                dgDepartmentList.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgDepartmentList.AllowUserToAddRows = false;
                dgDepartmentList.ClearSelection();

                // Hide columns not needed in the grid
                dgDepartmentList.Columns["DepartmentID"].Visible = false;
            }
        }

        //clear all fields
        private void ClearFields()
        {
            _selectedDepartmentID = -1;
            txtDepartment.Text = string.Empty;
            cmbHeadOfDepartment.SelectedIndex = 0; // back to "(None)"
            dgDepartmentList.ClearSelection();
        }

        //Clicking a row auti-fills the field
        private void dgDepartmentList_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dgDepartmentList.Rows[e.RowIndex];

            // Guard: skip if the row has no valid DepartmentID (e.g. empty grid)
            if (row.Cells["DepartmentID"].Value == null ||
                row.Cells["DepartmentID"].Value == DBNull.Value) return;

            _selectedDepartmentID = Convert.ToInt32(row.Cells["DepartmentID"].Value);
            txtDepartment.Text = row.Cells["DepartmentName"].Value.ToString();

            // We need to look up the HeadEmployeeID from the DB to set the ComboBox
            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT HeadEmployeeID FROM departmenttab WHERE DepartmentID = @id", con);
                cmd.Parameters.AddWithValue("@id", _selectedDepartmentID);
                object result = cmd.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                {
                    // No head assigned — reset to "(None)" which is index 0
                    cmbHeadOfDepartment.SelectedIndex = 0;
                }

                else
                {
                    cmbHeadOfDepartment.SelectedValue = Convert.ToInt32(result);
                }

                // Match the stored ID back to the ComboBox
                //cmbHeadOfDepartment.SelectedValue =
                //    (result == DBNull.Value || result == null) ? DBNull.Value : result;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDepartment.Text))
            {
                MessageBox.Show("Please enter a Department Name.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Get the selected employee ID (null if "(None)" was picked)
            object headID = cmbHeadOfDepartment.SelectedValue;
            object headParam = (headID == null || headID == DBNull.Value)
                ? (object)DBNull.Value
                : Convert.ToInt32(headID);

            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO departmenttab (DepartmentName, HeadEmployeeID) " +
                    "VALUES (@name, @head)", con);
                cmd.Parameters.AddWithValue("@name", txtDepartment.Text.Trim());
                cmd.Parameters.AddWithValue("@head", headParam);

                try
                {
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Department saved successfully!", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ClearFields();
                    LoadDepartments();
                }
                catch (SqlException ex) when (ex.Number == 2627) // unique constraint
                {
                    MessageBox.Show("That department name already exists.", "Duplicate",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (_selectedDepartmentID == -1)
            {
                MessageBox.Show("Please select a department from the list first.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtDepartment.Text))
            {
                MessageBox.Show("Please enter a Department Name.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            object headID = cmbHeadOfDepartment.SelectedValue;
            object headParam = (headID == null || headID == DBNull.Value)
                ? (object)DBNull.Value
                : Convert.ToInt32(headID);

            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "UPDATE departmenttab SET DepartmentName = @name, HeadEmployeeID = @head " +
                    "WHERE DepartmentID = @id", con);
                cmd.Parameters.AddWithValue("@name", txtDepartment.Text.Trim());
                cmd.Parameters.AddWithValue("@head", headParam);
                cmd.Parameters.AddWithValue("@id", _selectedDepartmentID);
                //cmd.ExecuteNonQuery();

                try
                {
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Department updated!", "Success",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ClearFields();
                    LoadDepartments();
                }
                catch (SqlException ex) when (ex.Number == 2627)
                {
                    MessageBox.Show("That department name already exists.", "Duplicate",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedDepartmentID == -1)
            {
                MessageBox.Show("Please select a department to delete.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to delete this department?",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlCommand cmd = new SqlCommand(
                        "DELETE FROM departmenttab WHERE DepartmentID = @id", con);
                    cmd.Parameters.AddWithValue("@id", _selectedDepartmentID);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Department deleted.", "Deleted",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadDepartments();
            }
        }



        private void btnNew_Click(object sender, EventArgs e)
        {
            ClearFields();
        }

    }
}
