using CanAnalizer.Definition;
using CanAnalizer.Entities;
using CanAnalizer.Extentions;

namespace CanAnalizer.UI;

public class ParameterDefinitionForm : Form
{
    private readonly DataBag _dataBag;
    private readonly IList<ParameterDefinition> _existingDefinitions;
    private CanId? _selectedCanId;
    private ParameterDefinition _parameterToEdit;
    private ParameterDefinition _parameterToShow;

    public ParameterDefinition? Result { get; private set; }
    private EditorState WindowState
    {
        get
        {
            if (_parameterToEdit != null)
            {
                return _isLock.Checked ? EditorState.EditLocked : EditorState.Edit;
            }
            else if (_parameterToShow != null)
            {
                return EditorState.Show;
            }
            else
            {
                return EditorState.Idle;
            }
        }
    }
    private RadioButton _rbFlag;
    private RadioButton _rbNumeric;
    private TextBox _nameBox;
    private ComboBox _idCombo;
    private BitGridControl _bitGrid;
    private Label _selectionLabel;
    private Panel _numericPanel;
    private ComboBox _ConvOrder;
    private ComboBox _unitCombo;
    private Button _saveBtn;
    private Label value;
    private CheckBox chBInvestigation;
    private Button _saveAndStay;
    private CheckBox checkBox1;
    private ComboBox _ConvSign;
    private CheckBox checkBox2;
    private ComboBox _enumName;
    private NumericUpDown _enumVal;
    private Button _enumDel;
    private Button _enumSave;
    private ComboBox _enumNewStates;
    private Label label1;
    private Panel panel1;
    private CheckBox _isLock;
    private Button _paramChip;
    private static readonly string[] CommonUnits =
            ["об/мин", "км/ч", "°", "%", "В", "А", "°C", "кПа", "л", "Н·м"];

    public ParameterDefinitionForm(DataBag dataBag, IList<ParameterDefinition> existingDefinitions, CanId canId = default, ParameterDefinition parameter = null)
    {
        _dataBag = dataBag;
        _existingDefinitions = existingDefinitions;
        _selectedCanId = canId;
        _parameterToEdit = parameter;
        Text = "Добавить расшифровку параметра";
        Width = 420;
        Height = 620;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        InitializeComponent();
        BuildBehavior();

        PopulateIdCombo();
        _ConvOrder.Items.AddRange(Enum.GetNames<NumericConversionOrder>());
        _ConvOrder.SelectedIndex = 0;
        _ConvSign.Items.AddRange(Enum.GetNames<NumericConversionSign>());
        _ConvSign.SelectedIndex = 0;
        _unitCombo.Items.AddRange(CommonUnits);

        UpdateModeVisibility();
        if (_parameterToEdit is not null)
        {
            SetParameterToEdit(_parameterToEdit);
            UpdateSelectionLabel();
        }
    }

    private void SetParameterToEdit(ParameterDefinition parameterToEdit)
    {
        if (!_dataBag.IdsByKey.ContainsKey(_parameterToEdit.IdKey))
        {
            _parameterToEdit = null;
            MessageBox.Show("В текущей сессии нет такого CanID");
            return;
        }

        _selectedCanId = _dataBag.IdsByKey[_parameterToEdit.IdKey];
        SetCanId();
        SetChip(parameterToEdit);
        SetEditMode(true);
    }

    private void ResetForm()
    {
        _nameBox.Text = "";
        _rbFlag.Checked = true;
        _bitGrid.SetMode(BitSelectMode.SingleBit);
        _unitCombo.Text = "";
        chBInvestigation.Checked = false;
    }

    private void FillForm(ParameterDefinition parameterToEdit)
    {
        _nameBox.Text = parameterToEdit.Name;
        if (_parameterToEdit.Kind == ParameterKind.Numeric)
        {
            _rbNumeric.Checked = true;
            _ConvOrder.SelectedIndex = (int)_parameterToEdit.ConversionOrder!;
            _ConvSign.SelectedIndex = (int)_parameterToEdit.ConversionSign!;
            _bitGrid.SetSelection(_parameterToEdit.BitFrom, _parameterToEdit.BitTo);
        }
        else
        {
            _bitGrid.SetSelection(_parameterToEdit.BitFrom, _parameterToEdit.BitTo);
        }
        _unitCombo.Text = _parameterToEdit.Unit;
        chBInvestigation.Checked = _parameterToEdit.IsInvestigation;
    }

