using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ICityMap
{
    public partial class ContractsForm : BaseForm
    {
        // Constants for folder names under each contract
        private const string SoftCopyFolderName = "soft copy";
        private const string ScanFolderName = "scan";
        private const string LogsFolderName = "Logs";

        // Selection state
        private string selectedContractName = string.Empty;
        private string selectedContractPath = string.Empty;
        private string selectedIndependentItemName = string.Empty;

        // UI components
        private Panel contentPanel;
        private Panel independentItemsPanel;
        private Label contractNameLabel;
        private Label itemNameLabel;
        private Panel pathsPanel;
        private Button[] pathButtons = new Button[3];
        private Label titleLabel;
        private Label subFoldersLabel;
        private TextBox contractsSearchBox;
        private FlowLayoutPanel contractsFlow;
        private List<Button> allContractButtons = new List<Button>();
        private Button contractDeselectButton;
        private Button itemDeselectButton;

        // File system watcher for monitoring changes
        private FileSystemWatcher fileSystemWatcher;

        // Resize throttling timer
        private System.Windows.Forms.Timer resizeTimer;

        // Search debouncing timer
        private System.Windows.Forms.Timer searchTimer;

        // Cached contract folders
        private List<string> cachedContractFolders = new List<string>();
        private bool contractsLoaded = false;

        // Contract button zoom scale
        private float contractButtonScale = 1.0f;

        // Contracts folder path
        // private const string ContractsFolderPath = @"\\10.0.166.88\Document Control Depratment";
        private const string ContractsFolderPath = @"D:\Mountain view\Projects\1-New Cairo(East Cairo)\I CITY NEW CAIRO\DMC";

        public ContractsForm()
        {
            // Enable double buffering to reduce flickering and improve performance
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            this.SetStyle(ControlStyles.UserPaint, true);

            InitializeComponent();
            SetupFileSystemWatcher();
            SetupResizeTimer();
            LoadContracts();
        }

        private void InitializeComponent()
        {
            this.Text = "I-City Map";
            this.Size = new Size(1920, 1080);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(245, 245, 245);
            this.KeyPreview = true;

            // Help button in bottom right corner
            Button helpButton = new Button
            {
                Text = "?",
                Font = new Font("Arial", 14, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(52, 152, 219),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(40, 40),
                Location = new Point(this.ClientSize.Width - 50, this.ClientSize.Height - 50),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            helpButton.FlatAppearance.BorderSize = 0;
            helpButton.MouseEnter += (s, e) => helpButton.BackColor = Color.FromArgb(41, 128, 185);
            helpButton.MouseLeave += (s, e) => helpButton.BackColor = Color.FromArgb(52, 152, 219);
            helpButton.Click += OnHelpButtonClick;
            this.Controls.Add(helpButton);
            helpButton.BringToFront();

            // Content panel
            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(245, 245, 245)
            };
            contentPanel.MouseWheel += OnMouseWheel;
            this.Controls.Add(contentPanel);

            // Handle resize to update layout
            this.Resize += OnFormResize;
            contentPanel.Resize += OnContentPanelResize;

            ShowContractsPage();
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            // Throttle resize events using timer
            if (resizeTimer == null)
            {
                resizeTimer = new System.Windows.Forms.Timer();
                resizeTimer.Interval = 100; // 100ms delay
                resizeTimer.Tick += (s, args) =>
                {
                    resizeTimer.Stop();
                    UpdateResponsiveLayout();
                };
            }
            resizeTimer.Stop();
            resizeTimer.Start();
        }

        private void OnContentPanelResize(object sender, EventArgs e)
        {
            // Throttle resize events using timer
            if (resizeTimer == null)
            {
                resizeTimer = new System.Windows.Forms.Timer();
                resizeTimer.Interval = 100; // 100ms delay
                resizeTimer.Tick += (s, args) =>
                {
                    resizeTimer.Stop();
                    UpdateResponsiveLayout();
                };
            }
            resizeTimer.Stop();
            resizeTimer.Start();
        }

        private void UpdateResponsiveLayout()
        {
            if (contentPanel == null) return;

            // Suspend layout to batch UI updates
            contentPanel.SuspendLayout();

            int availableWidth = contentPanel.ClientSize.Width;
            int availableHeight = contentPanel.ClientSize.Height;

            // Calculate if we're on a smaller screen
            bool isSmallScreen = availableWidth < 1400;

            // Update independent items panel
            if (independentItemsPanel != null)
            {
                int panelWidth = isSmallScreen ? Math.Min(700, availableWidth - 40) : 950;
                int panelHeight = isSmallScreen ? 300 : 350;

                independentItemsPanel.Size = new Size(panelWidth, panelHeight);
                independentItemsPanel.Location = new Point(availableWidth - panelWidth - 20, 10);

                // Recreate buttons if size changed significantly
                if (Math.Abs(independentItemsPanel.Width - panelWidth) > 50)
                {
                    CreateIndependentContractButtonsTop();
                }
            }

            // Update labels width
            int labelMaxWidth = isSmallScreen ?
                Math.Max(300, availableWidth - 800) :
                Math.Min(600, availableWidth - 1000);

            if (contractNameLabel != null)
            {
                contractNameLabel.Size = new Size(labelMaxWidth - 40, 30);
            }

            if (itemNameLabel != null)
            {
                itemNameLabel.Size = new Size(labelMaxWidth - 40, 30);
            }

            // Update deselect buttons position
            if (contractDeselectButton != null)
            {
                contractDeselectButton.Location = new Point(20 + labelMaxWidth - 35, 80);
            }

            if (itemDeselectButton != null)
            {
                itemDeselectButton.Location = new Point(20 + labelMaxWidth - 35, 120);
            }

            // Update paths panel
            if (pathsPanel != null)
            {
                int pathPanelWidth = Math.Min(labelMaxWidth, availableWidth - 40);
                pathsPanel.Size = new Size(pathPanelWidth, 64);
            }

            // Update contracts flow panel
            if (contractsFlow != null)
            {
                int flowTop = isSmallScreen ? 340 : 370;
                contractsFlow.Location = new Point(5, flowTop);
                contractsFlow.Size = new Size(availableWidth - 20, availableHeight - flowTop - 10);

                // Reload contracts with new sizing if width changed significantly
                var existingButtons = contractsFlow.Controls.OfType<Button>().ToArray();
                if (existingButtons.Any())
                {
                    var gridConfig = CalculateSmartGrid(existingButtons.Length, availableWidth - 40);
                    int newButtonSize = gridConfig.ButtonSize;

                    // Check if button size needs significant update
                    var firstButton = existingButtons.First();
                    if (Math.Abs(firstButton.Width - (int)(newButtonSize * 1.2)) > 20)
                    {
                        LoadContracts();
                    }
                }
            }

            // Update title and subfolder labels positioning
            if (titleLabel != null)
            {
                titleLabel.Location = new Point(20, 20);
            }

            if (subFoldersLabel != null)
            {
                int labelTop = isSmallScreen ? 270 : 300;
                subFoldersLabel.Location = new Point(5, labelTop);
            }

            // Resume layout after all updates
            contentPanel.ResumeLayout();
        }

        private void SetupFileSystemWatcher()
        {
            try
            {
                if (Directory.Exists(ContractsFolderPath))
                {
                    fileSystemWatcher = new FileSystemWatcher
                    {
                        Path = ContractsFolderPath,
                        NotifyFilter = NotifyFilters.DirectoryName,
                        Filter = "*.*",
                        EnableRaisingEvents = true
                    };

                    fileSystemWatcher.Created += OnContractsFolderChanged;
                    fileSystemWatcher.Deleted += OnContractsFolderChanged;
                    fileSystemWatcher.Renamed += OnContractsFolderChanged;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error setting up folder monitoring: {ex.Message}", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SetupResizeTimer()
        {
            // Initialize resize timer if not already done
            if (resizeTimer == null)
            {
                resizeTimer = new System.Windows.Forms.Timer();
                resizeTimer.Interval = 100; // 100ms delay
                resizeTimer.Tick += (s, args) =>
                {
                    resizeTimer.Stop();
                    UpdateResponsiveLayout();
                };
            }
        }

        private void OnContractsFolderChanged(object sender, FileSystemEventArgs e)
        {
            // Invalidate cache and refresh contracts list on UI thread
            contractsLoaded = false;
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => LoadContracts()));
            }
            else
            {
                LoadContracts();
            }
        }

        private void ShowContractsPage()
        {
            ClearContentPanel();

            int availableWidth = contentPanel.ClientSize.Width;
            bool isSmallScreen = availableWidth < 1400;

            // Title
            titleLabel = new Label
            {
                Text = "I-City Map",
                Font = new Font("Arial", 20, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 55, 109),
                Size = new Size(300, 50),
                Location = new Point(20, 20)
            };
            contentPanel.Controls.Add(titleLabel);

            // Independent items panel at far right
            int panelWidth = isSmallScreen ? Math.Min(700, availableWidth - 40) : 950;
            int panelHeight = isSmallScreen ? 300 : 350;
            
            independentItemsPanel = new Panel
            {
                Location = new Point(availableWidth - panelWidth - 20, 10),
                Size = new Size(panelWidth, panelHeight),
                AutoScroll = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            contentPanel.Controls.Add(independentItemsPanel);
            CreateIndependentContractButtonsTop();

            // Contract and item name display
            int labelMaxWidth = isSmallScreen ? 
                Math.Max(300, availableWidth - 800) : 
                Math.Min(600, availableWidth - 1000);

            contractNameLabel = new Label
            {
                Text = $"Contract: {(string.IsNullOrWhiteSpace(selectedContractName) ? "[Not Selected]" : selectedContractName)}",
                Font = new Font("Arial", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 55, 109),
                Size = new Size(labelMaxWidth - 40, 30), // Reduced width to make space for X button
                Location = new Point(20, 80),
                BackColor = Color.FromArgb(240, 248, 255),
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            contentPanel.Controls.Add(contractNameLabel);

            // Contract deselect button (X)
            Button contractDeselectButton = new Button
            {
                Text = "×",
                Font = new Font("Arial", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 55, 109),
                BackColor = Color.FromArgb(240, 248, 255),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(30, 30),
                Location = new Point(20 + labelMaxWidth - 35, 80),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            contractDeselectButton.FlatAppearance.BorderSize = 0;
            contractDeselectButton.MouseEnter += (s, e) => contractDeselectButton.BackColor = Color.FromArgb(220, 235, 255);
            contractDeselectButton.MouseLeave += (s, e) => contractDeselectButton.BackColor = Color.FromArgb(240, 248, 255);
            contractDeselectButton.Click += (s, e) =>
            {
                selectedContractName = string.Empty;
                selectedContractPath = string.Empty;
                selectedIndependentItemName = string.Empty; // Also clear item when contract is deselected
                UpdateContractItemLabels();
                UpdateThreePathsUI();
            };
            contentPanel.Controls.Add(contractDeselectButton);

            itemNameLabel = new Label
            {
                Text = $"Item: {(string.IsNullOrWhiteSpace(selectedIndependentItemName) ? "[Not Selected]" : selectedIndependentItemName)}",
                Font = new Font("Arial", 14, FontStyle.Regular),
                ForeColor = Color.FromArgb(25, 55, 109),
                Size = new Size(labelMaxWidth - 40, 30), // Reduced width to make space for X button
                Location = new Point(20, 120),
                BackColor = Color.FromArgb(240, 248, 255),
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            contentPanel.Controls.Add(itemNameLabel);

            // Item deselect button (X)
            Button itemDeselectButton = new Button
            {
                Text = "×",
                Font = new Font("Arial", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 55, 109),
                BackColor = Color.FromArgb(240, 248, 255),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(30, 30),
                Location = new Point(20 + labelMaxWidth - 35, 120),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            itemDeselectButton.FlatAppearance.BorderSize = 0;
            itemDeselectButton.MouseEnter += (s, e) => itemDeselectButton.BackColor = Color.FromArgb(220, 235, 255);
            itemDeselectButton.MouseLeave += (s, e) => itemDeselectButton.BackColor = Color.FromArgb(240, 248, 255);
            itemDeselectButton.Click += (s, e) =>
            {
                selectedIndependentItemName = string.Empty;
                UpdateContractItemLabels();
                UpdateThreePathsUI();
            };
            contentPanel.Controls.Add(itemDeselectButton);

            // Path buttons panel
            int pathPanelWidth = Math.Min(labelMaxWidth, availableWidth - 40);
            pathsPanel = new Panel
            {
                Location = new Point(20, 160),
                Size = new Size(pathPanelWidth, 64),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            contentPanel.Controls.Add(pathsPanel);

            CreateThreePathButtons();
            LoadContracts();
        }

        private void CreateThreePathButtons()
        {
            pathsPanel.Controls.Clear();

            // Create TableLayoutPanel for responsive path buttons
            TableLayoutPanel pathButtonsLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0)
            };

            // Set equal column widths (33.33% each)
            pathButtonsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            pathButtonsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            pathButtonsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            pathButtonsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            pathsPanel.Controls.Add(pathButtonsLayout);

            // Reversed order: Log, Scan, Soft Copy
            string[] labels = { "Log", "Scan", "Soft Copy" };

            for (int i = 0; i < 3; i++)
            {
                var btn = new Button
                {
                    Text = labels[i],
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(52, 152, 219),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Arial", 10, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Tag = string.Empty,
                    Margin = new Padding(5, 5, 5, 5)
                };

                int captured = i;
                btn.MouseEnter += (s, e) => btn.BackColor = Color.FromArgb(41, 128, 185);
                btn.MouseLeave += (s, e) => btn.BackColor = Color.FromArgb(52, 152, 219);
                btn.Click += (s, e) =>
                {
                    string pathOrFile = btn.Tag as string ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(pathOrFile))
                    {
                        string buttonName = labels[captured];
                        MessageBox.Show($"The {buttonName} folder/file is not available.",
                                      "Path Not Available", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    OpenPath(pathOrFile, $"Path {captured + 1}");
                };

                pathButtonsLayout.Controls.Add(btn, i, 0);
                pathButtons[i] = btn;
            }

            UpdateThreePathsUI();
        }

        private void UpdateThreePathsUI()
        {
            var paths = ResolveActionPaths();

            for (int i = 0; i < 3; i++)
            {
                var (label, target) = paths[i];

                var btn = pathButtons[i];
                if (btn == null) continue;

                btn.Text = label;
                btn.Tag = target;

                bool exists = !string.IsNullOrWhiteSpace(target) && (Directory.Exists(target) || File.Exists(target));
                btn.Enabled = !string.IsNullOrWhiteSpace(selectedContractName);

                if (exists)
                {
                    btn.FlatAppearance.BorderSize = 0;
                }
                else
                {
                    btn.FlatAppearance.BorderSize = 2;
                    btn.FlatAppearance.BorderColor = Color.FromArgb(255, 193, 7);
                }
            }
        }

        // Returns three actions based on current selection:
        // 1) logs/<item file>.xlsx (or closest match)
        // 2) scan/<item>
        // 3) soft copy/<item>
        private (string label, string target)[] ResolveActionPaths()
        {
            if (string.IsNullOrWhiteSpace(selectedContractPath))
            {
                return new (string, string)[]
                {
                    ("Log", string.Empty),
                    ("Scan", string.Empty),
                    ("Soft Copy", string.Empty)
                };
            }

            string contractFolder = selectedContractPath;

            // If no independent item selected yet, still present actions but point to parent folders
            bool hasItem = !string.IsNullOrWhiteSpace(selectedIndependentItemName);
            string itemName = selectedIndependentItemName ?? string.Empty;

            string softCopyTarget = Path.Combine(contractFolder, SoftCopyFolderName);
            string scanTarget = Path.Combine(contractFolder, ScanFolderName);
            string logsFolder = Path.Combine(contractFolder, LogsFolderName);

            if (hasItem)
            {
                // Soft copy -> contract/soft copy/<item>
                softCopyTarget = Path.Combine(softCopyTarget, itemName);

                // Scan -> contract/scan/<item>
                scanTarget = Path.Combine(scanTarget, itemName);
            }

            // Logs: file inside logs that matches item name
            string logTarget = logsFolder; // Default to folder
            if (hasItem)
            {
                // If item is selected, only look for the specific file
                string bestFile = FindBestLogFileForItem(logsFolder, itemName);
                if (!string.IsNullOrWhiteSpace(bestFile))
                {
                    logTarget = bestFile; // Point to the specific file
                }
                else
                {
                    logTarget = string.Empty; // Don't point to folder if item selected but file not found
                }
            }
            // If no item selected, logTarget remains as logsFolder

            // Reversed order: Log, Scan, Soft Copy
            return new (string, string)[]
            {
                ("Log", logTarget),
                ("Scan", scanTarget),
                ("Soft Copy", softCopyTarget)
            };
        }

        private string FindBestLogFileForItem(string logsFolder, string itemName)
        {
            try
            {
                if (!Directory.Exists(logsFolder)) return string.Empty;
                if (string.IsNullOrWhiteSpace(itemName) || string.IsNullOrWhiteSpace(selectedContractName)) return string.Empty;

                // Expected format: "item name-(contract name).xlsx"
                string expectedFileName = $"{itemName}-({selectedContractName})";

        // Look for Excel files with the exact format first
        string[] excelExtensions = { ".xlsx", ".xlsm", ".xlsb", ".xls", ".xltx", ".xltm", ".xlt", ".xlam", ".xla" };
        var exactMatches = Directory.EnumerateFiles(logsFolder)
                                           .Where(f =>
                                           {
                                               string fileName = Path.GetFileNameWithoutExtension(f);
                                               return fileName.Equals(expectedFileName, StringComparison.OrdinalIgnoreCase);
                                           })
                                           .Where(f => excelExtensions.Any(ext => f.EndsWith(ext, StringComparison.OrdinalIgnoreCase)))
                                           .OrderBy(f => f)
                                           .ToList();

                // Return the first exact match if found
                if (exactMatches.Any())
                {
                    return exactMatches.First();
                }

                // If no exact match, look for files containing both item name and contract name
                var partialMatches = Directory.EnumerateFiles(logsFolder)
                                             .Where(f =>
                                             {
                                                 string fileName = Path.GetFileNameWithoutExtension(f);
                                                 return fileName.IndexOf(itemName, StringComparison.OrdinalIgnoreCase) >= 0 &&
                                                        fileName.IndexOf(selectedContractName, StringComparison.OrdinalIgnoreCase) >= 0;
                                             })
                                             .Where(f =>
                                                 f.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                                                 f.EndsWith(".xlsm", StringComparison.OrdinalIgnoreCase) ||
                                                 f.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
                                             .OrderBy(f => f)
                                             .ToList();

                return partialMatches.FirstOrDefault() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private void LoadContracts()
        {
            try
            {
                // Clear existing contracts display
                var existingContractsFlow = contentPanel.Controls.OfType<FlowLayoutPanel>().FirstOrDefault(f => f.Name == "contractsFlow");
                var existingContractsLabel = contentPanel.Controls.OfType<Label>().FirstOrDefault(l => l.Text == "Contracts:");

                if (existingContractsFlow != null)
                {
                    contentPanel.Controls.Remove(existingContractsFlow);
                }

                if (!Directory.Exists(ContractsFolderPath))
                {
                    Label notFoundLabel = new Label
                    {
                        Text = "Contracts folder not found",
                        Font = new Font("Arial", 12),
                        ForeColor = Color.Red,
                        Size = new Size(300, 30),
                        Location = new Point(20, 250)
                    };
                    contentPanel.Controls.Add(notFoundLabel);
                    return;
                }

                string[] subFolders;
                if (!contractsLoaded)
                {
                    cachedContractFolders = Directory.GetDirectories(ContractsFolderPath)
                                                     .OrderBy(Path.GetFileName, new NaturalStringComparer())
                                                     .ToList();
                    contractsLoaded = true;
                }
                subFolders = cachedContractFolders.ToArray();

                int availableWidth = contentPanel.ClientSize.Width;
                int availableHeight = contentPanel.ClientSize.Height;
                bool isSmallScreen = availableWidth < 1400;

                if (subFolders.Length > 0)
                {
                    if (existingContractsLabel == null)
                    {
                        int labelTop = isSmallScreen ? 270 : 300;
                        subFoldersLabel = new Label
                        {
                            Text = "Contracts:",
                            Font = new Font("Arial", 14, FontStyle.Bold),
                            ForeColor = Color.FromArgb(40, 40, 40),
                            Size = new Size(140, 30),
                            Location = new Point(5, labelTop)
                        };
                        contentPanel.Controls.Add(subFoldersLabel);

                        // Add search Panel with TextBox inside for modern look
                        Panel searchPanel = new Panel
                        {
                            Size = new Size(202, 32),
                            Location = new Point(150, labelTop),
                            BackColor = Color.White,
                            BorderStyle = BorderStyle.FixedSingle,
                            Anchor = AnchorStyles.Top | AnchorStyles.Left
                        };
                        contractsSearchBox = new TextBox
                        {
                            Font = new Font("Segoe UI", 12),
                            Size = new Size(200, 30),
                            Location = new Point(1, 1),
                            PlaceholderText = "Search contracts...",
                            Anchor = AnchorStyles.Top | AnchorStyles.Left,
                            BackColor = Color.White,
                            ForeColor = Color.FromArgb(64, 64, 64),
                            BorderStyle = BorderStyle.None
                        };
                        searchPanel.MouseEnter += (s, e) => contractsSearchBox.BackColor = Color.FromArgb(248, 248, 248);
                        searchPanel.MouseLeave += (s, e) => contractsSearchBox.BackColor = Color.White;
                        contractsSearchBox.Enter += (s, e) => contractsSearchBox.BackColor = Color.FromArgb(248, 248, 248);
                        contractsSearchBox.Leave += (s, e) => contractsSearchBox.BackColor = Color.White;
                        contractsSearchBox.TextChanged += OnContractsSearchTextChanged;
                        searchPanel.Controls.Add(contractsSearchBox);
                        contentPanel.Controls.Add(searchPanel);
                    }

                    // Create responsive FlowLayoutPanel for contracts
                    int flowTop = isSmallScreen ? 340 : 370;
                    contractsFlow = new FlowLayoutPanel
                    {
                        Name = "contractsFlow",
                        Location = new Point(5, flowTop),
                        Size = new Size(availableWidth - 20, availableHeight - flowTop - 10),
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                        FlowDirection = FlowDirection.LeftToRight,
                        WrapContents = true,
                        AutoScroll = true,
                        Padding = new Padding(0, 0, 0, 0)
                    };
                    contentPanel.Controls.Add(contractsFlow);

                    // Calculate button size based on contract count and available width
                    var gridConfig = CalculateSmartGrid(subFolders.Length, availableWidth - 40);
                    int buttonSize = (int)(gridConfig.ButtonSize * contractButtonScale);
                    int fontSize = CalculateFontSize(buttonSize);

                    allContractButtons.Clear();
                    foreach (string subFolder in subFolders)
                    {
                        string folderName = Path.GetFileName(subFolder);

                        Button subFolderButton = new Button
                        {
                            Text = folderName,
                            Size = new Size((int)(buttonSize * 2.5), buttonSize),
                            BackColor = Color.FromArgb(25, 55, 109),
                            ForeColor = Color.White,
                            FlatStyle = FlatStyle.Flat,
                            Font = new Font("Arial", fontSize, FontStyle.Bold),
                            Cursor = Cursors.Hand,
                            TextAlign = ContentAlignment.MiddleCenter,
                            Margin = new Padding(3, 3, 3, 3),
                            AutoSize = false
                        };

                        subFolderButton.MouseEnter += (s, e) => subFolderButton.BackColor = Color.FromArgb(35, 65, 119);
                        subFolderButton.MouseLeave += (s, e) => subFolderButton.BackColor = Color.FromArgb(25, 55, 109);

                        // Select contract (doesn't navigate)
                        subFolderButton.Click += (s, e) =>
                        {
                            SelectContract(subFolder, folderName);
                            UpdateThreePathsUI();
                        };

                        contractsFlow.Controls.Add(subFolderButton);
                        allContractButtons.Add(subFolderButton);
                    }
                }
                else
                {
                    Label noSubFoldersLabel = new Label
                    {
                        Text = "No contracts found",
                        Font = new Font("Arial", 12),
                        ForeColor = Color.FromArgb(128, 128, 128),
                        Size = new Size(300, 30),
                        Location = new Point(20, 250)
                    };
                    contentPanel.Controls.Add(noSubFoldersLabel);
                }
            }
            catch (Exception ex)
            {
                Label errorLabel = new Label
                {
                    Text = $"Error reading folder: {ex.Message}",
                    Font = new Font("Arial", 10),
                    ForeColor = Color.Red,
                    Size = new Size(500, 50),
                    Location = new Point(20, 250)
                };
                contentPanel.Controls.Add(errorLabel);
            }
        }

        private void SelectContract(string contractFolderPath, string contractName)
        {
            selectedContractName = contractName;
            selectedContractPath = contractFolderPath;

            // Ensure required subfolders exist for this contract
            EnsureRequiredSubfoldersForContract(contractFolderPath);

            UpdateContractItemLabels();
            UpdateThreePathsUI();
        }

        private void SelectIndependentItem(string itemName)
        {
            selectedIndependentItemName = itemName;
            UpdateContractItemLabels();
            UpdateThreePathsUI();
        }

        private void UpdateContractItemLabels()
        {
            if (contractNameLabel != null)
            {
                contractNameLabel.Text = $"Contract: {(string.IsNullOrWhiteSpace(selectedContractName) ? "[Not Selected]" : selectedContractName)}";
            }

            if (itemNameLabel != null)
            {
                itemNameLabel.Text = $"Item: {(string.IsNullOrWhiteSpace(selectedIndependentItemName) ? "[Not Selected]" : selectedIndependentItemName)}";
            }
        }

        private void EnsureRequiredSubfoldersForContract(string contractPath)
        {
            try
            {
                if (!Directory.Exists(contractPath)) return;

                string soft = Path.Combine(contractPath, SoftCopyFolderName);
                string scan = Path.Combine(contractPath, ScanFolderName);
                string logs = Path.Combine(contractPath, LogsFolderName);

                if (!Directory.Exists(soft)) Directory.CreateDirectory(soft);
                if (!Directory.Exists(scan)) Directory.CreateDirectory(scan);
                if (!Directory.Exists(logs)) Directory.CreateDirectory(logs);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating folders for contract: {ex.Message}", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void CreateIndependentContractButtonsTop()
        {
            independentItemsPanel.Controls.Clear();

            int panelWidth = independentItemsPanel.Width;
            bool isSmallPanel = panelWidth < 850;

            // First group
            var group1Items = new List<string>
            {
                "1-Shop dwg",
                "2-As Built",
                "3-Transmittal",
                "4-Letters",
                "5-Quantity Survey",
                "6-RFI",
                "7-RFA",
                "8-Material Submittal",
                "9-Document Submittal",
                "10-MOM",
                "11-CVI",
                "12-Variation Order",
                "13-Variation Instruction"
            };

            // Second group
            var group2Items = new List<string>
            {
                "14-Inspection Request",
                "15-MIR",
                "16-NCR",
                "17-CPR",
                "18-Start New Activity",
                "19-Site Instruction",
                "20-SWI",
                "21-Safety Violation",
                "22-Daily Report"
            };

            // Layout settings - adjust for smaller panels
            int btnWidth = isSmallPanel ? 95 : 130;
            int btnHeight = isSmallPanel ? 50 : 60;
            int gapX = 3;
            int gapY = 3;
            int columnsPerRow = isSmallPanel ? 5 : 7;
            int fontSize = isSmallPanel ? 8 : 9;

            // Create first group
            CreateItemGroup(group1Items, 0, btnWidth, btnHeight, gapX, gapY, columnsPerRow, fontSize);

            // Calculate separator position
            int group1Rows = (int)Math.Ceiling((double)group1Items.Count / columnsPerRow);
            int separatorY = group1Rows * (btnHeight + gapY) + 10;

            // Calculate separator width to match the buttons' total width
            int itemsInRow = Math.Min(columnsPerRow, group1Items.Count);
            int totalButtonsWidth = itemsInRow * btnWidth + (itemsInRow - 1) * gapX;
            int separatorWidth = totalButtonsWidth;

            // Add separator line (aligned with buttons from right)
            Panel separator = new Panel
            {
                BackColor = Color.FromArgb(108, 117, 125),
                Size = new Size(separatorWidth, 2),
                Location = new Point(panelWidth - totalButtonsWidth - 10, separatorY)
            };
            independentItemsPanel.Controls.Add(separator);

            // Create second group below separator
            int group2StartY = separatorY + 15;
            CreateItemGroup(group2Items, group2StartY, btnWidth, btnHeight, gapX, gapY, columnsPerRow, fontSize);
        }

        private void CreateItemGroup(List<string> items, int startY, int btnWidth, int btnHeight, int gapX, int gapY, int columnsPerRow, int fontSize)
        {
            int panelWidth = independentItemsPanel.Width;
            int y = startY;

            // Group items into rows
            for (int rowStart = 0; rowStart < items.Count; rowStart += columnsPerRow)
            {
                int itemsInRow = Math.Min(columnsPerRow, items.Count - rowStart);
                int totalButtonsWidth = itemsInRow * btnWidth + (itemsInRow - 1) * gapX;
                int startX = panelWidth - totalButtonsWidth - 10;

                int x = startX;

                for (int i = 0; i < itemsInRow; i++)
                {
                    string itemName = items[rowStart + i];

                    var itemButton = new Button
                    {
                        Text = itemName,
                        Size = new Size(btnWidth, btnHeight),
                        Location = new Point(x, y),
                        BackColor = Color.FromArgb(52, 152, 219),
                        ForeColor = Color.White,
                        FlatStyle = FlatStyle.Flat,
                        Font = new Font("Arial", fontSize, FontStyle.Bold),
                        Cursor = Cursors.Hand,
                        TextAlign = ContentAlignment.MiddleCenter
                    };

                    itemButton.MouseEnter += (s, e) => itemButton.BackColor = Color.FromArgb(41, 128, 185);
                    itemButton.MouseLeave += (s, e) => itemButton.BackColor = Color.FromArgb(52, 152, 219);
                    itemButton.Click += (s, e) =>
                    {
                        SelectIndependentItem(itemName);
                    };

                    independentItemsPanel.Controls.Add(itemButton);

                    x += btnWidth + gapX;
                }

                y += btnHeight + gapY;
            }
        }

        private (int ButtonSize, int Columns, int SpacingX, int SpacingY) CalculateSmartGrid(int itemCount, int availableWidth)
        {
            int buttonSize, columns, spacingX, spacingY;

            // Special handling for 40+ items to ensure all fit without scroll
            if (itemCount >= 40)
            {
                if (availableWidth >= 1400)
                {
                    // Large screen: 9 columns, larger buttons
                    columns = 9;
                    buttonSize = 130;
                    spacingX = 12;
                    spacingY = 12;
                }
                else
                {
                    // Small screen: 7 columns, smaller buttons
                    columns = 7;
                    buttonSize = 60;
                    spacingX = 10;
                    spacingY = 10;
                }

            // Ensure the grid fits within available width
            int totalWidthCheck = columns * (int)(buttonSize * 1.5) + (columns - 1) * spacingX;
            if (totalWidthCheck > availableWidth && columns > 1)
            {
                columns = Math.Max(1, availableWidth / ((int)(buttonSize * 1.5) + spacingX));

                if (columns > 1)
                {
                    int remainingWidth = availableWidth - columns * (int)(buttonSize * 1.5);
                    spacingX = Math.Max(8, remainingWidth / (columns - 1));
                }
            }

                return (buttonSize, columns, spacingX, spacingY);
            }

            // Adjust grid based on available width and item count for smaller counts
            if (availableWidth < 1200)
            {
                // Smaller screen adjustments - reduced button sizes for 1366x768
                if (itemCount >= 30)
                {
                    columns = 10;
                    buttonSize = 65;
                    spacingX = 8;
                    spacingY = 8;
                }
                else if (itemCount >= 20)
                {
                    columns = 7;
                    buttonSize = 80;
                    spacingX = 8;
                    spacingY = 8;
                }
                else if (itemCount >= 10)
                {
                    columns = 4;
                    buttonSize = 110;
                    spacingX = 10;
                    spacingY = 10;
                }
                else if (itemCount >= 5)
                {
                    columns = 3;
                    buttonSize = 130;
                    spacingX = 12;
                    spacingY = 12;
                }
                else
                {
                    columns = 2;
                    buttonSize = 160;
                    spacingX = 15;
                    spacingY = 15;
                }
            }
            else
            {
                // Larger screen settings
                if (itemCount >= 30)
                {
                    columns = 14;
                    buttonSize = 100;
                    spacingX = 15;
                    spacingY = 15;
                }
                else if (itemCount >= 20)
                {
                    columns = 10;
                    buttonSize = 120;
                    spacingX = 10;
                    spacingY = 10;
                }
                else if (itemCount >= 10)
                {
                    columns = 4;
                    buttonSize = 160;
                    spacingX = 18;
                    spacingY = 18;
                }
                else if (itemCount >= 5)
                {
                    columns = 3;
                    buttonSize = 190;
                    spacingX = 20;
                    spacingY = 20;
                }
                else
                {
                    columns = 2;
                    buttonSize = 225;
                    spacingX = 25;
                    spacingY = 25;
                }
            }

            // Ensure the grid fits within available width
            int totalWidth = columns * (int)(buttonSize * 1.5) + (columns - 1) * spacingX;
            if (totalWidth > availableWidth && columns > 1)
            {
                columns = Math.Max(1, availableWidth / ((int)(buttonSize * 1.5) + spacingX));

                if (columns > 1)
                {
                    int remainingWidth = availableWidth - columns * (int)(buttonSize * 1.5);
                    spacingX = Math.Max(8, remainingWidth / (columns - 1));
                }
            }

            return (buttonSize, columns, spacingX, spacingY);
        }

        private int CalculateFontSize(int buttonSize)
        {
            if (buttonSize >= 225) return 14;
            else if (buttonSize >= 190) return 13;
            else if (buttonSize >= 160) return 12;
            else if (buttonSize >= 120) return 11;
            else if (buttonSize >= 100) return 10;
            else return 9;
        }

        private void OpenPath(string path, string pathType)
        {
            try
            {
                if (Directory.Exists(path) || File.Exists(path))
                {
                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                    {
                        if (Directory.Exists(path))
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = "explorer.exe",
                                Arguments = $"\"{path}\"",
                                UseShellExecute = true
                            });
                        }
                        else
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = path,
                                UseShellExecute = true
                            });
                        }
                    }
                    else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                    {
                        Process.Start("open", $"\"{path}\"");
                    }
                    else
                    {
                        Process.Start("xdg-open", $"\"{path}\"");
                    }
                }
                else
                {
                    MessageBox.Show($"Path not found:\n{path}", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Cannot open {pathType} path:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnContractsSearchTextChanged(object sender, EventArgs e)
        {
            // Debounce search input to improve performance
            if (searchTimer == null)
            {
                searchTimer = new System.Windows.Forms.Timer();
                searchTimer.Interval = 300; // 300ms delay
                searchTimer.Tick += (s, args) =>
                {
                    searchTimer.Stop();
                    PerformSearch();
                };
            }
            searchTimer.Stop();
            searchTimer.Start();
        }

        private void PerformSearch()
        {
            if (contractsSearchBox == null || allContractButtons == null) return;

            string searchText = contractsSearchBox.Text.Trim().ToLowerInvariant();

            foreach (var button in allContractButtons)
            {
                if (string.IsNullOrWhiteSpace(searchText))
                {
                    button.Visible = true;
                }
                else
                {
                    string buttonText = button.Text.ToLowerInvariant();
                    button.Visible = buttonText.Contains(searchText);
                }
            }
        }

        private void OnMouseWheel(object sender, MouseEventArgs e)
        {
            // Only zoom if Control key is pressed
            if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
            {
                return;
            }

            // Adjust zoom scale based on mouse wheel delta
            float zoomFactor = 0.1f;
            if (e.Delta > 0)
            {
                contractButtonScale = Math.Min(2.0f, contractButtonScale + zoomFactor);
            }
            else if (e.Delta < 0)
            {
                contractButtonScale = Math.Max(0.5f, contractButtonScale - zoomFactor);
            }

            // Reload contracts with new scale
            LoadContracts();
        }

        private void ClearContentPanel()
        {
            contentPanel.Controls.Clear();
            contentPanel.AutoScrollPosition = new Point(0, 0);
        }

        private void OnHelpButtonClick(object sender, EventArgs e)
        {
            string helpText = "Welcome to the I-City Map application!\n\n" +
                "Main Features:\n\n" +
                "1. Selecting Contracts:\n" +
                "   - Click on any contract from the list to select it\n" +
                "   - You can search for contracts using the search box\n\n" +
                "2. Selecting Items:\n" +
                "   - In the right panel, choose the desired item type\n" +
                "   - Items are divided into two groups for easy access\n\n" +
                "3. Path Buttons:\n" +
                "   - Log: Opens the log file for the selected item\n" +
                "   - Scan: Opens the scanned folder\n" +
                "   - Soft Copy: Opens the Soft copy folder\n\n" +
                "4. Search and Zoom:\n" +
                "   - Use the search box to quickly find contracts\n" +
                "   - Press Ctrl + mouse wheel to zoom in or out on contract buttons\n\n" +
                "5. Deselect:\n" +
                "   - Click on X next to the contract or item name to deselect\n\n" +
                "Tips:\n" +
                "- The Log, Scan, and Soft Copy buttons have a yellow border when the path is not available\n" +
                "- The application supports different screen sizes and adapts to the size\n\n" +
                "Development by: Ahmed Hamdy";

            MessageBox.Show(helpText, "Help - I-City Map", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Natural sort comparer (numbers inside names sorted numerically)
        private class NaturalStringComparer : IComparer<string>
        {
            private static readonly Regex ChunkRegex = new Regex(@"\d+|\D+", RegexOptions.Compiled);

            public int Compare(string? x, string? y)
            {
                if (ReferenceEquals(x, y)) return 0;
                if (x == null) return -1;
                if (y == null) return 1;

                var xChunks = ChunkRegex.Matches(x);
                var yChunks = ChunkRegex.Matches(y);
                int len = Math.Min(xChunks.Count, yChunks.Count);

                for (int i = 0; i < len; i++)
                {
                    string a = xChunks[i].Value;
                    string b = yChunks[i].Value;

                    bool aIsNum = int.TryParse(a, out int ai);
                    bool bIsNum = int.TryParse(b, out int bi);

                    if (aIsNum && bIsNum)
                    {
                        int cmp = ai.CompareTo(bi);
                        if (cmp != 0) return cmp;
                    }
                    else
                    {
                        int cmp = string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
                        if (cmp != 0) return cmp;
                    }
                }

                return x.Length.CompareTo(y.Length);
            }
        }
    }
}