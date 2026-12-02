using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace RSLMonitoringSystem
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void ClearAllFields()
        {
            txtUsername.Text = string.Empty;
            txtPassword.Text = string.Empty;
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            bool loginOk = false;

            try
            {
                using (SqlConnection con = DB.Open())
                using (SqlCommand cnn = new SqlCommand("SELECT PasswordHash FROM logintab WHERE Username = @user", con))
                {
                    cnn.Parameters.AddWithValue("@user", txtUsername.Text);

                    object result = cnn.ExecuteScalar();
                    string storedHash = (result == null || result == DBNull.Value) ? null : result.ToString();

                    loginOk = PasswordHasher.Verify(txtPassword.Text, storedHash);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Database Error:" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!loginOk)
            {
                MessageBox.Show(this, "Invalid Username or Password", "Login Failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ClearAllFields();
            this.Hide();

            DialogResult mainResult;
            using (Main mn = new Main())
            {
                mainResult = mn.ShowDialog();       // the code waits here until Main closes
            }

            if (mainResult == DialogResult.OK)      // the user pressed Logout
            {
                this.Show();                        // back to the login screen
                txtUsername.Focus();
            }
            else                                    // the user closed Main with the X
            {
                this.Close();                       // end the program
            }
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {

        }

        private void txtUsername_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if(string.IsNullOrWhiteSpace(txtPassword.Text))
                {
                    txtPassword.Focus();
                }

                else
                {
                    btnLogin.PerformClick();
                }

                e.SuppressKeyPress = true;
            }

            else if (e.KeyCode == Keys.Down)
            {
                txtPassword.Focus();    //move cursor to next box
                e.SuppressKeyPress = true;  //prevents ding sound when pressing Enter
            }
        }

        private void txtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnLogin.PerformClick();    //click login button manually
                e.SuppressKeyPress = true;
            }

            else if (e.KeyCode == Keys.Up)
            {
                txtUsername.Focus();
                e.SuppressKeyPress = true;
            }
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }
    }
}