    private void SetLock(bool isActive, bool isLocked)
    {
        _isLock.Checked = isLocked;
        _isLock.Enabled = isActive;
    }

    private void SetChip(ParameterDefinition parameter)
    {
        _parameterToShow = parameter;
        if (parameter is null)
        {
            _paramChip.Text = "";
            _paramChip.Enabled = false;
            return;
        }
        _paramChip.Text = $"{_parameterToShow.GetName()}: {_parameterToShow.GetState()}";
        _paramChip.Enabled = true;
        _bitGrid.SetSelection(_parameterToShow.BitFrom, _parameterToShow.BitTo);
    }

    private void BuildBehavior()
    {
        _rbFlag.CheckedChanged += (_, _) => UpdateModeVisibility();
        _rbNumeric.CheckedChanged += (_, _) => UpdateModeVisibility();

        _idCombo.SelectedIndexChanged += (_, _) => OnIdSelected();

        _bitGrid.SelectionChanged += (_, _) => UpdateSelectionLabel();
    }

    private void UpdateModeVisibility()
    {
        bool isNumeric = _rbNumeric.Checked;
        checkBox2.Enabled = isNumeric;
        _numericPanel.Visible = isNumeric;
        _bitGrid.SetMode(isNumeric ? BitSelectMode.Range : BitSelectMode.SingleBit);
        UpdateSelectionLabel();
    }

    private void PopulateIdCombo()
    {
        _idCombo.Items.Clear();
        foreach (var key in _dataBag.IdsByKey.Keys.OrderBy(k => k))
            _idCombo.Items.Add(key);
    }

    private void OnIdSelected()
    {
        if (_selectedCanId != null)
            _selectedCanId.PayloadUpdated -= CanId_PayloadUpdated;

        if (_idCombo.SelectedItem is not string key || !_dataBag.IdsByKey.TryGetValue(key, out var canId))
        {
            _selectedCanId = null;
            _bitGrid.SetData(new byte[8]);
            return;
        }

        _selectedCanId = canId;
        _selectedCanId.PayloadUpdated += CanId_PayloadUpdated;

        _bitGrid.SetData(canId.LastPayload?.Data ?? new byte[8]);
        _bitGrid.SetNoticedBits(_selectedCanId.UniqPayloads);
        RefreshUsedBits(key);
    }

    private void RefreshUsedBits(string idKey)
    {
        var usedBits = _existingDefinitions
            .Where(p => p.IdKey == idKey)
            .SelectMany(p => Enumerable.Range(p.BitFrom, p.BitTo - p.BitFrom + 1));

        _bitGrid.SetUsedBits(usedBits);
    }

