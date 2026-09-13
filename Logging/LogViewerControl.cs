using CanAnalizer.Logging;

namespace CanAnalizer.UI;

// Хост-контрол: 5 чекбоксов сверху (4 фильтра + автоперемотка) + список + скроллбар.
// Хранение логов и вся тяжёлая логика (индексация, виртуализация, поиск по времени) - в LogListView.
public class LogViewerControl : UserControl
{
    private readonly CheckBox _knownCheck = new() { Text = "Известные", Checked = true, AutoSize = true };
    private readonly CheckBox _investigationCheck = new() { Text = "Наблюдение", AutoSize = true };
    private readonly CheckBox _reviewCheck = new() { Text = "Пересмотр", AutoSize = true };
    private readonly CheckBox _unknownCheck = new() { Text = "Неизвестные", AutoSize = true };
    private readonly CheckBox _autoScrollCheck = new() { Text = "Автоперемотка", Checked = true, AutoSize = true };

    private readonly LogListView _listView = new() { Dock = DockStyle.Fill };
    private readonly VScrollBar _scrollBar = new() { Dock = DockStyle.Right };

    public event Action<Log?>? SelectedLogChanged;

    public LogViewerControl()
    {
        var topPanel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(3) };
        topPanel.Controls.Add(_knownCheck);
        topPanel.Controls.Add(_investigationCheck);
        topPanel.Controls.Add(_reviewCheck);
        topPanel.Controls.Add(_unknownCheck);
        topPanel.Controls.Add(_autoScrollCheck);

        var listPanel = new Panel { Dock = DockStyle.Fill };
        listPanel.Controls.Add(_listView);
        listPanel.Controls.Add(_scrollBar);

        Controls.Add(listPanel);
        Controls.Add(topPanel);

        _knownCheck.CheckedChanged += (_, _) => ApplyFilters();
        _investigationCheck.CheckedChanged += (_, _) => ApplyFilters();
        _reviewCheck.CheckedChanged += (_, _) => ApplyFilters();
        _unknownCheck.CheckedChanged += (_, _) => ApplyFilters();
        _autoScrollCheck.CheckedChanged += (_, _) => _listView.AutoScrollEnabled = _autoScrollCheck.Checked;

        _listView.ScrollRangeChanged += max => { _scrollBar.Maximum = max; _scrollBar.LargeChange = Math.Max(1, _listView.VisibleRowCount); };
        _listView.ScrollOffsetChanged += offset => { if (_scrollBar.Value != offset) _scrollBar.Value = Math.Min(offset, _scrollBar.Maximum); };
        _scrollBar.Scroll += (_, e) => _listView.SetScrollOffset(e.NewValue);

        _listView.SelectedLogChanged += log => SelectedLogChanged?.Invoke(log);

        _listView.AutoScrollEnabled = true;
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        _listView.SetFilters(
            _knownCheck.Checked,
            _investigationCheck.Checked,
            _reviewCheck.Checked,
            _unknownCheck.Checked);
    }

    public Log? SelectedLog => _listView.SelectedLog;

    // ===================== Точки входа для внешнего кода =====================
    // Могут вызываться из любого потока - LogListView сам переносит работу
    // с UI-структурами на UI-поток через Invoke.

    public void AddDefined(ParameterDefinition parameter, TimeSpan time) =>
        _listView.AddDefined(parameter, time);

    public void AddInvestigation(ParameterDefinition parameter, TimeSpan time) =>
        _listView.AddInvestigation(parameter, time);

    public void AddUndefinedEnumState(ParameterDefinition parameter, TimeSpan time) =>
        _listView.AddUndefinedEnumState(parameter, time);

    public void AddUndefined(DataPointer dataPointer, byte state, TimeSpan time) =>
        _listView.AddUndefined(dataPointer, state, time);
}
