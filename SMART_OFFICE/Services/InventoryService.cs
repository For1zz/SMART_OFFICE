using System.Globalization;
using System.Text;
using SMART_OFFICE.Interfaces;
using SMART_OFFICE.Models;

namespace SMART_OFFICE.Services
{
    /// <summary>Бизнес-логика модуля «Склад и товары».</summary>
    public class InventoryService
    {
        private readonly IRepository<Product> _products;
        private readonly IRepository<Category> _categories;
        private readonly IRepository<Supplier> _suppliers;
        private readonly IRepository<StockMovement> _movements;
        private readonly IActivityLog _log;

        public InventoryService(
            IRepository<Product> products,
            IRepository<Category> categories,
            IRepository<Supplier> suppliers,
            IRepository<StockMovement> movements,
            IActivityLog log)
        {
            _products = products;
            _categories = categories;
            _suppliers = suppliers;
            _movements = movements;
            _log = log;
        }

        public IReadOnlyList<Category> Categories => _categories.GetAll();
        public IReadOnlyList<Supplier> Suppliers => _suppliers.GetAll();
        public IReadOnlyList<StockMovement> Movements => _movements.GetAll();

        public Product GetProduct(int id) =>
            _products.GetById(id) ?? throw new ValidationException("Товар не найден.");

        public string CategoryName(int id) => _categories.GetById(id)?.Name ?? "—";
        public string SupplierName(int id) => _suppliers.GetById(id)?.Name ?? "—";

        /// <summary>1. Добавление товара с проверкой уникальности артикула.</summary>
        public Product AddProduct(Product product)
        {
            if (_products.GetAll().Any(p => p.Sku == product.Sku))
                throw new ValidationException($"Товар с артикулом {product.Sku} уже существует.");
            _products.Add(product);
            if (product.Quantity > 0)
                _movements.Add(new StockMovement(product.Id, product.Name, MovementType.Receipt, product.Quantity, "Начальный остаток"));
            _log.Write($"Добавлен товар «{product.Name}» ({product.Sku}).");
            return product;
        }

        /// <summary>2. Приёмка товара на склад.</summary>
        public void ReceiveStock(int productId, int amount, string comment = "")
        {
            var p = GetProduct(productId);
            p.Receive(amount);
            _movements.Add(new StockMovement(p.Id, p.Name, MovementType.Receipt, amount, comment));
            _log.Write($"Приход: «{p.Name}» +{amount}. Остаток {p.Quantity}.");
        }

        /// <summary>3. Отгрузка товара со склада.</summary>
        public void ShipStock(int productId, int amount, string comment = "")
        {
            var p = GetProduct(productId);
            p.Ship(amount);
            _movements.Add(new StockMovement(p.Id, p.Name, MovementType.Shipment, amount, comment));
            _log.Write($"Расход: «{p.Name}» −{amount}. Остаток {p.Quantity}.");
        }

        /// <summary>4. Поиск по названию/артикулу и фильтр по категории.</summary>
        public IEnumerable<Product> Search(string? text, int? categoryId = null)
        {
            var q = _products.GetAll().AsEnumerable();
            if (!string.IsNullOrWhiteSpace(text))
                q = q.Where(p => p.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                              || p.Sku.Contains(text, StringComparison.OrdinalIgnoreCase));
            if (categoryId.HasValue)
                q = q.Where(p => p.CategoryId == categoryId.Value);
            return q.OrderBy(p => p.Name);
        }

        /// <summary>5. Общая стоимость склада.</summary>
        public decimal GetTotalValue() => _products.GetAll().Sum(p => p.TotalValue);

        /// <summary>6. Товары с низким остатком.</summary>
        public IEnumerable<Product> GetLowStock() => _products.GetAll().Where(p => p.IsLowStock);

        /// <summary>7. Товары с истекающим сроком годности.</summary>
        public IEnumerable<PerishableProduct> GetExpiringSoon(int days = 7) =>
            _products.GetAll().OfType<PerishableProduct>().Where(p => p.DaysLeft <= days);

        /// <summary>8. Скидка на всю категорию (через интерфейс IDiscountable).</summary>
        public int ApplyCategoryDiscount(int categoryId, decimal percent)
        {
            var items = _products.GetAll().Where(p => p.CategoryId == categoryId).ToList();
            if (items.Count == 0) throw new ValidationException("В категории нет товаров.");
            foreach (IDiscountable d in items) d.ApplyDiscount(percent);
            _log.Write($"Скидка {percent}% на категорию «{CategoryName(categoryId)}» ({items.Count} поз.).");
            return items.Count;
        }

        /// <summary>9. Расчёт стоимости хранения на заданное число дней.</summary>
        public decimal CalculateStorageCost(int days) =>
            _products.GetAll().Sum(p => p.StoragePerDay * p.Quantity * days);

        /// <summary>10. Удаление товара.</summary>
        public void RemoveProduct(int id)
        {
            var p = GetProduct(id);
            _products.Remove(id);
            _log.Write($"Удалён товар «{p.Name}».");
        }

        public IEnumerable<StockMovement> GetMovements(int? productId = null) =>
            _movements.GetAll().Where(m => productId == null || m.ProductId == productId)
                              .OrderByDescending(m => m.Date);

        /// <summary>Отчёт через интерфейс IReportable (полиморфизм).</summary>
        public string BuildReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"ОТЧЁТ ПО СКЛАДУ  {DateTime.Now:dd.MM.yyyy HH:mm}");
            sb.AppendLine(new string('-', 80));
            foreach (IReportable r in _products.GetAll().OrderBy(p => p.Name))
                sb.AppendLine(r.GetReportLine());
            sb.AppendLine(new string('-', 80));
            sb.AppendLine($"Итого: {GetTotalValue():N2}");
            return sb.ToString();
        }

        public void ExportCsv(string path)
        {
            var sb = new StringBuilder("Артикул;Название;Тип;Категория;Поставщик;Остаток;Цена;Сумма\n");
            var ci = CultureInfo.InvariantCulture;
            foreach (var p in _products.GetAll())
                sb.AppendLine(string.Join(';', p.Sku, p.Name, p.TypeName, CategoryName(p.CategoryId),
                    SupplierName(p.SupplierId), p.Quantity, p.Price.ToString("F2", ci), p.TotalValue.ToString("F2", ci)));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            _log.Write($"Экспорт в CSV: {path}");
        }
    }
}

