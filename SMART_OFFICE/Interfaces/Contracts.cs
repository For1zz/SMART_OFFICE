namespace SMART_OFFICE.Interfaces
{
    /// <summary>Сущность с уникальным идентификатором.</summary>
    public interface IEntity
    {
        int Id { get; set; }
    }

    /// <summary>Универсальный контракт хранилища данных.</summary>
    public interface IRepository<T> where T : IEntity
    {
        T Add(T item);
        bool Remove(int id);
        T? GetById(int id);
        IReadOnlyList<T> GetAll();
    }

    /// <summary>Объект, умеющий формировать строку для отчёта.</summary>
    public interface IReportable
    {
        string GetReportLine();
    }

    /// <summary>Объект, к которому можно применить скидку.</summary>
    public interface IDiscountable
    {
        void ApplyDiscount(decimal percent);
    }

    /// <summary>Журнал событий системы.</summary>
    public interface IActivityLog
    {
        event Action<string>? EntryAdded;
        void Write(string message);
        IReadOnlyList<string> Entries { get; }
    }
}

