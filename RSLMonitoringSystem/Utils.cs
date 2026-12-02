using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RSLMonitoringSystem
{
    
    public static class Utils
    {
        // ----------------------------- Auto-capitalizes first letter of every word as user types ------------------
        public static void AutoCapitalize(object sender, EventArgs e)
        {
            TextBox tb = sender as TextBox;
            if (tb == null || string.IsNullOrEmpty(tb.Text)) return;

            // Connector words that should stay lowercase (except at the start)
            string[] exceptions = { "la", "de", "del", "ng", "mga", "at", "ng", "sa" };

            int cursorPos = tb.SelectionStart;

            string[] words = tb.Text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Length == 0) continue;

                // Always capitalize the first word, skip exceptions for the rest
                if (i == 0 || !Array.Exists(exceptions, ex => ex == words[i].ToLower()))
                    words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1);
                else
                    words[i] = words[i].ToLower();  // force exception words to lowercase
            }

            tb.Text = string.Join(" ", words);
            tb.SelectionStart = cursorPos;
        }

        // ------------------------------ Rounded badge for labels -------------------------
        public static void MakeRoundedBadge(Label lbl, Color backColor, Color borderColor, Color textColor)
        {
            lbl.Paint += (s, pe) =>
            {
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
                {
                    int r = 8;
                    Rectangle rect = new Rectangle(0, 0, lbl.Width - 1, lbl.Height - 1);
                    path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                    path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                    path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                    path.CloseAllFigures();
                    pe.Graphics.FillPath(new SolidBrush(backColor), path);
                    pe.Graphics.DrawPath(new Pen(borderColor), path);
                    pe.Graphics.DrawString(lbl.Text, lbl.Font,
                        new SolidBrush(textColor), 6, 3);
                }
            };
        }

        // ---------------------------- Make an outline to every word ----------------------------
        public static void MakeOutlineLabel(Label lbl)
        {
            lbl.Paint += (s, pe) =>
            {
                
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
                using (Pen outlinePen = new Pen(Color.Black, 3f))
                using (SolidBrush fillBrush = new SolidBrush(lbl.ForeColor))
                {
                    path.AddString(lbl.Text, lbl.Font.FontFamily,
                        (int)lbl.Font.Style, lbl.Font.Size,
                        new Point(0, 0), StringFormat.GenericDefault);

                    pe.Graphics.DrawPath(outlinePen, path);  // black border
                    pe.Graphics.FillPath(fillBrush, path);   // original color fill
                }
            };

            lbl.BackColor = Color.Transparent;
            
        }


    }
}
