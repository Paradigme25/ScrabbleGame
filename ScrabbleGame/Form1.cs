using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Timers;
using System.IO;
namespace ScrabbleGame
{
    public partial class Form1 : Form
    {
        private const int BoardSize = 15;
        private const int CellSize = 35;
        private const int RackSize = 7;
        private const int TotalTimeSeconds = 180;
        private const int MaxPlayers = 4;
        private const int MinPlayers = 2;
        private Button[,] boardButtons;
        private List<List<Button>> playerRackButtons;
        private List<List<char>> playerRacks;
        private List<string> playerNames;
        private List<int> playerScores;
        private List<int> consecutivePasses;
        private List<Color> playerColors = new List<Color>
        {
            Color.FromArgb(0, 120, 215),
            Color.FromArgb(220, 60, 60),
            Color.FromArgb(0, 160, 80),
            Color.FromArgb(150, 80, 180)
        };
        private Random random;
        private System.Timers.Timer gameTimer;
        private List<char> letterBag;
        private HashSet<string> dictionary;
        private Dictionary<string, string> wordVariations;
        private Label[] scoreLabels;
        private Label currentPlayerLabel;
        private Label timerLabel;
        private Label hintLabel;
        private Label dictionaryStatusLabel;
        private Label playerCountLabel;
        private Label tilesLeftLabel;
        private Button submitButton;
        private Button shuffleButton;
        private Button newGameButton;
        private Button hintButton;
        private Button passButton;
        private Button exchangeButton;
        private Button loadDictionaryButton;
        private int numberOfPlayers;
        private int currentPlayer;
        private char? selectedLetter;
        private List<Point> currentWordCells;
        private int timeLeft;
        private bool isFirstMove;
        private bool gameEnded;
        private enum CellMultiplier
        {
            None,
            DoubleLetter,
            TripleLetter,
            DoubleWord,
            TripleWord
        }
        private CellMultiplier[,] boardMultipliers;
        private Dictionary<char, int> letterValues = new Dictionary<char, int>
        {
            {'А', 1}, {'Б', 3}, {'В', 1}, {'Г', 3}, {'Д', 2},
            {'Е', 1}, {'Ё', 3}, {'Ж', 5}, {'З', 5}, {'И', 1},
            {'Й', 4}, {'К', 2}, {'Л', 2}, {'М', 2}, {'Н', 1},
            {'О', 1}, {'П', 2}, {'Р', 1}, {'С', 1}, {'Т', 1},
            {'У', 2}, {'Ф', 10}, {'Х', 5}, {'Ц', 5}, {'Ч', 5},
            {'Ш', 8}, {'Щ', 10}, {'Ъ', 10}, {'Ы', 4}, {'Ь', 3},
            {'Э', 8}, {'Ю', 8}, {'Я', 3}, {' ', 0}
        };
        public Form1()
        {
            InitializeComponent();
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            AskNumberOfPlayers();
        }
        private void AskNumberOfPlayers()
        {
            Form playerSelectForm = new Form
            {
                Text = "Настройка игры",
                Size = new Size(300, 250),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };
            Label instructionLabel = new Label
            {
                Text = "Выберите количество игроков:",
                Location = new Point(20, 20),
                Size = new Size(250, 25),
                Font = new Font("Arial", 12)
            };
            RadioButton[] playerRadioButtons = new RadioButton[3];
            string[] playerTexts = { "2 игрока", "3 игрока", "4 игрока" };
            for (int i = 0; i < 3; i++)
            {
                playerRadioButtons[i] = new RadioButton
                {
                    Text = playerTexts[i],
                    Location = new Point(20, 50 + i * 30),
                    Size = new Size(100, 25),
                    Font = new Font("Arial", 12),
                    Tag = i + 2
                };
                playerSelectForm.Controls.Add(playerRadioButtons[i]);
            }
            playerRadioButtons[0].Checked = true;
            Button startButton = new Button
            {
                Text = "Начать игру",
                Location = new Point(70, 150),
                Size = new Size(150, 50),
                Font = new Font("Arial", 12, FontStyle.Bold),
                BackColor = Color.LightGreen
            };
            playerSelectForm.Controls.Add(instructionLabel);
            playerSelectForm.Controls.Add(startButton);
            startButton.Click += (s, e) =>
            {
                foreach (RadioButton rb in playerRadioButtons)
                {
                    if (rb.Checked)
                    {
                        numberOfPlayers = (int)rb.Tag;
                        break;
                    }
                }
                playerNames = new List<string>();
                for (int i = 0; i < numberOfPlayers; i++)
                {
                    playerNames.Add($"Игрок {i + 1}");
                }
                playerSelectForm.DialogResult = DialogResult.OK;
                playerSelectForm.Close();
            };
            if (playerSelectForm.ShowDialog() == DialogResult.OK)
            {
                SetupMainForm();
                InitializeGameComponents();
                LoadDictionaryFromFile();
                InitializeGame();
            }
            else
            {
                this.Close();
            }
        }
        private void SetupMainForm()
        {
            this.Text = "Скрэббл";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Size = new Size(950, 875);
        }
        private void InitializeGameComponents()
        {
            InitializeMultipliers();
            int boardPanelX = 60;
            int boardPanelY = 40;
            for (int j = 0; j < BoardSize; j++)
            {
                Label colLabel = new Label();
                colLabel.Text = ((char)('A' + j)).ToString();
                colLabel.Location = new Point(boardPanelX + j * CellSize + CellSize / 2 - 8, boardPanelY - 25);
                colLabel.Size = new Size(20, 20);
                colLabel.Font = new Font("Arial", 10, FontStyle.Bold);
                colLabel.TextAlign = ContentAlignment.MiddleCenter;
                this.Controls.Add(colLabel);
            }
            for (int i = 0; i < BoardSize; i++)
            {
                Label rowLabel = new Label();
                rowLabel.Text = (i + 1).ToString();
                int offset = (i + 1) >= 10 ? -5 : 0;
                rowLabel.Location = new Point(boardPanelX - 25 + offset, boardPanelY + i * CellSize + CellSize / 2 - 8);
                rowLabel.Size = new Size(20 + Math.Abs(offset), 20);
                rowLabel.Font = new Font("Arial", 10, FontStyle.Bold);
                rowLabel.TextAlign = ContentAlignment.MiddleCenter;
                this.Controls.Add(rowLabel);
            }
            Panel boardPanel = new Panel();
            boardPanel.Location = new Point(boardPanelX, boardPanelY);
            boardPanel.Size = new Size(BoardSize * CellSize, BoardSize * CellSize);
            boardPanel.BorderStyle = BorderStyle.FixedSingle;
            boardPanel.BackColor = Color.Beige;
            boardButtons = new Button[BoardSize, BoardSize];
            currentWordCells = new List<Point>();
            for (int i = 0; i < BoardSize; i++)
            {
                for (int j = 0; j < BoardSize; j++)
                {
                    boardButtons[i, j] = new Button();
                    boardButtons[i, j].Size = new Size(CellSize, CellSize);
                    boardButtons[i, j].Location = new Point(j * CellSize, i * CellSize);
                    boardButtons[i, j].Font = new Font("Arial", 14, FontStyle.Bold);
                    boardButtons[i, j].Tag = new Point(i, j);
                    boardButtons[i, j].Click += BoardButton_Click;
                    SetCellColorAndText(boardButtons[i, j], boardMultipliers[i, j]);
                    boardButtons[i, j].FlatStyle = FlatStyle.Flat;
                    boardButtons[i, j].FlatAppearance.BorderSize = 1;
                    boardButtons[i, j].FlatAppearance.BorderColor = Color.Black;
                    boardPanel.Controls.Add(boardButtons[i, j]);
                }
            }
            this.Controls.Add(boardPanel);
            CreatePlayerPanels(boardPanel);
            CreateControlPanel(boardPanel);
            gameTimer = new System.Timers.Timer(1000);
            gameTimer.Elapsed += GameTimer_Elapsed;
            gameTimer.AutoReset = true;
        }
        private void CreatePlayerPanels(Panel boardPanel)
        {
            int boardWidth = BoardSize * CellSize;
            int boardX = boardPanel.Location.X;
            int startX = boardX;
            int startY = boardPanel.Bottom + 15;
            int panelHeight = 110;
            int panelSpacing = 10;
            int rowSpacing = 10;
            playerRackButtons = new List<List<Button>>();
            scoreLabels = new Label[numberOfPlayers];
            int playerPanelWidth;
            if (numberOfPlayers == 2)
            {
                playerPanelWidth = (boardWidth - panelSpacing) / 2;
                for (int playerIndex = 0; playerIndex < numberOfPlayers; playerIndex++)
                {
                    int panelX = startX + (playerIndex * (playerPanelWidth + panelSpacing));
                    CreateSinglePlayerPanel(playerIndex, panelX,
                                           startY, playerPanelWidth, panelHeight);
                }
            }
            else
            {
                playerPanelWidth = (boardWidth - panelSpacing) / 2;
                for (int playerIndex = 0; playerIndex < numberOfPlayers; playerIndex++)
                {
                    int row = playerIndex / 2;
                    int col = playerIndex % 2;
                    int panelY = startY + (row * (panelHeight + rowSpacing));
                    int panelX = startX + (col * (playerPanelWidth + panelSpacing));
                    CreateSinglePlayerPanel(playerIndex, panelX,
                                           panelY, playerPanelWidth, panelHeight);
                }
            }
        }
        private void CreateSinglePlayerPanel(int playerIndex, int x, int y, int width, int height)
        {
            Panel playerPanel = new Panel();
            playerPanel.Location = new Point(x, y);
            playerPanel.Size = new Size(width, height);
            playerPanel.BorderStyle = BorderStyle.FixedSingle;
            playerPanel.BackColor = Color.White;
            Panel colorStrip = new Panel();
            colorStrip.Location = new Point(5, 55);
            colorStrip.Size = new Size(width - 10, 5);
            colorStrip.BackColor = playerColors[playerIndex];
            playerPanel.Controls.Add(colorStrip);
            Label playerTitle = new Label();
            playerTitle.Text = $"{playerNames[playerIndex]}";
            playerTitle.Location = new Point(5, 10);
            playerTitle.Size = new Size(width - 10, 20);
            playerTitle.Font = new Font("Arial", 10, FontStyle.Bold);
            playerTitle.ForeColor = playerColors[playerIndex];
            playerPanel.Controls.Add(playerTitle);
            scoreLabels[playerIndex] = new Label();
            scoreLabels[playerIndex].Text = "0 очков";
            scoreLabels[playerIndex].Location = new Point(5, 30);
            scoreLabels[playerIndex].Size = new Size(width - 10, 20);
            scoreLabels[playerIndex].Font = new Font("Arial", 9);
            scoreLabels[playerIndex].ForeColor = Color.Black;
            playerPanel.Controls.Add(scoreLabels[playerIndex]);
            int buttonWidth = Math.Min(CellSize, (width - 20) / RackSize);
            int totalWidth = buttonWidth * RackSize;
            int buttonStartX = (width - totalWidth) / 2;
            List<Button> rackButtons = new List<Button>();
            for (int i = 0; i < RackSize; i++)
            {
                Button btn = new Button();
                btn.Size = new Size(buttonWidth, CellSize);
                btn.Location = new Point(buttonStartX + i * buttonWidth, 65);
                Font buttonFont;
                if (buttonWidth < 25) buttonFont = new Font("Arial", 10, FontStyle.Bold);
                else if (buttonWidth < 30) buttonFont = new Font("Arial", 12, FontStyle.Bold);
                else buttonFont = new Font("Arial", 14, FontStyle.Bold);
                btn.Font = buttonFont;
                btn.Tag = new Point(playerIndex, i);
                btn.Click += PlayerRackButton_Click;
                btn.BackColor = Color.White;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderColor = Color.LightGray;
                btn.FlatAppearance.BorderSize = 1;
                rackButtons.Add(btn);
                playerPanel.Controls.Add(btn);
            }
            if (playerRackButtons == null) playerRackButtons = new List<List<Button>>();
            playerRackButtons.Add(rackButtons);
            this.Controls.Add(playerPanel);
        }
        private void PlayerRackButton_Click(object sender, EventArgs e)
        {
            if (gameEnded) return;
            Button btn = (Button)sender;
            Point tag = (Point)btn.Tag;
            int playerIndex = tag.X;
            int rackIndex = tag.Y;
            if (playerIndex != currentPlayer) return;
            if (rackIndex < playerRacks[playerIndex].Count)
            {
                selectedLetter = playerRacks[playerIndex][rackIndex];
                for (int i = 0; i < numberOfPlayers; i++)
                {
                    for (int j = 0; j < RackSize; j++)
                    {
                        if (i == playerIndex && j < playerRackButtons[i].Count)
                        {
                            if (j == rackIndex)
                            {
                                if (selectedLetter == ' ')
                                {
                                    playerRackButtons[i][j].BackColor = Color.DarkGray;
                                    playerRackButtons[i][j].FlatAppearance.BorderColor = Color.Black;
                                    playerRackButtons[i][j].FlatAppearance.BorderSize = 1;
                                }
                                else
                                {
                                    playerRackButtons[i][j].BackColor = Color.LightYellow;
                                    playerRackButtons[i][j].FlatAppearance.BorderColor = Color.Gold;
                                    playerRackButtons[i][j].FlatAppearance.BorderSize = 2;
                                }
                            }
                            else
                            {
                                if (playerRacks[i][j] == ' ' && j < playerRacks[i].Count)
                                {
                                    playerRackButtons[i][j].BackColor = Color.Black;
                                    playerRackButtons[i][j].FlatAppearance.BorderColor = Color.Black;
                                    playerRackButtons[i][j].FlatAppearance.BorderSize = 1;
                                }
                                else
                                {
                                    playerRackButtons[i][j].BackColor = Color.White;
                                    playerRackButtons[i][j].FlatAppearance.BorderColor = Color.LightGray;
                                    playerRackButtons[i][j].FlatAppearance.BorderSize = 1;
                                }
                            }
                        }
                        else if (j < playerRackButtons[i].Count)
                        {
                            ResetRackHighlights(playerRackButtons[i]);
                        }
                    }
                }
                ResetBoardHighlights();
            }
        }
        private void CreateControlPanel(Panel boardPanel)
        {
            int panelX = boardPanel.Right + 20;
            int panelWidth = 280;
            Panel infoPanel = new Panel();
            infoPanel.Location = new Point(panelX, 40);
            infoPanel.Size = new Size(panelWidth, 430);
            infoPanel.BorderStyle = BorderStyle.FixedSingle;
            infoPanel.BackColor = Color.WhiteSmoke;
            Label titleLabel = new Label();
            titleLabel.Text = "СКРЭББЛ";
            titleLabel.Location = new Point(40, 10);
            titleLabel.Size = new Size(200, 30);
            titleLabel.Font = new Font("Arial", 16, FontStyle.Bold);
            titleLabel.ForeColor = Color.DarkBlue;
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;
            infoPanel.Controls.Add(titleLabel);
            playerCountLabel = new Label();
            playerCountLabel.Location = new Point(15, 55);
            playerCountLabel.Size = new Size(250, 20);
            playerCountLabel.Font = new Font("Arial", 12, FontStyle.Bold);
            playerCountLabel.Text = $"Игроков: {numberOfPlayers}";
            infoPanel.Controls.Add(playerCountLabel);
            currentPlayerLabel = new Label();
            currentPlayerLabel.Location = new Point(15, 80);
            currentPlayerLabel.Size = new Size(250, 20);
            currentPlayerLabel.Font = new Font("Arial", 12, FontStyle.Bold);
            infoPanel.Controls.Add(currentPlayerLabel);
            tilesLeftLabel = new Label();
            tilesLeftLabel.Location = new Point(15, 120);
            tilesLeftLabel.Size = new Size(250, 20);
            tilesLeftLabel.Font = new Font("Arial", 10, FontStyle.Bold);
            tilesLeftLabel.ForeColor = Color.DarkGreen;
            infoPanel.Controls.Add(tilesLeftLabel);
            timerLabel = new Label();
            timerLabel.Location = new Point(15, 140);
            timerLabel.Size = new Size(250, 15);
            timerLabel.Font = new Font("Arial", 10);
            infoPanel.Controls.Add(timerLabel);
            dictionaryStatusLabel = new Label();
            dictionaryStatusLabel.Location = new Point(15, 180);
            dictionaryStatusLabel.Size = new Size(250, 20);
            dictionaryStatusLabel.Font = new Font("Arial", 10);
            dictionaryStatusLabel.ForeColor = Color.DarkGreen;
            infoPanel.Controls.Add(dictionaryStatusLabel);
            hintLabel = new Label();
            hintLabel.Location = new Point(15, 200);
            hintLabel.Size = new Size(250, 90);
            hintLabel.Font = new Font("Arial", 9);
            hintLabel.BorderStyle = BorderStyle.FixedSingle;
            hintLabel.BackColor = Color.LightYellow;
            infoPanel.Controls.Add(hintLabel);
            Label passesInfoLabel = new Label();
            passesInfoLabel.Location = new Point(15, 300);
            passesInfoLabel.Size = new Size(250, 100);
            passesInfoLabel.Font = new Font("Arial", 8);
            passesInfoLabel.Name = "passesInfoLabel";
            passesInfoLabel.BorderStyle = BorderStyle.FixedSingle;
            passesInfoLabel.BackColor = Color.LightCyan;
            infoPanel.Controls.Add(passesInfoLabel);
            this.Controls.Add(infoPanel);
            Panel buttonPanel = new Panel();
            buttonPanel.Location = new Point(panelX, infoPanel.Bottom + 10);
            buttonPanel.Size = new Size(panelWidth, 300);
            buttonPanel.BackColor = Color.WhiteSmoke;
            int buttonY = 10;
            int buttonHeight = 35;
            int buttonSpacing = 5;
            submitButton = new Button();
            submitButton.Location = new Point(25, buttonY);
            submitButton.Size = new Size(230, buttonHeight);
            submitButton.Text = "Ход готов";
            submitButton.Font = new Font("Arial", 11, FontStyle.Bold);
            submitButton.BackColor = Color.LightGreen;
            submitButton.Click += SubmitButton_Click;
            buttonPanel.Controls.Add(submitButton);
            buttonY += buttonHeight + buttonSpacing;
            shuffleButton = new Button();
            shuffleButton.Location = new Point(25, buttonY);
            shuffleButton.Size = new Size(230, buttonHeight);
            shuffleButton.Text = "Перемешать буквы";
            shuffleButton.Font = new Font("Arial", 11);
            shuffleButton.Click += ShuffleButton_Click;
            buttonPanel.Controls.Add(shuffleButton);
            buttonY += buttonHeight + buttonSpacing;
            exchangeButton = new Button();
            exchangeButton.Location = new Point(25, buttonY);
            exchangeButton.Size = new Size(230, buttonHeight);
            exchangeButton.Text = "Обменять буквы";
            exchangeButton.Font = new Font("Arial", 11);
            exchangeButton.Click += ExchangeButton_Click;
            buttonPanel.Controls.Add(exchangeButton);
            buttonY += buttonHeight + buttonSpacing;
            passButton = new Button();
            passButton.Location = new Point(25, buttonY);
            passButton.Size = new Size(230, buttonHeight);
            passButton.Text = "Пропустить ход";
            passButton.Font = new Font("Arial", 11);
            passButton.Click += PassButton_Click;
            buttonPanel.Controls.Add(passButton);
            buttonY += buttonHeight + buttonSpacing;
            hintButton = new Button();
            hintButton.Location = new Point(25, buttonY);
            hintButton.Size = new Size(230, buttonHeight);
            hintButton.Text = "Подсказка";
            hintButton.Font = new Font("Arial", 11);
            hintButton.BackColor = Color.LightGoldenrodYellow;
            hintButton.Click += HintButton_Click;
            buttonPanel.Controls.Add(hintButton);
            buttonY += buttonHeight + buttonSpacing;
            loadDictionaryButton = new Button();
            loadDictionaryButton.Location = new Point(25, buttonY);
            loadDictionaryButton.Size = new Size(230, buttonHeight);
            loadDictionaryButton.Text = "Загрузить словарь";
            loadDictionaryButton.Font = new Font("Arial", 11);
            loadDictionaryButton.BackColor = Color.LightSkyBlue;
            loadDictionaryButton.Click += LoadDictionaryButton_Click;
            buttonPanel.Controls.Add(loadDictionaryButton);
            buttonY += buttonHeight + buttonSpacing;
            newGameButton = new Button();
            newGameButton.Location = new Point(25, buttonY);
            newGameButton.Size = new Size(230, buttonHeight);
            newGameButton.Text = "Новая игра";
            newGameButton.Font = new Font("Arial", 11, FontStyle.Bold);
            newGameButton.BackColor = Color.LightCoral;
            newGameButton.Click += NewGameButton_Click;
            buttonPanel.Controls.Add(newGameButton);
            this.Controls.Add(buttonPanel);
        }
        private void InitializeMultipliers()
        {
            boardMultipliers = new CellMultiplier[BoardSize, BoardSize];
            SetMultiplier(7, 7, CellMultiplier.DoubleWord);
            SetMultiplier(0, 0, CellMultiplier.TripleWord);
            SetMultiplier(0, 7, CellMultiplier.TripleWord);
            SetMultiplier(0, 14, CellMultiplier.TripleWord);
            SetMultiplier(7, 0, CellMultiplier.TripleWord);
            SetMultiplier(7, 14, CellMultiplier.TripleWord);
            SetMultiplier(14, 0, CellMultiplier.TripleWord);
            SetMultiplier(14, 7, CellMultiplier.TripleWord);
            SetMultiplier(14, 14, CellMultiplier.TripleWord);
            SetMultiplier(1, 1, CellMultiplier.DoubleWord);
            SetMultiplier(2, 2, CellMultiplier.DoubleWord);
            SetMultiplier(3, 3, CellMultiplier.DoubleWord);
            SetMultiplier(4, 4, CellMultiplier.DoubleWord);
            SetMultiplier(10, 10, CellMultiplier.DoubleWord);
            SetMultiplier(11, 11, CellMultiplier.DoubleWord);
            SetMultiplier(12, 12, CellMultiplier.DoubleWord);
            SetMultiplier(13, 13, CellMultiplier.DoubleWord);
            SetMultiplier(1, 13, CellMultiplier.DoubleWord);
            SetMultiplier(2, 12, CellMultiplier.DoubleWord);
            SetMultiplier(3, 11, CellMultiplier.DoubleWord);
            SetMultiplier(4, 10, CellMultiplier.DoubleWord);
            SetMultiplier(10, 4, CellMultiplier.DoubleWord);
            SetMultiplier(11, 3, CellMultiplier.DoubleWord);
            SetMultiplier(12, 2, CellMultiplier.DoubleWord);
            SetMultiplier(13, 1, CellMultiplier.DoubleWord);
            SetMultiplier(1, 5, CellMultiplier.TripleLetter);
            SetMultiplier(1, 9, CellMultiplier.TripleLetter);
            SetMultiplier(5, 1, CellMultiplier.TripleLetter);
            SetMultiplier(5, 5, CellMultiplier.TripleLetter);
            SetMultiplier(5, 9, CellMultiplier.TripleLetter);
            SetMultiplier(5, 13, CellMultiplier.TripleLetter);
            SetMultiplier(9, 1, CellMultiplier.TripleLetter);
            SetMultiplier(9, 5, CellMultiplier.TripleLetter);
            SetMultiplier(9, 9, CellMultiplier.TripleLetter);
            SetMultiplier(9, 13, CellMultiplier.TripleLetter);
            SetMultiplier(13, 5, CellMultiplier.TripleLetter);
            SetMultiplier(13, 9, CellMultiplier.TripleLetter);
            SetMultiplier(0, 3, CellMultiplier.DoubleLetter);
            SetMultiplier(0, 11, CellMultiplier.DoubleLetter);
            SetMultiplier(2, 6, CellMultiplier.DoubleLetter);
            SetMultiplier(2, 8, CellMultiplier.DoubleLetter);
            SetMultiplier(3, 0, CellMultiplier.DoubleLetter);
            SetMultiplier(3, 7, CellMultiplier.DoubleLetter);
            SetMultiplier(3, 14, CellMultiplier.DoubleLetter);
            SetMultiplier(6, 2, CellMultiplier.DoubleLetter);
            SetMultiplier(6, 6, CellMultiplier.DoubleLetter);
            SetMultiplier(6, 8, CellMultiplier.DoubleLetter);
            SetMultiplier(6, 12, CellMultiplier.DoubleLetter);
            SetMultiplier(7, 3, CellMultiplier.DoubleLetter);
            SetMultiplier(7, 11, CellMultiplier.DoubleLetter);
            SetMultiplier(8, 2, CellMultiplier.DoubleLetter);
            SetMultiplier(8, 6, CellMultiplier.DoubleLetter);
            SetMultiplier(8, 8, CellMultiplier.DoubleLetter);
            SetMultiplier(8, 12, CellMultiplier.DoubleLetter);
            SetMultiplier(11, 0, CellMultiplier.DoubleLetter);
            SetMultiplier(11, 7, CellMultiplier.DoubleLetter);
            SetMultiplier(11, 14, CellMultiplier.DoubleLetter);
            SetMultiplier(12, 6, CellMultiplier.DoubleLetter);
            SetMultiplier(12, 8, CellMultiplier.DoubleLetter);
            SetMultiplier(14, 3, CellMultiplier.DoubleLetter);
            SetMultiplier(14, 11, CellMultiplier.DoubleLetter);
        }
        private void SetMultiplier(int row, int col, CellMultiplier multiplier)
        {
            if (row >= 0 && row < BoardSize && col >= 0 && col < BoardSize)
                boardMultipliers[row, col] = multiplier;
        }
        private Color GetColorForMultiplier(CellMultiplier multiplier)
        {
            switch (multiplier)
            {
                case CellMultiplier.DoubleLetter: return Color.FromArgb(180, 230, 255);
                case CellMultiplier.TripleLetter: return Color.FromArgb(100, 150, 255);
                case CellMultiplier.DoubleWord: return Color.FromArgb(255, 180, 200);
                case CellMultiplier.TripleWord: return Color.FromArgb(255, 100, 100);
                default: return Color.White;
            }
        }
        private string GetMultiplierText(CellMultiplier multiplier)
        {
            switch (multiplier)
            {
                case CellMultiplier.DoubleLetter: return "x2\nб";
                case CellMultiplier.TripleLetter: return "x3\nб";
                case CellMultiplier.DoubleWord: return "x2\nсл";
                case CellMultiplier.TripleWord: return "x3\nсл";
                default: return "";
            }
        }
        private void SetCellColorAndText(Button button, CellMultiplier multiplier)
        {
            button.BackColor = GetColorForMultiplier(multiplier);
            if (multiplier != CellMultiplier.None)
            {
                button.Text = GetMultiplierText(multiplier);
                button.Font = new Font("Arial", 7, FontStyle.Bold);
                button.TextAlign = ContentAlignment.MiddleCenter;
                button.ForeColor = Color.Black;
            }
            else
            {
                button.Text = "";
                button.ForeColor = Color.Black;
            }
            button.FlatAppearance.BorderColor = Color.Black;
            button.FlatAppearance.BorderSize = 1;
        }
        private void LoadDictionaryFromFile()
        {
            try
            {
                string[] possiblePaths = new string[]
                {
                    "russian-nouns.txt"
                };
                string foundPath = null;
                foreach (string path in possiblePaths)
                {
                    if (File.Exists(path))
                    {
                        foundPath = path;
                        break;
                    }
                }
                if (foundPath == null)
                {
                    dictionary = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    wordVariations = new Dictionary<string, string>();
                    dictionaryStatusLabel.Text = "Словарь: не загружен";
                    MessageBox.Show("Файл словаря не найден.\n\nДля игры создайте файл 'russian-nouns.txt'\nв папке с игрой или выберите файл через кнопку 'Загрузить словарь'.\n\nФайл должен содержать русские существительные в нижнем регистре,\nкаждое слово на новой строке.",
                        "Информация", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                LoadDictionaryFile(foundPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке словаря: " + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                dictionary = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                wordVariations = new Dictionary<string, string>();
                dictionaryStatusLabel.Text = "Словарь: ошибка загрузки";
            }
        }
        private void LoadDictionaryFile(string filePath)
        {
            dictionary = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            wordVariations = new Dictionary<string, string>();
            int loadedWords = 0;
            int skippedWords = 0;
            int invalidWords = 0;
            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        skippedWords++;
                        continue;
                    }
                    string lowerLine = line.ToLower();
                    if (!IsValidDictionaryWord(lowerLine))
                    {
                        invalidWords++;
                        continue;
                    }
                    dictionary.Add(line.ToUpper());
                    loadedWords++;
                    string variationKey = GetWordVariationKey(line.ToUpper());
                    if (!wordVariations.ContainsKey(variationKey))
                    {
                        wordVariations.Add(variationKey, line.ToUpper());
                    }
                }
            }
            dictionaryStatusLabel.Text = $"Словарь: {loadedWords} слов";
            MessageBox.Show($"Словарь успешно загружен!\n\nЗагружено слов: {loadedWords}\nПропущено (неправильные): {invalidWords}\nПропущено (пустые): {skippedWords}\nФайл: {Path.GetFileName(filePath)}",
                "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private bool IsValidDictionaryWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word) || word.Length < 2)
                return false;
            foreach (char c in word)
            {
                if (!IsRussianLetter(c))
                    return false;
            }
            if (word.Contains("-") || word.Contains("'") || word.Contains("`") ||
                word.Contains("’") || word.Contains(".") || word.Contains(" "))
                return false;
            return true;
        }
        private bool IsRussianLetter(char c)
        {
            return (c >= 'А' && c <= 'Я') || (c >= 'а' && c <= 'я') || c == 'Ё' || c == 'ё';
        }
        private string GetWordVariationKey(string word)
        {
            return word.Replace('Ё', 'Е').Replace('ё', 'е');
        }
        private bool IsWordInDictionary(string word)
        {
            if (dictionary == null || dictionary.Count == 0)
                return false;
            string upperWord = word.ToUpper();
            if (dictionary.Contains(upperWord))
                return true;
            string variationKey = GetWordVariationKey(upperWord);
            if (wordVariations.ContainsKey(variationKey))
            {
                return true;
            }
            return false;
        }
        private void LoadDictionaryButton_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Выберите файл словаря";
            openFileDialog.Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*";
            openFileDialog.DefaultExt = "txt";
            openFileDialog.InitialDirectory = Application.StartupPath;
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    LoadDictionaryFile(openFileDialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при загрузке файла: " + ex.Message,
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private void InitializeGame()
        {
            random = new Random();
            playerScores = new List<int>();
            playerRacks = new List<List<char>>();
            consecutivePasses = new List<int>();
            for (int i = 0; i < numberOfPlayers; i++)
            {
                playerScores.Add(0);
                playerRacks.Add(new List<char>());
                consecutivePasses.Add(0);
            }
            currentPlayer = 0;
            selectedLetter = null;
            currentWordCells = new List<Point>();
            isFirstMove = true;
            gameEnded = false;
            timeLeft = TotalTimeSeconds;
            InitializeLetterBag();
            for (int i = 0; i < numberOfPlayers; i++)
            {
                FillPlayerRack(i);
            }
            ClearBoard();
            UpdatePlayerDisplays();
            UpdateScoreDisplay();
            UpdateCurrentPlayerDisplay();
            UpdateTilesLeftDisplay();
            UpdatePassesInfoDisplay();
            StartTimer();
        }
        private void InitializeLetterBag()
        {
            letterBag = new List<char>();
            Dictionary<char, int> letterDistribution = new Dictionary<char, int>
            {
                {'А', 10}, {'Б', 3}, {'В', 5}, {'Г', 3}, {'Д', 5},
                {'Е', 8}, {'Ё', 1}, {'Ж', 2}, {'З', 2}, {'И', 8},
                {'Й', 4}, {'К', 6}, {'Л', 4}, {'М', 5}, {'Н', 8},
                {'О', 10}, {'П', 6}, {'Р', 6}, {'С', 6}, {'Т', 5},
                {'У', 3}, {'Ф', 1}, {'Х', 2}, {'Ц', 1}, {'Ч', 2},
                {'Ш', 1}, {'Щ', 1}, {'Ъ', 1}, {'Ы', 2}, {'Ь', 2},
                {'Э', 1}, {'Ю', 1}, {'Я', 3}, {' ', 2}
            };
            foreach (var kvp in letterDistribution)
            {
                for (int i = 0; i < kvp.Value; i++)
                {
                    letterBag.Add(kvp.Key);
                }
            }
            ShuffleList(letterBag);
        }
        private void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
        private void FillPlayerRack(int playerIndex)
        {
            while (playerRacks[playerIndex].Count < RackSize && letterBag.Count > 0)
            {
                playerRacks[playerIndex].Add(DrawLetterFromBag());
            }
        }
        private char DrawLetterFromBag()
        {
            if (letterBag.Count > 0)
            {
                char letter = letterBag[0];
                letterBag.RemoveAt(0);
                return letter;
            }
            return ' ';
        }
        private void ClearBoard()
        {
            for (int i = 0; i < BoardSize; i++)
            {
                for (int j = 0; j < BoardSize; j++)
                {
                    boardButtons[i, j].Text = "";
                    SetCellColorAndText(boardButtons[i, j], boardMultipliers[i, j]);
                }
            }
        }
        private void UpdatePlayerDisplays()
        {
            for (int i = 0; i < numberOfPlayers; i++)
            {
                UpdateRackDisplay(i);
            }
        }
        private void UpdateRackDisplay(int playerIndex)
        {
            for (int i = 0; i < RackSize; i++)
            {
                if (i < playerRacks[playerIndex].Count && playerRacks[playerIndex][i] != ' ')
                {
                    playerRackButtons[playerIndex][i].Text = playerRacks[playerIndex][i].ToString();
                    playerRackButtons[playerIndex][i].Enabled = true;
                    playerRackButtons[playerIndex][i].BackColor = Color.White;
                    playerRackButtons[playerIndex][i].ForeColor = Color.Black;
                    playerRackButtons[playerIndex][i].FlatAppearance.BorderColor = Color.LightGray;
                    playerRackButtons[playerIndex][i].FlatAppearance.BorderSize = 1;
                }
                else if (i < playerRacks[playerIndex].Count && playerRacks[playerIndex][i] == ' ')
                {
                    playerRackButtons[playerIndex][i].Text = "";
                    playerRackButtons[playerIndex][i].Enabled = true;
                    playerRackButtons[playerIndex][i].BackColor = Color.Black;
                    playerRackButtons[playerIndex][i].ForeColor = Color.Black;
                    playerRackButtons[playerIndex][i].FlatAppearance.BorderColor = Color.Black;
                    playerRackButtons[playerIndex][i].FlatAppearance.BorderSize = 1;
                }
                else
                {
                    playerRackButtons[playerIndex][i].Text = "";
                    playerRackButtons[playerIndex][i].Enabled = false;
                    playerRackButtons[playerIndex][i].BackColor = Color.White;
                    playerRackButtons[playerIndex][i].FlatAppearance.BorderColor = Color.LightGray;
                    playerRackButtons[playerIndex][i].FlatAppearance.BorderSize = 1;
                }
            }
        }
        private void UpdateScoreDisplay()
        {
            for (int i = 0; i < numberOfPlayers; i++)
            {
                if (scoreLabels[i] != null)
                {
                    scoreLabels[i].Text = $"{playerScores[i]} очков";
                }
            }
        }
        private void UpdateCurrentPlayerDisplay()
        {
            currentPlayerLabel.Text = $"Ходит: {playerNames[currentPlayer]}";
            if (currentPlayer < playerColors.Count)
            {
                currentPlayerLabel.ForeColor = playerColors[currentPlayer];
            }
            playerCountLabel.Text = $"Игроков: {numberOfPlayers} | Ход: {currentPlayer + 1}/{numberOfPlayers}";
        }
        private void UpdateTilesLeftDisplay()
        {
            if (tilesLeftLabel != null)
            {
                int tilesInBags = letterBag.Count;
                int tilesOnRacks = 0;
                int tilesOnBoard = 0;
                for (int i = 0; i < numberOfPlayers; i++)
                {
                    tilesOnRacks += playerRacks[i].Count;
                }
                for (int i = 0; i < BoardSize; i++)
                {
                    for (int j = 0; j < BoardSize; j++)
                    {
                        string cellText = boardButtons[i, j].Text;
                        if (!string.IsNullOrEmpty(cellText) && cellText != "▣" &&
                            !cellText.Contains("x2") && !cellText.Contains("x3"))
                        {
                            tilesOnBoard++;
                        }
                        else if (cellText == "" && boardButtons[i, j].BackColor == Color.Black)
                        {
                            tilesOnBoard++;
                        }
                    }
                }
                int totalTiles = tilesInBags + tilesOnRacks + tilesOnBoard;
                tilesLeftLabel.Text = $"Фишек осталось: {tilesInBags} (всего: {totalTiles})";
                if (tilesInBags <= 10)
                    tilesLeftLabel.ForeColor = Color.Red;
                else if (tilesInBags <= 30)
                    tilesLeftLabel.ForeColor = Color.Orange;
                else
                    tilesLeftLabel.ForeColor = Color.DarkGreen;
            }
        }
        private void UpdatePassesInfoDisplay()
        {
            foreach (Control control in this.Controls)
            {
                if (control is Panel && control.Controls.Find("passesInfoLabel", true).Length > 0)
                {
                    Label passesInfoLabel = (Label)control.Controls.Find("passesInfoLabel", true)[0];
                    string passesInfo = "Пропуски ходов:\n";
                    for (int i = 0; i < numberOfPlayers; i++)
                    {
                        passesInfo += $"{playerNames[i]}: {consecutivePasses[i]} раз\n";
                    }
                    passesInfoLabel.Text = passesInfo;
                    if (consecutivePasses.All(p => p >= 2))
                    {
                        passesInfoLabel.BackColor = Color.LightCoral;
                        passesInfoLabel.Text += "\nВнимание: 2 круга пропусков!";
                    }
                    else if (consecutivePasses.Any(p => p >= 2))
                    {
                        passesInfoLabel.BackColor = Color.LightYellow;
                    }
                    else
                    {
                        passesInfoLabel.BackColor = Color.LightCyan;
                    }
                    break;
                }
            }
        }
        private void StartTimer()
        {
            timeLeft = TotalTimeSeconds;
            UpdateTimerDisplay();
            gameTimer.Start();
        }
        private void UpdateTimerDisplay()
        {
            if (timerLabel.InvokeRequired)
            {
                timerLabel.Invoke(new Action(UpdateTimerDisplay));
                return;
            }
            int minutes = timeLeft / 60;
            int seconds = timeLeft % 60;
            timerLabel.Text = "Время: " + minutes.ToString("00") + ":" + seconds.ToString("00");
            if (timeLeft <= 30)
                timerLabel.ForeColor = Color.Red;
            else if (timeLeft <= 60)
                timerLabel.ForeColor = Color.Orange;
            else
                timerLabel.ForeColor = Color.Black;
        }
        private void GameTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => { GameTimer_Elapsed(sender, e); }));
                return;
            }
            timeLeft--;
            UpdateTimerDisplay();
            if (timeLeft <= 0)
            {
                gameTimer.Stop();
                MessageBox.Show($"Время вышло! {playerNames[currentPlayer]} пропускает ход.",
                    "Время", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                consecutivePasses[currentPlayer]++;
                UpdatePassesInfoDisplay();
                SwitchToNextPlayer();
            }
        }
        private void BoardButton_Click(object sender, EventArgs e)
        {
            if (gameEnded) return;
            Button btn = (Button)sender;
            Point pos = (Point)btn.Tag;
            if (selectedLetter.HasValue && (string.IsNullOrEmpty(btn.Text) ||
                btn.Text.Contains("x2") || btn.Text.Contains("x3")))
            {
                if (isFirstMove)
                {
                    if (currentWordCells.Count == 0)
                    {
                        if (pos.X != 7 || pos.Y != 7)
                        {
                            MessageBox.Show("Первая буква первого хода должна быть на центральной клетке (H8)!",
                                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                    }
                    else
                    {
                        bool sameRow = currentWordCells.All(p => p.X == currentWordCells[0].X);
                        bool sameCol = currentWordCells.All(p => p.Y == currentWordCells[0].Y);
                        if (!sameRow && !sameCol)
                        {
                            MessageBox.Show("Все буквы первого хода должны быть на одной линии!",
                                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                        bool passesThroughCenter = false;
                        foreach (Point p in currentWordCells)
                        {
                            if (p.X == 7 && p.Y == 7)
                            {
                                passesThroughCenter = true;
                                break;
                            }
                        }
                        if (!passesThroughCenter)
                        {
                            MessageBox.Show("Первое слово должно проходить через центральную клетку (H8)!",
                                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                    }
                }
                else
                {
                    if (!IsAdjacentToExistingLetters(pos))
                    {
                        MessageBox.Show("Новая буква должна примыкать к существующим буквам!",
                            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                }
                if (selectedLetter.Value == ' ')
                {
                    btn.Text = "";
                    btn.BackColor = Color.Black;
                    btn.ForeColor = Color.Black;
                    btn.FlatAppearance.BorderColor = Color.Black;
                    btn.FlatAppearance.BorderSize = 1;
                }
                else
                {
                    btn.Text = selectedLetter.Value.ToString();
                    btn.BackColor = Color.White;
                    btn.ForeColor = Color.Black;
                    btn.FlatAppearance.BorderColor = Color.Black;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.Font = new Font("Arial", 14, FontStyle.Bold);
                }
                btn.TextAlign = ContentAlignment.MiddleCenter;
                currentWordCells.Add(pos);
                playerRacks[currentPlayer].Remove(selectedLetter.Value);
                selectedLetter = null;
                for (int i = 0; i < numberOfPlayers; i++)
                {
                    ResetRackHighlights(playerRackButtons[i]);
                }
                UpdatePlayerDisplays();
            }
        }
        private bool IsAdjacentToExistingLetters(Point pos)
        {
            if (isFirstMove) return true;
            Point[] dirs = { new Point(-1, 0), new Point(1, 0), new Point(0, -1), new Point(0, 1) };
            foreach (Point dir in dirs)
            {
                int nr = pos.X + dir.X;
                int nc = pos.Y + dir.Y;
                if (nr >= 0 && nr < BoardSize && nc >= 0 && nc < BoardSize)
                {
                    string cellText = boardButtons[nr, nc].Text;
                    if (!string.IsNullOrEmpty(cellText) && cellText != "▣" &&
                        !cellText.Contains("x2") && !cellText.Contains("x3"))
                        return true;
                    else if (cellText == "" && boardButtons[nr, nc].BackColor == Color.Black)
                    {
                        return true;
                    }
                }
            }
            if (currentWordCells.Count > 0)
            {
                foreach (Point existingCell in currentWordCells)
                {
                    if (Math.Abs(existingCell.X - pos.X) + Math.Abs(existingCell.Y - pos.Y) == 1)
                        return true;
                }
            }
            return false;
        }
        private void SubmitButton_Click(object sender, EventArgs e)
        {
            if (gameEnded) return;
            if (currentWordCells.Count == 0)
            {
                MessageBox.Show("Сначала разместите хотя бы одну букву на поле!",
                    "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (isFirstMove)
            {
                if (currentWordCells.Count < 2)
                {
                    MessageBox.Show("Первое слово должно состоять как минимум из двух букв!",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UndoCurrentMove();
                    return;
                }
                bool passesThroughCenter = false;
                foreach (Point cell in currentWordCells)
                {
                    if (cell.X == 7 && cell.Y == 7)
                    {
                        passesThroughCenter = true;
                        break;
                    }
                }
                if (!passesThroughCenter)
                {
                    MessageBox.Show("Первое слово должно проходить через центральную клетку (H8)!",
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UndoCurrentMove();
                    return;
                }
            }
            List<string> formedWords = GetAllFormedWords();
            bool allWordsValid = true;
            List<string> invalidWords = new List<string>();
            foreach (string word in formedWords)
            {
                if (!IsWordInDictionary(word))
                {
                    allWordsValid = false;
                    invalidWords.Add(word);
                }
            }
            if (!allWordsValid)
            {
                MessageBox.Show($"Слова не найдены в словаре:\n{string.Join("\n", invalidWords)}\n\nХод отменен.",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UndoCurrentMove();
                return;
            }
            int turnScore = CalculateTurnScore(formedWords);
            bool usedAllLetters = false;
            if (currentWordCells.Count == RackSize && playerRacks[currentPlayer].Count == 0)
            {
                int lettersInRackBeforeMove = playerRacks[currentPlayer].Count + currentWordCells.Count;
                if (lettersInRackBeforeMove == RackSize)
                {
                    turnScore += 50;
                    usedAllLetters = true;
                }
            }
            playerScores[currentPlayer] += turnScore;
            consecutivePasses[currentPlayer] = 0;
            FillPlayerRack(currentPlayer);
            currentWordCells.Clear();
            isFirstMove = false;
            UpdateScoreDisplay();
            UpdatePlayerDisplays();
            UpdateTilesLeftDisplay();
            UpdatePassesInfoDisplay();
            string message = $"Ход принят!\nОбразовано слов: {formedWords.Count}\nОчков за ход: {turnScore}";
            if (usedAllLetters)
            {
                message += "\nБОНУС: +50 очков за использование всех 7 букв!";
            }
            MessageBox.Show(message, "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            CheckForEndGame();
            if (!gameEnded)
            {
                SwitchToNextPlayer();
            }
        }
        private List<string> GetAllFormedWords()
        {
            List<string> words = new List<string>();
            string mainWord = GetMainWord();
            if (!string.IsNullOrEmpty(mainWord) && mainWord.Length > 1)
                words.Add(mainWord);
            List<string> additional = GetAdditionalWords();
            words.AddRange(additional.Where(w => w.Length > 1));
            return words.Distinct().ToList();
        }
        private string GetMainWord()
        {
            if (currentWordCells.Count == 0) return "";
            List<Point> sorted = currentWordCells.OrderBy(p => p.X).ThenBy(p => p.Y).ToList();
            bool isHorizontal = sorted.All(p => p.X == sorted[0].X);
            bool isVertical = sorted.All(p => p.Y == sorted[0].Y);
            if (!isHorizontal && !isVertical) return "";
            if (isHorizontal)
            {
                int row = sorted[0].X;
                int start = sorted[0].Y;
                int end = sorted[sorted.Count - 1].Y;
                while (start > 0 && !string.IsNullOrEmpty(boardButtons[row, start - 1].Text) &&
                       boardButtons[row, start - 1].Text != "▣" &&
                       !boardButtons[row, start - 1].Text.Contains("x2") &&
                       !boardButtons[row, start - 1].Text.Contains("x3"))
                    start--;
                while (start > 0 && boardButtons[row, start - 1].Text == "" &&
                       boardButtons[row, start - 1].BackColor == Color.Black)
                    start--;
                while (end < BoardSize - 1 && !string.IsNullOrEmpty(boardButtons[row, end + 1].Text) &&
                       boardButtons[row, end + 1].Text != "▣" &&
                       !boardButtons[row, end + 1].Text.Contains("x2") &&
                       !boardButtons[row, end + 1].Text.Contains("x3"))
                    end++;
                while (end < BoardSize - 1 && boardButtons[row, end + 1].Text == "" &&
                       boardButtons[row, end + 1].BackColor == Color.Black)
                    end++;
                return BuildWord(row, start, 0, 1, end - start + 1);
            }
            else
            {
                int col = sorted[0].Y;
                int start = sorted[0].X;
                int end = sorted[sorted.Count - 1].X;
                while (start > 0 && !string.IsNullOrEmpty(boardButtons[start - 1, col].Text) &&
                       boardButtons[start - 1, col].Text != "▣" &&
                       !boardButtons[start - 1, col].Text.Contains("x2") &&
                       !boardButtons[start - 1, col].Text.Contains("x3"))
                    start--;
                while (start > 0 && boardButtons[start - 1, col].Text == "" &&
                       boardButtons[start - 1, col].BackColor == Color.Black)
                    start--;
                while (end < BoardSize - 1 && !string.IsNullOrEmpty(boardButtons[end + 1, col].Text) &&
                       boardButtons[end + 1, col].Text != "▣" &&
                       !boardButtons[end + 1, col].Text.Contains("x2") &&
                       !boardButtons[end + 1, col].Text.Contains("x3"))
                    end++;
                while (end < BoardSize - 1 && boardButtons[end + 1, col].Text == "" &&
                       boardButtons[end + 1, col].BackColor == Color.Black)
                    end++;
                return BuildWord(start, col, 1, 0, end - start + 1);
            }
        }
        private List<string> GetAdditionalWords()
        {
            List<string> words = new List<string>();
            foreach (Point cell in currentWordCells)
            {
                string verticalWord = GetVerticalWordAt(cell.X, cell.Y);
                if (!string.IsNullOrEmpty(verticalWord) && verticalWord.Length > 1 && !words.Contains(verticalWord))
                    words.Add(verticalWord);
                string horizontalWord = GetHorizontalWordAt(cell.X, cell.Y);
                if (!string.IsNullOrEmpty(horizontalWord) && horizontalWord.Length > 1 && !words.Contains(horizontalWord))
                    words.Add(horizontalWord);
            }
            return words;
        }
        private string GetVerticalWordAt(int row, int col)
        {
            string cellText = boardButtons[row, col].Text;
            bool isJoker = (cellText == "" && boardButtons[row, col].BackColor == Color.Black);
            if ((string.IsNullOrEmpty(cellText) && !isJoker) || cellText == "▣" ||
                cellText.Contains("x2") || cellText.Contains("x3"))
                return "";
            int start = row;
            int end = row;
            while (start > 0 && !string.IsNullOrEmpty(boardButtons[start - 1, col].Text) &&
                   boardButtons[start - 1, col].Text != "▣" &&
                   !boardButtons[start - 1, col].Text.Contains("x2") &&
                   !boardButtons[start - 1, col].Text.Contains("x3"))
                start--;
            while (start > 0 && boardButtons[start - 1, col].Text == "" &&
                   boardButtons[start - 1, col].BackColor == Color.Black)
                start--;
            while (end < BoardSize - 1 && !string.IsNullOrEmpty(boardButtons[end + 1, col].Text) &&
                   boardButtons[end + 1, col].Text != "▣" &&
                   !boardButtons[end + 1, col].Text.Contains("x2") &&
                   !boardButtons[end + 1, col].Text.Contains("x3"))
                end++;
            while (end < BoardSize - 1 && boardButtons[end + 1, col].Text == "" &&
                   boardButtons[end + 1, col].BackColor == Color.Black)
                end++;
            if (end - start + 1 <= 1)
                return "";
            return BuildWord(start, col, 1, 0, end - start + 1);
        }
        private string GetHorizontalWordAt(int row, int col)
        {
            string cellText = boardButtons[row, col].Text;
            bool isJoker = (cellText == "" && boardButtons[row, col].BackColor == Color.Black);
            if ((string.IsNullOrEmpty(cellText) && !isJoker) || cellText == "▣" ||
                cellText.Contains("x2") || cellText.Contains("x3"))
                return "";
            int start = col;
            int end = col;
            while (start > 0 && !string.IsNullOrEmpty(boardButtons[row, start - 1].Text) &&
                   boardButtons[row, start - 1].Text != "▣" &&
                   !boardButtons[row, start - 1].Text.Contains("x2") &&
                   !boardButtons[row, start - 1].Text.Contains("x3"))
                start--;
            while (start > 0 && boardButtons[row, start - 1].Text == "" &&
                   boardButtons[row, start - 1].BackColor == Color.Black)
                start--;
            while (end < BoardSize - 1 && !string.IsNullOrEmpty(boardButtons[row, end + 1].Text) &&
                   boardButtons[row, end + 1].Text != "▣" &&
                   !boardButtons[row, end + 1].Text.Contains("x2") &&
                   !boardButtons[row, end + 1].Text.Contains("x3"))
                end++;
            while (end < BoardSize - 1 && boardButtons[row, end + 1].Text == "" &&
                   boardButtons[row, end + 1].BackColor == Color.Black)
                end++;
            if (end - start + 1 <= 1)
                return "";
            return BuildWord(row, start, 0, 1, end - start + 1);
        }
        private string BuildWord(int startRow, int startCol, int rowStep, int colStep, int length)
        {
            string word = "";
            for (int i = 0; i < length; i++)
            {
                int r = startRow + i * rowStep;
                int c = startCol + i * colStep;
                string cellText = boardButtons[r, c].Text;
                if (cellText == "" && boardButtons[r, c].BackColor == Color.Black)
                {
                    word += " ";
                }
                else
                {
                    word += cellText.Replace("▣", "");
                }
            }
            return word;
        }
        private int CalculateTurnScore(List<string> words)
        {
            int totalScore = 0;
            foreach (string word in words)
            {
                int wordScore = 0;
                int wordMultiplier = 1;
                List<Point> wordCells = GetCellsForWord(word);
                foreach (Point cell in wordCells)
                {
                    string cellText = boardButtons[cell.X, cell.Y].Text;
                    if (string.IsNullOrEmpty(cellText)) continue;
                    if (cellText == "" && boardButtons[cell.X, cell.Y].BackColor == Color.Black)
                    {
                        wordScore += 0;
                    }
                    else if (letterValues.ContainsKey(cellText[0]))
                    {
                        int letterScore = letterValues[cellText[0]];
                        if (currentWordCells.Contains(cell))
                        {
                            switch (boardMultipliers[cell.X, cell.Y])
                            {
                                case CellMultiplier.DoubleLetter:
                                    letterScore *= 2;
                                    break;
                                case CellMultiplier.TripleLetter:
                                    letterScore *= 3;
                                    break;
                            }
                        }
                        wordScore += letterScore;
                    }
                    if (currentWordCells.Contains(cell))
                    {
                        switch (boardMultipliers[cell.X, cell.Y])
                        {
                            case CellMultiplier.DoubleWord:
                                wordMultiplier *= 2;
                                break;
                            case CellMultiplier.TripleWord:
                                wordMultiplier *= 3;
                                break;
                        }
                    }
                }
                totalScore += wordScore * wordMultiplier;
            }
            return totalScore;
        }
        private List<Point> GetCellsForWord(string word)
        {
            List<Point> cells = new List<Point>();
            for (int i = 0; i < BoardSize; i++)
            {
                for (int j = 0; j < BoardSize; j++)
                {
                    string cellText = boardButtons[i, j].Text;
                    if (!string.IsNullOrEmpty(cellText) && cellText != "▣" &&
                        !cellText.Contains("x2") && !cellText.Contains("x3"))
                    {
                        string horizontalWord = GetHorizontalWordAt(i, j);
                        if (horizontalWord == word)
                        {
                            int start = j;
                            while (start > 0 && !string.IsNullOrEmpty(boardButtons[i, start - 1].Text) &&
                                   boardButtons[i, start - 1].Text != "▣" &&
                                   !boardButtons[i, start - 1].Text.Contains("x2") &&
                                   !boardButtons[i, start - 1].Text.Contains("x3"))
                                start--;
                            for (int k = 0; k < word.Length; k++)
                                cells.Add(new Point(i, start + k));
                            return cells;
                        }
                        string verticalWord = GetVerticalWordAt(i, j);
                        if (verticalWord == word)
                        {
                            int start = i;
                            while (start > 0 && !string.IsNullOrEmpty(boardButtons[start - 1, j].Text) &&
                                   boardButtons[start - 1, j].Text != "▣" &&
                                   !boardButtons[start - 1, j].Text.Contains("x2") &&
                                   !boardButtons[start - 1, j].Text.Contains("x3"))
                                start--;
                            for (int k = 0; k < word.Length; k++)
                                cells.Add(new Point(start + k, j));
                            return cells;
                        }
                    }
                    else if (cellText == "" && boardButtons[i, j].BackColor == Color.Black)
                    {
                        string horizontalWord = GetHorizontalWordAt(i, j);
                        if (horizontalWord == word)
                        {
                            int start = j;
                            while (start > 0 && !string.IsNullOrEmpty(boardButtons[i, start - 1].Text) &&
                                   boardButtons[i, start - 1].Text != "▣" &&
                                   !boardButtons[i, start - 1].Text.Contains("x2") &&
                                   !boardButtons[i, start - 1].Text.Contains("x3"))
                                start--;
                            for (int k = 0; k < word.Length; k++)
                                cells.Add(new Point(i, start + k));
                            return cells;
                        }
                        string verticalWord = GetVerticalWordAt(i, j);
                        if (verticalWord == word)
                        {
                            int start = i;
                            while (start > 0 && !string.IsNullOrEmpty(boardButtons[start - 1, j].Text) &&
                                   boardButtons[start - 1, j].Text != "▣" &&
                                   !boardButtons[start - 1, j].Text.Contains("x2") &&
                                   !boardButtons[start - 1, j].Text.Contains("x3"))
                                start--;
                            for (int k = 0; k < word.Length; k++)
                                cells.Add(new Point(start + k, j));
                            return cells;
                        }
                    }
                }
            }
            return cells;
        }
        private void UndoCurrentMove()
        {
            foreach (Point cell in currentWordCells)
            {
                string cellText = boardButtons[cell.X, cell.Y].Text;
                if (!string.IsNullOrEmpty(cellText))
                {
                    char letterToAdd = cellText[0];
                    playerRacks[currentPlayer].Add(letterToAdd);
                }
                else if (boardButtons[cell.X, cell.Y].BackColor == Color.Black && cellText == "")
                {
                    playerRacks[currentPlayer].Add(' ');
                }
                boardButtons[cell.X, cell.Y].Text = "";
                SetCellColorAndText(boardButtons[cell.X, cell.Y], boardMultipliers[cell.X, cell.Y]);
            }
            currentWordCells.Clear();
            UpdatePlayerDisplays();
            UpdateTilesLeftDisplay();
            ResetBoardHighlights();
        }
        private void ShuffleButton_Click(object sender, EventArgs e)
        {
            if (gameEnded) return;
            ShuffleList(playerRacks[currentPlayer]);
            UpdatePlayerDisplays();
        }
        private void ExchangeButton_Click(object sender, EventArgs e)
        {
            if (gameEnded) return;
            if (letterBag.Count < RackSize)
            {
                MessageBox.Show("В мешке недостаточно букв для обмена!",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show("Обменять все буквы? После обмена ход перейдет следующему игроку.",
                "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            foreach (char letter in playerRacks[currentPlayer])
            {
                letterBag.Add(letter);
            }
            playerRacks[currentPlayer].Clear();
            ShuffleList(letterBag);
            FillPlayerRack(currentPlayer);
            consecutivePasses[currentPlayer]++;
            UpdatePlayerDisplays();
            UpdateTilesLeftDisplay();
            UpdatePassesInfoDisplay();
            MessageBox.Show("Буквы успешно обменены! Ход переходит следующему игроку.",
                "Обмен", MessageBoxButtons.OK, MessageBoxIcon.Information);
            SwitchToNextPlayer();
        }
        private void HintButton_Click(object sender, EventArgs e)
        {
            if (gameEnded || dictionary == null || dictionary.Count == 0) return;
            List<string> possible = FindPossibleWords(playerRacks[currentPlayer]);
            if (possible.Count > 0)
            {
                Random rnd = new Random();
                List<string> hints = new List<string>();
                for (int i = 0; i < Math.Min(3, possible.Count); i++)
                {
                    int idx = rnd.Next(possible.Count);
                    hints.Add(possible[idx]);
                    possible.RemoveAt(idx);
                }
                hintLabel.Text = "Возможные слова:\n" + string.Join("\n", hints);
            }
            else
            {
                hintLabel.Text = "Не найдено слов\nиз ваших букв\nСловарь: " + dictionary.Count + " слов";
            }
        }
        private List<string> FindPossibleWords(List<char> letters)
        {
            List<string> result = new List<string>();
            if (dictionary == null || dictionary.Count == 0)
                return result;
            string lettersStr = new string(letters.Where(c => c != ' ').ToArray()).ToUpper();
            foreach (string word in dictionary)
            {
                if (word.Length <= 7 && word.Length >= 2 && CanFormWord(word, lettersStr))
                {
                    int score = 0;
                    foreach (char c in word)
                    {
                        if (letterValues.ContainsKey(c))
                            score += letterValues[c];
                    }
                    result.Add(word + " (" + score.ToString() + " очков)");
                }
            }
            return result.OrderByDescending(w =>
            {
                string scorePart = w.Split('(')[1].Split(' ')[0];
                return int.Parse(scorePart);
            }).Take(10).ToList();
        }
        private bool CanFormWord(string word, string available)
        {
            List<char> letters = available.ToList();
            foreach (char c in word)
            {
                if (!letters.Contains(c))
                    return false;
                letters.Remove(c);
            }
            return true;
        }
        private void PassButton_Click(object sender, EventArgs e)
        {
            if (gameEnded) return;
            if (MessageBox.Show("Пропустить ход?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                consecutivePasses[currentPlayer]++;
                UpdatePassesInfoDisplay();
                SwitchToNextPlayer();
            }
        }
        private void CheckForEndGame()
        {
            if (playerRacks[currentPlayer].Count == 0 && letterBag.Count == 0)
            {
                EndGame(currentPlayer, "used_all_tiles");
                return;
            }
            if (consecutivePasses.All(p => p >= 2))
            {
                EndGame(-1, "all_passed_two_rounds");
                return;
            }
            if (letterBag.Count == 0)
            {
                bool canAnyonePlay = false;
                for (int i = 0; i < numberOfPlayers; i++)
                {
                    if (CanPlayerMakeMove(i))
                    {
                        canAnyonePlay = true;
                        break;
                    }
                }
                if (!canAnyonePlay)
                {
                    EndGame(-1, "no_moves_possible");
                }
            }
        }
        private bool CanPlayerMakeMove(int playerIndex)
        {
            return playerRacks[playerIndex].Count > 0;
        }

        private void EndGame(int playerWhoFinished, string endReason)
        {
            if (gameEnded) return;
            gameEnded = true;
            gameTimer.Stop();

            int[] leftoverScores = new int[numberOfPlayers];
            for (int i = 0; i < numberOfPlayers; i++)
            {
                leftoverScores[i] = playerRacks[i].Sum(c =>
                    letterValues.ContainsKey(c) ? letterValues[c] : 0);
            }

            if (playerWhoFinished >= 0)
            {
                for (int i = 0; i < numberOfPlayers; i++)
                {
                    if (i != playerWhoFinished)
                    {
                        playerScores[playerWhoFinished] += leftoverScores[i];
                        playerScores[i] -= leftoverScores[i];
                        if (playerScores[i] < 0) playerScores[i] = 0;
                    }
                }
            }
            else
            {
                for (int i = 0; i < numberOfPlayers; i++)
                {
                    playerScores[i] -= leftoverScores[i];
                    if (playerScores[i] < 0) playerScores[i] = 0;
                }
            }

            UpdateScoreDisplay();

            string message = "";

            switch (endReason)
            {
                case "used_all_tiles":
                    message += $"ИГРА ОКОНЧЕНА!\n";
                    break;
                case "all_passed_two_rounds":
                    message += "ИГРА ОКОНЧЕНА!\nВСЕ ИГРОКИ ПРОПУСТИЛИ ХОД ПО 2 КРУГА ПОДРЯД\n";
                    break;
                case "no_moves_possible":
                    message += "ИГРА ОКОНЧЕНА!\n";
                    break;
            }

            var rankedPlayers = playerScores
                .Select((score, index) => new { Index = index, Score = score, Name = playerNames[index] })
                .OrderByDescending(p => p.Score)
                .ToList();

            var winners = rankedPlayers.Where(p => p.Score == rankedPlayers[0].Score).ToList();

            if (winners.Count == 1)
            {
                message += $"\n🏆 ПОБЕДА ИГРОКА {winners[0].Name}!\n";
            }
            else
            {
                message += "\nНИЧЬЯ!\n";
            }

            message += "\nРезультаты:\n";
            for (int i = 0; i < rankedPlayers.Count; i++)
            {
                message += $"{rankedPlayers[i].Name}: {rankedPlayers[i].Score} очков\n";
            }

            MessageBox.Show(message, "Конец игры", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private int CountTilesOnBoard()
        {
            int count = 0;
            for (int i = 0; i < BoardSize; i++)
            {
                for (int j = 0; j < BoardSize; j++)
                {
                    string cellText = boardButtons[i, j].Text;
                    if (!string.IsNullOrEmpty(cellText) && cellText != "▣" &&
                        !cellText.Contains("x2") && !cellText.Contains("x3"))
                    {
                        count++;
                    }
                    else if (cellText == "" && boardButtons[i, j].BackColor == Color.Black)
                    {
                        count++;
                    }
                }
            }
            return count;
        }
        private void SwitchToNextPlayer()
        {
            if (gameEnded) return;
            if (currentWordCells.Count > 0)
            {
                UndoCurrentMove();
            }
            currentWordCells.Clear();
            selectedLetter = null;
            for (int i = 0; i < numberOfPlayers; i++)
            {
                ResetRackHighlights(playerRackButtons[i]);
            }
            ResetBoardHighlights();
            currentPlayer = (currentPlayer + 1) % numberOfPlayers;
            timeLeft = TotalTimeSeconds;
            UpdateTimerDisplay();
            gameTimer.Start();
            UpdateCurrentPlayerDisplay();
            UpdateTilesLeftDisplay();
            hintLabel.Text = "";
            CheckForEndGame();
        }
        private void NewGameButton_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Начать новую игру? Текущий прогресс будет потерян.",
                "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                gameTimer.Stop();
                this.Controls.Clear();
                AskNumberOfPlayers();
            }
        }
        private void ResetRackHighlights(List<Button> rackButtons)
        {
            foreach (Button btn in rackButtons)
            {
                if (btn.BackColor == Color.Black && btn.Text == "")
                {
                    btn.BackColor = Color.Black;
                    btn.ForeColor = Color.Black;
                    btn.FlatAppearance.BorderColor = Color.Black;
                    btn.FlatAppearance.BorderSize = 1;
                }
                else if (btn.Text == "")
                {
                    btn.BackColor = Color.White;
                    btn.ForeColor = Color.Black;
                    btn.FlatAppearance.BorderColor = Color.LightGray;
                    btn.FlatAppearance.BorderSize = 1;
                }
                else
                {
                    btn.BackColor = Color.White;
                    btn.ForeColor = Color.Black;
                    btn.FlatAppearance.BorderColor = Color.LightGray;
                    btn.FlatAppearance.BorderSize = 1;
                }
            }
        }
        private void ResetBoardHighlights()
        {
            for (int i = 0; i < BoardSize; i++)
            {
                for (int j = 0; j < BoardSize; j++)
                {
                    string cellText = boardButtons[i, j].Text;
                    if (string.IsNullOrEmpty(cellText) || cellText.Contains("x2") || cellText.Contains("x3"))
                        SetCellColorAndText(boardButtons[i, j], boardMultipliers[i, j]);
                }
            }
        }
    }
}