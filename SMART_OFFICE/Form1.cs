using SMART_OFFICE.Data;
using SMART_OFFICE.Interfaces;
using SMART_OFFICE.Models;
using SMART_OFFICE.Services;
using SMART_OFFICE.UI;

namespace SMART_OFFICE
{
    public partial class Form1 : Form
    {
        private readonly InventoryService _service;
        private readonly IActivityLog _log = new ActivityLog();

        private readonly DataGridView _grid = new();
        private readonly DataGridView _movGrid = new();
        private readonly ListBox _logBox = new();
        private readonly TextBox _search = new();
        private readonly ComboBox _catFilter = new();
        private readonly Label _lblTotal = new(), _lblItems = new(), _lblLow = new(), _lblExp = new();
        private readonly Label _status = new();

        public Form1()
        {
            InitializeComponent();

            var cats = new InMemoryRepository<Category>();
            var sups = new InMemoryRepository<Supplier>();
            var prods = new InMemoryRepository<Product>();
            var movs = new InMemoryRepository<StockMovement>();
            SeedData.Fill(cats, sups, prods);
            _service = new InventoryService(prods, cats, sups, movs, _log);
            foreach (var p in prods.GetAll())
                movs.Add(new StockMovement(p.Id, p.Name, MovementType.Receipt, Math.Max(p.Quantity, 1), "Начальный остаток"));

            BuildUi();
            _log.EntryAdded += line => _logBox.Items.Insert(0, line);
            _log.Write("Система SMART OFFICE запущена. Модуль «Склад и товары».");
            RefreshAll();
        }

        // ================= UI =================
        private void BuildUi()
        {
            Text = "SMART OFFICE — Склад и товары";
            Font = Theme.Base;
            BackColor = Theme.Background;
            MinimumSize = new Size(1100, 700);
            ClientSize = new Size(1280, 760);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);

            root.Controls.Add(BuildSidebar(), 0, 0);
            root.Controls.Add(BuildContent(), 1, 0);
        }

