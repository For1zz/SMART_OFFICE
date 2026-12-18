using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>Рисование схем: функциональная карта, архитектура, диаграмма классов.</summary>
public static class Diagrams
{
    static readonly Font Title = new("Segoe UI Semibold", 15F);
    static readonly Font Body = new("Consolas", 12.5F);
    static readonly Font Small = new("Segoe UI", 12F);
    static readonly Pen Line = new(Color.FromArgb(55, 65, 81), 2.2f);

    public static (byte[] png, int w, int h) ToPng(Bitmap b)
    {
        using var ms = new MemoryStream();
        b.Save(ms, ImageFormat.Png);
        return (ms.ToArray(), b.Width, b.Height);
    }

    static Graphics G(Bitmap b)
    {
        var g = Graphics.FromImage(b);
        g.Clear(Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        return g;
    }

    // ---------- Функциональная карта ----------
    public static (byte[], int, int) FunctionalMap()
    {
        var bmp = new Bitmap(1700, 820);
        using var g = G(bmp);
        var center = new Rectangle(600, 20, 500, 90);
        FillBox(g, center, Color.FromArgb(17, 24, 39), "SMART OFFICE", Color.White, new Font("Segoe UI Semibold", 22F));
        string[] mods = { "Главная панель", "CRM — клиенты", "Склад и товары", "Финансы и бухгалтерия", "Управление персоналом",
                          "Проекты и задачи", "Электронный документооборот", "Аналитика и отчёты", "Пользователи и безопасность", "Настройки системы" };
        string[] sub = { "сводка показателей", "клиенты, история", "ОСНОВНОЙ МОДУЛЬ (реализован)", "доходы, расходы, баланс", "сотрудники, должности",
                         "задачи, сроки", "документы, согласование", "отчёты, графики", "роли, доступ", "параметры системы" };
        for (int i = 0; i < 10; i++)
        {
            int col = i % 5, row = i / 5;
            var r = new Rectangle(20 + col * 335, 220 + row * 270, 310, 190);
            bool main = i == 2;
            using (var path = Round(r, 14))
            {
                g.FillPath(new SolidBrush(main ? Color.FromArgb(37, 99, 235) : Color.FromArgb(243, 244, 246)), path);
                g.DrawPath(new Pen(main ? Color.FromArgb(30, 64, 175) : Color.FromArgb(156, 163, 175), 2.5f), path);
            }
            var fg = main ? Color.White : Color.FromArgb(31, 41, 55);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(mods[i], new Font("Segoe UI Semibold", 15F), new SolidBrush(fg), new Rectangle(r.X, r.Y + 20, r.Width, 80), sf);
            g.DrawString(sub[i], Small, new SolidBrush(main ? Color.White : Color.FromArgb(107, 114, 128)), new Rectangle(r.X + 10, r.Y + 100, r.Width - 20, 70), sf);
            g.DrawLine(new Pen(Color.FromArgb(156, 163, 175), 1.8f), center.X + center.Width / 2, center.Bottom, r.X + r.Width / 2, r.Y);
        }
        return ToPng(bmp);
    }

    // ---------- Архитектура ----------
    public static (byte[], int, int) Architecture()
    {
        var bmp = new Bitmap(1700, 980);
        using var g = G(bmp);
        var layers = new (string name, string text, Color c)[]
        {
            ("UI (пользовательский интерфейс)", "Form1, ProductDialog, AmountDialog, Theme", Color.FromArgb(219, 234, 254)),
            ("Services (бизнес-логика)", "InventoryService — 10 методов бизнес-операций, отчёт, экспорт", Color.FromArgb(220, 252, 231)),
            ("Interfaces (контракты)", "IEntity, IRepository<T>, IReportable, IDiscountable, IActivityLog", Color.FromArgb(254, 243, 199)),
            ("Data (данные)", "InMemoryRepository<T>, ActivityLog, SeedData", Color.FromArgb(243, 232, 255)),
        };
        var rects = new List<Rectangle>();
        for (int i = 0; i < layers.Length; i++)
        {
            var r = new Rectangle(240, 30 + i * 220, 900, 150);
            rects.Add(r);
            FillBox(g, r, layers[i].c, layers[i].name, Color.FromArgb(31, 41, 55), Title, layers[i].text);
        }
        // Models (справа)
        var models = new Rectangle(1300, 30, 360, 670);
        FillBox(g, models, Color.FromArgb(254, 226, 226), "Models (модели)", Color.FromArgb(31, 41, 55), Title,
            "Entity\nCategory\nSupplier\nStockMovement\nProduct (абстрактный)\n  GeneralProduct\n  PerishableProduct\n  ElectronicsProduct\nValidationException\nInsufficientStockException");
        // Tests (слева)
        var tests = new Rectangle(20, 250, 190, 150);
        FillBox(g, tests, Color.FromArgb(229, 231, 235), "Tests", Color.FromArgb(31, 41, 55), Title, "SMART_OFFICE.Tests\n24 сценария");

        // Стрелки: UI -> Services -> Interfaces ; Data -> Interfaces (реализует)
        Arrow(g, new Point(690, rects[0].Bottom), new Point(690, rects[1].Y), "вызывает");
        Arrow(g, new Point(690, rects[1].Bottom), new Point(690, rects[2].Y), "использует");
        Arrow(g, new Point(690, rects[3].Y), new Point(690, rects[2].Bottom), "реализует", dashed: true, hollow: true);
        Arrow(g, new Point(rects[1].X, 325), new Point(tests.Right, 325), "", dashed: true);
        // Все слои используют модели
        for (int i = 0; i < 4; i++)
            Arrow(g, new Point(rects[i].Right, rects[i].Y + 75), new Point(models.X, rects[i].Y + 75), i == 0 ? "использует" : "", dashed: true);
        g.DrawString("Стрелка = зависимость (сплошная — использование,\nпунктир — реализация / вспомогательная связь)", Small,
            Brushes.DimGray, 240, 900);
        return ToPng(bmp);
    }

    // ---------- Диаграмма классов ----------
    public static (byte[], int, int) ClassDiagram()
    {
        var bmp = new Bitmap(1800, 1180);
        using var g = G(bmp);

        var iEntity = Box(g, 740, 20, 320, "«interface»\nIEntity", new[] { "+ Id : int" }, Color.FromArgb(254, 243, 199));
        var entity = Box(g, 740, 200, 320, "«abstract»\nEntity", new[] { "+ Id : int" }, Color.FromArgb(226, 232, 240));
        var category = Box(g, 40, 330, 330, "Category", new[] { "+ Name : string" }, Color.FromArgb(219, 234, 254));
        var supplier = Box(g, 40, 480, 330, "Supplier", new[] { "+ Name : string", "+ Phone : string" }, Color.FromArgb(219, 234, 254));
        var move = Box(g, 1430, 340, 340, "StockMovement", new[] { "+ ProductId : int", "+ Type : MovementType", "+ Quantity : int", "+ Date : DateTime", "+ Comment : string" }, Color.FromArgb(219, 234, 254));
        var product = Box(g, 640, 400, 520, "«abstract»\nProduct", new[]
        {
            "+ Name : string", "+ Sku : string", "+ Price : decimal", "+ MinStock : int", "+ Quantity : int {private set}",
            "+ CategoryId, SupplierId : int", "+ Receive(amount)", "+ Ship(amount)", "+ ApplyDiscount(percent)",
            "+ GetReportLine() : string", "+ {abstract} TypeName : string", "+ {abstract} StoragePerDay : decimal", "+ {abstract} Details : string"
        }, Color.FromArgb(220, 252, 231));
        var iRep = Box(g, 1330, 20, 440, "«interface»\nIReportable", new[] { "+ GetReportLine() : string" }, Color.FromArgb(254, 243, 199));
        var iDisc = Box(g, 1330, 170, 440, "«interface»\nIDiscountable", new[] { "+ ApplyDiscount(percent)" }, Color.FromArgb(254, 243, 199));
        var general = Box(g, 180, 900, 420, "GeneralProduct", new[] { "TypeName = \"Обычный\"", "StoragePerDay = 0.5" }, Color.FromArgb(209, 250, 229));
        var perish = Box(g, 690, 900, 440, "PerishableProduct", new[] { "+ ExpiryDate : DateTime", "+ DaysLeft : int", "+ IsExpired : bool", "StoragePerDay = 2" }, Color.FromArgb(209, 250, 229));
        var electro = Box(g, 1230, 900, 440, "ElectronicsProduct", new[] { "+ WarrantyMonths : int", "StoragePerDay = 1.5" }, Color.FromArgb(209, 250, 229));

        Inherit(g, entity, iEntity, dashed: true);          // Entity реализует IEntity
        Inherit(g, category, entity);
        Inherit(g, supplier, entity, fromSide: true);
        Inherit(g, move, entity);
        Inherit(g, product, entity);
        Inherit(g, product, iRep, dashed: true, toRight: true);
        Inherit(g, product, iDisc, dashed: true, toRight: true, offset: 40);
        Inherit(g, general, product);
        Inherit(g, perish, product);
        Inherit(g, electro, product);
        g.DrawString("Сплошная линия с полым треугольником — наследование, пунктирная — реализация интерфейса.", Small, Brushes.DimGray, 40, 1130);
        return ToPng(bmp);
    }

    // ---------- Вспомогательное ----------
    static Rectangle Box(Graphics g, int x, int y, int w, string title, string[] lines, Color fill)
    {
        int titleLines = title.Split('\n').Length;
        int headH = 14 + titleLines * 26;
        int h = headH + 14 + lines.Length * 26;
        var r = new Rectangle(x, y, w, h);
        g.FillRectangle(new SolidBrush(fill), r);
        g.DrawRectangle(new Pen(Color.FromArgb(55, 65, 81), 2.2f), r);
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(title, Title, Brushes.Black, new RectangleF(x, y + 8, w, headH), sf);
        g.DrawLine(Line, x, y + headH, x + w, y + headH);
        for (int i = 0; i < lines.Length; i++)
            g.DrawString(lines[i], Body, Brushes.Black, x + 12, y + headH + 8 + i * 26);
        return r;
    }

    static void FillBox(Graphics g, Rectangle r, Color fill, string title, Color fg, Font f, string? sub = null)
    {
        using var path = Round(r, 12);
        g.FillPath(new SolidBrush(fill), path);
        g.DrawPath(new Pen(Color.FromArgb(55, 65, 81), 2.2f), path);
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = sub == null ? StringAlignment.Center : StringAlignment.Near };
        g.DrawString(title, f, new SolidBrush(fg), new Rectangle(r.X, r.Y + (sub == null ? 0 : 14), r.Width, sub == null ? r.Height : 34), sf);
        if (sub != null)
            g.DrawString(sub, Small, new SolidBrush(fg), new Rectangle(r.X + 10, r.Y + 54, r.Width - 20, r.Height - 54), new StringFormat { Alignment = StringAlignment.Center });
    }