    private void CanId_PayloadUpdated(object? sender, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => CanId_PayloadUpdated(sender, e)));
            return;
        }

        if (_selectedCanId?.LastPayload != null)
        {
            _bitGrid.SetData(_selectedCanId.LastPayload.Data);
            _bitGrid.SetNoticedBits(_selectedCanId.UniqPayloads);
        }
        UpdateValue();
    }

    private void UpdateSelectionLabel()
    {
        if (_bitGrid.SelectedFrom == null)
        {
            _selectionLabel.Text = "Бит не выбран";
            return;
        }

        _selectionLabel.Text = _bitGrid.SelectedFrom == _bitGrid.SelectedTo
            ? $"Выбран бит: {_bitGrid.SelectedFrom}"
            : $"Выбраны биты: {_bitGrid.SelectedFrom}-{_bitGrid.SelectedTo} " +
              $"(длина {_bitGrid.SelectedTo - _bitGrid.SelectedFrom + 1})";
        UpdateValue();
        var otherParam = IsOtherParam(_bitGrid.SelectedFrom.Value, _bitGrid.SelectedTo.Value);
        if (WindowState == EditorState.Idle || WindowState == EditorState.Show)
        {
            SetChip(otherParam);
        }
        else if (WindowState == EditorState.Edit && otherParam != null)
        {
            _bitGrid.SetSelection(_parameterToEdit.BitFrom, _parameterToEdit.BitTo);
        }
    }

    private ParameterDefinition IsOtherParam(int selectedFrom, int selectedTo)
    {
        //todo - убрать эту проверку, когда машина состояний будет доработана
        if (_selectedCanId == null)
            return null;
        foreach (var item in _existingDefinitions)
        {
            if (_parameterToEdit is not null && item.Id == _parameterToEdit.Id)
            {
                continue;
            }
            if (item.IdKey != _selectedCanId.IdKey)
            {
                continue;
            }
            if (item.BitFrom <= selectedTo && item.BitTo >= selectedFrom)
            {
                return item;
            }
        }
        return null;
    }

    private void OnSave(bool isContinue = false)
    {
        if (string.IsNullOrWhiteSpace(_nameBox.Text) && !chBInvestigation.Checked)
        {
            MessageBox.Show("Укажите название параметра.");
            return;
        }

        if (_idCombo.SelectedItem is not string idKey)
        {
            MessageBox.Show("Выберите ID.");
            return;
        }

        if (_bitGrid.SelectedFrom == null || _bitGrid.SelectedTo == null)
        {
            MessageBox.Show("Выберите бит(ы) на сетке.");
            return;
        }

        int bitFrom = _bitGrid.SelectedFrom.Value;
        int bitTo = _bitGrid.SelectedTo.Value;
        var kind = _rbFlag.Checked ? ParameterKind.Flag : ParameterKind.Numeric;

        string? unit = null;

        if (kind == ParameterKind.Numeric)
        {
            int length = bitTo - bitFrom + 1;
            unit = _unitCombo.Text;
        }

        if (_parameterToEdit is null)
        {
            Result = new ParameterDefinition();
        }
        else
        {
            Result = _parameterToEdit;
        }

        Result.Name = _nameBox.Text.Trim();
        Result.IdKey = idKey;
        Result.Kind = kind;
        Result.BitFrom = bitFrom;
        Result.BitTo = bitTo;
        Result.ConversionOrder = kind == ParameterKind.Numeric ? (NumericConversionOrder)_ConvOrder.SelectedIndex : null;
        Result.ConversionSign = kind == ParameterKind.Numeric ? (NumericConversionSign)_ConvSign.SelectedIndex : null;
        Result.Unit = unit;
        Result.IsInvestigation = chBInvestigation.Checked;

        DialogResult = isContinue ? DialogResult.Continue : DialogResult.OK;
        Close();
    }

    private void InitializeComponent()
    {
        _rbFlag = new RadioButton();
        _rbNumeric = new RadioButton();
        _nameBox = new TextBox();
        _idCombo = new ComboBox();
        _bitGrid = new BitGridControl();
        _selectionLabel = new Label();
        _numericPanel = new Panel();
        _ConvSign = new ComboBox();
        _unitCombo = new ComboBox();
        _ConvOrder = new ComboBox();
        _saveBtn = new Button();
        value = new Label();
        chBInvestigation = new CheckBox();
        _saveAndStay = new Button();
        checkBox1 = new CheckBox();
        checkBox2 = new CheckBox();
        _enumName = new ComboBox();
        _enumVal = new NumericUpDown();
        _enumDel = new Button();
        _enumSave = new Button();
        _enumNewStates = new ComboBox();
        label1 = new Label();
        panel1 = new Panel();
        _isLock = new CheckBox();
        _paramChip = new Button();
        _numericPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_enumVal).BeginInit();
        panel1.SuspendLayout();
        SuspendLayout();
        // 
        // _rbFlag
        // 
        _rbFlag.AutoSize = true;
        _rbFlag.Location = new Point(12, 12);
        _rbFlag.Name = "_rbFlag";
        _rbFlag.Size = new Size(63, 24);
        _rbFlag.TabIndex = 0;
        _rbFlag.TabStop = true;
        _rbFlag.Text = "Флаг";
        _rbFlag.UseVisualStyleBackColor = true;
        // 
        // _rbNumeric
        // 
        _rbNumeric.AutoSize = true;
        _rbNumeric.Location = new Point(81, 12);
        _rbNumeric.Name = "_rbNumeric";
        _rbNumeric.Size = new Size(73, 24);
        _rbNumeric.TabIndex = 1;
        _rbNumeric.TabStop = true;
        _rbNumeric.Text = "Число";
        _rbNumeric.UseVisualStyleBackColor = true;
        // 
        // _nameBox
        // 
        _nameBox.Location = new Point(12, 77);
        _nameBox.Name = "_nameBox";
        _nameBox.Size = new Size(225, 27);
        _nameBox.TabIndex = 2;
        // 
        // _idCombo
        // 
        _idCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _idCombo.FormattingEnabled = true;
        _idCombo.Location = new Point(12, 110);
        _idCombo.Name = "_idCombo";
        _idCombo.Size = new Size(225, 28);
        _idCombo.TabIndex = 3;
        // 
        // _bitGrid
        // 
        _bitGrid.BackColor = Color.White;
        _bitGrid.Location = new Point(12, 144);
        _bitGrid.Name = "_bitGrid";
        _bitGrid.Size = new Size(225, 262);
        _bitGrid.TabIndex = 4;
        _bitGrid.Text = "bitGridControl1";
        // 
        // _selectionLabel
        // 
        _selectionLabel.AutoSize = true;
        _selectionLabel.Location = new Point(12, 409);
        _selectionLabel.Name = "_selectionLabel";
        _selectionLabel.Size = new Size(34, 20);
        _selectionLabel.TabIndex = 5;
        _selectionLabel.Text = "hint";
        // 
        // _numericPanel
        // 
        _numericPanel.Controls.Add(_ConvSign);
        _numericPanel.Controls.Add(_unitCombo);
        _numericPanel.Controls.Add(_ConvOrder);
        _numericPanel.Location = new Point(12, 432);
        _numericPanel.Name = "_numericPanel";
        _numericPanel.Size = new Size(225, 72);
        _numericPanel.TabIndex = 6;
        // 
        // _ConvSign
        // 
        _ConvSign.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _ConvSign.DropDownStyle = ComboBoxStyle.DropDownList;
        _ConvSign.FormattingEnabled = true;
        _ConvSign.Location = new Point(118, 3);
        _ConvSign.Name = "_ConvSign";
        _ConvSign.Size = new Size(104, 28);
        _ConvSign.TabIndex = 2;
        _ConvSign.SelectedIndexChanged += _ConvSign_SelectedIndexChanged;
        // 
        // _unitCombo
        // 
        _unitCombo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _unitCombo.FormattingEnabled = true;
        _unitCombo.Location = new Point(3, 37);
        _unitCombo.Name = "_unitCombo";
        _unitCombo.Size = new Size(219, 28);
        _unitCombo.TabIndex = 1;
        // 
        // _ConvOrder
        // 
        _ConvOrder.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _ConvOrder.DropDownStyle = ComboBoxStyle.DropDownList;
        _ConvOrder.FormattingEnabled = true;
        _ConvOrder.Location = new Point(3, 3);
        _ConvOrder.Name = "_ConvOrder";
        _ConvOrder.Size = new Size(104, 28);
        _ConvOrder.TabIndex = 0;
        _ConvOrder.SelectedIndexChanged += _conversionCombo_SelectedIndexChanged;
        // 
        // _saveBtn
        // 
        _saveBtn.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _saveBtn.Location = new Point(12, 532);
        _saveBtn.Name = "_saveBtn";
        _saveBtn.Size = new Size(107, 63);
        _saveBtn.TabIndex = 7;
        _saveBtn.Text = "Сохранить";
        _saveBtn.UseVisualStyleBackColor = true;
        _saveBtn.Click += _saveBtn_Click;
        // 
        // value
        // 
        value.AutoSize = true;
        value.Location = new Point(12, 509);
        value.Name = "value";
        value.Size = new Size(44, 20);
        value.TabIndex = 2;
        value.Text = "value";
        // 
        // chBInvestigation
        // 
        chBInvestigation.AutoSize = true;
        chBInvestigation.Location = new Point(12, 42);
        chBInvestigation.Name = "chBInvestigation";
        chBInvestigation.Size = new Size(121, 24);
        chBInvestigation.TabIndex = 9;
        chBInvestigation.Text = "Наблюдение";
        chBInvestigation.UseVisualStyleBackColor = true;
        // 
        // _saveAndStay
        // 
        _saveAndStay.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _saveAndStay.Location = new Point(130, 532);
        _saveAndStay.Name = "_saveAndStay";
        _saveAndStay.Size = new Size(107, 63);
        _saveAndStay.TabIndex = 10;
        _saveAndStay.Text = "Сохранить и продолжить";
        _saveAndStay.UseVisualStyleBackColor = true;
        _saveAndStay.Click += _saveAndStay_Click;
        // 
        // checkBox1
        // 
        checkBox1.AutoSize = true;
        checkBox1.Location = new Point(139, 42);
        checkBox1.Name = "checkBox1";
        checkBox1.Size = new Size(106, 24);
        checkBox1.TabIndex = 11;
        checkBox1.Text = "Известные";
        checkBox1.UseVisualStyleBackColor = true;
        checkBox1.CheckedChanged += checkBox1_CheckedChanged;
        // 
        // checkBox2
        // 
        checkBox2.AutoSize = true;
        checkBox2.Enabled = false;
        checkBox2.Location = new Point(258, 79);
        checkBox2.Name = "checkBox2";
        checkBox2.Size = new Size(133, 24);
        checkBox2.TabIndex = 12;
        checkBox2.Text = "Перечисление";
        checkBox2.UseVisualStyleBackColor = true;
        checkBox2.CheckedChanged += checkBox2_CheckedChanged;
        // 
        // _enumName
        // 
        _enumName.FormattingEnabled = true;
        _enumName.Location = new Point(7, 35);
        _enumName.Name = "_enumName";
        _enumName.Size = new Size(90, 28);
        _enumName.TabIndex = 13;
        _enumName.SelectedIndexChanged += _enumName_SelectedIndexChanged;
        // 
        // _enumVal
        // 
        _enumVal.Location = new Point(103, 35);
        _enumVal.Maximum = new decimal(new int[] { 1874919423, 2328306, 0, 0 });
        _enumVal.Minimum = new decimal(new int[] { -1530494977, 232830, 0, int.MinValue });
        _enumVal.Name = "_enumVal";
        _enumVal.Size = new Size(69, 27);
        _enumVal.TabIndex = 14;
        _enumVal.ThousandsSeparator = true;
        // 
        // _enumDel
        // 
        _enumDel.BackColor = Color.FromArgb(255, 128, 128);
        _enumDel.Location = new Point(149, 64);
        _enumDel.Name = "_enumDel";
        _enumDel.Size = new Size(23, 23);
        _enumDel.TabIndex = 15;
        _enumDel.Text = "X";
        _enumDel.UseVisualStyleBackColor = false;
        // 
        // _enumSave
        // 
        _enumSave.BackColor = Color.FromArgb(128, 255, 128);
        _enumSave.Location = new Point(120, 64);
        _enumSave.Name = "_enumSave";
        _enumSave.Size = new Size(23, 23);
        _enumSave.TabIndex = 16;
        _enumSave.Text = "+";
        _enumSave.UseVisualStyleBackColor = false;
        _enumSave.Click += _enumSave_Click;
        // 
        // _enumNewStates
        // 
        _enumNewStates.FormattingEnabled = true;
        _enumNewStates.Location = new Point(103, 6);
        _enumNewStates.Name = "_enumNewStates";
        _enumNewStates.Size = new Size(69, 28);
        _enumNewStates.TabIndex = 17;
        _enumNewStates.SelectedIndexChanged += _enumNewStates_SelectedIndexChanged;
        // 
        // label1
        // 
        label1.AutoSize = true;
        label1.Location = new Point(7, 9);
        label1.Name = "label1";
        label1.Size = new Size(114, 20);
        label1.TabIndex = 18;
        label1.Text = "Новые из лога:";
        // 
        // panel1
        // 
        panel1.Controls.Add(label1);
        panel1.Controls.Add(_enumName);
        panel1.Controls.Add(_enumNewStates);
        panel1.Controls.Add(_enumVal);
        panel1.Controls.Add(_enumSave);
        panel1.Controls.Add(_enumDel);
        panel1.Enabled = false;
        panel1.Location = new Point(258, 104);
        panel1.Name = "panel1";
        panel1.Size = new Size(179, 94);
        panel1.TabIndex = 19;
        // 
        // _isLock
        // 
        _isLock.AutoSize = true;
        _isLock.Enabled = false;
        _isLock.Location = new Point(258, 253);
        _isLock.Name = "_isLock";
        _isLock.Size = new Size(74, 24);
        _isLock.TabIndex = 20;
        _isLock.Text = "Замок";
        _isLock.UseVisualStyleBackColor = true;
        _isLock.CheckedChanged += _isLock_CheckedChanged;
        // 
        // _paramChip
        // 
        _paramChip.AutoSize = true;
        _paramChip.Enabled = false;
        _paramChip.Location = new Point(258, 283);
        _paramChip.Name = "_paramChip";
        _paramChip.Size = new Size(179, 29);
        _paramChip.TabIndex = 21;
        _paramChip.UseVisualStyleBackColor = true;
        _paramChip.Click += _paramChip_Click;
        // 
        // ParameterDefinitionForm
        // 
        ClientSize = new Size(486, 607);
        Controls.Add(_paramChip);
        Controls.Add(_isLock);
        Controls.Add(panel1);
        Controls.Add(checkBox2);
        Controls.Add(checkBox1);
        Controls.Add(_saveAndStay);
        Controls.Add(chBInvestigation);
        Controls.Add(value);
        Controls.Add(_saveBtn);
        Controls.Add(_numericPanel);
        Controls.Add(_selectionLabel);
        Controls.Add(_bitGrid);
        Controls.Add(_idCombo);
        Controls.Add(_nameBox);
        Controls.Add(_rbNumeric);
        Controls.Add(_rbFlag);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        Name = "ParameterDefinitionForm";
        Shown += ParameterDefinitionForm_Shown;
        _numericPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_enumVal).EndInit();
        panel1.ResumeLayout(false);
        panel1.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    private void _paramChip_Click(object? sender, EventArgs e)
    {
        var curIsEdit = WindowState != EditorState.Show;
        SetEditMode(!curIsEdit);
    }

    private void SetEditMode(bool isEdit)
    {
        if (isEdit)
        {
            _parameterToEdit = _parameterToShow;
            _paramChip.BackColor = Color.Green;
            SetLock(true, true);
            FillForm(_parameterToEdit);
        }
        else
        {
            _bitGrid.SetSelection(_parameterToEdit.BitFrom, _parameterToEdit.BitTo);
            _parameterToEdit = null;
            _paramChip.BackColor = SystemColors.Control;
            SetLock(false, false);
            ResetForm();
        }
    }

    private void checkBox1_CheckedChanged(object? sender, EventArgs e)
    {
        _bitGrid.IsUsedShowing = checkBox1.Checked;
        _bitGrid.Invalidate();
    }

    private void ParameterDefinitionForm_Shown(object? sender, EventArgs e)
    {
        if (_selectedCanId != default)
        {
            SetCanId();
        }
    }

    private void SetCanId()
    {
        var preSelected = _selectedCanId;
        _idCombo.SelectedIndex = -1;
        _idCombo.SelectedIndex = _idCombo.Items.IndexOf(preSelected.IdHex + "S");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (_selectedCanId != null)
            _selectedCanId.PayloadUpdated -= CanId_PayloadUpdated;
        base.OnFormClosed(e);
    }

    private void _conversionCombo_SelectedIndexChanged(object sender, EventArgs e)
    {
        UpdateValue();
    }

    private void _ConvSign_SelectedIndexChanged(object sender, EventArgs e)
    {
        UpdateValue();
    }

    public void UpdateValue()
    {
        if (_rbFlag.Checked && _bitGrid.SelectedFrom is not null)
        {
            value.Text = _bitGrid.GetData().GetBit(_bitGrid.SelectedFrom.Value)
                .ToString();
        }
        else if (_rbNumeric.Checked && _bitGrid.SelectedFrom is not null && _bitGrid.SelectedTo is not null)
        {
            value.Text = _bitGrid.GetData().GetBits(_bitGrid.SelectedFrom.Value,
                _bitGrid.SelectedTo.Value - _bitGrid.SelectedFrom.Value + 1,
                (NumericConversionOrder)_ConvOrder.SelectedIndex,
                (NumericConversionSign)_ConvSign.SelectedIndex)
                .ToString();
        }
    }

    private void _saveAndStay_Click(object sender, EventArgs e)
    {
        OnSave(true);
    }

    private void _saveBtn_Click(object sender, EventArgs e)
    {
        OnSave();
    }

    private void checkBox2_CheckedChanged(object sender, EventArgs e)
    {
        panel1.Enabled = checkBox2.Checked;
        PopulateEnumValues();
    }

    private void PopulateEnumValues()
    {
        _enumVal.Value = 0;

        _enumNewStates.Items.Clear();
        var uniqVals = new HashSet<int>();
        foreach (var item in _selectedCanId.UniqPayloads)
        {
            var val = item.Data.GetBits(_parameterToEdit.BitFrom, _parameterToEdit.BitLength, _parameterToEdit.ConversionOrder!.Value, _parameterToEdit.ConversionSign!.Value);
            uniqVals.Add(val);
        }
        uniqVals = uniqVals.Except(_parameterToEdit.EnumStatesInfo?.EnumValues?.Keys?.ToArray() ?? []).ToHashSet();
        foreach (var val in uniqVals)
            _enumNewStates.Items.Add(val);


        _enumName.Items.Clear();
        if (_parameterToEdit.EnumStatesInfo is not null)
        {
            foreach (var val in _parameterToEdit.EnumStatesInfo!.EnumValues.Values)
                _enumName.Items.Add(val);
        }
        _enumName.SelectedIndex = -1;
    }

    private void _enumNewStates_SelectedIndexChanged(object sender, EventArgs e)
    {
        _enumVal.Value = (int)_enumNewStates.SelectedItem;
    }

    private void _enumName_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (_enumName.SelectedIndex < 0)
            return;
        _enumVal.Value = _parameterToEdit.EnumStatesInfo.GetValByName(_enumName.Text);
    }

    private void _enumSave_Click(object sender, EventArgs e)
    {
        if (_enumName.Items.Contains(_enumName.Text))
        {

        }
        if (_parameterToEdit.EnumStatesInfo is null)
        {
            if (MessageBox.Show("Изменить число на перечисление?", "Внимание", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                _parameterToEdit.EnumStatesInfo = new EnumStates()
                {
                    OverrideName = "Test" + _parameterToEdit.Name
                };
            }
            else
            {
                return;
            }
        }
        if (_parameterToEdit.EnumStatesInfo.IsSame((int)_enumVal.Value, _enumName.Text))
        {
            MessageBox.Show("Такое значение уже есть");
            return;
        }
        _parameterToEdit.EnumStatesInfo.AddOrEdit((int)_enumVal.Value, _enumName.Text);
        PopulateEnumValues();
    }

    private void _isLock_CheckedChanged(object sender, EventArgs e)
    {
        _bitGrid.Enabled = !_isLock.Checked;
        if (_isLock.Checked)
        {
            _bitGrid.SetSelection(_parameterToEdit.BitFrom, _parameterToEdit.BitTo);
        }
    }
}