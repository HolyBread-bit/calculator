using System;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new CalculatorWindow());
    }
}

internal sealed class CalculatorWindow : Form
{
    private static readonly Color Ink = Color.FromArgb(245, 242, 255);
    private static readonly Color Panel = Color.FromArgb(36, 39, 61);
    private static readonly Color Accent = Color.FromArgb(194, 175, 255);
    private readonly TextBox expression = new TextBox();
    private readonly Label result = new Label();
    private readonly Button basic;
    private readonly Button advanced;
    private readonly TableLayoutPanel layout = new TableLayoutPanel();
    private readonly TableLayoutPanel science;
    private bool degrees = true;
    private string answer;

    public CalculatorWindow()
    {
        Text = "Калькулятор";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(420, 464);
        MinimumSize = new Size(355, 490);
        BackColor = Color.FromArgb(20, 22, 38);
        ForeColor = Ink;
        Font = new Font("Segoe UI", 11);
        KeyPreview = true;
        KeyDown += HandleKey;

        layout.Dock = DockStyle.Fill;
        layout.Padding = new Padding(18);
        layout.ColumnCount = 1;
        layout.RowCount = 6;
        foreach (int height in new[] { 44, 44, 92, 0, 0, 8 })
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        layout.RowStyles[4] = new RowStyle(SizeType.Percent, 100);
        Controls.Add(layout);

        var heading = new Label
        {
            Text = "Калькулятор", Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 19, FontStyle.Bold)
        };
        layout.Controls.Add(heading, 0, 0);

        var modes = Grid(2, 1);
        basic = MakeButton("Обычный", () => SetMode(false));
        advanced = MakeButton("Инженерный", () => SetMode(true));
        modes.Controls.Add(basic);
        modes.Controls.Add(advanced);
        layout.Controls.Add(modes, 0, 1);

        var screen = new Panel
        {
            Dock = DockStyle.Fill, Margin = new Padding(4, 6, 4, 8), Padding = new Padding(10),
            BackColor = Color.FromArgb(13, 15, 29)
        };
        expression.Dock = DockStyle.Top;
        expression.BackColor = screen.BackColor;
        expression.ForeColor = Color.FromArgb(201, 202, 223);
        expression.BorderStyle = BorderStyle.None;
        expression.TextAlign = HorizontalAlignment.Right;
        expression.AccessibleName = "Выражение";
        expression.MaxLength = 1000;
        expression.TextChanged += (sender, args) =>
        {
            answer = null;
            result.Text = expression.TextLength == 0 ? "0" : "…";
        };
        result.Dock = DockStyle.Fill;
        result.TextAlign = ContentAlignment.MiddleRight;
        result.Font = new Font("Segoe UI", 19, FontStyle.Bold);
        result.AutoEllipsis = true;
        result.Text = "0";
        screen.Controls.Add(result);
        screen.Controls.Add(expression);
        layout.Controls.Add(screen, 0, 2);

        science = Grid(4, 3);
        Button angle = MakeButton("DEG", null);
        angle.AccessibleName = "Углы в градусах";
        angle.Click += (sender, args) =>
        {
            degrees = !degrees;
            angle.Text = degrees ? "DEG" : "RAD";
            angle.AccessibleName = degrees ? "Углы в градусах" : "Углы в радианах";
            if (answer != null) Evaluate();
        };
        science.Controls.Add(angle);
        foreach (string token in new[] { "sin(", "cos(", "tan(", "sqrt(", "^", "log(", "ln(", "(", ")", "π", "e" })
        {
            string label = token == "sqrt(" ? "√" : token == "^" ? "xʸ" : token.Length > 1 ? token.TrimEnd('(') : token;
            science.Controls.Add(MakeButton(label, () => Insert(token)));
        }
        layout.Controls.Add(science, 0, 3);

        var keypad = Grid(4, 5);
        var clear = MakeButton("AC", () => expression.Clear());
        clear.AccessibleName = "Очистить";
        var erase = MakeButton("⌫", Erase);
        erase.AccessibleName = "Удалить символ";
        keypad.Controls.Add(clear);
        keypad.Controls.Add(erase);
        foreach (string key in new[] { "%", "÷", "7", "8", "9", "×", "4", "5", "6", "−", "1", "2", "3", "+", "0", "." })
        {
            Button button = MakeButton(key, () => Insert(key));
            if ("%÷×−+".Contains(key)) button.BackColor = Color.FromArgb(56, 45, 82);
            keypad.Controls.Add(button);
        }
        var negate = MakeButton("±", Negate);
        negate.AccessibleName = "Сменить знак";
        keypad.Controls.Add(negate);
        var equals = MakeButton("=", Evaluate);
        equals.AccessibleName = "Вычислить";
        PaintSelected(equals, true);
        keypad.Controls.Add(equals);
        layout.Controls.Add(keypad, 0, 4);

