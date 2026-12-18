using SMART_OFFICE.Interfaces;

namespace SMART_OFFICE.Models
{
    /// <summary>Базовая сущность предметной области.</summary>
    public abstract class Entity : IEntity
    {
        public int Id { get; set; }
    }

    /// <summary>Категория товаров.</summary>
    public class Category : Entity
    {
        private string _name = "";

        public string Name
        {
            get => _name;
            set => _name = string.IsNullOrWhiteSpace(value)
                ? throw new ValidationException("Название категории не может быть пустым.")
                : value.Trim();
        }

        public Category(string name) => Name = name;

        public override string ToString() => Name;
    }

    /// <summary>Поставщик.</summary>
    public class Supplier : Entity
    {
        private string _name = "";
        private string _phone = "";

        public string Name
        {
            get => _name;
            set => _name = string.IsNullOrWhiteSpace(value)
                ? throw new ValidationException("Название поставщика не может быть пустым.")
                : value.Trim();
        }

        public string Phone
        {
            get => _phone;
            set => _phone = value?.Trim() ?? "";
        }

        public Supplier(string name, string phone = "")
        {
            Name = name;
            Phone = phone;
        }

        public override string ToString() => Name;
    }

    public enum MovementType
    {
        Receipt,
        Shipment
    }

    /// <summary>Складская операция (приход или расход).</summary>
    public class StockMovement : Entity
    {
        public int ProductId { get; }
        public string ProductName { get; }
        public MovementType Type { get; }
        public int Quantity { get; }
        public DateTime Date { get; }
        public string Comment { get; }

        public StockMovement(int productId, string productName, MovementType type, int quantity, string comment = "")
        {
            if (quantity <= 0)
                throw new ValidationException("Количество в операции должно быть положительным.");
            ProductId = productId;
            ProductName = productName;
            Type = type;
            Quantity = quantity;
            Comment = comment;
            Date = DateTime.Now;
        }
    }
}

