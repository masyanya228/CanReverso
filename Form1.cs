using CanAnalizer.Analize;
using CanAnalizer.Analysis;
using CanAnalizer.Entities;
using CanAnalizer.Extentions;
using CanAnalizer.UI;

using System.Diagnostics;
using System.IO.Ports;
using System.Text;

namespace CanAnalizer
{
    public partial class Form1 : Form
    {
        public List<ParameterDefinition> ParameterDefinitions = new List<ParameterDefinition>();
        public BitStates BitStatesInfo = new BitStates();

        private readonly BindingSource _gridBinding = new();
        private readonly BindingSource _paramDefBinding = new();

        private SerialPort? _serialPort;
        private readonly DataBag _dataBag = new();
        private const double EmaAlpha = 0.3;

        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private const int BaudRate = 500000;
        private readonly StringBuilder _rxBuffer = new();

        // ---- Состояние текущей сессии анализа (null = сессия не идёт) ----
        private AnalysisSession? _activeSession;
        private TimeSpan? _currentRepetitionStart;
        private TimeSpan _lockedUntil; // "До действия" заблокировано, пока clock < _lockedUntil
        private bool IsLogDisabled = false;

        public Form1()
        {
            InitializeComponent();
            _grid.DataSource = _gridBinding;

            _refreshTimer.Start();
            _lockTimer.Start();

            RefreshPorts();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ParameterDefinitions = DBExtentions.ReadFromFile<List<ParameterDefinition>>();
            BitStatesInfo = DBExtentions.ReadFromFile<BitStates>("BitStates.json");
            Text += " " + ParameterDefinitions.Where(x => !x.IsInvestigation).Sum(x => x.BitLength) * 100 / BitStatesInfo.Changed.Count + "%";

            SetupParamDefGrid();
            //var filtered = CsvTraceParser.LoadAndDeduplicate(@"C:\Users\marse\Downloads\SavvyCAN_CIBuild\SavvyCAN-Windows_x64\stableLog_RoadToChilling.csv");
            //CsvTraceParser.WriteToFile(@"logs\trace_dedup.txt", filtered);

            //var packets = CsvTraceParser.Load(@"logs\trace_dedup.txt");
            //CsvTraceParser.WriteToFile(@"logs\filtered510.txt", packets.Where(x => x.IdHex == "00000510"));
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e) => Disconnect();

        private void RefreshBtn_Click(object? sender, EventArgs e) => RefreshPorts();
        private void ConnectBtn_Click(object? sender, EventArgs e) => ToggleConnection();

        private void AddParamItem_Click(object? sender, EventArgs e) => OpenParameterDefinitionDialog();
        private void LoadCsvItem_Click(object? sender, EventArgs e) => OpenCsvPlaybackDialog();
        private void StopCsvItem_Click(object? sender, EventArgs e) => StopCsvPlayback();

        private void StartSessionBtn_Click(object? sender, EventArgs e) => StartSession();
        private void MarkBeforeBtn_Click(object? sender, EventArgs e) => MarkBefore();
        private void MarkAfterBtn_Click(object? sender, EventArgs e) => MarkAfter();
        private void StopSessionBtn_Click(object? sender, EventArgs e) => StopSession();

        private void RefreshTimer_Tick(object? sender, EventArgs e) => RefreshGrid();
        private void LockTimer_Tick(object? sender, EventArgs e) => UpdateLockState();


