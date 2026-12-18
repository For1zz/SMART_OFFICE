using SMART_OFFICE.Interfaces;

namespace SMART_OFFICE.Models
{
    /// <summary>
    /// Абстрактный товар. Демонстрирует инкапсуляцию (проверка значений,
    /// закрытый setter количества) и абстракцию (абстрактные члены).
    /// </summary>
    public abstract class Product : Entity, IReportable, IDiscountable
    {
        private string _name = "";
        private string _sku = "";
        private decimal _price;
        private int _minStock;

        public string Name
        {
            get => _name;
            set => _name = string.IsNullOrWhiteSpace(value)
                ? throw new ValidationException("Название товара не может быть пустым.")
                : value.Trim();
        }

        public string Sku
        {
            get => _sku;
            set => _sku = string.IsNullOrWhiteSpace(value)
                ? throw new ValidationException("Артикул не может быть пустым.")
                : value.Trim().ToUpperInvariant();
        }

        public decimal Price
        {
            get => _price;
            set => _price = value < 0
                ? throw new ValidationException("Цена не может быть отрицательной.")
                : decimal.Round(value, 2);
        }

        public int MinStock
        {
            get => _minStock;
            set => _minStock = value < 0
                ? throw new ValidationException("Минимальный остаток не может быть отрицательным.")
                : value;
        }

        /// <summary>Остаток изменяется только методами Receive / Ship.</summary>
        public int Quantity { get; private set; }

        public int CategoryId { get; set; }
        public int SupplierId { get; set; }

        protected Product(string name, string sku, decimal price, int quantity, int minStock)
        {
            if (quantity < 0)
                throw new ValidationException("Количество не может быть отрицательным.");
            Name = name;
            Sku = sku;
            Price = price;
            MinStock = minStock;
            Quantity = quantity;
        }

        // ----- абстрактные члены (полиморфизм) -----
        public abstract string TypeName { get; }
        /// <summary>Стоимость хранения одной единицы в сутки.</summary>
        public abstract decimal StoragePerDay { get; }
        public abstract string Details { get; }

        // ----- безопасное изменение состояния -----
        public void Receive(int amount)
        {
            if (amount <= 0) throw new ValidationException("Количество прихода должно быть больше нуля.");
            Quantity += amount;
        }

        public void Ship(int amount)
        {
            if (amount <= 0) throw new ValidationException("Количество отгрузки должно быть больше нуля.");
            if (amount > Quantity) throw new InsufficientStockException(Name, Quantity, amount);
            Quantity -= amount;
        }

        public void ApplyDiscount(decimal percent)
        {
            if (percent <= 0 || percent >= 100)
                throw new ValidationException("Скидка должна быть в диапазоне от 0 до 100 процентов.");
            Price = Price * (100 - percent) / 100m;
        }

        public decimal TotalValue => Price * Quantity;
        public bool IsLowStock => Quantity <= MinStock;

        public virtual string GetReportLine() =>
            $"{Sku,-10} {Name,-28} {Quantity,5} шт × {Price,10:N2} = {TotalValue,12:N2}";
    }

    /// <summary>Обычный товар.</summary>
    public class GeneralProduct : Product
    {
        public GeneralProduct(string name, string sku, decimal price, int quantity, int minStock)
            : base(name, sku, price, quantity, minStock) { }

        public override string TypeName => "Обычный";
        public override decimal StoragePerDay => 0.5m;
        public override string Details => "—";
    }

    /// <summary>Скоропортящийся товар со сроком годности.</summary>
    public class PerishableProduct : Product
    {
        public DateTime ExpiryDate { get; set; }

        public PerishableProduct(string name, string sku, decimal price, int quantity, int minStock, DateTime expiry)
            : base(name, sku, price, quantity, minStock) => ExpiryDate = expiry;

        public override string TypeName => "Скоропортящийся";
        public override decimal StoragePerDay => 2m;
        public override string Details => $"Годен до {ExpiryDate:dd.MM.yyyy}";
        public bool IsExpired => ExpiryDate.Date < DateTime.Today;
        public int DaysLeft => (ExpiryDate.Date - DateTime.Today).Days;

        public override string GetReportLine() => base.GetReportLine() + $"  [срок: {ExpiryDate:dd.MM.yyyy}]";
    }

    /// <summary>Электроника с гарантией.</summary>
    public class ElectronicsProduct : Product
    {
        private int _warrantyMonths;

        public int WarrantyMonths
        {
            get => _warrantyMonths;
            set => _warrantyMonths = value < 0
                ? throw new ValidationException("Гарантия не может быть отрицательной.")
                : value;
        }

        public ElectronicsProduct(string name, string sku, decimal price, int quantity, int minStock, int warrantyMonths)
            : base(name, sku, price, quantity, minStock) => WarrantyMonths = warrantyMonths;

        public override string TypeName => "Электроника";
        public override decimal StoragePerDay => 1.5m;
        public override string Details => $"Гарантия {WarrantyMonths} мес.";
    }
}

