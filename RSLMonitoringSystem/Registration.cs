using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using System.IO;
using System.Linq.Expressions;

namespace RSLMonitoringSystem
{
    public partial class Registration : Form
    {

        //DataTable table = new DataTable();
        bool _photoChanged = false;
        bool _isLoading = false;

        public Registration()
        {
            InitializeComponent();
        }

        private void Registration_Load(object sender, EventArgs e)
        {
            txtLastName.TextChanged += Utils.AutoCapitalize;
            txtFirstName.TextChanged += Utils.AutoCapitalize;
            txtMiddleName.TextChanged += Utils.AutoCapitalize;
            txtSuffix.TextChanged += Utils.AutoCapitalize;
            textBox9.TextChanged += Utils.AutoCapitalize;  // Role
            textBox10.TextChanged += Utils.AutoCapitalize;  // Location of Work
            txtEmergencyName.TextChanged += Utils.AutoCapitalize;

            LoadDepartmentsIntoComboBox();

            if (this.Tag != null)   //check if there's an ID passed to us
            {
                string idToLoad = this.Tag.ToString();
                textBox1.Text = idToLoad;  //put the ID in the box so the LoadSpecificEmployee method can find this
                textBox1.ReadOnly = true;
                LoadSpecificEmployee(idToLoad); //Call existing method to load from SQL
            }

            else
            {
                // new employee auto-generate
                textBox1.Text = GenerateEmployeeID().ToString();
                textBox1.ReadOnly = true;   // user can't type on the box
            }
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            dateTimePicker1.CustomFormat = "MM/dd/yyyy";
        }

