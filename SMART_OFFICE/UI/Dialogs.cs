using SMART_OFFICE.Models;

namespace SMART_OFFICE.UI
{
    /// <summary>Универсальный диалог: число + необязательный комментарий.</summary>
    public class AmountDialog : Form
    {
        private readonly NumericUpDown _num = new();
        private readonly TextBox _comment = new();
        public int Amount => (int)_num.Value;
        public string Comment => _comment.Text.Trim();

        public AmountDialog(string title, string label, int min, int max, int value, bool withComment)
        {
            Text = title;
            Font = Theme.Base;
            BackColor = Theme.Card;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = false;
            ClientSize = new Size(340, withComment ? 190 : 130);

            Controls.Add(new Label { Text = label, Left = 20, Top = 18, AutoSize = true });
            _num.SetBounds(20, 44, 300, 28);
            _num.Minimum = min; _num.Maximum = max; _num.Value = Math.Clamp(value, min, max);
            Controls.Add(_num);

            int y = 84;
            if (withComment)
            {
                Controls.Add(new Label { Text = "Комментарий", Left = 20, Top = 80, AutoSize = true });
                _comment.SetBounds(20, 104, 300, 28);
                Controls.Add(_comment);
                y = 146;
            }

            var ok = Theme.MakeButton("OK", Theme.Primary);
            ok.SetBounds(130, y, 90, 34); ok.AutoSize = false; ok.DialogResult = DialogResult.OK;
            var cancel = Theme.MakeButton("Отмена", Theme.Muted);
            cancel.SetBounds(230, y, 90, 34); cancel.AutoSize = false; cancel.DialogResult = DialogResult.Cancel;
            Controls.AddRange(new Control[] { ok, cancel });
            AcceptButton = ok; CancelButton = cancel;
        }
    }

    /// <summary>Диалог создания нового товара.</summary>
    public class ProductDialog : Form
    {
        private readonly TextBox _name = new(), _sku = new();
        private readonly NumericUpDown _price = new(), _qty = new(), _min = new(), _extra = new();
        private readonly ComboBox _type = new(), _cat = new(), _sup = new();
        private readonly DateTimePicker _expiry = new();
        private readonly Label _extraLabel = new();

        public Product? Result { get; private set; }

        public ProductDialog(IReadOnlyList<Category> cats, IReadOnlyList<Supplier> sups)
        {
            Text = "Новый товар";
            Font = Theme.Base;
            BackColor = Theme.Card;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = MinimizeBox = false;
            ClientSize = new Size(400, 470);

            int y = 16;
            void Row(string caption, Control c)
            {
                Controls.Add(new Label { Text = caption, Left = 20, Top = y, AutoSize = true, ForeColor = Theme.Muted });
                c.SetBounds(20, y + 22, 360, 28);
                Controls.Add(c);
                y += 56;
            }

            _type.DropDownStyle = ComboBoxStyle.DropDownList;
            _type.Items.AddRange(new object[] { "Обычный", "Скоропортящийся", "Электроника" });
            _type.SelectedIndex = 0;
            _type.SelectedIndexChanged += (_, _) => UpdateExtra();
            Row("Тип товара", _type);
            Row("Название", _name);
            Row("Артикул", _sku);

            _price.Maximum = 100_000_000; _price.DecimalPlaces = 2;
            _qty.Maximum = 1_000_000; _min.Maximum = 1_000_000;
            Row("Цена", _price);
            Row("Начальное количество", _qty);
            Row("Минимальный остаток", _min);

            _cat.DropDownStyle = ComboBoxStyle.DropDownList;
            _cat.DataSource = cats.ToList();
            _sup.DropDownStyle = ComboBoxStyle.DropDownList;
            _sup.DataSource = sups.ToList();

            // Дополнительное поле (срок годности / гарантия) — показывается по типу
            _extraLabel.SetBounds(20, y, 360, 20);
            _extraLabel.ForeColor = Theme.Muted;
            _extra.SetBounds(20, y + 22, 360, 28); _extra.Maximum = 120;
            _expiry.SetBounds(20, y + 22, 360, 28); _expiry.Value = DateTime.Today.AddDays(14);
            Controls.AddRange(new Control[] { _extraLabel, _extra, _expiry });
            y += 56;
            UpdateExtra();

            // Категория и поставщик — справа внизу в две колонки
            ClientSize = new Size(400, y + 130);
            Controls.Add(new Label { Text = "Категория", Left = 20, Top = y, AutoSize = true, ForeColor = Theme.Muted });
            _cat.SetBounds(20, y + 22, 175, 28); Controls.Add(_cat);
            Controls.Add(new Label { Text = "Поставщик", Left = 205, Top = y, AutoSize = true, ForeColor = Theme.Muted });
            _sup.SetBounds(205, y + 22, 175, 28); Controls.Add(_sup);
            y += 66;

            var ok = Theme.MakeButton("Сохранить", Theme.Primary);
            ok.SetBounds(180, y, 100, 34); ok.AutoSize = false;
            ok.Click += (_, _) => Save();
            var cancel = Theme.MakeButton("Отмена", Theme.Muted);
            cancel.SetBounds(290, y, 90, 34); cancel.AutoSize = false; cancel.DialogResult = DialogResult.Cancel;
            Controls.AddRange(new Control[] { ok, cancel });
            AcceptButton = ok; CancelButton = cancel;
        }

        private void UpdateExtra()
        {
            bool perish = _type.SelectedIndex == 1, electro = _type.SelectedIndex == 2;
            _expiry.Visible = perish;
            _extra.Visible = electro;
            _extraLabel.Visible = perish || electro;
            _extraLabel.Text = perish ? "Годен до" : "Гарантия, мес.";
        }

        private void Save()
        {
            try
            {
                string name = _name.Text, sku = _sku.Text;
                decimal price = _price.Value;
                int qty = (int)_qty.Value, min = (int)_min.Value;
                Product p = _type.SelectedIndex switch
                {
                    1 => new PerishableProduct(name, sku, price, qty, min, _expiry.Value.Date),
                    2 => new ElectronicsProduct(name, sku, price, qty, min, (int)_extra.Value),
                    _ => new GeneralProduct(name, sku, price, qty, min)
                };
                p.CategoryId = ((Category)_cat.SelectedItem!).Id;
                p.SupplierId = ((Supplier)_sup.SelectedItem!).Id;
                Result = p;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}

