using System.Diagnostics;

namespace ShutdownTimer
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

        private void label3_Click(object sender, EventArgs e)
        {

        }

        public void CalculateSecond_Click(object sender, EventArgs e)
        {
            int TotalSeconds = (int)(Hour.Value * 3600 + Minute.Value * 60 + Second.Value);
            TotalSecondsLabel.Text = TotalSeconds.ToString();
        }

        private void TotalSeconds_Click(object sender, EventArgs e)
        {

        }

        private void EngageShutdownButton_Click(object sender, EventArgs e)
        {
            int shutdownseconds = (int)(Hour.Value * 3600 + Minute.Value * 60 + Second.Value);

            string command = $"shutdown -s -t {shutdownseconds}";

            if (ExecutePowerShellCommand(command))
            {
                MessageBox.Show($"{shutdownseconds} saniye sonra bilgisayar kapanacak þekilde ayarlandý.",
                                "Baþarýlý",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
            }
        }

        private bool ExecutePowerShellCommand(string command)
        {
            try
            {
                ProcessStartInfo processInfo = new ProcessStartInfo();
                processInfo.FileName = "powershell.exe";
                processInfo.Arguments = $"-Command \"{command}\"";

                processInfo.RedirectStandardError = true;
                processInfo.UseShellExecute = false;

                // PowerShell penceresini sakla
                processInfo.CreateNoWindow = true;

                using (Process process = new Process())
                {
                    process.StartInfo = processInfo;
                    process.Start();


                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    // Eðer bir hata metni varsa...
                    if (!string.IsNullOrEmpty(error))
                    {

                        if (command == "shutdown -a" && error.Contains("Zamanlanm"))
                        {
                            MessageBox.Show("Ýptal edilecek zamanlanmýþ bir kapatma iþlemi bulunamadý.",
                                            "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return false; // Ýþlem yapýlmadý
                        }

                        // Hata göster
                        MessageBox.Show($"PowerShell Hatasý: {error}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }

                    return true; // Baþarýlý
                }
            }
            catch (Exception ex)
            {
                // Hata yakala
                MessageBox.Show($"Sistem Hatasý: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void CancelShutdown_Click(object sender, EventArgs e)
        {
            string command = "shutdown -a";

            if (ExecutePowerShellCommand(command))
            {
                MessageBox.Show("Zamanlanmýþ kapatma iþlemi baþarýyla iptal edildi.",
                                "Ýptal Edildi",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}

