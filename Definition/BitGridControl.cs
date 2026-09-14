using CanAnalizer.Entities;
using CanAnalizer.Extentions;

using System.ComponentModel;

namespace CanAnalizer.UI;

public class BitGridControl : Control
{
    private const int Columns = 8;
    private const int Rows = 8;
    private const int CellSize = 28;
    private const int HeaderHeight = 18;
    private const int HexRowHeight = 20;

    private byte[] _data = new byte[8];
    private readonly HashSet<int> _usedBits = [];
    private Dictionary<int, int> _noticedBits = [];
    private List<CanPayload> UniqPayloads = [];
    private bool _isDragging;
    private int? _dragAnchorGlobal;

    public BitSelectMode Mode { get; private set; } = BitSelectMode.SingleBit;

    public int? SelectedFrom { get; private set; }
    
    public int? SelectedTo { get; private set; }
    
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsUsedShowing { get; set; }

    public event EventHandler? SelectionChanged;

    public BitGridControl()
    {
        DoubleBuffered = true;
        Size = new Size(Columns * CellSize, HeaderHeight + Rows * CellSize + HexRowHeight);
        BackColor = Color.White;
    }

    public void SetUsedBits(IEnumerable<int> globalBitIndices)
    {
        _usedBits.Clear();
        foreach (var b in globalBitIndices) _usedBits.Add(b);
        Invalidate();
    }

    public void SetNoticedBits(List<CanPayload> payloads)
    {
        UniqPayloads = payloads;
        _noticedBits = UniqPayloads.Select(x => x.Data).CountNoticedBits();
        Invalidate();
    }

    public byte[] GetData()
    {
        return _data;
    }

    public void SetData(byte[] data)
    {
        _data = new byte[8];
        Array.Copy(data, _data, Math.Min(data.Length, 8));
        Invalidate();
    }

    public void SetMode(BitSelectMode mode)
    {
        Mode = mode;
        ClearSelection();
    }

    public void ClearSelection()
    {
        SelectedFrom = null;
        SelectedTo = null;
        Invalidate();
    }

    private static int GlobalIndex(int col, int row) => col * Rows + row;

    private (int col, int row)? HitTest(Point p)
    {
        int gridY = p.Y - HeaderHeight;
        if (p.X < 0 || gridY < 0) return null;

        int col = p.X / CellSize;
        int row = gridY / CellSize;
        if (col < 0 || col >= Columns || row < 0 || row >= Rows) return null;

        return (col, row);
    }

    private int GetBit(int col, int row)
    {
        return (_data[col] >> (7 - row)) & 1;
    }

    public void SetSelection(int from, int to)
    {
        if (SelectedFrom == from && SelectedTo == to)
            return;
        SelectedFrom = from;
        SelectedTo = to;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        var hit = HitTest(e.Location);
        if (hit == null) return;

        int global = GlobalIndex(hit.Value.col, hit.Value.row);

        if (Mode == BitSelectMode.SingleBit)
        {
            SelectedFrom = SelectedTo = global;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
        else
        {
            _isDragging = true;
            _dragAnchorGlobal = global;
            SelectedFrom = SelectedTo = global;
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_isDragging || _dragAnchorGlobal == null) return;

        var hit = HitTest(e.Location);
        if (hit == null) return;

        int current = GlobalIndex(hit.Value.col, hit.Value.row);
        SelectedFrom = Math.Min(_dragAnchorGlobal.Value, current);
        SelectedTo = Math.Max(_dragAnchorGlobal.Value, current);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_isDragging) return;

        _isDragging = false;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var max = _noticedBits.Count > 0 ? _noticedBits.Max(x => x.Value) : 1;

        using var gridPen = new Pen(Color.Gray);
        using var selectedBrush = new SolidBrush(Color.FromArgb(255, 100, 180, 255));
        using var usedBrush = new SolidBrush(Color.FromArgb(255, 255, 190, 120));
        using var bitOneBrush = new SolidBrush(Color.FromArgb(255, 235, 235, 235));
        using var bitZeroBrush = new SolidBrush(Color.White);
        using var textBrush = new SolidBrush(Color.Black);
        using var font = new Font(FontFamily.GenericSansSerif, 8);

        for (int col = 0; col < Columns; col++)
        {
            // Заголовок столбца D1..D8
            var headerRect = new Rectangle(col * CellSize, 0, CellSize, HeaderHeight);
            g.DrawString($"D{col + 1}", font, textBrush, headerRect, new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            });

            for (int row = 0; row < Rows; row++)
            {
                var cellRect = new Rectangle(col * CellSize, HeaderHeight + row * CellSize, CellSize, CellSize);
                int global = GlobalIndex(col, row);
                bool isSelected = SelectedFrom != null && global >= SelectedFrom && global <= SelectedTo;
                bool isUsed = _usedBits.Contains(global);
                bool isNoticed = _noticedBits.ContainsKey(global);
                int bitVal = GetBit(col, row);

                SolidBrush fillBrush;
                if (isSelected)
                {
                    fillBrush = selectedBrush;
                }
                else if (isUsed && IsUsedShowing)
                {
                    fillBrush = usedBrush;
                }
                else if (isNoticed)
                {
                    int value = _noticedBits[global];

                    if (max == 1)
                    {
                        fillBrush = new SolidBrush(Color.FromArgb(0, 120, 215));
                    }
                    else
                    {
                        float t = Math.Clamp((float)(value - 1) / (max - 1), 0f, 1f);

                        Color blue = Color.FromArgb(0, 120, 215);
                        Color red = Color.Red;

                        byte r = (byte)(blue.R + t * (red.R - blue.R));
                        byte gr = (byte)(blue.G + t * (red.G - blue.G));
                        byte b = (byte)(blue.B + t * (red.B - blue.B));

                        fillBrush = new SolidBrush(Color.FromArgb(r, gr, b));
                    }
                }
                else
                {
                    // Обычная логика для не отмеченных битов
                    fillBrush = (bitVal == 1 ? bitOneBrush : bitZeroBrush);
                }

                g.FillRectangle(fillBrush, cellRect);
                g.DrawRectangle(gridPen, cellRect);

                g.DrawString(bitVal.ToString(), font, textBrush, cellRect, new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                });
            }

            var hexRect = new Rectangle(col * CellSize, HeaderHeight + Rows * CellSize, CellSize, HexRowHeight);
            g.DrawString(_data[col].ToString("X2"), font, textBrush, hexRect, new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            });
        }
    }
}