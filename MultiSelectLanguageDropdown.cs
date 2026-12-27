namespace SubMe;

internal sealed class MultiSelectLanguageDropdown : UserControl
{
    private readonly TextBox _displayBox;
    private readonly Button _dropButton;
    private readonly CheckedListBox _checkedList;
    private readonly ToolStripDropDown _dropDown;
    private readonly List<LanguageOption> _items = [];
    private bool _suppressItemCheck;

    public MultiSelectLanguageDropdown()
    {
        Height = 23;

        _displayBox = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = SystemColors.Window,
            Cursor = Cursors.Hand
        };
        _displayBox.Click += (_, _) => ToggleDropDown();

        _dropButton = new Button
        {
            Dock = DockStyle.Right,
            Width = 24,
            Text = "▾",
            TabStop = false,
            Padding = Padding.Empty
        };
        _dropButton.Click += (_, _) => ToggleDropDown();

        Controls.Add(_displayBox);
        Controls.Add(_dropButton);

        _checkedList = new CheckedListBox
        {
            CheckOnClick = true,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false,
            Size = new Size(340, 220)
        };
        _checkedList.ItemCheck += CheckedList_ItemCheck;

        var host = new ToolStripControlHost(_checkedList)
        {
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            AutoSize = false,
            Size = _checkedList.Size
        };

        _dropDown = new ToolStripDropDown
        {
            Padding = Padding.Empty,
            AutoClose = true
        };
        _dropDown.Items.Add(host);
    }

    public int ItemCount => _items.Count;

    public void SetPlaceholder(string text)
    {
        _displayBox.PlaceholderText = text;
    }

    public void Populate(
        IReadOnlyList<LanguageOption> availableLanguages,
        IReadOnlyList<string> osPreferredOrder,
        IReadOnlyList<string> selectedCodes)
    {
        var priorityMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < osPreferredOrder.Count; i++)
        {
            priorityMap.TryAdd(osPreferredOrder[i], i);
        }

        var selectedSet = new HashSet<string>(selectedCodes, StringComparer.OrdinalIgnoreCase);

        var sorted = availableLanguages
            .OrderBy(lang => GetPriority(lang.Code, priorityMap))
            .ThenBy(lang => lang.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(lang => lang.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _suppressItemCheck = true;
        try
        {
            _items.Clear();
            _checkedList.Items.Clear();

            for (int i = 0; i < sorted.Count; i++)
            {
                var lang = sorted[i];
                _items.Add(lang);
                var label = priorityMap.ContainsKey(lang.Code) || priorityMap.ContainsKey(BaseCode(lang.Code))
                    ? $"★ {lang.Name} ({lang.Code})"
                    : $"{lang.Name} ({lang.Code})";
                _checkedList.Items.Add(label, selectedSet.Contains(lang.Code));
            }
        }
        finally
        {
            _suppressItemCheck = false;
        }

        UpdateDisplayText();
    }

    public void SetSelectedCodesRaw(string rawCodes)
    {
        var parsed = rawCodes
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(static s => s.ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (_items.Count == 0)
        {
            _displayBox.Text = string.Join(", ", parsed);
            return;
        }

        var set = new HashSet<string>(parsed, StringComparer.OrdinalIgnoreCase);
        _suppressItemCheck = true;
        try
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _checkedList.SetItemChecked(i, set.Contains(_items[i].Code));
            }
        }
        finally
        {
            _suppressItemCheck = false;
        }

        UpdateDisplayText();
    }

    public string GetSelectedCodesCsv()
    {
        if (_items.Count == 0)
        {
            return _displayBox.Text.Trim();
        }

        var selected = new List<string>();
        for (int i = 0; i < _items.Count; i++)
        {
            if (_checkedList.GetItemChecked(i))
            {
                selected.Add(_items[i].Code);
            }
        }

        return string.Join(",", selected);
    }

    private void ToggleDropDown()
    {
        if (_items.Count == 0)
        {
            return;
        }

        if (_dropDown.Visible)
        {
            _dropDown.Close();
            return;
        }

        var width = Math.Max(Width, 260);
        _checkedList.Size = new Size(width, 220);
        if (_dropDown.Items[0] is ToolStripControlHost host)
        {
            host.Size = _checkedList.Size;
        }

        _dropDown.Show(this, new Point(0, Height));
    }

    private void CheckedList_ItemCheck(object? sender, ItemCheckEventArgs e)
    {
        if (_suppressItemCheck)
        {
            return;
        }

        // Update summary after CheckedListBox finishes applying the check change.
        BeginInvoke(UpdateDisplayText);
    }

    private void UpdateDisplayText()
    {
        if (_items.Count == 0)
        {
            return;
        }

        var selected = new List<string>();
        for (int i = 0; i < _items.Count; i++)
        {
            if (_checkedList.GetItemChecked(i))
            {
                selected.Add(_items[i].Code);
            }
        }

        _displayBox.Text = string.Join(", ", selected);
    }

    private static int GetPriority(string code, Dictionary<string, int> priorityMap)
    {
        if (priorityMap.TryGetValue(code, out var exact))
        {
            return exact * 2;
        }

        if (priorityMap.TryGetValue(BaseCode(code), out var basePrio))
        {
            return basePrio * 2 + 1;
        }

        return int.MaxValue;
    }

    private static string BaseCode(string code)
    {
        var dash = code.IndexOf('-');
        return dash > 0 ? code[..dash] : code;
    }
}