        private Control BuildSidebar()
        {
            var side = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar, Padding = new Padding(0, 10, 0, 0) };
            var logo = new Label
            {
                Text = "SMART OFFICE",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15F),
                Dock = DockStyle.Top,
                Height = 64,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(10, 10, 10, 0) };
            string[] modules = { "Главная панель", "CRM — клиенты", "Склад и товары", "Финансы", "Персонал", "Проекты и задачи", "Документооборот", "Аналитика", "Пользователи", "Настройки" };
            foreach (var m in modules)
            {
                bool active = m == "Склад и товары";
                var b = new Label
                {
                    Text = "  " + m,
                    Width = 200,
                    Height = 40,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = active ? Theme.Bold : Theme.Base,
                    ForeColor = active ? Color.White : Color.FromArgb(156, 163, 175),
                    BackColor = active ? Theme.Primary : Color.Transparent,
                    Margin = new Padding(0, 0, 0, 4),
                    Cursor = active ? Cursors.Default : Cursors.Hand
                };
                if (!active)
                {
                    b.Click += (_, _) => MessageBox.Show($"Модуль «{m.Trim()}» описан на уровне функциональной карты системы.",
                        "SMART OFFICE", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    b.MouseEnter += (_, _) => b.BackColor = Color.FromArgb(31, 41, 55);
                    b.MouseLeave += (_, _) => b.BackColor = Color.Transparent;
                }
                list.Controls.Add(b);
            }
            side.Controls.Add(list);
            side.Controls.Add(logo);
            return side;
        }

        private Control BuildContent()
        {
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(20, 16, 20, 12) };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));   // заголовок
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));   // карточки
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));   // панель инструментов
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 62));    // таблица
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 38));    // вкладки

            content.Controls.Add(new Label
            {
                Text = "Склад и товары",
                Font = Theme.Title,
                ForeColor = Theme.Text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            content.Controls.Add(BuildCards(), 0, 1);
            content.Controls.Add(BuildToolbar(), 0, 2);

            Theme.StyleGrid(_grid);
            _grid.Dock = DockStyle.Fill;
            _grid.CellFormatting += GridCellFormatting;
            _grid.CellDoubleClick += (_, _) => ReceiveSelected();
            content.Controls.Add(_grid, 0, 3);

            var tabs = new TabControl { Dock = DockStyle.Fill, Font = Theme.Base, Margin = new Padding(0, 10, 0, 0) };
            var tabMov = new TabPage("Движение товара");
            var tabLog = new TabPage("Журнал событий");
            Theme.StyleGrid(_movGrid);
            _movGrid.Dock = DockStyle.Fill;
            tabMov.Controls.Add(_movGrid);
            _logBox.Dock = DockStyle.Fill;
            _logBox.BorderStyle = BorderStyle.None;
            _logBox.Font = new Font("Consolas", 10F);
            tabLog.Controls.Add(_logBox);
            tabs.TabPages.Add(tabMov);
            tabs.TabPages.Add(tabLog);
            content.Controls.Add(tabs, 0, 4);
            return content;
        }

        private Control BuildCards()
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
            for (int i = 0; i < 4; i++) row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            row.Controls.Add(Card("Стоимость склада", _lblTotal, Theme.Primary), 0, 0);
            row.Controls.Add(Card("Позиций товаров", _lblItems, Theme.Success), 1, 0);
            row.Controls.Add(Card("Низкий остаток", _lblLow, Theme.Warning), 2, 0);
            row.Controls.Add(Card("Истекает срок (7 дн.)", _lblExp, Theme.Danger), 3, 0);
            return row;
        }

        private static Control Card(string caption, Label value, Color accent)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Card, Margin = new Padding(0, 0, 12, 8), Padding = new Padding(16, 10, 8, 8) };
            var bar = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accent };
            value.Dock = DockStyle.Fill;
            value.Font = new Font("Segoe UI Semibold", 18F);
            value.ForeColor = Theme.Text;
            value.TextAlign = ContentAlignment.MiddleLeft;
            var cap = new Label { Text = caption, Dock = DockStyle.Top, Height = 22, ForeColor = Theme.Muted };
            card.Controls.Add(value);
            card.Controls.Add(cap);
            card.Controls.Add(bar);
            return card;
        }

        private Control BuildToolbar()
        {
            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 6, 0, 0) };

            _search.Width = 200; _search.Margin = new Padding(0, 6, 8, 0);
            _search.PlaceholderText = "Поиск: название или артикул";
            _search.TextChanged += (_, _) => RefreshGrid();

            _catFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            _catFilter.Width = 150; _catFilter.Margin = new Padding(0, 6, 14, 0);
            _catFilter.Items.Add("Все категории");
            foreach (var c in _service.Categories) _catFilter.Items.Add(c);
            _catFilter.SelectedIndex = 0;
            _catFilter.SelectedIndexChanged += (_, _) => RefreshGrid();

            var add = Theme.MakeButton("＋ Товар", Theme.Primary);
            var recv = Theme.MakeButton("Приход", Theme.Success);
            var ship = Theme.MakeButton("Расход", Theme.Warning);
            var disc = Theme.MakeButton("Скидка", Color.FromArgb(124, 58, 237));
            var del = Theme.MakeButton("Удалить", Theme.Danger);
            var rep = Theme.MakeButton("Отчёт", Theme.Muted);
            var csv = Theme.MakeButton("CSV", Theme.Muted);
            add.Click += (_, _) => AddProduct();
            recv.Click += (_, _) => ReceiveSelected();
            ship.Click += (_, _) => ShipSelected();
            disc.Click += (_, _) => Discount();
            del.Click += (_, _) => DeleteSelected();
            rep.Click += (_, _) => ShowReport();
            csv.Click += (_, _) => ExportCsv();

            bar.Controls.AddRange(new Control[] { _search, _catFilter, add, recv, ship, disc, del, rep, csv });
            return bar;
        }

        // ================= Данные =================
        private void RefreshAll()
        {
            RefreshGrid();
            RefreshMovements();
            _lblTotal.Text = $"{_service.GetTotalValue():N0} ₸";
            _lblItems.Text = _service.Search(null).Count().ToString();
            _lblLow.Text = _service.GetLowStock().Count().ToString();
            _lblExp.Text = _service.GetExpiringSoon().Count().ToString();
        }

        private void RefreshGrid()
        {
            int? cat = _catFilter.SelectedItem is Category c ? c.Id : null;
            int? selected = SelectedId();
            _grid.DataSource = _service.Search(_search.Text, cat).Select(p => new
            {
                p.Id,
                Артикул = p.Sku,
                Название = p.Name,
                Тип = p.TypeName,
                Категория = _service.CategoryName(p.CategoryId),
                Поставщик = _service.SupplierName(p.SupplierId),
                Остаток = p.Quantity,
                Цена = p.Price,
                Сумма = p.TotalValue,
                Особенности = p.Details
            }).ToList();

            if (_grid.Columns.Count == 0) return;
            _grid.Columns["Id"]!.Visible = false;
            _grid.Columns["Цена"]!.DefaultCellStyle.Format = "N2";
            _grid.Columns["Сумма"]!.DefaultCellStyle.Format = "N2";
            _grid.Columns["Цена"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Сумма"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Остаток"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["Название"]!.FillWeight = 160;

            if (selected != null)
                foreach (DataGridViewRow r in _grid.Rows)
                    if (Convert.ToInt32(r.Cells["Id"].Value) == selected) { r.Selected = true; break; }
        }

        private void RefreshMovements()
        {
            _movGrid.DataSource = _service.GetMovements().Take(200).Select(m => new
            {
                Дата = m.Date.ToString("dd.MM.yyyy HH:mm"),
                Товар = m.ProductName,
                Операция = m.Type == MovementType.Receipt ? "Приход" : "Расход",
                Количество = m.Quantity,
                Комментарий = m.Comment
            }).ToList();
        }

        private void GridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "Остаток") return;
            int id = Convert.ToInt32(_grid.Rows[e.RowIndex].Cells["Id"].Value);
            var p = _service.GetProduct(id);
            if (p.IsLowStock)
            {
                e.CellStyle!.ForeColor = Theme.Danger;
                e.CellStyle.Font = Theme.Bold;
            }
        }

        private int? SelectedId() =>
            _grid.CurrentRow != null && _grid.Columns.Contains("Id") ? Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value) : null;

        // ================= Действия =================
        private void Run(Action action)
        {
            try
            {
                action();
                RefreshAll();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InsufficientStockException ex)
            {
                MessageBox.Show(ex.Message, "Недостаточно товара", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Непредвиденная ошибка: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AddProduct()
        {
            using var dlg = new ProductDialog(_service.Categories, _service.Suppliers);
            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Result != null)
                Run(() => _service.AddProduct(dlg.Result));
        }

        private void ReceiveSelected()
        {
            if (SelectedId() is not int id) return;
            using var dlg = new AmountDialog("Приход товара", "Количество", 1, 1_000_000, 10, true);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                Run(() => _service.ReceiveStock(id, dlg.Amount, dlg.Comment));
        }

        private void ShipSelected()
        {
            if (SelectedId() is not int id) return;
            using var dlg = new AmountDialog("Расход товара", "Количество", 1, 1_000_000, 1, true);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                Run(() => _service.ShipStock(id, dlg.Amount, dlg.Comment));
        }

        private void Discount()
        {
            if (_catFilter.SelectedItem is not Category cat)
            {
                MessageBox.Show("Выберите категорию в фильтре, чтобы применить скидку.", "Скидка",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using var dlg = new AmountDialog($"Скидка на «{cat.Name}»", "Процент скидки", 1, 99, 10, false);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                Run(() => _service.ApplyCategoryDiscount(cat.Id, dlg.Amount));
        }

        private void DeleteSelected()
        {
            if (SelectedId() is not int id) return;
            var p = _service.GetProduct(id);
            if (MessageBox.Show($"Удалить товар «{p.Name}»?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                Run(() => _service.RemoveProduct(id));
        }

        private void ShowReport()
        {
            var box = new TextBox
            {
                Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both,
                Font = new Font("Consolas", 10F), Text = _service.BuildReport(), WordWrap = false
            };
            var f = new Form { Text = "Отчёт по складу", Size = new Size(900, 520), StartPosition = FormStartPosition.CenterParent };
            f.Controls.Add(box);
            box.Select(0, 0);
            f.ShowDialog(this);
        }

        private void ExportCsv()
        {
            using var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "sklad.csv" };
            if (dlg.ShowDialog(this) == DialogResult.OK)
                Run(() => _service.ExportCsv(dlg.FileName));
        }
    }
}
