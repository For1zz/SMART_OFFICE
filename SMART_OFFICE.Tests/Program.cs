using System.Text;
using SMART_OFFICE.Data;
using SMART_OFFICE.Interfaces;
using SMART_OFFICE.Models;
using SMART_OFFICE.Services;

// Лёгкий тест-раннер без внешних пакетов.
// Каждый тест возвращает фактический результат в виде строки;
// тест пройден, если он совпал с ожидаемым.
record TestCase(string Scenario, string Input, string Expected, Func<string> Run);

static class Program
{
    static InventoryService NewService(out IRepository<Product> prods)
    {
        var cats = new InMemoryRepository<Category>();
        var sups = new InMemoryRepository<Supplier>();
        prods = new InMemoryRepository<Product>();
        var movs = new InMemoryRepository<StockMovement>();
        SeedData.Fill(cats, sups, prods);
        return new InventoryService(prods, cats, sups, movs, new ActivityLog());
    }

    static string Catch(Action a)
    {
        try { a(); return "Исключение не возникло"; }
        catch (ValidationException) { return "ValidationException"; }
        catch (InsufficientStockException) { return "InsufficientStockException"; }
        catch (Exception ex) { return ex.GetType().Name; }
    }

    static int Main(string[] args)
    {
        var tests = new List<TestCase>
        {
            new("Добавление товара", "Новый GeneralProduct, артикул NEW-1, qty 10",
                "Товар найден поиском, остаток 10",
                () => { var s = NewService(out _);
                        s.AddProduct(new GeneralProduct("Тестовый", "NEW-1", 100, 10, 1));
                        var p = s.Search("NEW-1").Single();
                        return $"Товар найден поиском, остаток {p.Quantity}"; }),

            new("Дубликат артикула", "Добавить товар с артикулом MLK-001",
                "ValidationException",
                () => { var s = NewService(out _);
                        return Catch(() => s.AddProduct(new GeneralProduct("Копия", "mlk-001", 1, 1, 0))); }),

            new("Поиск по названию", "Строка «молоко» (другой регистр)",
                "Найдено 1: Молоко 3.2%",
                () => { var s = NewService(out _);
                        var r = s.Search("молоко").ToList();
                        return $"Найдено {r.Count}: {r[0].Name}"; }),

            new("Фильтр по категории", "Категория «Электроника» (Id=2)",
                "Найдено 3",
                () => { var s = NewService(out _);
                        return $"Найдено {s.Search(null, 2).Count()}"; }),

            new("Поиск несуществующего", "Строка «zzz»",
                "Найдено 0",
                () => { var s = NewService(out _);
                        return $"Найдено {s.Search("zzz").Count()}"; }),

            new("Приход товара", "MLK-001: остаток 60, приход +15",
                "Остаток 75",
                () => { var s = NewService(out _);
                        var p = s.Search("MLK-001").Single();
                        s.ReceiveStock(p.Id, 15);
                        return $"Остаток {p.Quantity}"; }),

            new("Расход товара", "MLK-001: остаток 60, расход −10",
                "Остаток 50",
                () => { var s = NewService(out _);
                        var p = s.Search("MLK-001").Single();
                        s.ShipStock(p.Id, 10);
                        return $"Остаток {p.Quantity}"; }),

            new("Расход больше остатка", "NTB-100: остаток 8, расход 9",
                "InsufficientStockException",
                () => { var s = NewService(out _);
                        var p = s.Search("NTB-100").Single();
                        return Catch(() => s.ShipStock(p.Id, 9)); }),

            new("Граница: расход всего остатка", "NTB-100: остаток 8, расход 8",
                "Остаток 0",
                () => { var s = NewService(out _);
                        var p = s.Search("NTB-100").Single();
                        s.ShipStock(p.Id, 8);
                        return $"Остаток {p.Quantity}"; }),

            new("Нулевое количество прихода", "Приход 0",
                "ValidationException",
                () => { var s = NewService(out _);
                        var p = s.Search("MLK-001").Single();
                        return Catch(() => s.ReceiveStock(p.Id, 0)); }),

            new("Отрицательная цена", "Price = −5",
                "ValidationException",
                () => Catch(() => new GeneralProduct("Т", "T-1", -5, 1, 0))),

            new("Отрицательный остаток при создании", "quantity = −1",
                "ValidationException",
                () => Catch(() => new GeneralProduct("Т", "T-2", 10, -1, 0))),

            new("Пустое название", "Name = «   »",
                "ValidationException",
                () => Catch(() => new GeneralProduct("   ", "T-3", 10, 1, 0))),

            new("Нормализация артикула", "Sku = « abc-1 »",
                "ABC-1",
                () => new GeneralProduct("Т", " abc-1 ", 10, 1, 0).Sku),

            new("Стоимость склада", "Сумма Цена×Остаток по демо-данным",
                "Совпадает с ручным расчётом",
                () => { var s = NewService(out var prods);
                        decimal expected = prods.GetAll().Sum(p => p.Price * p.Quantity);
                        return s.GetTotalValue() == expected ? "Совпадает с ручным расчётом" : "Не совпадает"; }),

            new("Низкий остаток", "Демо-данные: остаток ≤ минимума",
                "Найдено 3",
                () => { var s = NewService(out _);
                        return $"Найдено {s.GetLowStock().Count()}"; }),

            new("Скоропортящиеся (7 дней)", "Срок ≤ 7 дней: молоко, йогурт",
                "Найдено 2",
                () => { var s = NewService(out _);
                        return $"Найдено {s.GetExpiringSoon(7).Count()}"; }),

            new("Скидка на категорию", "Канцелярия, 10%; ручка 120 → 108",
                "Цена 108,00",
                () => { var s = NewService(out _);
                        s.ApplyCategoryDiscount(3, 10);
                        return $"Цена {s.Search("PEN-001").Single().Price:N2}"; }),

            new("Недопустимая скидка", "Скидка 100%",
                "ValidationException",
                () => { var s = NewService(out _);
                        return Catch(() => s.ApplyCategoryDiscount(3, 100)); }),

            new("Стоимость хранения", "Хранение 10 дней по демо-данным",
                "Совпадает с ручным расчётом",
                () => { var s = NewService(out var prods);
                        decimal expected = prods.GetAll().Sum(p => p.StoragePerDay * p.Quantity * 10);
                        return s.CalculateStorageCost(10) == expected ? "Совпадает с ручным расчётом" : "Не совпадает"; }),

            new("Удаление товара", "Удалить MLK-001",
                "Поиск возвращает 0",
                () => { var s = NewService(out _);
                        var p = s.Search("MLK-001").Single();
                        s.RemoveProduct(p.Id);
                        return $"Поиск возвращает {s.Search("MLK-001").Count()}"; }),

            new("Удаление несуществующего", "Id = 9999",
                "ValidationException",
                () => { var s = NewService(out _);
                        return Catch(() => s.RemoveProduct(9999)); }),

            new("Полиморфизм", "Три типа товара, вызов Details",
                "Годен до …; Гарантия 24 мес.; —",
                () => { Product[] ps = {
                            new PerishableProduct("a", "A", 1, 1, 0, new DateTime(2030, 1, 5)),
                            new ElectronicsProduct("b", "B", 1, 1, 0, 24),
                            new GeneralProduct("c", "C", 1, 1, 0) };
                        return string.Join("; ", ps.Select(p => p.Details)).Replace("05.01.2030", "…"); }),

            new("Журнал движений", "Приход 5 и расход 2",
                "Движений по товару: 3 (начальный + 2)",
                () => { var s = NewService(out _);
                        var p = s.Search("PEN-001").Single();
                        s.AddProduct(new GeneralProduct("Тест", "JRN-1", 1, 4, 0));
                        var t = s.Search("JRN-1").Single();
                        s.ReceiveStock(t.Id, 5); s.ShipStock(t.Id, 2);
                        return $"Движений по товару: {s.GetMovements(t.Id).Count()} (начальный + 2)"; }),
        };

        var sb = new StringBuilder();
        int passed = 0, n = 0;
        foreach (var t in tests)
        {
            n++;
            string actual;
            try { actual = t.Run(); } catch (Exception ex) { actual = "Сбой: " + ex.Message; }
            bool ok = actual == t.Expected;
            if (ok) passed++;
            Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {n,2}. {t.Scenario}");
            if (!ok) Console.WriteLine($"        ожидалось: {t.Expected}\n        получено:  {actual}");
            sb.AppendLine(string.Join('\t', n, t.Scenario, t.Input, t.Expected, actual, ok ? "Пройден" : "Не пройден"));
        }
        Console.WriteLine($"\nИтого: {passed} из {n}");
        if (args.Length > 0) File.WriteAllText(args[0], sb.ToString(), new UTF8Encoding(false));
        return passed == n ? 0 : 1;
    }
}

