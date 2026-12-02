using System;
using System.Device.Location;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace RSLMonitoringSystem
{
    public partial class LocationMap : Form
    {
        private GeoCoordinateWatcher _watcher;
        private bool _gotPosition = false;     // true once Windows gave us a real position
        private int _searchId = 0;             // changes on every search, so an old timeout is ignored

        private bool _mapReady = false;        // true once the map page has finished loading
        private GeoCoordinate _lastPlace = null;   // the newest position, in case it arrives before the map is ready

        public LocationMap()
        {
            InitializeComponent();
        }

        // ------------------------ Start the map ------------------------
        private async void LocationMap_Load(object sender, EventArgs e)
        {
            try
            {
                // A folder the embedded browser can write its own files to
                string dataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "RSLMonitoringSystem", "WebView2");

                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, dataFolder);
                await webMap.EnsureCoreWebView2Async(env);
                if (IsDisposed) return;

                // OpenStreetMap requires every app to identify itself.
                // TODO: replace the e-mail below with your office's real e-mail address.
                webMap.CoreWebView2.Settings.UserAgent =
                    "RSLMonitoringSystem/1.0 (Windows desktop app; contact: sindangandtc@gmail.com)";

                // Serve map.html from the app folder at a web address,
                // so the map tile requests carry a proper Referer
                webMap.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    "rslmap.local", Application.StartupPath, CoreWebView2HostResourceAccessKind.Allow);

                webMap.CoreWebView2.NavigationCompleted += (s, args) =>
                {
                    _mapReady = true;
                    if (_lastPlace != null) ShowOnMap(_lastPlace);   // a position arrived before the map was ready
                };

                webMap.CoreWebView2.Navigate("https://rslmap.local/map.html");
            }
            catch (Exception)
            {
                lblLocation.Text = "The map could not start.\n" +
                                   "Please make sure the Microsoft Edge WebView2 Runtime is installed.";
            }
        }

        // Puts the pin on the map by calling the setLocation() function inside map.html
        private async void ShowOnMap(GeoCoordinate place)
        {
            if (!_mapReady || webMap.CoreWebView2 == null) return;

            double accuracy = double.IsNaN(place.HorizontalAccuracy) ? 0 : place.HorizontalAccuracy;

            // InvariantCulture makes sure numbers are written with a dot, whatever the PC's region settings
            string script = string.Format(CultureInfo.InvariantCulture,
                "setLocation({0}, {1}, {2});", place.Latitude, place.Longitude, accuracy);

            try
            {
                await webMap.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch (Exception)
            {
                // The map page is not ready, or the window is closing
            }
        }

        // ------------------------ Find the computer's location ------------------------
        private async void btnGetLocation_Click_1(object sender, EventArgs e)
        {
            StopWatcher();                      // close the previous search, if there was one

            btnGetLocation.Enabled = false;
            lblLocation.Text = "Looking for your location...";
            _gotPosition = false;
            _searchId++;
            int myId = _searchId;

            _watcher = new GeoCoordinateWatcher(GeoPositionAccuracy.High);
            _watcher.PositionChanged += Watcher_PositionChanged;
            _watcher.StatusChanged += Watcher_StatusChanged;
            _watcher.Start();                   // runs in the background, so the window does not freeze

            // Give Windows up to 20 seconds. "No data" at the start is normal,
            // so we only complain if nothing arrives after waiting.
            await Task.Delay(20000);
            if (IsDisposed || myId != _searchId) return;

            if (!_gotPosition)
            {
                lblLocation.Text = "Your device might be offline. Windows could not find this PC's location. " +
                                   "Please check that Location is turned on in Windows settings.";
                btnGetLocation.Enabled = true;
            }
        }

        private void Watcher_PositionChanged(object sender, GeoPositionChangedEventArgs<GeoCoordinate> e)
        {
            GeoCoordinate place = e.Position.Location;
            if (place.IsUnknown) return;
            if (IsDisposed || !IsHandleCreated) return;

            try
            {
                // The watcher reports from another thread, so BeginInvoke passes the work to the screen thread
                BeginInvoke(new Action(() =>
                {
                    _gotPosition = true;
                    btnGetLocation.Enabled = true;      // allow pressing it again to refresh

                    string accuracy = double.IsNaN(place.HorizontalAccuracy)
                        ? "unknown"
                        : "about " + Math.Round(place.HorizontalAccuracy) + " meters";

                    lblLocation.Text = "Latitude: " + place.Latitude.ToString("0.00000", CultureInfo.InvariantCulture) + "\n" +
                                       "Longitude: " + place.Longitude.ToString("0.00000", CultureInfo.InvariantCulture) + "\n" +
                                       "Accuracy: " + accuracy;

                    _lastPlace = place;
                    ShowOnMap(place);                   // show it on the map
                }));
            }
            catch (Exception)
            {
                // The window was closed while the position was on its way
            }
        }

        private void Watcher_StatusChanged(object sender, GeoPositionStatusChangedEventArgs e)
        {
            // "NoData" shows up briefly while Windows is still searching, so we ignore it here.
            // Only "Disabled" means location is really turned off.
            if (e.Status != GeoPositionStatus.Disabled) return;
            if (IsDisposed || !IsHandleCreated) return;

            try
            {
                BeginInvoke(new Action(() =>
                {
                    lblLocation.Text = "Location is turned off in Windows.\n" +
                                       "Open Settings > Privacy & security > Location, turn it on, " +
                                       "and also turn on \"Let desktop apps access your location\".";
                    btnGetLocation.Enabled = true;
                }));
            }
            catch (Exception)
            {
                // The window is already closed
            }
        }

        // Stops listening and frees the watcher
        private void StopWatcher()
        {
            if (_watcher == null) return;

            _watcher.PositionChanged -= Watcher_PositionChanged;
            _watcher.StatusChanged -= Watcher_StatusChanged;
            _watcher.Stop();
            _watcher.Dispose();
            _watcher = null;
        }

        // Stop the watcher when the window closes
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            StopWatcher();
            base.OnFormClosed(e);
        }
    }
}