        private void _grid_CellMouseDoubleClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0)
                return;
            var selected = _gridBinding[e.RowIndex] as DisplayRow;
            OpenParameterDefinitionDialog(_dataBag.IdsByKey[selected.Id + "S"]);
        }

        private void OpenCsvPlaybackDialog()
        {
            using var dialog = new OpenFileDialog { Filter = "CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*" };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                StartCsvPlayback(dialog.FileName, 20, 10);
            }
        }

        private void OpenParameterDefinitionDialog(CanId canId = default, ParameterDefinition parameter = default)
        {
            var dialog = new ParameterDefinitionForm(_dataBag, ParameterDefinitions, canId, parameter);
        a:
            var dialogRes = dialog.ShowDialog(this);
            if (dialog.Result != null)
            {
                ParameterDefinitions.Add(dialog.Result);
                ParameterDefinitions.SaveToFile();
                MessageBox.Show($"Параметр сохранён:\n{dialog.Result}", "Готово");
            }
            if (dialogRes == DialogResult.Continue)
            {
                goto a;
            }
        }

        // ===================== Подключение к порту =====================

        private void RefreshPorts()
        {
            _portCombo.Items.Clear();
            _portCombo.Items.AddRange(SerialPort.GetPortNames());
            if (_portCombo.Items.Count > 0) _portCombo.SelectedIndex = 0;
        }

        private void ToggleConnection()
        {
            if (_serialPort is { IsOpen: true }) Disconnect();
            else Connect();
        }

        private void Connect()
        {
            if (_portCombo.SelectedItem is not string portName)
            {
                MessageBox.Show("Выберите COM-порт.");
                return;
            }

            try
            {
                _serialPort = new SerialPort(portName, BaudRate, Parity.None, 8, StopBits.One);
                _serialPort.DataReceived += SerialPort_DataReceived;
                _serialPort.Open();

                _connectBtn.Text = "Отключить";
                _statusLabel.Text = $"Подключено: {portName} @ {BaudRate}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}");
            }
        }

        private void Disconnect()
        {
            if (_serialPort != null)
            {
                _serialPort.DataReceived -= SerialPort_DataReceived;
                if (_serialPort.IsOpen) _serialPort.Close();
                _serialPort.Dispose();
                _serialPort = null;
            }
            _connectBtn.Text = "Подключить";
            _statusLabel.Text = "Не подключено";
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (_serialPort == null || !_serialPort.IsOpen) return;

            string chunk;
            try { chunk = _serialPort.ReadExisting(); }
            catch { return; }

            _rxBuffer.Append(chunk);

            while (true)
            {
                string buffered = _rxBuffer.ToString();
                int idx = buffered.IndexOf('\r');
                if (idx < 0) break;

                string frame = buffered[..idx];
                _rxBuffer.Remove(0, idx + 1);

                if (frame.Length > 0) ParseAndDispatch(frame);
            }
        }

        // ===================== Парсинг SLCAN + обновление DataBag =====================
        private void ParseAndDispatch(string frame)
        {
            var parsed = TryParseSlcan(frame);
            if (parsed == null) return;

            var (idHex, ext, _, dataHex) = parsed.Value;
            byte[] data = dataHex.HexToBytes();
            var now = _clock.Elapsed;

            // UpdateModel не трогает элементы управления - можно спокойно вызывать
            // прямо из потока приёма, без Invoke, т.к. дальше он не обращается к UI.
            UpdateModel(idHex, ext, data, now);
        }

        private CancellationTokenSource? _playbackCts;

        private void ParseAndDispatchCsv(string line)
        {
            var parsed = TryParseCsvFrame(line);
            if (parsed == null) return;

            var (idHex, ext, data) = parsed.Value;
            var now = _clock.Elapsed;

            UpdateModel(idHex, ext, data, now);
        }

        // "Проигрывает" файл построчно с задержкой между сообщениями, как будто данные
        // приходят по COM-порту в реальном времени. Работает в UI-потоке через async/await
        // (Task.Delay не блокирует форму), поэтому UpdateModel можно звать напрямую -
        // как и в живом варианте, она сама не трогает элементы управления.
        private async void StartCsvPlayback(string path, int delayMs = 50, int packetsPerTick = 1)
        {
            _playbackCts?.Cancel();
            _playbackCts = new CancellationTokenSource();
            var token = _playbackCts.Token;

            var lines = File.ReadAllLines(path)
                .Where(l => !string.IsNullOrWhiteSpace(l) &&
                            !l.StartsWith("Time Stamp", StringComparison.OrdinalIgnoreCase))
                .ToList();

            _sessionStatusLabel.Text = $"Проигрывание файла: 0 / {lines.Count}";

            try
            {
                int packetsInTick = packetsPerTick;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (token.IsCancellationRequested) break;
                    ParseAndDispatchCsv(lines[i]);
                    packetsInTick--;
                    if (packetsInTick > 0)
                    {
                        continue;
                    }
                    packetsInTick = packetsPerTick;
                    _sessionStatusLabel.Text = $"Проигрывание файла: {i + 1} / {lines.Count}";

                    await Task.Delay(delayMs, token);
                }
            }
            catch (TaskCanceledException)
            {
                // остановлено пользователем через StopCsvPlayback() - штатная ситуация
            }

            _sessionStatusLabel.Text = token.IsCancellationRequested
                ? "Проигрывание остановлено"
                : "Проигрывание завершено";
        }

        private void StopCsvPlayback() => _playbackCts?.Cancel();

        private void UpdateModel(string idHex, bool ext, byte[] data, TimeSpan now)
        {
            string key = idHex + (ext ? "E" : "S");

            if (!_dataBag.IdsByKey.TryGetValue(key, out var canId))
            {
                canId = new CanId { IdHex = idHex, Extended = ext };
                _dataBag.IdsByKey[key] = canId;
            }

            // AmountPerSec: EMA поверх мгновенного интервала от предыдущего LastStamp
            if (canId.LastPayload != null)
            {
                double deltaMs = (now - canId.LastStamp).TotalMilliseconds;
                if (deltaMs > 0)
                {
                    double instantRate = 1000.0 / deltaMs;
                    double smoothed = EmaAlpha * instantRate + (1 - EmaAlpha) * canId.AmountPerSec;
                    canId.AmountPerSec = (int)Math.Round(smoothed);
                }
            }
            canId.LastStamp = now;

            var target = canId.UniqPayloads.FirstOrDefault(p => p.Data.AsSpan().SequenceEqual(data));
            if (target == null)
            {
                target = new CanPayload { Id = canId, Data = data, Amount = 0, Updated = now };
                canId.UniqPayloads.Add(target);
                canId.RaisePayloadUpdated();
                var matchedById = ParameterDefinitions.Where(x => x.IsIDMatch(key)).ToArray();
                foreach (var parameter in matchedById)
                {
                    if (!IsLogDisabled && parameter.IsStateChanged(canId.LastPayload?.Data ?? new byte[8], target.Data, out string curState))
                    {
                        BeginInvoke(() => { _resultsBox.AppendText($"{parameter.Name}: {curState}\r\n"); });
                    }
                }
            }
            else if (!ReferenceEquals(target, canId.LastPayload))
            {
                canId.RaisePayloadUpdated();
                var matchedById = ParameterDefinitions.Where(x => x.IsIDMatch(key)).ToArray();
                foreach (var parameter in matchedById)
                {
                    if (!IsLogDisabled && parameter.IsStateChanged(canId.LastPayload.Data, target.Data, out string curState))
                    {
                        BeginInvoke(() => { _resultsBox.AppendText($"{parameter.Name}: {curState}\r\n"); });
                    }
                }
                target.Updated = now;
            }

            target.Amount++;
            canId.LastPayload = target;

            // Если сейчас идёт запись сессии анализа - параллельно копируем сырой кадр
            _activeSession?.Frames.Add(new RawFrame { Stamp = now, IdKey = key, Data = data });
        }

        private record DisplayRow(string Id, string Type, int RatePerSec, ulong TotalCount, int UniqCount, string LastData);

        private void RefreshGrid()
        {
            //return;
            var rows = _dataBag.IdsByKey.Values
                .OrderBy(c => c.IdHex)
                .Select(c => new DisplayRow(
                    c.IdHex,
                    c.Type,
                    c.AmountPerSec,
                    (ulong)c.UniqPayloads.Sum(p => (long)p.Amount),
                    c.UniqPayloads.Count,
                    c.LastPayload != null ? Convert.ToHexString(c.LastPayload.Data) : ""))
                .ToList();

            _gridBinding.DataSource = rows;

            RefreshParamDefGrid();
        }

        // ===================== Управление сессией анализа =====================
        private void StartSession()
        {
            _activeSession = new AnalysisSession { SessionStart = _clock.Elapsed };
            _currentRepetitionStart = null;
            _lockedUntil = TimeSpan.Zero;

            _startSessionBtn.Enabled = false;
            _markBeforeBtn.Enabled = true;
            _markAfterBtn.Enabled = false;
            _stopSessionBtn.Enabled = true;

            _sessionStatusLabel.Text = "Сессия идёт. Повторов записано: 0";
            _resultsBox.Clear();
        }

        private void MarkBefore()
        {
            if (_activeSession == null) return;

            _currentRepetitionStart = _clock.Elapsed;
            _markBeforeBtn.Enabled = false;
            _markAfterBtn.Enabled = true;

            _sessionStatusLabel.Text =
                $"Повтор #{_activeSession.Repetitions.Count + 1}: выполните действие, затем нажмите \"После действия\"";
        }

        private void MarkAfter()
        {
            if (_activeSession == null || _currentRepetitionStart == null) return;

            var now = _clock.Elapsed;
            _activeSession.Repetitions.Add(new ActionWindow
            {
                ActionStart = _currentRepetitionStart.Value,
                ActionEnd = now
            });
            _currentRepetitionStart = null;

            // Margin = минимальная пауза, как договорились - блокируем "До действия"
            _lockedUntil = now + TimeSpan.FromMilliseconds(ActionWindow.MarginMs);

            _markAfterBtn.Enabled = false;
            // _markBeforeBtn останется выключенной до истечения _lockedUntil - см. UpdateLockState()

            _sessionStatusLabel.Text = $"Повторов записано: {_activeSession.Repetitions.Count}. Пауза перед следующим...";
        }

        private void UpdateLockState()
        {
            if (_activeSession == null || _currentRepetitionStart != null) return;

            bool locked = _clock.Elapsed < _lockedUntil;
            _markBeforeBtn.Enabled = !locked;

            if (locked)
            {
                double remaining = (_lockedUntil - _clock.Elapsed).TotalSeconds;
                _sessionStatusLabel.Text =
                    $"Повторов записано: {_activeSession.Repetitions.Count}. " +
                    $"Подождите ещё {remaining:0.0} сек (можно и дольше - это улучшит анализ)";
            }
            else if (_activeSession.Repetitions.Count > 0)
            {
                _sessionStatusLabel.Text =
                    $"Повторов записано: {_activeSession.Repetitions.Count}. Можно повторить действие или нажать \"Стоп\"";
            }
        }

        private void StopSession()
        {
            if (_activeSession == null) return;

            _activeSession.SessionEnd = _clock.Elapsed;

            _startSessionBtn.Enabled = true;
            _markBeforeBtn.Enabled = false;
            _markAfterBtn.Enabled = false;
            _stopSessionBtn.Enabled = false;

            if (_activeSession.Repetitions.Count == 0)
            {
                _sessionStatusLabel.Text = "Сессия остановлена: повторов не было записано";
                _activeSession = null;
                return;
            }

            var candidates = AnalysisEngine.Analyze(_activeSession, AnalysisEngine.DefaultScoreThreshold);
            RenderResults(candidates, _activeSession.Repetitions.Count);

            _sessionStatusLabel.Text = $"Анализ завершён. Найдено кандидатов: {candidates.Count}";
            _activeSession = null;
        }

        private void RenderResults(List<Candidate> candidates, int totalRepetitions)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Всего повторов: {totalRepetitions}");
            sb.AppendLine($"Найдено кандидатов (score >= {AnalysisEngine.DefaultScoreThreshold:P0}): {candidates.Count}");
            sb.AppendLine(new string('-', 60));

            foreach (var c in candidates)
            {
                sb.AppendLine($"ID: {c.IdKey}   Kind: {c.Kind}   Score: {c.Score:P0} ({c.MatchedRepetitions}/{c.TotalRepetitions})");
                sb.AppendLine($"  Changed bit mask : {Convert.ToHexString(c.ChangedBitMask)}");
                sb.AppendLine($"  Baseline value   : {Convert.ToHexString(c.BaselineValue)}");
                sb.AppendLine($"  Action value     : {Convert.ToHexString(c.ActionValue)}");
                sb.AppendLine();
            }

            _resultsBox.Text = sb.ToString();
        }

        // ===================== Разбор SLCAN =====================
        private static (string id, bool ext, int dlc, string data)? TryParseSlcan(string frame)
        {
            if (frame.Length < 2) return null;

            char type = frame[0];
            if (type != 't' && type != 'T') return null;
            bool ext = type == 'T';

            int idLen = ext ? 8 : 3;
            if (frame.Length < 1 + idLen + 1) return null;

            string id = frame.Substring(1, idLen);
            char dlcChar = frame[1 + idLen];
            if (!dlcChar.IsHexDigit()) return null;

            int dlc = Convert.ToInt32(dlcChar.ToString(), 16);
            if (dlc is < 0 or > 8) return null;

            int dataStart = 1 + idLen + 1;
            int dataLen = dlc * 2;
            if (frame.Length < dataStart + dataLen) return null;

            string data = frame.Substring(dataStart, dataLen);
            return (id, ext, dlc, data);
        }

        // Парсит одну строку в формате: Time Stamp,ID,Extended,Dir,Bus,LEN,D1..D8,
        // (Dir всегда "Rx" - не используется дальше). Аналог TryParseSlcan, но под CSV.
        private static (string idHex, bool ext, byte[] data)? TryParseCsvFrame(string line)
        {
            var fields = line.Split(',');
            if (fields.Length < 6) return null;

            string idHex = fields[1].TrimStart('0');
            if (!bool.TryParse(fields[2], out bool ext)) return null;
            if (!int.TryParse(fields[5], out int dlc)) return null;
            if (dlc is < 0 or > 8) return null;

            var data = new byte[dlc];
            for (int i = 0; i < dlc; i++)
            {
                int fieldIndex = 6 + i;
                if (fieldIndex >= fields.Length) return null;
                if (!byte.TryParse(fields[fieldIndex], System.Globalization.NumberStyles.HexNumber, null, out data[i]))
                    return null;
            }

            return (idHex, ext, data);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Disconnect();
            base.OnFormClosing(e);
        }

        private async void подсчитатьМетрикиToolStripMenuItem_Click(object sender, EventArgs e)
        {
            IsLogDisabled = true;
            var total = 0;
            var couter = 0;
            int linesPerTick = 10000;
            int packetsInTick = linesPerTick;
            using var dialog = new OpenFileDialog { Filter = "CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*", Multiselect = true };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                var files = dialog.FileNames;
                foreach (var file in files)
                {
                    var lines = File.ReadAllLines(file)
                        .Where(l => !string.IsNullOrWhiteSpace(l) &&
                                    !l.StartsWith("Time Stamp", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    total += lines.Count;
                    foreach (var line in lines)
                    {
                        ParseAndDispatchCsv(line);
                        couter++;
                        packetsInTick--;
                        if (packetsInTick > 0)
                        {
                            continue;
                        }
                        packetsInTick = linesPerTick;
                        _sessionStatusLabel.Text = $"Проигрывание файла: {couter} / {total}";
                        progressBar1.Value = couter * 100 / total;
                        await Task.Delay(100);
                    }
                }
                _sessionStatusLabel.Text = $"Проигрывание файла: {couter} / {total}";
                progressBar1.Value = couter * 100 / total;
                var res = BitStateAnalyzer.AnalyzeAll(_dataBag);
                BitStateAnalyzer.Merge(BitStatesInfo, res).SaveToFile("BitStates.json");
                BitStates check = new BitStates();
                check = DBExtentions.ReadFromFile<BitStates>("BitStates.json");
            }
            IsLogDisabled = false;
        }


        private const string BitLengthColumnName = "BitRange";
        private void SetupParamDefGrid()
        {
            _ParamDefGrid.AutoGenerateColumns = false;
            _ParamDefGrid.Columns.Clear();
            _ParamDefGrid.AllowUserToAddRows = false;
            _ParamDefGrid.AllowUserToDeleteRows = false;
            _ParamDefGrid.RowHeadersVisible = false;
            _ParamDefGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            _ParamDefGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "NameColumn",
                HeaderText = "Название",
                DataPropertyName = nameof(ParameterDefinition.Name),
                ReadOnly = true
            });

            _ParamDefGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "StateColumn",
                HeaderText = "Состояние",
                DataPropertyName = nameof(ParameterDefinition.State),
                ReadOnly = true
            });

            _ParamDefGrid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "IsInvestigationColumn",
                HeaderText = "В работе",
                DataPropertyName = nameof(ParameterDefinition.IsInvestigation),
                ReadOnly = false
            });

            _ParamDefGrid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "IsHideColumn",
                HeaderText = "Скрыт",
                DataPropertyName = nameof(ParameterDefinition.IsHide),
                ReadOnly = false
            });

            _ParamDefGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "IdKeyColumn",
                HeaderText = "ID",
                DataPropertyName = nameof(ParameterDefinition.IdKey),
                ReadOnly = true
            });

            _ParamDefGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "BitFromColumn",
                HeaderText = "Бит",
                DataPropertyName = nameof(ParameterDefinition.BitFrom),
                ReadOnly = true
            });

            _ParamDefGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = BitLengthColumnName,
                HeaderText = "Длина (диапазон)",
                ReadOnly = true
            });

            // Чекбоксы по умолчанию коммитят значение в объект только когда фокус
            // покидает ячейку. Чтобы IsInvestigation/IsHide обновлялись сразу по клику,
            // принудительно завершаем редактирование ячейки в момент её изменения.
            _ParamDefGrid.CurrentCellDirtyStateChanged += (_, _) =>
            {
                if (_ParamDefGrid.CurrentCell is DataGridViewCheckBoxCell && _ParamDefGrid.IsCurrentCellDirty)
                    _ParamDefGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            _ParamDefGrid.DataSource = _paramDefBinding;
            _paramDefBinding.DataSource = ParameterDefinitions.OrderBy(x => x.BitFrom).OrderBy(x => x.IdKey).ToArray();
        }

        private void RefreshParamDefGrid()
        {
            _paramDefBinding.ResetBindings(false);

            foreach (DataGridViewRow row in _ParamDefGrid.Rows)
            {
                if (row.DataBoundItem is not ParameterDefinition pd) continue;

                row.Cells[BitLengthColumnName].Value = pd.Kind == ParameterKind.Numeric
                    ? $"{pd.BitLength} ({pd.BitFrom}-{pd.BitTo})"
                    : "";
            }
        }

        private void _ParamDefGrid_CellMouseDoubleClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var selected = _paramDefBinding[e.RowIndex] as ParameterDefinition;
            OpenParameterDefinitionDialog(default, ParameterDefinitions.FirstOrDefault(x => x.Id == selected.Id));
        }
    }
}
