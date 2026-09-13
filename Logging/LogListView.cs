using CanAnalizer.Logging;
using System.ComponentModel;

namespace CanAnalizer.UI;

// Собственно виртуализированный список: сам хранит логи (потокобезопасно) и рисует
// только видимые строки. Категория лога назначается один раз при добавлении
// и больше не меняется, поэтому классификация не требует пересмотра.
public class LogListView : Control
{
    private const int RowHeight = 18;
    private const int TimeColumnWidth = 90;

    // Хранилище логов теперь здесь (раньше было в LogService) - под своим локом,
    // т.к. Add*-методы могут вызываться из фонового потока.
    private readonly object _dataLock = new();
    private readonly List<Log> _logs = [];

    private Log GetLogAt(int index)
    {
        lock (_dataLock) return _logs[index];
    }

    private readonly List<int> _knownIndices = [];
    private readonly List<int> _investigationIndices = [];
    private readonly List<int> _reviewIndices = [];
    private readonly List<int> _unknownIndices = [];

    private List<int> _activeIndices = [];
    private bool _showKnown = true, _showInvestigation, _showReview, _showUnknown;

    private int _scrollOffset;
    private int? _selectedGlobalIndex;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool AutoScrollEnabled { get; set; } = true;

    public event Action<int>? ScrollRangeChanged; // передаёт новое значение Maximum для внешнего scrollbar
    public event Action<int>? ScrollOffsetChanged; // программный скролл (авто/ректр.) - синхронизировать scrollbar
    public event Action<Log?>? SelectedLogChanged;

    public int VisibleRowCount => Math.Max(1, ClientSize.Height / RowHeight);

    public Log? SelectedLog => _selectedGlobalIndex != null ? GetLogAt(_selectedGlobalIndex.Value) : null;