        SetMode(false);
        Shown += (sender, args) => expression.Focus();
    }

    private static TableLayoutPanel Grid(int columns, int rows)
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = columns, RowCount = rows, Margin = Padding.Empty
        };
        for (int i = 0; i < columns; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        for (int i = 0; i < rows; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
        return grid;
    }

    private Button MakeButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
            BackColor = Panel, ForeColor = Ink, Margin = new Padding(4), UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        if (action != null) button.Click += (sender, args) => { action(); expression.Focus(); };
        return button;
    }

    private static void PaintSelected(Button button, bool selected)
    {
        button.BackColor = selected ? Accent : Panel;
        button.ForeColor = selected ? Color.FromArgb(30, 23, 54) : Ink;
    }

    private void SetMode(bool engineering)
    {
        int extraHeight = (int)Math.Round(124 * (DeviceDpi / 96.0));
        int currentHeight = (int)layout.RowStyles[3].Height;
        int targetHeight = engineering ? extraHeight : 0;
        layout.RowStyles[3].Height = targetHeight;
        science.Visible = engineering;
        ClientSize = new Size(ClientSize.Width, ClientSize.Height + targetHeight - currentHeight);
        PaintSelected(basic, !engineering);
        PaintSelected(advanced, engineering);
        basic.AccessibleDescription = engineering ? "" : "Текущий режим";
        advanced.AccessibleDescription = engineering ? "Текущий режим" : "";
    }

    private void Insert(string token)
    {
        if (answer != null)
        {
            expression.Text = "+−×÷^%".Contains(token) ? answer : "";
            expression.SelectionStart = expression.TextLength;
        }
        expression.SelectedText = token;
    }

    private void Erase()
    {
        if (expression.SelectionLength == 0 && expression.SelectionStart > 0)
        {
            expression.SelectionStart--;
            expression.SelectionLength = 1;
        }
        expression.SelectedText = "";
    }

    private void Negate()
    {
        string value = answer ?? expression.Text.Trim();
        expression.Text = value.Length == 0 ? "-" : "-(" + value + ")";
        expression.SelectionStart = expression.TextLength;
    }

    private void HandleKey(object sender, KeyEventArgs args)
    {
        if (args.KeyCode == Keys.Escape) expression.Clear();
        else if (args.KeyCode == Keys.Enter && expression.Focused) Evaluate();
        else return;
        args.SuppressKeyPress = true;
    }

    private void Evaluate()
    {
        if (string.IsNullOrWhiteSpace(expression.Text)) return;
        try
        {
            double value = Expression.Calculate(expression.Text, degrees);
            // Keep enough digits to round-trip the value when continuing a calculation.
            answer = value.ToString("G17", CultureInfo.InvariantCulture);
            result.Text = value.ToString("G14", CultureInfo.InvariantCulture);
        }
        catch (FormatException error)
        {
            answer = null;
            result.Text = error.Message;
        }
    }
}

internal sealed class Expression
{
    private static readonly Regex TokenPattern = new Regex(
        @"(?:\d+(?:\.\d*)?|\.\d+)(?:e[+-]?\d+)?|sqrt|sin|cos|tan|log|ln|[eπ()+*/^%-]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly MatchCollection tokens;
    private readonly bool degrees;
    private int index;

    private Expression(string input, bool degrees)
    {
        this.degrees = degrees;
        string source = Regex.Replace(input, @"\s", "").Replace(',', '.')
            .Replace('×', '*').Replace('÷', '/').Replace('−', '-');
        tokens = TokenPattern.Matches(source);
        int length = 0;
        foreach (Match token in tokens) length += token.Length;
        if (length != source.Length || tokens.Count > 300)
            throw new FormatException("Проверьте выражение");
    }

    public static double Calculate(string input, bool degrees)
    {
        var parser = new Expression(input, degrees);
        double value = parser.Sum();
        if (parser.index != parser.tokens.Count) throw new FormatException("Проверьте выражение");
        if (double.IsInfinity(value) || double.IsNaN(value)) throw new FormatException("Результат не определён");
        return value;
    }

    private string Current { get { return index < tokens.Count ? tokens[index].Value.ToLowerInvariant() : ""; } }

    private bool Take(string token)
    {
        if (Current != token) return false;
        index++;
        return true;
    }

    private double Sum()
    {
        double value = Product();
        while (true)
        {
            if (Take("+")) value += Product();
            else if (Take("-")) value -= Product();
            else return value;
        }
    }

    private double Product()
    {
        double value = Power();
        while (true)
        {
            if (Take("*")) value *= Power();
            else if (Take("/"))
            {
                double divisor = Power();
                if (divisor == 0) throw new FormatException("Деление на ноль");
                value /= divisor;
            }
            else return value;
        }
    }

    private double Power()
    {
        if (Take("+")) return Power();
        if (Take("-")) return -Power();
        double value = Atom();
        while (Take("%")) value /= 100;
        return Take("^") ? Math.Pow(value, Power()) : value;
    }

    private double Parentheses()
    {
        if (!Take("(")) throw new FormatException("Нужна открывающая скобка");
        double value = Sum();
        if (!Take(")")) throw new FormatException("Закройте скобку");
        return value;
    }

    private double Atom()
    {
        if (Current == "(") return Parentheses();
        string token = Current;
        if (token.Length == 0) throw new FormatException("Проверьте выражение");
        index++;
        switch (token)
        {
            case "π": return Math.PI;
            case "e": return Math.E;
            case "sqrt": return Math.Sqrt(Parentheses());
            case "log": return Math.Log10(Parentheses());
            case "ln": return Math.Log(Parentheses());
            case "sin": return Math.Sin(Angle(Parentheses()));
            case "cos": return Math.Cos(Angle(Parentheses()));
            case "tan":
                double angle = Angle(Parentheses());
                if (Math.Abs(Math.Cos(angle)) < 1e-14) throw new FormatException("Тангенс не определён");
                return Math.Tan(angle);
            default:
                double value;
                if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    return value;
                throw new FormatException("Проверьте выражение");
        }
    }

    private double Angle(double value)
    {
        return degrees ? value * (Math.PI / 180) : value;
    }
}
