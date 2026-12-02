using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using OpenCvSharp;
using OpenCvSharp.Extensions;
using System.Data.SqlClient;

namespace RSLMonitoringSystem
{
    public partial class Camera : Form
    {
        private VideoCapture _capture;      // the camera
        private Thread _cameraThread;       // reads the camera in the background
        private volatile bool _running;     // tells the thread to keep going or stop

        // NEW: face detection
        private CascadeClassifier _faceDetector;            // the face finder
        private Rect[] _lastFaces = new Rect[0];            // faces found in the last check
        private DateTime _lastSeen = DateTime.Now;          // last time a face was seen
        private const int AbsentAfterSeconds = 5;          // seconds without a face before "ABSENT"
        private const int DetectEveryNFrames = 5;           // check for faces on every 5th frame
        private bool _wasAbsent = false;    // remembers the last status, so we ding only once
        private SoundPlayer _alertSound;    // your own alert sound

        private string _lastLogged = null;   // the last status we saved, so we only save changes
        private volatile bool _cameraStarted = false;   // true once the camera really opened

        private DateTime _faceStreakStart = DateTime.MinValue;   // when the current run of face detections began
        private bool _everConfirmed = false;                     // true once a face was seen long enough to count
        private const double ConfirmFaceSeconds = 1.0;           // a face must be seen this long before it counts



        public Camera()
        {
            InitializeComponent();
        }

        private void Camera_Load(object sender, EventArgs e)
        {
            RefreshLogGrid();

            // Load your own sound. If the file is missing, we use the Windows sound instead.
            string soundPath = Path.Combine(Application.StartupPath, "alert.wav");
            if (File.Exists(soundPath))
                _alertSound = new SoundPlayer(soundPath);

            _running = true;
            _cameraThread = new Thread(CameraLoop);
            _cameraThread.IsBackground = true;
            _cameraThread.Start();
        }

        // This runs in the background, so the window never freezes
        private void CameraLoop()
        {
            try
            {
                ShowStatus("Opening camera...");
                _capture = new VideoCapture(0, VideoCaptureAPIs.DSHOW);

                if (!_capture.IsOpened())
                {
                    ShowStatus("Cannot open the camera");
                    return;
                }

                // Ask for a simple, fast picture format
                _capture.Set(VideoCaptureProperties.FourCC, VideoWriter.FourCC('M', 'J', 'P', 'G'));
                _capture.Set(VideoCaptureProperties.FrameWidth, 640);
                _capture.Set(VideoCaptureProperties.FrameHeight, 480);

                // NEW: load the face detection file that sits beside your .exe
                string path = Path.Combine(Application.StartupPath, "haarcascade_frontalface_default.xml");
                if (!File.Exists(path))
                {
                    ShowStatus("Missing file: haarcascade_frontalface_default.xml");
                    return;
                }
                _faceDetector = new CascadeClassifier(path);
                _lastSeen = DateTime.Now;       // start counting from now
                _cameraStarted = true;          // the camera is on

                int frames = 0;
                int failedReads = 0;

                while (_running)
                {
                    using (Mat frame = new Mat())
                    {
                        if (!_capture.Read(frame) || frame.Empty())
                        {
                            failedReads++;
                            if (failedReads % 30 == 0)
                                ShowStatus("No picture from camera yet (" + failedReads + " tries)");
                            Thread.Sleep(30);
                            continue;
                        }

                        frames++;

                        // NEW: look for faces only every Nth frame, so the video stays smooth
                        if (frames % DetectEveryNFrames == 0)
                        {
                            DetectFaces(frame);
                            ShowPresence();
                        }

                        // NEW: draw a green box around each face found
                        foreach (Rect face in _lastFaces)
                            Cv2.Rectangle(frame, face, new Scalar(0, 255, 0), 2);

                        ShowFrame(BitmapConverter.ToBitmap(frame));
                    }
                }
            }
            catch (Exception ex)
            {
                ShowStatus("Camera error: " + ex.Message);
            }
            finally
            {
                // Turn the camera off when the loop ends
                if (_capture != null)
                {
                    _capture.Release();
                    _capture.Dispose();
                    _capture = null;
                }

                if (_faceDetector != null)
                {
                    _faceDetector.Dispose();
                    _faceDetector = null;
                }
            }
        }

        // NEW: find faces in one picture
        private void DetectFaces(Mat frame)
        {
            using (Mat gray = new Mat())
            {
                Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);

                // OPTIONAL: if the picture is almost black (lens covered), there is nobody to find.
                // A black picture is what makes the detector imagine a face when the lid closes.
                if (Cv2.Mean(gray).Val0 < 20)
                {
                    _lastFaces = new Rect[0];
                }
                else
                {
                    Cv2.EqualizeHist(gray, gray);       // helps in poor lighting

                    _lastFaces = _faceDetector.DetectMultiScale(
                        gray,
                        1.1,                                    // scale factor
                        5,                                      // higher = fewer false detections
                        HaarDetectionTypes.ScaleImage,
                        new OpenCvSharp.Size(80, 80));          // ignore tiny false detections
                }
            }