    public LogListView()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
    }

    // ===================== Добавление логов =====================

    public void AddDefined(ParameterDefinition parameter, TimeSpan time)
    {
        var log = new Log(parameter, time)
        {
            IsUndefined = false,
            IsInvestigation = false,
            IsNewEnumState = false,
            Name = parameter.GetName(),
            State = parameter.GetState(),
            ParameterId = parameter.Id
        };
        AddInternal(log, _knownIndices, () => _showKnown);
    }

    public void AddInvestigation(ParameterDefinition parameter, TimeSpan time)
    {
        var log = new Log(parameter, time)
        {
            IsUndefined = false,
            IsInvestigation = true,
            IsNewEnumState = false,
            Name = parameter.GetName(),
            State = parameter.GetState(),
            ParameterId = parameter.Id
        };
        AddInternal(log, _investigationIndices, () => _showInvestigation);
    }

    public void AddUndefinedEnumState(ParameterDefinition parameter, TimeSpan time)
    {
        var log = new Log(parameter, time)
        {
            IsUndefined = false,
            IsInvestigation = false,
            IsNewEnumState = true,
            Name = parameter.GetName(),
            State = parameter.GetState(),
            ParameterId = parameter.Id
        };
        AddInternal(log, _reviewIndices, () => _showReview);
    }

    public void AddUndefined(DataPointer dataPointer, byte state, TimeSpan time)
    {
        var log = new Log(dataPointer, time)
        {
            IsUndefined = true,
            IsInvestigation = false,
            IsNewEnumState = false,
            State = state.ToString()
        };
        AddInternal(log, _unknownIndices, () => _showUnknown);
    }

    // Добавление в _logs - под локом (может звать фоновый поток).
    // Работа с UI-структурами (индексы категорий, _activeIndices, Invalidate) -
    // только на UI-потоке, поэтому переносится через Invoke при необходимости.
    private void AddInternal(Log log, List<int> categoryIndices, Func<bool> isFilterActive)
    {
        int globalIndex;
        lock (_dataLock)
        {
            _logs.Add(log);
            globalIndex = _logs.Count - 1;
        }

        if (InvokeRequired)
            BeginInvoke(new Action(() => ApplyNewLog(globalIndex, categoryIndices, isFilterActive)));
        else
            ApplyNewLog(globalIndex, categoryIndices, isFilterActive);
    }

    private void ApplyNewLog(int globalIndex, List<int> categoryIndices, Func<bool> isFilterActive)
    {
        categoryIndices.Add(globalIndex);

        // Новые глобальные индексы всегда больше всех предыдущих, поэтому
        // добавление в конец сохраняет сортировку _activeIndices без полного
        // пересчёта/мерджа - мердж нужен только при переключении фильтров.
        if (isFilterActive()) _activeIndices.Add(globalIndex);

        RaiseScrollRangeChanged();

        if (AutoScrollEnabled) ScrollToEnd();
        else ClampScrollOffset();

        Invalidate();
    }

    // ===================== Фильтры =====================

    // Меняет активный набор фильтров. Перед пересборкой запоминает время лога
    // в ЦЕНТРЕ видимой области, после пересборки находит ближайшую по времени
    // позицию в новом наборе и центрирует на ней.
    public void SetFilters(bool known, bool investigation, bool review, bool unknown)
    {
        var centerTime = GetCenterVisibleTime();

        _showKnown = known;
        _showInvestigation = investigation;
        _showReview = review;
        _showUnknown = unknown;

        _activeIndices = MergeSelected();
        RaiseScrollRangeChanged();

        if (centerTime != null && _activeIndices.Count > 0)
        {
            int pos = FindNearestPositionByTime(_activeIndices, centerTime.Value);
            CenterOnPosition(pos);
        }
        else
        {
            _scrollOffset = 0;
        }

        ClampScrollOffset();
        Invalidate();
    }

    public void SetScrollOffset(int offset)
    {
        _scrollOffset = offset;
        ClampScrollOffset();
        Invalidate();
    }

    // k-way merge - каждый из 4 источников уже отсортирован по возрастанию
    // (индексы добавляются строго в порядке появления).
    private List<int> MergeSelected()
    {
        var sources = new List<List<int>>();
        if (_showKnown) sources.Add(_knownIndices);
        if (_showInvestigation) sources.Add(_investigationIndices);
        if (_showReview) sources.Add(_reviewIndices);
        if (_showUnknown) sources.Add(_unknownIndices);

        if (sources.Count == 0) return [];
        if (sources.Count == 1) return [.. sources[0]];

        var pointers = new int[sources.Count];
        var result = new List<int>(sources.Sum(s => s.Count));

        while (true)
        {
            int bestSource = -1;
            int bestValue = int.MaxValue;
            for (int s = 0; s < sources.Count; s++)
            {
                if (pointers[s] < sources[s].Count && sources[s][pointers[s]] < bestValue)
                {
                    bestValue = sources[s][pointers[s]];
                    bestSource = s;
                }
            }
            if (bestSource == -1) break;
            result.Add(bestValue);
            pointers[bestSource]++;
        }
        return result;
    }

    private TimeSpan? GetCenterVisibleTime()
    {
        if (_activeIndices.Count == 0) return null;
        int centerPos = Math.Min(_scrollOffset + VisibleRowCount / 2, _activeIndices.Count - 1);
        return GetLogAt(_activeIndices[centerPos]).Time;
    }

    // Бинарный поиск: _activeIndices хронологически отсортирован, поэтому
    // Time по позиции монотонно неубывает.
    private int FindNearestPositionByTime(List<int> indices, TimeSpan target)
    {
        int lo = 0, hi = indices.Count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (GetLogAt(indices[mid]).Time < target) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    private void CenterOnPosition(int pos) => _scrollOffset = Math.Max(0, pos - VisibleRowCount / 2);

    private void ScrollToEnd()
    {
        _scrollOffset = Math.Max(0, _activeIndices.Count - VisibleRowCount);
        ScrollOffsetChanged?.Invoke(_scrollOffset);
    }

    private void ClampScrollOffset()
    {
        int maxOffset = Math.Max(0, _activeIndices.Count - VisibleRowCount);
        int clamped = Math.Clamp(_scrollOffset, 0, maxOffset);
        if (clamped != _scrollOffset)
        {
            _scrollOffset = clamped;
            ScrollOffsetChanged?.Invoke(_scrollOffset);
        }
    }

    private void RaiseScrollRangeChanged() =>
        ScrollRangeChanged?.Invoke(Math.Max(0, _activeIndices.Count - VisibleRowCount));

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ClampScrollOffset();
        RaiseScrollRangeChanged();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int pos = _scrollOffset + e.Y / RowHeight;
        if (pos < 0 || pos >= _activeIndices.Count) return;

        _selectedGlobalIndex = _activeIndices[pos];
        Invalidate();
        SelectedLogChanged?.Invoke(GetLogAt(_selectedGlobalIndex.Value));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _scrollOffset += e.Delta > 0 ? -3 : 3;
        ClampScrollOffset();
        Invalidate();
    }

    // Без анимации прокрутки - рисуем ровно то, что попадает в видимую область,
    // по фиксированной высоте строки, никаких промежуточных состояний между кадрами.
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;

        using var font = new Font(FontFamily.GenericSansSerif, 8);
        using var textBrush = new SolidBrush(Color.Black);
        using var selectedBrush = new SolidBrush(Color.FromArgb(255, 180, 210, 255));
        using var gridPen = new Pen(Color.Gainsboro);

        int visibleRows = VisibleRowCount;

        for (int row = 0; row < visibleRows; row++)
        {
            int pos = _scrollOffset + row;
            if (pos >= _activeIndices.Count) break;

            int globalIndex = _activeIndices[pos];
            var log = GetLogAt(globalIndex);
            var rowRect = new Rectangle(0, row * RowHeight, ClientSize.Width, RowHeight);

            if (globalIndex == _selectedGlobalIndex)
                g.FillRectangle(selectedBrush, rowRect);

            g.DrawString(log.Time.ToString(@"hh\:mm\:ss\.fff"), font, textBrush,
                new Rectangle(2, rowRect.Top, TimeColumnWidth - 4, RowHeight));

            g.DrawString(log.ToString(), font, textBrush,
                new Rectangle(TimeColumnWidth + 4, rowRect.Top, ClientSize.Width - TimeColumnWidth - 6, RowHeight));

            g.DrawLine(gridPen, 0, rowRect.Bottom - 1, ClientSize.Width, rowRect.Bottom - 1);
        }

        g.DrawLine(gridPen, TimeColumnWidth, 0, TimeColumnWidth, ClientSize.Height);
    }
}
