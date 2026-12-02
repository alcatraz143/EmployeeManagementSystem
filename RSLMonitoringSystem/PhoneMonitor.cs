using System;
using System.Linq;
using System.Media;
using System.Threading.Tasks;
using InTheHand.Net;
using InTheHand.Net.Bluetooth;
using InTheHand.Net.Sockets;

namespace RSLMonitoringSystem
{
    // The possible states of the phone link
    public enum PhoneState { NotLinked, Checking, Near, NoReply, Away }

    // Keeps checking the linked phone for as long as the app is open,
    // even when the Phone Tracker window is closed.
    // Main and Phone Tracker both listen to it, so they always show the same status.
    public static class PhoneMonitor
    {
        // Other forms subscribe to this, and it is raised after every check
        public static event Action StateChanged;

        public static PhoneState State { get; private set; } = PhoneState.NotLinked;
        public static DateTime LastSeen { get; private set; } = DateTime.MinValue;   // last time the phone answered
        public static bool SoundEnabled = true;                                      // ding when the phone goes AWAY

        private const int AwayAfterSeconds = 15;     // seconds of silence before AWAY
        private static int _trackingId = 0;          // changes on every Start/Stop, so an old loop stops itself
        private static DateTime _trackingStartedAt;  // when tracking began
        private static bool _wasAway = false;        // so we ding only once

        // Starts (or restarts) checking the phone saved in the settings
        public static async void Start()
        {
            string address = Properties.Settings.Default.PhoneAddress;

            if (string.IsNullOrEmpty(address))
            {
                _trackingId++;                       // stop any old loop
                SetState(PhoneState.NotLinked);
                return;
            }

            _trackingId++;
            int myId = _trackingId;                  // this loop's ticket number

            _trackingStartedAt = DateTime.Now;
            LastSeen = DateTime.MinValue;
            _wasAway = false;
            SetState(PhoneState.Checking);

            // NEW: make sure the saved phone is still paired with this PC.
            // If it was removed in Windows, forget it, so we do not report AWAY for a phone that is gone.
            bool stillPaired = await Task.Run(() => IsStillPaired(address));
            if (myId != _trackingId) return;

            if (!stillPaired)
            {
                ClearSavedPhone();
                SetState(PhoneState.NotLinked);
                return;
            }

            // Keeps going until a newer loop starts or Stop() is called
            while (myId == _trackingId)
            {
                bool inRange = await CheckPhoneOnceAsync(address, 10);
                if (myId != _trackingId) return;

                ApplyCheckResult(inRange);
                await Task.Delay(5000);              // wait 5 seconds, then check again
            }
        }

        // Stops checking (used when the user logs out)
        public static void Stop()
        {
            _trackingId++;
        }

        // NEW: forgets the saved phone and shows "No Phone Selected"
        public static void Unlink()
        {
            _trackingId++;                           // stop the checking loop
            ClearSavedPhone();
            LastSeen = DateTime.MinValue;
            SetState(PhoneState.NotLinked);
        }

        // NEW: erases the phone saved in the settings
        private static void ClearSavedPhone()
        {
            Properties.Settings.Default.PhoneName = "";
            Properties.Settings.Default.PhoneAddress = "";
            Properties.Settings.Default.Save();
        }

        // NEW: is the saved phone still in the list of devices paired with this PC?
        private static bool IsStillPaired(string phoneAddress)
        {
            try
            {
                using (BluetoothClient client = new BluetoothClient())
                {
                    // Only devices already paired with this PC (no searching the air)
                    var paired = client.DiscoverDevices(255, true, true, false).ToList();

                    // An empty list could just mean Bluetooth is turned off,
                    // so in that case we keep the saved phone instead of erasing it.
                    if (paired.Count == 0)
                        return true;

                    return paired.Any(d => d.DeviceAddress.ToString() == phoneAddress);
                }
            }
            catch (Exception)
            {
                return true;    // if we cannot tell, do not erase anything
            }
        }

        // Asks the phone once. Returns true if it answered.
        private static bool IsPhoneInRange(string phoneAddress)
        {
            try
            {
                BluetoothAddress address = BluetoothAddress.Parse(phoneAddress);
                BluetoothDeviceInfo device = new BluetoothDeviceInfo(address);

                // Check 1 (instant): does Windows say the phone is connected right now?
                device.Refresh();
                if (device.Connected)
                    return true;

                // Check 2 (slow): ask the phone for its list of services
                ServiceRecord[] records = device.GetServiceRecords(BluetoothService.PublicBrowseGroup);
                return records != null && records.Length > 0;
            }
            catch (Exception)
            {
                return false;   // no answer means out of range, or Bluetooth is off
            }
        }

        // Runs the check in the background and never waits longer than the time limit
        private static async Task<bool> CheckPhoneOnceAsync(string phoneAddress, int timeoutSeconds)
        {
            Task<bool> check = Task.Run(() => IsPhoneInRange(phoneAddress));
            Task winner = await Task.WhenAny(check, Task.Delay(timeoutSeconds * 1000));

            if (winner != check)
                return false;

            return check.Result;
        }

        // Decides NEAR, NO REPLY or AWAY from the result of one check
        private static void ApplyCheckResult(bool inRange)
        {
            if (inRange)
            {
                LastSeen = DateTime.Now;
                _wasAway = false;
                SetState(PhoneState.Near);
                return;
            }

            // Count the silence from the last answer, or from when tracking began
            DateTime since = (LastSeen == DateTime.MinValue) ? _trackingStartedAt : LastSeen;

            if ((DateTime.Now - since).TotalSeconds > AwayAfterSeconds)
            {
                // Ding only at the moment it changes to AWAY
                if (!_wasAway && SoundEnabled)
                    SystemSounds.Exclamation.Play();

                _wasAway = true;
                SetState(PhoneState.Away);
            }
            else
            {
                // No answer yet, but not long enough to call it AWAY
                SetState(PhoneState.NoReply);
            }
        }

        private static void SetState(PhoneState state)
        {
            State = state;

            try
            {
                if (StateChanged != null)
                    StateChanged();      // tell Main and Phone Tracker to refresh
            }
            catch (Exception)
            {
                // A form that is closing must never stop the checking loop
            }
        }
    }
}