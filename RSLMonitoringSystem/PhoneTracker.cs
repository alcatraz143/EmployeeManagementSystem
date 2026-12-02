using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using InTheHand.Net.Sockets;

namespace RSLMonitoringSystem
{
    public partial class PhoneTracker : Form
    {
        private List<BluetoothDeviceInfo> _pairedPhones = new List<BluetoothDeviceInfo>();
        private Color _statusColor = Color.Gray;     // color of the circle
        private bool _loadingList = false;           // true while we fill the list, so selecting does not trigger tracking

        public PhoneTracker()
        {
            InitializeComponent();
        }

        private async void PhoneTracker_Load(object sender, EventArgs e)
        {
            // Listen to the monitor. It keeps running even when this window is closed.
            PhoneMonitor.StateChanged += ShowState;

            // The sound checkbox controls the monitor's sound
            chkSound.Checked = PhoneMonitor.SoundEnabled;
            chkSound.CheckedChanged += (s, args) => PhoneMonitor.SoundEnabled = chkSound.Checked;

            ShowState();     // show the current status right away

            await LoadPairedPhonesAsync();
            if (IsDisposed) return;

            // If the saved phone is no longer paired, forget it
            string savedAddress = Properties.Settings.Default.PhoneAddress;
            if (!string.IsNullOrEmpty(savedAddress))
            {
                SelectSavedPhone(savedAddress);

                if (cboPhones.SelectedIndex < 0 && _pairedPhones.Count > 0)
                    PhoneMonitor.Unlink();
            }

            //// Select the saved phone in the list (the monitor is already tracking it)
            //string savedAddress = Properties.Settings.Default.PhoneAddress;
            //if (!string.IsNullOrEmpty(savedAddress))
            //{
            //    SelectSavedPhone(savedAddress);

            //    if (cboPhones.SelectedIndex < 0)
            //        lblDetails.Text = "Your saved phone was not found. Please pair it in Windows, then select it from the list.";
            //}
        }

        // Stop listening when this window closes. The monitor itself keeps running.
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            PhoneMonitor.StateChanged -= ShowState;
            base.OnFormClosed(e);
        }

        // Shows the monitor's current status on this form
        private void ShowState()
        {
            string phoneName = Properties.Settings.Default.PhoneName;

            string lastSeen = (PhoneMonitor.LastSeen == DateTime.MinValue)
                ? "not yet"
                : PhoneMonitor.LastSeen.ToString("hh:mm:ss tt");

            switch (PhoneMonitor.State)
            {
                case PhoneState.Near:
                    SetPhoneStatus("Phone: NEAR", Color.Green);
                    break;
                case PhoneState.Away:
                    SetPhoneStatus("Phone: AWAY", Color.Red);
                    break;
                case PhoneState.NoReply:
                    SetPhoneStatus("Phone: No reply...", Color.Orange);
                    break;
                case PhoneState.Checking:
                    SetPhoneStatus("Phone: Checking...", Color.Gray);
                    break;
                default:
                    SetPhoneStatus("No Phone Selected", Color.Gray);
                    lblDetails.Text = "Select your phone from the list.";
                    return;
            }

            lblDetails.Text = phoneName + "\nLast seen: " + lastSeen;
        }

        private void picPhoneStatus_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;   // smooth edges
            using (SolidBrush brush = new SolidBrush(_statusColor))
            {
                e.Graphics.FillEllipse(brush, 2, 2, picPhoneStatus.Width - 5, picPhoneStatus.Height - 5);
            }
        }

        private void SetPhoneStatus(string text, Color color)
        {
            _statusColor = color;
            lblPhoneStatus.Text = text;
            picPhoneStatus.Invalidate();     // redraw the circle
        }

        // Finds the phones already paired with this PC and fills the drop-down list
        private async Task LoadPairedPhonesAsync()
        {
            try
            {
                // Search in the background so the window does not freeze
                List<BluetoothDeviceInfo> found = await Task.Run(() =>
                {
                    using (BluetoothClient client = new BluetoothClient())
                    {
                        return client.DiscoverDevices(255, true, true, false).ToList();
                    }
                });

                if (IsDisposed) return;

                _loadingList = true;
                _pairedPhones = found;
                cboPhones.Items.Clear();
                foreach (BluetoothDeviceInfo device in found)
                    cboPhones.Items.Add(device.DeviceName);
                _loadingList = false;

                if (found.Count == 0)
                    lblDetails.Text = "No paired devices found. Pair the phone in Windows first.";
            }
            catch (Exception)
            {
                _loadingList = false;
                lblDetails.Text = "Bluetooth is not available. Please turn it on and reopen this window.";
            }
        }

        // Selects the previously saved phone in the list
        private void SelectSavedPhone(string savedAddress)
        {
            _loadingList = true;
            for (int i = 0; i < _pairedPhones.Count; i++)
            {
                if (_pairedPhones[i].DeviceAddress.ToString() == savedAddress)
                {
                    cboPhones.SelectedIndex = i;
                    break;
                }
            }
            _loadingList = false;
        }

        private void cboPhones_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loadingList || cboPhones.SelectedIndex < 0) return;

            BluetoothDeviceInfo phone = _pairedPhones[cboPhones.SelectedIndex];

            // Save the choice, so the app remembers it next time
            Properties.Settings.Default.PhoneName = phone.DeviceName;
            Properties.Settings.Default.PhoneAddress = phone.DeviceAddress.ToString();
            Properties.Settings.Default.Save();

            PhoneMonitor.Start();     // start checking the newly selected phone
        }

        // "Check Now" restarts the check right away
        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(Properties.Settings.Default.PhoneAddress))
            {
                lblDetails.Text = "Please select your phone from the list first.";
                return;
            }

            PhoneMonitor.Start();
        }

        private void btnClearHistory_Click(object sender, EventArgs e)
        {

        }

        private void btnUnlink_Click(object sender, EventArgs e)
        {
            _loadingList = true;
            cboPhones.SelectedIndex = -1;       // clear the drop-down
            cboPhones.Refresh();                // redraw it right now, not later when the mouse touches it
            _loadingList = false;

            PhoneMonitor.Unlink();              // then forget the phone
        }
    }
}