            if (_lastFaces.Length > 0)
            {
                // A face was found. If it is the first one in a row, start timing.
                if (_faceStreakStart == DateTime.MinValue)
                    _faceStreakStart = DateTime.Now;

                // Count the person as present only after the face has been seen for a full second
                if ((DateTime.Now - _faceStreakStart).TotalSeconds >= ConfirmFaceSeconds)
                {
                    _lastSeen = DateTime.Now;
                    _everConfirmed = true;
                }
            }
            else
            {
                _faceStreakStart = DateTime.MinValue;   // no face, so the streak is broken
            }
        }

        private void PlayAlert()
        {
            try
            {
                if (_alertSound != null)
                    _alertSound.Play();                 // your own sound
                else
                    SystemSounds.Exclamation.Play();    // backup, if alert.wav was not found
            }
            catch (Exception)
            {
                SystemSounds.Exclamation.Play();        // backup, if the .wav file is not valid
            }
        }

        // NEW: decide PRESENT or ABSENT and show it on the label
        private void ShowPresence()
        {
            double secondsAway = (DateTime.Now - _lastSeen).TotalSeconds;
            bool isAbsent = secondsAway > AbsentAfterSeconds;
            string lastSeenText = _lastSeen.ToString("hh:mm:ss tt");
            int faceCount = _lastFaces.Length;

            // Save a log row only when the status changes
            string current = isAbsent ? "Away" : "Present";
            bool waitingForFirstFace = (_lastLogged == null && !_everConfirmed && !isAbsent);

            if (!waitingForFirstFace && current != _lastLogged)
            {
                _lastLogged = current;
                SaveCameraLog(current);
            }

            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (isAbsent)
                    {
                        lblStatus.Text = "Status: AWAY";
                        lblStatus.ForeColor = Color.Red;

                        // Ding only at the moment it changes from PRESENT to ABSENT
                        if (!_wasAbsent && chkSound.Checked)
                        {
                            PlayAlert();
                            //if (_alertSound != null)
                            //    _alertSound.Play();                 // your own sound
                            //else
                            //    SystemSounds.Exclamation.Play();    // backup, if alert.wav was not found
                        }
                    }
                    else
                    {
                        lblStatus.Text = "Status: PRESENT";
                        lblStatus.ForeColor = Color.Green;
                    }

                    _wasAbsent = isAbsent;      // remember for the next check

                    lblDetails.Text = "Faces detected: " + faceCount + "\nLast seen: " + lastSeenText;
                }));
            }
            catch (Exception)
            {
                // The window was closed, so there is nothing to update
            }
        }

        // Only the main thread may touch controls, so BeginInvoke passes the work to it
        private void ShowFrame(Bitmap picture)
        {
            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed)
                    {
                        picture.Dispose();
                        return;
                    }

                    Image oldImage = pbCamera.Image;
                    pbCamera.Image = picture;
                    if (oldImage != null) oldImage.Dispose();
                }));
            }
            catch (Exception)
            {
                // The window was closed while a picture was on its way, so just throw it away
                picture.Dispose();
            }
        }

        private void ShowStatus(string message)
        {
            try
            {
                BeginInvoke(new Action(() => { this.Text = message; }));
            }
            catch (Exception)
            {
                // The window is already closed, so there is nothing to update
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        // Not used anymore, but the designer still points to it, so keep it empty
        private void timerCamera_Tick(object sender, EventArgs e)
        {

        }

        private void Camera_FormClosing(object sender, FormClosingEventArgs e)
        {
            _running = false;                       // tell the loop to stop
            if (_cameraThread != null && _cameraThread.IsAlive)
                _cameraThread.Join(3000);           // wait up to 3 seconds for it to finish

            // Save "Camera Off", but only if the camera really started
            if (_cameraStarted)
                SaveCameraLogNow("Camera Off");

            if (_alertSound != null) _alertSound.Dispose();
        }

        private void pbCamera_Click(object sender, EventArgs e)
        {

        }

        // Shows the latest 100 log entries in the grid
        private void RefreshLogGrid()
        {
            try
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlDataAdapter da = new SqlDataAdapter(
                        "SELECT TOP 100 LogID AS [No.], Status, LoggedAt AS [Date and Time] " +
                        "FROM cameralogtab ORDER BY LoggedAt DESC, LogID DESC", con);

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvCameraLog.DataSource = dt;
                    dgvCameraLog.Columns["Date and Time"].DefaultCellStyle.Format = "MMM dd, yyyy  hh:mm:ss tt";
                }
            }
            catch (Exception ex)
            {
                this.Text = "Log error: " + ex.Message;    // shows the problem in the title bar
            }
        }

        // Saves one row in the background, so the video never stutters, then refreshes the grid
        private void SaveCameraLog(string status)
        {
            Task.Run(() =>
            {
                try
                {
                    using (SqlConnection con = DB.Open())
                    {
                        SqlCommand cmd = new SqlCommand("INSERT INTO cameralogtab (Status) VALUES (@status)", con);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.ExecuteNonQuery();
                    }

                    BeginInvoke(new Action(RefreshLogGrid));   // refresh on the screen thread
                }
                catch (Exception ex)
                {
                    ShowStatus("Log error: " + ex.Message);
                }
            });
        }

        // Saves one row immediately (no background thread). Used when the form is closing.
        private void SaveCameraLogNow(string status)
        {
            try
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlCommand cmd = new SqlCommand("INSERT INTO cameralogtab (Status) VALUES (@status)", con);
                    cmd.Parameters.AddWithValue("@status", status);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception)
            {
                // If saving fails, the window should still close
            }
        }


    }
}