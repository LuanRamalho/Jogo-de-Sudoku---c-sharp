using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;

namespace SudokuGame
{
    public partial class SudokuForm : Form
    {
        private TextBox[,] cells = new TextBox[9, 9];
        // Gabarito oficial baseado na imagem real do jogo
        private readonly int[,] targetBoard = {
            { 5, 3, 4, 6, 7, 8, 9, 1, 2 },
            { 6, 7, 2, 1, 9, 5, 3, 4, 8 },
            { 1, 9, 8, 3, 4, 2, 5, 6, 7 },
            { 8, 5, 9, 7, 6, 1, 4, 2, 3 },
            { 4, 2, 6, 8, 5, 3, 7, 9, 1 },
            { 7, 1, 3, 9, 2, 4, 8, 5, 6 },
            { 9, 6, 1, 5, 3, 7, 2, 8, 4 },
            { 2, 8, 7, 4, 1, 9, 6, 3, 5 },
            { 3, 4, 5, 2, 8, 6, 1, 7, 9 }
        };

        private System.Windows.Forms.Timer gameTimer = new System.Windows.Forms.Timer();
        private int totalSeconds = 0;
        private string currentDifficulty = "";
        private int totalHintsStock = 0; // Limite máximo de quadrados que podem ser adicionados
        private string highScoreFile = "highscores.txt";
        private Label lblTimerDisplay;
        private Button btnHint; // Referência global para atualizar o texto

