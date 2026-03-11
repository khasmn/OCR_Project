using Emgu.CV;
using Emgu.CV.CvEnum;
using Tesseract;
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;


namespace project_2
{
    public partial class Form1 : Form
    {

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);
        public Form1()
        {
            InitializeComponent();

            string x64Path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "x64");
            LoadLibrary(Path.Combine(x64Path, "leptonica-1.82.0.dll"));
            LoadLibrary(Path.Combine(x64Path, "libtesseract-5.dll"));
        }

        private void button1_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image file (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|All files (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        imageBox1.Image = new Mat(ofd.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error loading image: " + ex.Message);
                    }
                }
            }
        }
        private TesseractEngine? _ocrEngine;
        private void InitializeOcr()
        {
            if (_ocrEngine != null) return;

            try
            {
                string tessPath = Path.Combine(Application.StartupPath, "tessdata");

                _ocrEngine = new TesseractEngine(tessPath, "eng", EngineMode.Default);
                _ocrEngine.SetVariable("tessedit_char_whitelist", "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz- ");
                //MessageBox.Show("OCR Initialized Successfully!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("CRITICAL ERROR: " + ex.Message + "\n\nInner: " + ex.InnerException?.Message);
            }
        }

        private void ReadButton_Click(object sender, EventArgs e)
        {
            if (imageBox1.Image == null) return;
            InitializeOcr();
            if (_ocrEngine == null) return;

            // 1. Preprocessing
            Mat gray = new Mat();
            CvInvoke.CvtColor(imageBox1.Image, gray, ColorConversion.Bgr2Gray);

            // 2. RESIZE: This is the secret to high accuracy. 
            // Making the image 2x larger makes the characters much clearer for Tesseract.
            CvInvoke.Resize(gray, gray, new Size(), 2.0, 2.0, Inter.Cubic);

            // 3. THRESHOLD: Standard Binary works best for clean labels
            CvInvoke.Threshold(gray, gray, 0, 255, ThresholdType.Otsu | ThresholdType.Binary);

            // Show the "Bigger & Sharper" version so you can see the difference
            imageBox1.Image = gray;

            using (var bitmap = gray.ToBitmap())
            using (var ms = new System.IO.MemoryStream())
            {
                bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                ms.Position = 0;

                using (var pix = Pix.LoadFromMemory(ms.ToArray()))
                {
                    // Use PageSegMode.SparseText. This tells Tesseract: 
                    // "Find as much text as you can anywhere in the image."
                    using (var page = _ocrEngine.Process(pix, PageSegMode.SparseText))
                    {
                        string text = page.GetText();

                        if (string.IsNullOrWhiteSpace(text))
                        {
                            ResultBox.Text = "No text detected. Try zooming in more.";
                        }
                        else
                        {
                            ResultBox.Text = text.Trim();
                        }
                    }
                }
            }
        }

        private void ResultBox_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