        private void dateTimePicker1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Back)
            {
                dateTimePicker1.CustomFormat = "";
            }
        }

        private bool IsInputInvalid()
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text) || string.IsNullOrWhiteSpace(txtLastName.Text) ||
                string.IsNullOrWhiteSpace(txtFirstName.Text) || string.IsNullOrWhiteSpace(txtMiddleName.Text) ||
                string.IsNullOrWhiteSpace(cmbGender.Text) || string.IsNullOrWhiteSpace(textBox5.Text) ||
                string.IsNullOrWhiteSpace(textBox6.Text)  || string.IsNullOrWhiteSpace(textBox9.Text) ||
                string.IsNullOrWhiteSpace(textBox10.Text) || string.IsNullOrWhiteSpace(cmbEmploymentStatus.Text) ||
                string.IsNullOrWhiteSpace(cmbCiviltStatus.Text))
            {
                MessageBox.Show("Please fill-in all important fields", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return true;
            }   

            //trappings for photo
            if (pictureBox1.Image == null)
            {
                MessageBox.Show("Please upload an employee photo.", "Missing Photo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return true;
            }

            return false;
        }

        private bool DoesEmployeeExist()
        {
           // using (SqlConnection con = new SqlConnection(@"Data Source=DTC-MAIN\SQLEXPRESS;Initial Catalog=monitoringdb;Integrated Security=True")
            using (SqlConnection con = DB.Open())
            {
                //con.Open();
                SqlCommand checkID = new SqlCommand("SELECT COUNT(*) FROM employeetab WHERE employeeid = @id", con);
                checkID.Parameters.AddWithValue("@id", int.Parse(textBox1.Text));
                int idExists = (int)checkID.ExecuteScalar();

                if (idExists > 0)
                {
                    MessageBox.Show("This Employee ID is already taken. Please use a unique ID.", "Duplicate ID", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    //con.Close();
                    return true;
                }
            }
            return false;
        }
        
        private bool IsEmployeeMissing()
        {
            //if (string.IsNullOrWhiteSpace(textBox1.Text))
            //{
            //    MessageBox.Show("Please enter or select an Employee ID to update", "Missing ID", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            //    return true;
            //}

            //using (SqlConnection con = new SqlConnection(@"Data Source=DTC-MAIN\SQLEXPRESS;Initial Catalog=monitoringdb;Integrated Security=True"))
            using (SqlConnection con = DB.Open())
            {
                //con.Open();
                SqlCommand checkID = new SqlCommand("SELECT COUNT(*) FROM employeetab WHERE employeeid = @id", con);
                checkID.Parameters.AddWithValue("@id", int.Parse(textBox1.Text));
                int count = (int)checkID.ExecuteScalar();

                if (count == 0)
                {
                    MessageBox.Show("This Employee ID does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    //con.Close();
                    return true;
                }
                
            }
            return false;
        }

        private bool HasUnsavedPhoto()
        {
            if (_photoChanged)
            {
                DialogResult result = MessageBox.Show("You have uploaded a photo that has not been saved or updated yet.\n\nDo you want to continue without saving the photo?", "Unsaved Photo", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                return result == DialogResult.No;       // return true = stop action
            }

            return false;
        }

       
        private void btnSave_Click(object sender, EventArgs e)
        {
            if (IsInputInvalid()) return;
            if (DoesEmployeeExist()) return;       

            string sql = @"INSERT INTO employeetab
                           (EmployeeID, LastName, FirstName, MiddleName, Suffix,
                            Dob, Gender, Phone, Email,
                            Department, HeadOfDepartment, Role, Location,
                            EmploymentStatus, CivilStatus, DateHired,
                            GSIS_No, pagIBIG_No, PhilHealth_No, TIN,
                            EmergencyContactName, EmergencyContactPhone, Photo)
                            VALUES
                            (@id, @last, @first, @mid, @suf,
                            @dob, @gender, @phone, @email,
                            @dept, @head, @role, @loc,
                            @status, @civilstatus, @hired,
                            @gsis, @pagibig, @philhealth, @tin,
                            @emergencyName, @emergencyPhone, @photo)";

            try
            {
                //using (SqlConnection con = new SqlConnection(@"Data Source=DTC-MAIN\SQLEXPRESS;Initial Catalog=monitoringdb;Integrated Security=True"))
                using (SqlConnection con = DB.Open())
                {
                    //con.Open();

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        // --- BASIC INFO ---
                        cmd.Parameters.AddWithValue("@id", int.Parse(textBox1.Text)); // Employee ID

                        // New Split Names
                        cmd.Parameters.AddWithValue("@last", txtLastName.Text.Trim());
                        cmd.Parameters.AddWithValue("@first", txtFirstName.Text.Trim());
                        cmd.Parameters.AddWithValue("@mid", txtMiddleName.Text.Trim());
                        cmd.Parameters.AddWithValue("@suf", string.IsNullOrWhiteSpace(txtSuffix.Text) ? (object)DBNull.Value : txtSuffix.Text.Trim());

                        cmd.Parameters.AddWithValue("@dob", dateTimePicker1.Value);
                        cmd.Parameters.AddWithValue("@gender", cmbGender.Text); // Ideally change this to cmbGender later
                        cmd.Parameters.AddWithValue("@phone", textBox5.Text);
                        cmd.Parameters.AddWithValue("@email", textBox6.Text);

                        // --- WORK DETAILS ---                       
                        cmd.Parameters.AddWithValue("@dept",string.IsNullOrWhiteSpace(cmbDepartment.Text) || 
                            cmbDepartment.Text == "(Select Department)" ? (object)DBNull.Value : cmbDepartment.Text);   // allows empty field on Department
                        cmd.Parameters.AddWithValue("@head",string.IsNullOrWhiteSpace(txtHeadOfDepartment.Text) || 
                            txtHeadOfDepartment.Text == "(None)" ? (object)DBNull.Value : txtHeadOfDepartment.Text);    // allows empty field on HeadOfDepartment
                        cmd.Parameters.AddWithValue("@role", textBox9.Text);
                        cmd.Parameters.AddWithValue("@loc", textBox10.Text);

                        // New Professional Fields
                        cmd.Parameters.AddWithValue("@status", cmbEmploymentStatus.Text);
                        cmd.Parameters.AddWithValue("@civilstatus", cmbCiviltStatus.Text);
                        cmd.Parameters.AddWithValue("@hired", dtpDateHired.Value);

                        // --- GOVERNMENT IDs (Handle empty boxes gracefully) ---
                        // We use (object)DBNull.Value if the text is empty, so SQL gets a real NULL.
                        cmd.Parameters.AddWithValue("@gsis", string.IsNullOrWhiteSpace(txtGSIS.Text) ? (object)DBNull.Value : txtGSIS.Text);
                        cmd.Parameters.AddWithValue("@pagibig", string.IsNullOrWhiteSpace(txtPagIBIG.Text) ? (object)DBNull.Value : txtPagIBIG.Text);
                        cmd.Parameters.AddWithValue("@philhealth", string.IsNullOrWhiteSpace(txtPhilHealth.Text) ? (object)DBNull.Value : txtPhilHealth.Text);
                        cmd.Parameters.AddWithValue("@tin", string.IsNullOrWhiteSpace(txtTIN.Text) ? (object)DBNull.Value : txtTIN.Text);

                        // --- EMERGENCY CONTACT ---
                        cmd.Parameters.AddWithValue("@emergencyName", txtEmergencyName.Text);
                        cmd.Parameters.AddWithValue("@emergencyPhone", txtEmergencyPhone.Text);

                        // Photo
                        byte[] photoBytes = GetPhotoBytes();
                        SqlParameter photoParam = new SqlParameter("@photo", SqlDbType.VarBinary, -1);
                        photoParam.Value = (photoBytes != null) ? (object)photoBytes : DBNull.Value;
                        cmd.Parameters.Add(photoParam);
                        //cmd.Parameters.AddWithValue("@photo", photoBytes != null ? (object)photoBytes : DBNull.Value);

                        // Execute!
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Record Saved Succesfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _photoChanged = false;
                ClearAllFields();
                

            }

            catch (Exception ex)
            {
                MessageBox.Show("Database Error:" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

       
        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (IsEmployeeMissing()) return;
            if (IsInputInvalid()) return;

            string sql = @"UPDATE employeetab SET
                            LastName = @last,
                            FirstName = @first,
                            MiddleName = @mid,
                            Suffix = @suf,
                            Dob = @dob,
                            Gender = @gender,
                            Phone = @phone,
                            Email = @email,
                            Department = @dept,
                            HeadOfDepartment = @head,
                            Role = @role,
                            Location = @loc,
                            EmploymentStatus = @status,
                            CivilStatus = @civilstatus,
                            DateHired = @hired,
                            GSIS_No = @gsis,
                            pagIBIG_No = @pagibig,
                            PhilHealth_No = @philhealth,
                            TIN = @tin,
                            EmergencyContactName = @emergencyName,
                            EmergencyContactPhone = @emergencyPhone,
                            Photo = @photo
                           WHERE EmployeeID = @id";

            try
            {
                //using (SqlConnection con = new SqlConnection(@"Data Source=DTC-MAIN\SQLEXPRESS;Initial Catalog=monitoringdb;Integrated Security=True"))
                using (SqlConnection con = DB.Open())
                {
                    //con.Open();

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        // --- BASIC INFO ---
                        cmd.Parameters.AddWithValue("@id", int.Parse(textBox1.Text)); // Employee ID

                        // New Split Names
                        cmd.Parameters.AddWithValue("@last", txtLastName.Text.Trim());
                        cmd.Parameters.AddWithValue("@first", txtFirstName.Text.Trim());
                        cmd.Parameters.AddWithValue("@mid", txtMiddleName.Text.Trim());
                        cmd.Parameters.AddWithValue("@suf", string.IsNullOrWhiteSpace(txtSuffix.Text) ? (object)DBNull.Value : txtSuffix.Text.Trim());

                        cmd.Parameters.AddWithValue("@dob", dateTimePicker1.Value);
                        cmd.Parameters.AddWithValue("@gender", cmbGender.Text); // Ideally change this to cmbGender later
                        cmd.Parameters.AddWithValue("@phone", textBox5.Text);
                        cmd.Parameters.AddWithValue("@email", textBox6.Text);

                        // --- WORK DETAILS ---
                        cmd.Parameters.AddWithValue("@dept", string.IsNullOrWhiteSpace(cmbDepartment.Text) ||   
                            cmbDepartment.Text == "(Select Department)" ? (object)DBNull.Value : cmbDepartment.Text);   // allows empty field on Department
                        cmd.Parameters.AddWithValue("@head", string.IsNullOrWhiteSpace(txtHeadOfDepartment.Text) || 
                            txtHeadOfDepartment.Text == "(None)" ? (object)DBNull.Value : txtHeadOfDepartment.Text);    // allows empty field on HeadOfDepartment
                        cmd.Parameters.AddWithValue("@role", textBox9.Text);
                        cmd.Parameters.AddWithValue("@loc", textBox10.Text);

                        // New Professional Fields
                        cmd.Parameters.AddWithValue("@status", cmbEmploymentStatus.Text);
                        cmd.Parameters.AddWithValue("@civilstatus", cmbCiviltStatus.Text);
                        cmd.Parameters.AddWithValue("@hired", dtpDateHired.Value);

                        // --- GOVERNMENT IDs (Handle empty boxes gracefully) ---
                        // We use (object)DBNull.Value if the text is empty, so SQL gets a real NULL.
                        cmd.Parameters.AddWithValue("@gsis", string.IsNullOrWhiteSpace(txtGSIS.Text) ? (object)DBNull.Value : txtGSIS.Text);
                        cmd.Parameters.AddWithValue("@pagibig", string.IsNullOrWhiteSpace(txtPagIBIG.Text) ? (object)DBNull.Value : txtPagIBIG.Text);
                        cmd.Parameters.AddWithValue("@philhealth", string.IsNullOrWhiteSpace(txtPhilHealth.Text) ? (object)DBNull.Value : txtPhilHealth.Text);
                        cmd.Parameters.AddWithValue("@tin", string.IsNullOrWhiteSpace(txtTIN.Text) ? (object)DBNull.Value : txtTIN.Text);

                        // --- EMERGENCY CONTACT ---
                        cmd.Parameters.AddWithValue("@emergencyName", txtEmergencyName.Text);
                        cmd.Parameters.AddWithValue("@emergencyPhone", txtEmergencyPhone.Text);

                        //Photo
                        byte[] photoBytes = GetPhotoBytes();
                        SqlParameter photoParam = new SqlParameter("@photo", SqlDbType.VarBinary, -1);
                        photoParam.Value = (photoBytes != null) ? (object)photoBytes : DBNull.Value;
                        cmd.Parameters.Add(photoParam);
                        //byte[] photoBytes = GetPhotoBytes();
                        //cmd.Parameters.AddWithValue("@photo", photoBytes != null ? (object)photoBytes : DBNull.Value);

                        // Execute!
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Record Updated Succesfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _photoChanged = false;              

            }

            catch (Exception ex)
            {
                MessageBox.Show("Database Error:" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
       
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            //if (string.IsNullOrWhiteSpace(textBox1.Text))
            //{
            //    MessageBox.Show("Please select an employee from the list to delete", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            //    return;
            //}

            if (IsEmployeeMissing()) return;

            DialogResult dialogResult = MessageBox.Show("Are you sure you want to permanently delete this employee record?",
                "Confirm Deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (dialogResult == DialogResult.Yes)
            {
                try
                {                   
                    using (SqlConnection con = DB.Open())
                    {
                        

                        // clear the employee as head of department
                        int empID = int.Parse(textBox1.Text);
                        using (SqlCommand clearHead = new SqlCommand(
                        "UPDATE departmenttab SET HeadEmployeeID = NULL " +
                        "WHERE HeadEmployeeID = @id", con))
                        {
                            clearHead.Parameters.AddWithValue("@id", empID);
                            clearHead.ExecuteNonQuery();
                        }

                        // deletes the employee
                        using (SqlCommand cnn = new SqlCommand("DELETE FROM employeetab WHERE employeeid=@employeeid", con))
                        {
                            cnn.Parameters.AddWithValue("@employeeid", int.Parse(textBox1.Text));
                            cnn.ExecuteNonQuery();

                        }

                    }

                    MessageBox.Show("Record Deleted Successfully", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ClearAllFields();   //clear all fields after clicking delete button
                    
                }

                catch (SqlException ex) when (ex.Number == 547)  // catches FK violation specifically
                {
                    // friendly message instead of raw SQL error
                    MessageBox.Show(
                        "Cannot delete this employee because they have existing linked records\n" +
                        "(e.g. leave requests, points, or other related data).\n\n" +
                        "Please remove those records first before deleting the employee.",
                        "Cannot Delete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                catch (Exception ex)
                {
                    MessageBox.Show("Error: " + ex.Message);
                }
            }
        }

        private void btnNew_Click(object sender, EventArgs e)
        {
            if (HasUnsavedPhoto()) return;
            ClearAllFields();

            //textBox1.Text = "";
            //txtLastName.Text = "";
            //txtFirstName.Text = "";
            //txtMiddleName.Text = "";
            //txtSuffix.Text = "";
            //cmbGender.SelectedIndex = -1;
            //textBox5.Text = "";
            //textBox6.Text = "";
            ////textBox7.Text = "";
            ////textBox8.Text = "";
            //textBox9.Text = "";
            //textBox10.Text = "";
            //cmbEmploymentStatus.SelectedIndex = -1;
            //cmbCiviltStatus.SelectedIndex = -1;
            //txtGSIS.Text = "";
            //txtPagIBIG.Text = "";
            //txtPhilHealth.Text = "";
            //txtTIN.Text = "";
            //txtEmergencyName.Text = "";
            //txtEmergencyPhone.Text = "";
            //pictureBox1.Image = null;
            //_photoChanged = false;

            //textBox1.ReadOnly = false;
        }

        private void ClearAllFields()
        {
            //textBox1.Text = string.Empty;   // Employee ID
            textBox1.Text = GenerateEmployeeID().ToString();  
            textBox1.ReadOnly = true;

            txtLastName.Text = string.Empty;
            txtFirstName.Text = string.Empty;
            txtMiddleName.Text = string.Empty;
            txtSuffix.Text = string.Empty;
            textBox5.Text = string.Empty;   // Phone
            textBox6.Text = string.Empty;   // Email
            textBox9.Text = string.Empty;   // Role
            textBox10.Text = string.Empty;   // Location
            txtGSIS.Text = string.Empty;
            txtPagIBIG.Text = string.Empty;
            txtPhilHealth.Text = string.Empty;
            txtTIN.Text = string.Empty;
            txtEmergencyName.Text = string.Empty;
            txtEmergencyPhone.Text = string.Empty;
            txtHeadOfDepartment.Text = string.Empty;

            cmbGender.SelectedIndex = -1;
            cmbDepartment.SelectedIndex = 0;  // back to "(Select Department)"
            cmbEmploymentStatus.SelectedIndex = -1;
            cmbCiviltStatus.SelectedIndex = -1;

            dateTimePicker1.Value = DateTime.Today;
            dtpDateHired.Value = DateTime.Today;

            pictureBox1.Image = null;
            _photoChanged = false;
            //textBox1.ReadOnly = false;  // allow entering a new Employee ID

            //dataGridView1.ClearSelection();
        }

        private void btnDisplay_Click(object sender, EventArgs e)
        {
            if (HasUnsavedPhoto()) return;       

            EmployeeList listForm = new EmployeeList();
            //this.Hide();    // not close but only hides

            if (listForm.ShowDialog() == DialogResult.OK)   //open as a dialog waiting for other to finish
            {
                string idToLoad = listForm.SelectedEmployeeID;  //load data if user picked
                textBox1.Text = idToLoad;
                LoadSpecificEmployee(idToLoad);
            }

            //this.Show();    //back to visible when EmployeeList closes

        }

        private void LoadSpecificEmployee(string id)
        {
            using (SqlConnection con = DB.Open())
            {
                //con.Open();
                SqlCommand cmd = new SqlCommand("SELECT EmployeeID, LastName, FirstName, MiddleName, Suffix, " +
                    "Dob, Gender, Phone, Email, Department, HeadOfDepartment, Role, Location, " +
                    "EmploymentStatus, CivilStatus, DateHired, GSIS_No, pagIBIG_No, PhilHealth_No, TIN, " +
                    "EmergencyContactName, EmergencyContactPhone, Photo " +
                    "FROM employeetab WHERE EmployeeID = @id", con);
                cmd.Parameters.AddWithValue("@id", id);
                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    textBox1.Text = dr["EmployeeID"].ToString();
                    txtLastName.Text = dr["LastName"].ToString();
                    txtFirstName.Text = dr["FirstName"].ToString();
                    txtMiddleName.Text = dr["MiddleName"].ToString();
                    txtSuffix.Text = dr["Suffix"].ToString();

                    if (dr["Dob"] != DBNull.Value)
                        dateTimePicker1.Value = Convert.ToDateTime(dr["Dob"]);

                    cmbGender.Text = dr["Gender"].ToString();
                    textBox5.Text = dr["Phone"].ToString();
                    textBox6.Text = dr["Email"].ToString();
                    //textBox7.Text = dr["Department"].ToString();
                    //textBox8.Text = dr["HeadOfDepartment"].ToString();
                    cmbDepartment.Text = dr["Department"].ToString();
                    txtHeadOfDepartment.Text = dr["HeadOfDepartment"].ToString();
                    textBox9.Text = dr["Role"].ToString();
                    textBox10.Text = dr["Location"].ToString();

                    cmbEmploymentStatus.Text = dr["EmploymentStatus"].ToString();
                    cmbCiviltStatus.Text = dr["CivilStatus"].ToString();

                    if (dr["DateHired"] != DBNull.Value)
                        dtpDateHired.Value = Convert.ToDateTime(dr["DateHired"]);

                    txtGSIS.Text = dr["GSIS_No"].ToString();
                    txtPagIBIG.Text = dr["PagIBIG_No"].ToString();
                    txtPhilHealth.Text = dr["PhilHealth_No"].ToString();
                    txtTIN.Text = dr["TIN"].ToString();
                    txtEmergencyName.Text = dr["EmergencyContactName"].ToString();
                    txtEmergencyPhone.Text = dr["EmergencyContactPhone"].ToString();

                    pictureBox1.Image = null;
                    _photoChanged = false;
                    if (dr["Photo"] != DBNull.Value)
                    {
                        byte[] photoBytes = (byte[])dr["Photo"];
                        using(MemoryStream ms = new MemoryStream(photoBytes))
                        {
                            pictureBox1.Image = Image.FromStream (ms);
                        }
                    }

                    //else
                    //{
                    //    pictureBox1.Image = null; 
                    //}

                    textBox1.ReadOnly = true;

                }
            }
        }

        private int GenerateEmployeeID()
        {
            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT ISNULL(MAX(EmployeeID), 0) + 1 FROM employeetab", con);
                return (int)cmd.ExecuteScalar();
            }

        }

        

        // This method loads departments into the dropdown
        private void LoadDepartmentsIntoComboBox()
        {
            _isLoading = true;

            using (SqlConnection con = DB.Open())
            {
                SqlDataAdapter da = new SqlDataAdapter("SELECT DepartmentID, DepartmentName FROM departmenttab ORDER BY DepartmentName", con);

                DataTable dt = new DataTable();
                da.Fill(dt);

                // add a blank option at the top
                DataRow blank = dt.NewRow();
                blank["DepartmentID"] = DBNull.Value;
                blank["DepartmentName"] = "(Select Department)";
                dt.Rows.InsertAt(blank, 0);

                cmbDepartment.DataSource = dt;
                cmbDepartment.DisplayMember = "DepartmentName";
                cmbDepartment.ValueMember = "DepartmentID";
                cmbDepartment.SelectedIndex = 0;
            }

            _isLoading = false;

        }

        // auto-fill cmbHeadOfDepartment linked to cmbDeparment
        private void cmbDepartment_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isLoading) return;

            txtHeadOfDepartment.Text = "";

            if (cmbDepartment.SelectedValue == null || cmbDepartment.SelectedValue == DBNull.Value) return;

            int deptID = Convert.ToInt32(cmbDepartment.SelectedValue);

            using (SqlConnection con = DB.Open())
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT ISNULL(e.LastName + ', ' + e.FirstName, '(None)') AS HeadName " + 
                    "FROM departmenttab d " + 
                    "LEFT JOIN employeetab e ON d.HeadEmployeeID = e.EmployeeID " + 
                    "WHERE d.DepartmentID = @id", con);

                cmd.Parameters.AddWithValue("@id", deptID);
                object result = cmd.ExecuteScalar();

                txtHeadOfDepartment.Text = result != null ? result.ToString() : "(None)";
            }

        }

        private byte[] GetPhotoBytes()
        {
            if (pictureBox1.Image == null)
                return null;

            try
            {


                using (Bitmap bmp = new Bitmap(pictureBox1.Image))
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                    //pictureBox1.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                    return ms.ToArray();
                }
            }

            catch
            {
                return null;
            }
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
                ofd.Title = "Select Employee Photo";

                if(ofd.ShowDialog() == DialogResult.OK)
                {
                    pictureBox1.Image = Image.FromFile(ofd.FileName);
                    _photoChanged = true;
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if(HasUnsavedPhoto())
            {
                e.Cancel = true;    
                return;
            }
            base.OnFormClosing(e);

        }

    }
}