        public SudokuForm()
        {
            this.Text = "Sudoku Profissional";
            this.Size = new Size(520, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            SetupMenu();
        }

        private void SetupMenu()
        {
            this.Controls.Clear();
            this.BackColor = Color.WhiteSmoke;
            gameTimer.Stop();
            
            Label lblTitle = new Label { 
                Text = "SUDOKU", 
                Font = new Font("Segoe UI", 28, FontStyle.Bold), 
                Size = new Size(400, 70), 
                Location = new Point(60, 40), 
                TextAlign = ContentAlignment.MiddleCenter
            };

            string[] levels = { "Muito Fácil", "Fácil", "Médio", "Difícil", "Muito Difícil" };
            for (int i = 0; i < levels.Length; i++)
            {
                Button btn = new Button {
                    Text = levels[i],
                    Size = new Size(220, 45),
                    Location = new Point(150, 130 + (i * 55)),
                    Font = new Font("Segoe UI", 11, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.White
                };
                string level = levels[i];
                btn.Click += (s, e) => StartGame(level);
                this.Controls.Add(btn);
            }

            this.Controls.Add(lblTitle);
            ShowHighScores();
        }

        private void StartGame(string level)
        {
            currentDifficulty = level;
            totalSeconds = 0;
            this.Controls.Clear();

            // Define o limite máximo de dicas conforme sua regra
            if (level == "Muito Fácil") totalHintsStock = 15;
            else if (level == "Fácil") totalHintsStock = 10;
            else if (level == "Médio") totalHintsStock = 7;
            else if (level == "Difícil") totalHintsStock = 5;
            else if (level == "Muito Difícil") totalHintsStock = 3;

            TableLayoutPanel mainLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));

            lblTimerDisplay = new Label { 
                Text = "Nível: " + level + " | Tempo: 00:00:00", 
                Dock = DockStyle.Fill, 
                TextAlign = ContentAlignment.MiddleCenter, 
                Font = new Font("Segoe UI", 14, FontStyle.Bold) 
            };
            
            TableLayoutPanel grid = new TableLayoutPanel {
                ColumnCount = 9, RowCount = 9,
                Size = new Size(450, 450),
                Anchor = AnchorStyles.None,
                BackColor = Color.Black,
                Padding = new Padding(3)
            };

            for (int r = 0; r < 9; r++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 11.11f));
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11.11f));
                for (int c = 0; c < 9; c++)
                {
                    TextBox txt = new TextBox {
                        Multiline = true,
                        Dock = DockStyle.Fill,
                        TextAlign = HorizontalAlignment.Center,
                        Font = new Font("Segoe UI", 20, FontStyle.Bold),
                        MaxLength = 1,
                        BorderStyle = BorderStyle.None,
                        Margin = new Padding(1),
                        Tag = new Point(r, c)
                    };

                    int blockColor = (r / 3 + c / 3) % 2;
                    txt.BackColor = blockColor == 0 ? Color.White : Color.FromArgb(235, 235, 235);
                    
                    txt.KeyPress += (s, e) => {
                        if (!char.IsDigit(e.KeyChar) || e.KeyChar == '0') e.Handled = !char.IsControl(e.KeyChar);
                    };

                    txt.TextChanged += (s, e) => ValidateCell(txt);
                    cells[r, c] = txt;
                    grid.Controls.Add(txt, c, r);
                }
            }

            LoadInitialBoard();

            btnHint = new Button { 
                Text = $"DICA (Restam: {totalHintsStock})", 
                Dock = DockStyle.Fill, 
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.LightSkyBlue,
                FlatStyle = FlatStyle.Flat
            };
            btnHint.Click += (s, e) => UseHint();

            mainLayout.Controls.Add(lblTimerDisplay, 0, 0);
            mainLayout.Controls.Add(grid, 0, 1);
            mainLayout.Controls.Add(btnHint, 0, 2);
            this.Controls.Add(mainLayout);

            gameTimer.Interval = 1000;
            gameTimer.Tick -= UpdateTimer; // Previne duplicar o evento
            gameTimer.Tick += UpdateTimer;
            gameTimer.Start();
        }

        private void UpdateTimer(object sender, EventArgs e)
        {
            totalSeconds++;
            TimeSpan t = TimeSpan.FromSeconds(totalSeconds);
            lblTimerDisplay.Text = $"Nível: {currentDifficulty} | Tempo: {t.Hours:D2}:{t.Minutes:D2}:{t.Seconds:D2}";
        }

        private void ValidateCell(TextBox txt)
        {
            if (string.IsNullOrEmpty(txt.Text) || txt.ReadOnly) return;

            Point pos = (Point)txt.Tag;
            if (txt.Text == targetBoard[pos.X, pos.Y].ToString())
                txt.ForeColor = Color.Blue; // Acerto
            else
                txt.ForeColor = Color.Red; // Erro

            CheckWin(false);
        }

        private void LoadInitialBoard()
        {
            Random rng = new Random();
            int showCount = currentDifficulty == "Muito Fácil" ? 45 : (currentDifficulty == "Fácil" ? 35 : (currentDifficulty == "Médio" ? 25 : 20));
            
            int count = 0;
            while (count < showCount)
            {
                int r = rng.Next(9), c = rng.Next(9);
                if (string.IsNullOrEmpty(cells[r, c].Text))
                {
                    cells[r, c].Text = targetBoard[r, c].ToString();
                    cells[r, c].ReadOnly = true;
                    cells[r, c].ForeColor = Color.Black;
                    count++;
                }
            }
        }

        private void UseHint()
        {
            if (totalHintsStock <= 0) return;

            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 9; c++)
                {
                    // Preenche um quadrado por clique
                    if (string.IsNullOrEmpty(cells[r, c].Text) || cells[r, c].ForeColor == Color.Red)
                    {
                        cells[r, c].Text = targetBoard[r, c].ToString();
                        cells[r, c].ForeColor = Color.Blue;
                        cells[r, c].ReadOnly = true; // Impede mudar a dica dada
                        
                        totalHintsStock--;
                        btnHint.Text = $"DICA (Restam: {totalHintsStock})";

                        if (totalHintsStock <= 0) btnHint.Enabled = false;

                        CheckWin(true);
                        return; 
                    }
                }
            }
        }

        private void CheckWin(bool fromHint)
        {
            bool allCorrect = true;
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                    if (cells[r, c].Text != targetBoard[r, c].ToString()) allCorrect = false;

            if (allCorrect)
            {
                gameTimer.Stop();
                SaveHighScore();
                TimeSpan t = TimeSpan.FromSeconds(totalSeconds);
                MessageBox.Show($"Jogo Terminado!\nTempo Final: {t.Hours:D2}:{t.Minutes:D2}:{t.Seconds:D2}", "Fim de Jogo");
                SetupMenu();
            }
        }

        private void SaveHighScore()
        {
            try {
                string entry = $"{currentDifficulty}:{totalSeconds}";
                List<string> lines = File.Exists(highScoreFile) ? File.ReadAllLines(highScoreFile).ToList() : new List<string>();
                bool exists = false;
                for (int i = 0; i < lines.Count; i++) {
                    if (lines[i].StartsWith(currentDifficulty)) {
                        int oldTime = int.Parse(lines[i].Split(':')[1]);
                        if (totalSeconds < oldTime) lines[i] = entry;
                        exists = true;
                        break;
                    }
                }
                if (!exists) lines.Add(entry);
                File.WriteAllLines(highScoreFile, lines);
            } catch { }
        }

        private void ShowHighScores()
        {
            if (!File.Exists(highScoreFile)) return;
            string scoresText = "RECORDES (Menor Tempo):\n";
            foreach (string line in File.ReadAllLines(highScoreFile)) {
                try {
                    var p = line.Split(':');
                    TimeSpan t = TimeSpan.FromSeconds(int.Parse(p[1]));
                    scoresText += $"{p[0]}: {t.Hours:D2}:{t.Minutes:D2}:{t.Seconds:D2}\n";
                } catch { }
            }
            Label lbl = new Label { Text = scoresText, Top = 420, Left = 50, Size = new Size(400, 180), TextAlign = ContentAlignment.TopCenter, Font = new Font("Segoe UI", 10, FontStyle.Italic) };
            this.Controls.Add(lbl);
        }
    }
}