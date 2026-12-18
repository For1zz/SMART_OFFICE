using SMART_OFFICE.Interfaces;
using SMART_OFFICE.Models;

namespace SMART_OFFICE.Data
{
    /// <summary>Хранилище в памяти, реализует IRepository.</summary>
    public class InMemoryRepository<T> : IRepository<T> where T : IEntity
    {
        private readonly List<T> _items = new();
        private int _nextId = 1;

        public T Add(T item)
        {
            item.Id = _nextId++;
            _items.Add(item);
            return item;
        }

        public bool Remove(int id)
        {
            var item = GetById(id);
            return item != null && _items.Remove(item);
        }

        public T? GetById(int id) => _items.FirstOrDefault(i => i.Id == id);

        public IReadOnlyList<T> GetAll() => _items.AsReadOnly();
    }

    public class ActivityLog : IActivityLog
    {
        private readonly List<string> _entries = new();
        public event Action<string>? EntryAdded;
        public IReadOnlyList<string> Entries => _entries;

        public void Write(string message)
        {
            var line = $"{DateTime.Now:HH:mm:ss}  {message}";
            _entries.Add(line);
            EntryAdded?.Invoke(line);
        }
    }

    /// <summary>Начальные демонстрационные данные.</summary>
    public static class SeedData
    {
        public static void Fill(IRepository<Category> cats, IRepository<Supplier> sups, IRepository<Product> prods)
        {
            var food = cats.Add(new Category("Продукты"));
            var tech = cats.Add(new Category("Электроника"));
            var office = cats.Add(new Category("Канцелярия"));

            var s1 = sups.Add(new Supplier("ООО «АгроПоставка»", "+7 701 111 22 33"));
            var s2 = sups.Add(new Supplier("ТехноМир", "+7 702 444 55 66"));
            var s3 = sups.Add(new Supplier("КанцОпт", "+7 705 777 88 99"));

            Add(prods, new PerishableProduct("Молоко 3.2%", "MLK-001", 480, 60, 20, DateTime.Today.AddDays(5)), food, s1);
            Add(prods, new PerishableProduct("Йогурт клубничный", "YOG-014", 220, 12, 15, DateTime.Today.AddDays(3)), food, s1);
            Add(prods, new PerishableProduct("Сыр «Российский»", "CHS-007", 3200, 25, 8, DateTime.Today.AddDays(20)), food, s1);
            Add(prods, new ElectronicsProduct("Ноутбук Aero 15", "NTB-100", 389000, 8, 3, 24), tech, s2);
            Add(prods, new ElectronicsProduct("Смартфон Nova X", "PHN-220", 215000, 2, 5, 12), tech, s2);
            Add(prods, new ElectronicsProduct("Наушники Wave", "HDP-310", 18500, 40, 10, 6), tech, s2);
            Add(prods, new GeneralProduct("Бумага А4 (500 л.)", "PAP-A4", 2400, 150, 40), office, s3);
            Add(prods, new GeneralProduct("Ручка шариковая", "PEN-001", 120, 500, 100), office, s3);
            Add(prods, new GeneralProduct("Степлер офисный", "STP-050", 1900, 4, 6), office, s3);
        }

        private static void Add(IRepository<Product> repo, Product p, Category c, Supplier s)
        {
            p.CategoryId = c.Id;
            p.SupplierId = s.Id;
            repo.Add(p);
        }
    }
}

