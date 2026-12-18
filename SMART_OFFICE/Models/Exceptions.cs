namespace SMART_OFFICE.Models
{
    /// <summary>Ошибка проверки данных.</summary>
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }

    /// <summary>Недостаточно товара на складе.</summary>
    public class InsufficientStockException : Exception
    {
        public int Available { get; }
        public int Requested { get; }

        public InsufficientStockException(string product, int available, int requested)
            : base($"Недостаточно товара «{product}»: на складе {available}, запрошено {requested}.")
        {
            Available = available;
            Requested = requested;
        }
    }
}

