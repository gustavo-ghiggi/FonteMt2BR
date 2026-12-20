// Janela do FonteMt2BR (Windows Forms, .NET Framework 4).
using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Metin2FontPatcher
{
    static partial class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class MainForm : Form
    {
        static readonly Color Bg = Color.FromArgb(24, 18, 16);
        static readonly Color Panel = Color.FromArgb(36, 28, 24);
        static readonly Color Gold = Color.FromArgb(244, 196, 110);
        static readonly Color Text1 = Color.FromArgb(235, 228, 215);
        static readonly Color Text2 = Color.FromArgb(170, 160, 148);
        static readonly Color Red = Color.FromArgb(150, 28, 18);

        readonly Label dirLabel = new Label();
        readonly Button chooseBtn = new Button();
        readonly Button applyBtn = new Button();
        readonly Button restoreBtn = new Button();
        readonly TextBox logBox = new TextBox();
        string clientDir;

        public MainForm()
        {
            Text = "FonteMt2BR";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 470);
            BackColor = Bg;
            ForeColor = Text1;
            Font = new Font("Segoe UI", 9.5f);

            // cabeçalho: ícone + título
            var logo = new PictureBox { Location = new Point(20, 16), Size = new Size(64, 64), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
            try { logo.Image = new Icon(Icon, 64, 64).ToBitmap(); } catch { }
            var title = new Label { Text = "FonteMt2BR", Location = new Point(96, 16), AutoSize = true, ForeColor = Gold, Font = new Font("Segoe UI", 20f, FontStyle.Bold) };
            var subtitle = new Label { Text = "Fonte clássica do Metin2 BR (Tahoma) para o seu client", Location = new Point(98, 56), AutoSize = true, ForeColor = Text2 };

            // pasta do jogo
            var dirTitle = new Label { Text = "Pasta do jogo", Location = new Point(20, 98), AutoSize = true, ForeColor = Text2 };
            dirLabel.Location = new Point(20, 120);
            dirLabel.Size = new Size(380, 36);
            dirLabel.ForeColor = Text1;
            dirLabel.AutoEllipsis = true;
            Style(chooseBtn, "Escolher pasta...", Panel);
            chooseBtn.Location = new Point(410, 116);
            chooseBtn.Size = new Size(130, 32);
            chooseBtn.Click += delegate { ChooseFolder(); };

            // ações
            Style(applyBtn, "Aplicar fonte", Red);
            applyBtn.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            applyBtn.Location = new Point(20, 166);
            applyBtn.Size = new Size(330, 50);
            applyBtn.Click += delegate { Run(true); };

            Style(restoreBtn, "Restaurar originais", Panel);
            restoreBtn.Location = new Point(360, 166);
            restoreBtn.Size = new Size(180, 50);
            restoreBtn.Click += delegate { Run(false); };

            // registro
            logBox.Location = new Point(20, 230);
            logBox.Size = new Size(520, 190);
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.BackColor = Color.FromArgb(14, 10, 9);
            logBox.ForeColor = Text1;
            logBox.BorderStyle = BorderStyle.FixedSingle;
            logBox.Font = new Font("Consolas", 9f);

            var hint = new Label { Text = "Feche o jogo antes de aplicar. Um backup dos originais é feito automaticamente.", Location = new Point(20, 430), AutoSize = true, ForeColor = Text2 };
            var link = new LinkLabel { Text = "github.com/gustavo-ghiggi/FonteMt2BR", Location = new Point(20, 448), AutoSize = true, LinkColor = Gold, ActiveLinkColor = Text1 };
            link.LinkClicked += delegate { try { System.Diagnostics.Process.Start("https://github.com/gustavo-ghiggi/FonteMt2BR"); } catch { } };

            Controls.AddRange(new Control[] { logo, title, subtitle, dirTitle, dirLabel, chooseBtn, applyBtn, restoreBtn, logBox, hint, link });

            Log.Sink = AppendLog;
            SetClientDir(Program.FindClientDir());
            if (clientDir == null)
                AppendLog("Clique em \"Escolher pasta...\" e selecione a pasta do jogo (onde ficam o .exe do jogo e a pasta \"pack\").");
        }

        static void Style(Button b, string text, Color back)
        {
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = back;
            b.ForeColor = Color.FromArgb(245, 238, 225);
            b.FlatAppearance.BorderColor = Color.FromArgb(120, 90, 50);
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(back, 0.25f);
            b.Cursor = Cursors.Hand;
        }

        void SetClientDir(string dir)
        {
            clientDir = dir;
            dirLabel.Text = dir ?? "(não encontrada)";
            applyBtn.Enabled = restoreBtn.Enabled = dir != null;
        }

        void ChooseFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Selecione a pasta do jogo (onde ficam o .exe do jogo e a pasta \"pack\")";
                dlg.ShowNewFolderButton = false;
                if (clientDir != null) dlg.SelectedPath = clientDir;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string d = dlg.SelectedPath.TrimEnd('\\', '/');
                if (!Program.IsClientDir(d))
                {
                    MessageBox.Show(this, "Essa pasta não parece ser de um client de Metin2.\nEscolha a pasta onde ficam o .exe do jogo e a pasta \"pack\".",
                        "FonteMt2BR", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                SetClientDir(d);
                logBox.Clear();
            }
        }

        void AppendLog(string m)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(AppendLog), m); return; }
            logBox.AppendText(m + Environment.NewLine);
        }

        void Run(bool apply)
        {
            if (!apply && MessageBox.Show(this, "Voltar os arquivos originais do jogo?", "FonteMt2BR",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            logBox.Clear();
            applyBtn.Enabled = restoreBtn.Enabled = chooseBtn.Enabled = false;
            UseWaitCursor = true;
            string dir = clientDir;

            new Thread(delegate ()
            {
                int rc = 1; string error = null;
                try
                {
                    rc = apply ? Program.Apply(new Options { Dir = dir }) : Program.Restore(dir);
                }
                catch (IOException ex)
                {
                    error = "Não consegui acessar os arquivos do jogo:\n" + ex.Message +
                            "\n\nFeche o jogo e tente de novo. Se o jogo estiver em \"Arquivos de Programas\", abra o FonteMt2BR como administrador.";
                }
                catch (Exception ex) { error = ex.Message; }

                BeginInvoke(new Action(delegate
                {
                    UseWaitCursor = false;
                    applyBtn.Enabled = restoreBtn.Enabled = chooseBtn.Enabled = true;
                    if (error != null)
                    {
                        AppendLog(""); AppendLog("ERRO: " + error);
                        MessageBox.Show(this, error, "FonteMt2BR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else if (rc == 0)
                    {
                        MessageBox.Show(this, apply
                                ? "Pronto! A fonte foi aplicada.\nAbra o jogo para ver.\n\nSe o Windows bloquear o jogo, use \"Restaurar originais\"."
                                : "Pronto! Os arquivos originais foram restaurados.",
                            "FonteMt2BR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }));
            }) { IsBackground = true }.Start();
        }
    }
}
