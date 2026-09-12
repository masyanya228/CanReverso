namespace CanAnalizer;

partial class Form1
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        _menuStrip = new MenuStrip();
        _toolsMenu = new ToolStripMenuItem();
        _addParamItem = new ToolStripMenuItem();
        _loadCsvItem = new ToolStripMenuItem();
        _stopCsvItem = new ToolStripMenuItem();
        статическийАнализToolStripMenuItem = new ToolStripMenuItem();
        подсчитатьМетрикиToolStripMenuItem = new ToolStripMenuItem();
        _topPanel = new FlowLayoutPanel();
        _portCombo = new ComboBox();
        _refreshBtn = new Button();
        _connectBtn = new Button();
        _statusLabel = new Label();
        _startSessionBtn = new Button();
        _markBeforeBtn = new Button();
        _markAfterBtn = new Button();
        _stopSessionBtn = new Button();
        _sessionStatusLabel = new Label();
        _splitContainer = new SplitContainer();
        _grid = new DataGridView();
        _resultsBox = new TextBox();
        _refreshTimer = new System.Windows.Forms.Timer(components);
        _lockTimer = new System.Windows.Forms.Timer(components);
        progressBar1 = new ProgressBar();
        panel1 = new Panel();
        _sessionPanel = new FlowLayoutPanel();
        _menuStrip.SuspendLayout();
        _topPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_splitContainer).BeginInit();
        _splitContainer.Panel1.SuspendLayout();
        _splitContainer.Panel2.SuspendLayout();
        _splitContainer.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).BeginInit();
        panel1.SuspendLayout();
        _sessionPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _menuStrip
        // 
        _menuStrip.ImageScalingSize = new Size(20, 20);
        _menuStrip.Items.AddRange(new ToolStripItem[] { _toolsMenu, статическийАнализToolStripMenuItem });
        _menuStrip.Location = new Point(0, 0);
        _menuStrip.Name = "_menuStrip";
        _menuStrip.Size = new Size(1100, 28);
        _menuStrip.TabIndex = 0;
        _menuStrip.Text = "menuStrip";
        // 
        // _toolsMenu
        // 
        _toolsMenu.DropDownItems.AddRange(new ToolStripItem[] { _addParamItem, _loadCsvItem, _stopCsvItem });
        _toolsMenu.Name = "_toolsMenu";
        _toolsMenu.Size = new Size(117, 24);
        _toolsMenu.Text = "Инструменты";
        // 
        // _addParamItem
        // 
        _addParamItem.Name = "_addParamItem";
        _addParamItem.Size = new Size(347, 26);
        _addParamItem.Text = "Добавить расшифровку параметра...";
        _addParamItem.Click += AddParamItem_Click;
        // 
        // _loadCsvItem
        // 
        _loadCsvItem.Name = "_loadCsvItem";
        _loadCsvItem.Size = new Size(347, 26);
        _loadCsvItem.Text = "Загрузить CSV (эмуляция онлайн)...";
        _loadCsvItem.Click += LoadCsvItem_Click;
        // 
        // _stopCsvItem
        // 
        _stopCsvItem.Name = "_stopCsvItem";
        _stopCsvItem.Size = new Size(347, 26);
        _stopCsvItem.Text = "Остановить проигрывание";
        _stopCsvItem.Click += StopCsvItem_Click;
        // 
        // статическийАнализToolStripMenuItem
        // 
        статическийАнализToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { подсчитатьМетрикиToolStripMenuItem });
        статическийАнализToolStripMenuItem.Name = "статическийАнализToolStripMenuItem";
        статическийАнализToolStripMenuItem.Size = new Size(162, 24);
        статическийАнализToolStripMenuItem.Text = "Статический анализ";
        // 
        // подсчитатьМетрикиToolStripMenuItem
        // 
        подсчитатьМетрикиToolStripMenuItem.Name = "подсчитатьМетрикиToolStripMenuItem";
        подсчитатьМетрикиToolStripMenuItem.Size = new Size(235, 26);
        подсчитатьМетрикиToolStripMenuItem.Text = "Подсчитать метрики";
        подсчитатьМетрикиToolStripMenuItem.Click += подсчитатьМетрикиToolStripMenuItem_Click;
        // 
        // _topPanel
        // 
        _topPanel.Controls.Add(_portCombo);
        _topPanel.Controls.Add(_refreshBtn);
        _topPanel.Controls.Add(_connectBtn);
        _topPanel.Controls.Add(_statusLabel);
        _topPanel.Dock = DockStyle.Top;
        _topPanel.Location = new Point(0, 28);
        _topPanel.Name = "_topPanel";
        _topPanel.Padding = new Padding(5);
        _topPanel.Size = new Size(1100, 40);
        _topPanel.TabIndex = 1;
        // 
        // _portCombo
        // 
        _portCombo.Location = new Point(8, 8);
        _portCombo.Name = "_portCombo";
        _portCombo.Size = new Size(150, 28);
        _portCombo.TabIndex = 0;
        // 
        // _refreshBtn
        // 
        _refreshBtn.AutoSize = true;
        _refreshBtn.Location = new Point(164, 8);
        _refreshBtn.Name = "_refreshBtn";
        _refreshBtn.Size = new Size(136, 30);
        _refreshBtn.TabIndex = 1;
        _refreshBtn.Text = "Обновить порты";
        _refreshBtn.Click += RefreshBtn_Click;
        // 
        // _connectBtn
        // 
        _connectBtn.AutoSize = true;
        _connectBtn.Location = new Point(306, 8);
        _connectBtn.Name = "_connectBtn";
        _connectBtn.Size = new Size(105, 30);
        _connectBtn.TabIndex = 2;
        _connectBtn.Text = "Подключить";
        _connectBtn.Click += ConnectBtn_Click;
        // 
        // _statusLabel
        // 
        _statusLabel.AutoSize = true;
        _statusLabel.Location = new Point(417, 5);
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Size = new Size(119, 20);
        _statusLabel.TabIndex = 3;
        _statusLabel.Text = "Не подключено";
        // 
        // _startSessionBtn
        // 
        _startSessionBtn.AutoSize = true;
        _startSessionBtn.Location = new Point(3, 3);
        _startSessionBtn.Name = "_startSessionBtn";
        _startSessionBtn.Size = new Size(122, 30);
        _startSessionBtn.TabIndex = 0;
        _startSessionBtn.Text = "Начать сессию";
        _startSessionBtn.Click += StartSessionBtn_Click;
        // 
        // _markBeforeBtn
        // 
        _markBeforeBtn.AutoSize = true;
        _markBeforeBtn.Enabled = false;
        _markBeforeBtn.Location = new Point(131, 3);
        _markBeforeBtn.Name = "_markBeforeBtn";
        _markBeforeBtn.Size = new Size(105, 30);
        _markBeforeBtn.TabIndex = 1;
        _markBeforeBtn.Text = "До действия";
        _markBeforeBtn.Click += MarkBeforeBtn_Click;
        // 
        // _markAfterBtn
        // 
        _markAfterBtn.AutoSize = true;
        _markAfterBtn.Enabled = false;
        _markAfterBtn.Location = new Point(242, 3);
        _markAfterBtn.Name = "_markAfterBtn";
        _markAfterBtn.Size = new Size(129, 30);
        _markAfterBtn.TabIndex = 2;
        _markAfterBtn.Text = "После действия";
        _markAfterBtn.Click += MarkAfterBtn_Click;
        // 
        // _stopSessionBtn
        // 
        _stopSessionBtn.AutoSize = true;
        _stopSessionBtn.Enabled = false;
        _stopSessionBtn.Location = new Point(377, 3);
        _stopSessionBtn.Name = "_stopSessionBtn";
        _stopSessionBtn.Size = new Size(52, 30);
        _stopSessionBtn.TabIndex = 3;
        _stopSessionBtn.Text = "Стоп";
        _stopSessionBtn.Click += StopSessionBtn_Click;
        // 
        // _sessionStatusLabel
        // 
        _sessionStatusLabel.AutoSize = true;
        _sessionStatusLabel.Location = new Point(435, 0);
        _sessionStatusLabel.Name = "_sessionStatusLabel";
        _sessionStatusLabel.Size = new Size(150, 20);
        _sessionStatusLabel.TabIndex = 4;
        _sessionStatusLabel.Text = "Сессия не запущена";
        // 
        // _splitContainer
        // 
        _splitContainer.Dock = DockStyle.Fill;
        _splitContainer.Location = new Point(0, 136);
        _splitContainer.Name = "_splitContainer";
        _splitContainer.Orientation = Orientation.Horizontal;
        // 
        // _splitContainer.Panel1
        // 
        _splitContainer.Panel1.Controls.Add(_grid);
        // 
        // _splitContainer.Panel2
        // 
        _splitContainer.Panel2.Controls.Add(_resultsBox);
        _splitContainer.Size = new Size(1100, 564);
        _splitContainer.SplitterDistance = 330;
        _splitContainer.TabIndex = 3;
        // 
        // _grid
        // 
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        _grid.ColumnHeadersHeight = 29;
        _grid.Location = new Point(0, 0);
        _grid.Name = "_grid";
        _grid.ReadOnly = true;
        _grid.RowHeadersVisible = false;
        _grid.RowHeadersWidth = 51;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.Size = new Size(721, 290);
        _grid.TabIndex = 0;
        _grid.CellMouseDoubleClick += _grid_CellMouseDoubleClick;
        // 
        // _resultsBox
        // 
        _resultsBox.Dock = DockStyle.Fill;
        _resultsBox.Font = new Font("Consolas", 9F);
        _resultsBox.Location = new Point(0, 0);
        _resultsBox.Multiline = true;
        _resultsBox.Name = "_resultsBox";
        _resultsBox.ReadOnly = true;
        _resultsBox.ScrollBars = ScrollBars.Vertical;
        _resultsBox.Size = new Size(1100, 230);
        _resultsBox.TabIndex = 0;
        // 
        // _refreshTimer
        // 
        _refreshTimer.Interval = 500;
        _refreshTimer.Tick += RefreshTimer_Tick;
        // 
        // _lockTimer
        // 
        _lockTimer.Interval = 200;
        _lockTimer.Tick += LockTimer_Tick;
        // 
        // progressBar1
        // 
        progressBar1.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        progressBar1.Location = new Point(435, 22);
        progressBar1.Name = "progressBar1";
        progressBar1.Size = new Size(642, 29);
        progressBar1.TabIndex = 5;
        // 
        // panel1
        // 
        panel1.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        panel1.Controls.Add(_startSessionBtn);
        panel1.Controls.Add(_markBeforeBtn);
        panel1.Controls.Add(progressBar1);
        panel1.Controls.Add(_markAfterBtn);
        panel1.Controls.Add(_sessionStatusLabel);
        panel1.Controls.Add(_stopSessionBtn);
        panel1.Location = new Point(8, 8);
        panel1.Name = "panel1";
        panel1.Size = new Size(1080, 54);
        panel1.TabIndex = 1;
        // 
        // _sessionPanel
        // 
        _sessionPanel.Controls.Add(panel1);
        _sessionPanel.Dock = DockStyle.Top;
        _sessionPanel.Location = new Point(0, 68);
        _sessionPanel.Name = "_sessionPanel";
        _sessionPanel.Padding = new Padding(5);
        _sessionPanel.Size = new Size(1100, 68);
        _sessionPanel.TabIndex = 2;
        // 
        // Form1
        // 
        ClientSize = new Size(1100, 700);
        Controls.Add(_splitContainer);
        Controls.Add(_sessionPanel);
        Controls.Add(_topPanel);
        Controls.Add(_menuStrip);
        MainMenuStrip = _menuStrip;
        Name = "Form1";
        Text = "CAN Sniffer / Reverse Engineering Tool";
        FormClosing += Form1_FormClosing;
        Load += Form1_Load;
        _menuStrip.ResumeLayout(false);
        _menuStrip.PerformLayout();
        _topPanel.ResumeLayout(false);
        _topPanel.PerformLayout();
        _splitContainer.Panel1.ResumeLayout(false);
        _splitContainer.Panel2.ResumeLayout(false);
        _splitContainer.Panel2.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_splitContainer).EndInit();
        _splitContainer.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_grid).EndInit();
        panel1.ResumeLayout(false);
        panel1.PerformLayout();
        _sessionPanel.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    private System.Windows.Forms.MenuStrip _menuStrip;
    private System.Windows.Forms.ToolStripMenuItem _toolsMenu;
    private System.Windows.Forms.ToolStripMenuItem _addParamItem;
    private System.Windows.Forms.ToolStripMenuItem _loadCsvItem;
    private System.Windows.Forms.ToolStripMenuItem _stopCsvItem;

    private System.Windows.Forms.FlowLayoutPanel _topPanel;
    private System.Windows.Forms.ComboBox _portCombo;
    private System.Windows.Forms.Button _refreshBtn;
    private System.Windows.Forms.Button _connectBtn;
    private System.Windows.Forms.Label _statusLabel;
    private System.Windows.Forms.Button _startSessionBtn;
    private System.Windows.Forms.Button _markBeforeBtn;
    private System.Windows.Forms.Button _markAfterBtn;
    private System.Windows.Forms.Button _stopSessionBtn;
    private System.Windows.Forms.Label _sessionStatusLabel;

    private System.Windows.Forms.SplitContainer _splitContainer;
    private System.Windows.Forms.DataGridView _grid;
    private System.Windows.Forms.TextBox _resultsBox;

    private System.Windows.Forms.Timer _refreshTimer;
    private System.Windows.Forms.Timer _lockTimer;
    private ToolStripMenuItem статическийАнализToolStripMenuItem;
    private ToolStripMenuItem подсчитатьМетрикиToolStripMenuItem;
    private ProgressBar progressBar1;
    private Panel panel1;
    private FlowLayoutPanel _sessionPanel;
}