    static GraphicsPath Round(Rectangle r, int d)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Arrow(Graphics g, Point from, Point to, string label, bool dashed = false, bool hollow = false)
    {
        var pen = new Pen(Color.FromArgb(55, 65, 81), 2.2f);
        if (dashed) pen.DashStyle = DashStyle.Dash;
        g.DrawLine(pen, from, to);
        Head(g, from, to, hollow);
        if (label.Length > 0)
            g.DrawString(label, Small, Brushes.DimGray, (from.X + to.X) / 2 + 8, (from.Y + to.Y) / 2 - 12);
    }

    static void Head(Graphics g, Point from, Point to, bool hollow)
    {
        double ang = Math.Atan2(to.Y - from.Y, to.X - from.X);
        const double len = 20, spread = 0.42;
        var p1 = new PointF((float)(to.X - len * Math.Cos(ang - spread)), (float)(to.Y - len * Math.Sin(ang - spread)));
        var p2 = new PointF((float)(to.X - len * Math.Cos(ang + spread)), (float)(to.Y - len * Math.Sin(ang + spread)));
        var tri = new[] { to, p1, p2 };
        g.FillPolygon(hollow ? Brushes.White : new SolidBrush(Color.FromArgb(55, 65, 81)), tri);
        g.DrawPolygon(new Pen(Color.FromArgb(55, 65, 81), 2.2f), tri);
    }

    // Наследование / реализация: стрелка от child к parent с полым треугольником
    static void Inherit(Graphics g, Rectangle child, Rectangle parent, bool dashed = false, bool fromSide = false, bool toRight = false, int offset = 0)
    {
        Point a, b;
        if (toRight)
        {
            a = new Point(child.Right, child.Y + 40 + offset);
            b = new Point(parent.X, parent.Bottom - 20 - (offset == 0 ? 0 : 0));
        }
        else if (fromSide)
        {
            a = new Point(child.Right, child.Y + 20);
            b = new Point(parent.X, parent.Y + parent.Height / 2 + 30);
        }
        else
        {
            a = new Point(child.X + child.Width / 2, child.Y);
            b = new Point(Math.Clamp(a.X, parent.X + 30, parent.Right - 30), parent.Bottom);
        }
        var pen = new Pen(Color.FromArgb(55, 65, 81), 2.2f);
        if (dashed) pen.DashStyle = DashStyle.Dash;
        g.DrawLine(pen, a, b);
        Head(g, a, b, hollow: true);
    }
}

