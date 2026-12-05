---
id: csharp.delegates.linq-operators
title: "LINQ: агрегаты, группировка и соединения"
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 5
requires: [csharp.delegates.linq]
quickCheck: [average-empty, groupby-count, selectmany-flat, todictionary-duplicate]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-groupby
type: output
prompt: Что выведет код?
code: |
  string[] words = { "кот", "кит", "лось", "ёж", "лиса" };
  var groups = words.GroupBy(w => w.Length);
  foreach (var g in groups)
      Console.WriteLine($"{g.Key}: {string.Join(",", g)}");
answer: |
  3: кот,кит
  4: лось,лиса
  2: ёж
explain: |
  `GroupBy` раскладывает элементы по ключу — длине слова. Каждая группа хранит ключ в `Key` и сама является последовательностью своих элементов. Группы идут в порядке первого появления ключа.
variants:
  - code: |
      string[] words = { "кот", "кит", "лось", "ёж", "лиса" };
      var groups = words.GroupBy(w => w[0]);
      foreach (var g in groups)
          Console.WriteLine($"{g.Key}: {g.Count()}");
    answer: |
      к: 2
      л: 2
      ё: 1
    explain: |
      Ключ — первая буква. Группы идут в порядке первого появления ключа, `Count()` считает элементы группы.
```

::::

::::part Агрегаты

**Агрегаты** сводят последовательность к одному значению. Все они немедленные: перебирают последовательность сразу.

```csharp
int[] prices = { 300, 150, 420, 90 };

prices.Count();              // 4
prices.Count(p => p > 200);  // 2 — с условием
prices.Sum();                // 960
prices.Min();                // 90
prices.Max();                // 420
prices.Average();            // 240 — тип double
```

У всех есть форма с **селектором** — что именно считать у каждого элемента:

```csharp
var orders = new List<Order> { new("Анна", 300), new("Борис", 150), new("Анна", 420) };

int total = orders.Sum(o => o.Total);     // 870
int biggest = orders.Max(o => o.Total);   // 420 — само число
Order top = orders.MaxBy(o => o.Total)!;  // Order("Анна", 420) — элемент целиком

record Order(string Customer, int Total);
```

`Max(селектор)` возвращает **значение** ключа, а `MaxBy(селектор)` — **элемент**, у которого этот ключ наибольший. Раньше, до `MinBy`/`MaxBy`, для этого сортировали и брали первый — это медленнее: сортировка дороже одного прохода.

**Пустая последовательность** — частая ошибка:

| Метод | У пустой последовательности |
|---|---|
| `Count`, `Sum` | 0 |
| `Min`, `Max`, `Average` для `int`, `double` и т. п. | `InvalidOperationException` |
| `Min`, `Max`, `Average` для `int?` и других nullable | `null` |
| `MinBy`, `MaxBy`, а также `Min`/`Max` ссылочных типов | `null` |

Если коллекция может быть пустой, проверяют `Any()` заранее или переходят к nullable-типу: `orders.Max(o => (int?)o.Total)` вернёт `null` вместо исключения.

`Average` для целых чисел возвращает `double`, деления нацело не происходит: среднее `{ 1, 2 }` — `1.5`.

**`Aggregate`** — общий агрегат: проходит по элементам, накапливая результат. Ему передают начальное значение и функцию «накопленное + элемент → новое накопленное»:

```csharp
int product = new[] { 2, 3, 4 }.Aggregate(1, (acc, x) => acc * x);              // 24
string csv = new[] { "a", "b", "c" }.Aggregate("", (acc, s) => acc + s + ";");  // "a;b;c;"
```

На практике для сумм, минимумов и строк есть специальные методы и `string.Join`, а `Aggregate` берут для нестандартных сверток.

```quiz
id: average-empty
type: output
prompt: Что выведет код?
code: |
  var scores = new List<int>();
  Console.Write(scores.Sum() + " ");
  Console.Write(scores.Count() + " ");
  try
  {
      Console.Write(scores.Average());
  }
  catch (InvalidOperationException)
  {
      Console.Write("ошибка");
  }
answer: "0 0 ошибка"
explain: |
  Сумма и количество пустой последовательности — 0. Среднего у неё нет, и `Average` для `int` бросает исключение.
variants:
  - code: |
      var scores = new List<int?>();
      Console.Write(scores.Sum() + " ");
      Console.Write(scores.Max() == null);
    answer: "0 True"
    explain: |
      Для nullable-типов `Max` пустой последовательности возвращает `null` вместо исключения. Сумма пустой последовательности — 0.
```

```quiz
id: max-vs-maxby
type: output
prompt: Что выведет код?
code: |
  var cities = new[] { ("Омск", 1100), ("Казань", 1300), ("Тверь", 400) };
  Console.WriteLine(cities.Max(c => c.Item2));
  Console.WriteLine(cities.MaxBy(c => c.Item2).Item1);
answer: |
  1300
  Казань
explain: |
  `Max` с селектором возвращает само наибольшее значение, `MaxBy` — элемент, у которого оно наибольшее.
```

::::

::::part Группировка и SelectMany

**`GroupBy`** раскладывает элементы по **ключу**. Результат — последовательность групп `IGrouping<TKey, TElement>`: у каждой группы есть свойство `Key`, и сама группа — последовательность своих элементов.

```csharp
var orders = new List<Order>
{
    new("Анна", 300), new("Борис", 150), new("Анна", 420), new("Вера", 90), new("Борис", 60),
};

var byCustomer = orders
    .GroupBy(o => o.Customer)
    .Select(g => new { Customer = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total) });

foreach (var row in byCustomer)
    Console.WriteLine($"{row.Customer}: {row.Count} шт., {row.Total}");
// Анна: 2 шт., 720
// Борис: 2 шт., 210
// Вера: 1 шт., 90
```

![Как работает GroupBy](linq-groupby.svg "GroupBy раскладывает заказы по ключу, а Select сводит каждую группу к одной строке")

Типичная связка — `GroupBy`, затем `Select` с агрегатом по каждой группе: «сколько заказов у клиента», «средний балл по классу». Группы идут в порядке первого появления ключа; если нужен другой — добавляют `OrderBy`.

**`ToDictionary`** собирает последовательность в словарь, **`ToLookup`** — в «словарь списков»:

```csharp
Dictionary<int, Customer> byId = customers.ToDictionary(c => c.Id);  // ключ должен быть уникален
Dictionary<string, int> totals = orders
    .GroupBy(o => o.Customer)
    .ToDictionary(g => g.Key, g => g.Sum(o => o.Total));             // клиент → сумма

ILookup<string, Order> lookup = orders.ToLookup(o => o.Customer);
var annas = lookup["Анна"];  // все заказы Анны
var none = lookup["Яна"];    // пустая последовательность, не исключение
```

Если в `ToDictionary` два элемента дадут **одинаковый ключ**, будет `ArgumentException`. Когда ключи могут повторяться, нужен `GroupBy` или `ToLookup`. Отличие `ToLookup` от `GroupBy` — он выполняется сразу (немедленный) и даёт быстрый доступ по ключу; `GroupBy` отложенный.

**`SelectMany`** «расплющивает» вложенные последовательности: для каждого элемента берёт коллекцию и склеивает все коллекции в одну.

```csharp
var classes = new[]
{
    new { Name = "5А", Students = new[] { "Аня", "Боря" } },
    new { Name = "5Б", Students = new[] { "Вика" } },
};

var all = classes.SelectMany(c => c.Students);  // Аня, Боря, Вика
var nested = classes.Select(c => c.Students);   // две коллекции: [Аня, Боря], [Вика]
```

`Select` даёт столько элементов, сколько было на входе, — здесь последовательность массивов. `SelectMany` даёт по элементу на каждого ученика.

```quiz
id: groupby-count
type: output
prompt: Что выведет код?
code: |
  int[] numbers = { 4, 7, 10, 3, 8, 5 };
  var groups = numbers
      .GroupBy(n => n % 2 == 0 ? "чёт" : "нечет")
      .Select(g => $"{g.Key}={g.Sum()}");
  Console.WriteLine(string.Join(" ", groups));
answer: "чёт=22 нечет=15"
explain: |
  Первым встретился чётный элемент 4, поэтому первая группа — «чёт»: 4 + 10 + 8 = 22. Нечётные: 7 + 3 + 5 = 15.
variants:
  - code: |
      int[] numbers = { 7, 4, 10, 3, 8, 5 };
      var groups = numbers
          .GroupBy(n => n % 2 == 0 ? "чёт" : "нечет")
          .Select(g => $"{g.Key}={g.Max()}");
      Console.WriteLine(string.Join(" ", groups));
    answer: "нечет=7 чёт=10"
    explain: |
      Первым встретился нечётный элемент 7, поэтому первая группа — «нечет». Наибольшее среди нечётных — 7, среди чётных — 10.
```

```quiz
id: selectmany-flat
type: output
prompt: Что выведет код?
code: |
  string[] lines = { "a b", "c", "d e f" };
  var words = lines.SelectMany(l => l.Split(' '));
  var counts = lines.Select(l => l.Split(' ').Length);
  Console.WriteLine($"{words.Count()} {string.Join(",", counts)}");
answer: "6 2,1,3"
explain: |
  `SelectMany` склеивает слова всех строк в одну последовательность из 6 элементов. `Select` даёт по одному значению на строку — здесь число слов в ней.
variants:
  - code: |
      string[] lines = { "a b", "c", "d e f" };
      var words = lines.SelectMany(l => l.Split(' '));
      var parts = lines.Select(l => l.Split(' '));
      Console.WriteLine($"{string.Join("", words)} {parts.Count()}");
    answer: "abcdef 3"
    explain: |
      `SelectMany` даёт все слова подряд. `Select` даёт по массиву на строку, поэтому элементов три — столько же, сколько строк.
```

```quiz
id: todictionary-duplicate
type: choice
prompt: |
  У нескольких сотрудников может быть один отдел. Что произойдёт при `employees.ToDictionary(e => e.Department)`?
options:
  - "ArgumentException при первом повторе ключа"
  - "В словаре останется последний сотрудник отдела"
  - "В словаре останется первый сотрудник отдела"
  - "Значением станет список сотрудников отдела"
answer: 0
explain: |
  Ключ словаря должен быть уникален, и `ToDictionary` не выбирает за вас, кого оставить. Для «отдел → сотрудники» нужен `ToLookup` или `GroupBy`.
variants:
  - prompt: |
      Нужно по названию отдела быстро получать всех его сотрудников, у одного отдела их может быть много. Что подходит?
    options:
      - "employees.ToLookup(e => e.Department)"
      - "employees.ToDictionary(e => e.Department)"
      - "employees.Select(e => e.Department)"
      - "employees.SelectMany(e => e.Department)"
    explain: |
      `ToLookup` хранит для каждого ключа все элементы с этим ключом, а по отсутствующему ключу возвращает пустую последовательность. `ToDictionary` упадёт на повторе ключа.
```

::::

::::part Соединения и операции над множествами

**`Join`** соединяет две последовательности по совпадению ключей — как `INNER JOIN` в SQL. Указывают вторую последовательность, ключ у элемента первой, ключ у элемента второй и что получить из пары:

```csharp
var customers = new List<Customer> { new(1, "Анна"), new(2, "Борис"), new(3, "Вера") };
var orders = new List<Order> { new(10, 1, 300), new(11, 2, 150), new(12, 1, 420), new(13, 9, 50) };

var rows = orders.Join(
    customers,
    o => o.CustomerId,  // ключ заказа
    c => c.Id,          // ключ клиента
    (o, c) => $"{c.Name}: {o.Total}");
// Анна: 300, Борис: 150, Анна: 420

record Customer(int Id, string Name);
record Order(int Id, int CustomerId, int Total);
```

В результат попадают только пары с совпавшими ключами: заказ 13 с несуществующим клиентом 9 пропал, Вера без заказов — тоже. `Join` сначала строит по второй последовательности хеш-таблицу ключей, поэтому работает быстро даже на больших коллекциях.

Если нужны **все** элементы первой последовательности с их совпадениями (как `LEFT JOIN`), используют **`GroupJoin`**: для каждого клиента он даёт группу его заказов, возможно пустую.

```csharp
var report = customers.GroupJoin(
    orders,
    c => c.Id,
    o => o.CustomerId,
    (c, list) => $"{c.Name}: {list.Count()}");
// Анна: 2, Борис: 1, Вера: 0
```

**`Zip`** соединяет две последовательности по **позиции**: первый с первым, второй со вторым. Результат по длине короче из двух.

```csharp
var names = new[] { "Анна", "Борис", "Вера" };
var scores = new[] { 90, 75 };
var pairs = names.Zip(scores, (n, s) => $"{n}={s}");  // Анна=90, Борис=75
```

**Операции над множествами** убирают повторы в результате:

```csharp
int[] a = { 1, 2, 2, 3 };
int[] b = { 2, 3, 4 };

a.Union(b);      // 1, 2, 3, 4 — все без повторов
a.Intersect(b);  // 2, 3 — общие
a.Except(b);     // 1 — есть в a, нет в b
a.Concat(b);     // 1, 2, 2, 3, 2, 3, 4 — просто подряд, с повторами
```

Для своих классов эти методы, `Distinct` и `GroupBy` сравнивают элементы через `Equals` и `GetHashCode`: у записей (`record`) сравнение по значению работает само, у обычных классов — по ссылке, если не переопределить. Вместо этого можно сравнивать по ключу: `DistinctBy(p => p.Email)`, `ExceptBy`, `UnionBy`.

:::level middle

**`IEnumerable<T>` и `IQueryable<T>`.** Методы для `IEnumerable<T>` принимают делегаты и выполняются в памяти. Методы для `IQueryable<T>` с теми же именами принимают **деревья выражений** (`Expression<Func<T, bool>>`) — описание лямбды в виде данных. Провайдер, например Entity Framework, переводит такое дерево в SQL и выполняет на сервере базы данных.

Поэтому важно, где цепочка переходит из `IQueryable` в `IEnumerable`:

```csharp
// фильтр уйдёт в SQL: WHERE Total > 1000 — из базы придут только нужные строки
var big = db.Orders.Where(o => o.Total > 1000).ToList();

// AsEnumerable() — дальше всё в памяти: из базы придёт вся таблица
var slow = db.Orders.AsEnumerable().Where(o => o.Total > 1000).ToList();
```

Так же опасно передать `IQueryable` в метод с параметром `IEnumerable<T>`: дальнейшие `Where` уже не попадут в SQL. И наоборот, не всякая лямбда переводится в SQL: вызов своего метода внутри `Where` у `IQueryable` даст исключение при выполнении запроса.

**Производительность в памяти.** `list.Contains(x)` внутри `Where` — линейный поиск на каждый элемент, то есть O(n · m). Если второй набор большой, его один раз превращают в `HashSet<T>`, и проверка становится O(1). `Join` делает это сам.

**Побочные эффекты в лямбдах.** Лямбды запросов выполняются лениво, иногда несколько раз (при повторном переборе) или не для всех элементов (после `First`, `Take`). Изменять в них внешнее состояние — счётчики, списки, базу — ненадёжно: результат зависит от того, сколько раз и как далеко перебрали запрос.

```quiz
id: queryable-switch
type: choice
level: middle
prompt: |
  `db.Orders` — `IQueryable<Order>` из Entity Framework. Какой вариант загрузит из базы всю таблицу заказов, а фильтр выполнит в памяти?
options:
  - "db.Orders.AsEnumerable().Where(o => o.Paid).ToList()"
  - "db.Orders.Where(o => o.Paid).ToList()"
  - "db.Orders.Where(o => o.Paid).AsEnumerable().ToList()"
  - "db.Orders.Where(o => o.Paid).Take(10).ToList()"
answer: 0
explain: |
  После `AsEnumerable()` цепочка работает с `IEnumerable<T>`: `Where` получает обычный делегат и фильтрует в памяти то, что пришло из базы, — то есть все строки. В остальных вариантах `Where` вызван у `IQueryable` и попадёт в SQL.
```

:::

```quiz
id: join-inner
type: output
prompt: Что выведет код?
code: |
  var cities = new[] { (1, "Омск"), (2, "Тула"), (3, "Уфа") };
  var people = new[] { ("Аня", 2), ("Олег", 5), ("Ира", 2), ("Петя", 1) };
  var rows = people.Join(cities, p => p.Item2, c => c.Item1, (p, c) => $"{p.Item1}-{c.Item2}");
  Console.WriteLine(string.Join(" ", rows));
answer: "Аня-Тула Ира-Тула Петя-Омск"
explain: |
  `Join` оставляет только пары с совпавшими ключами, в порядке первой последовательности. У Олега город 5 не найден — его нет в результате, Уфы без жителей — тоже.
variants:
  - code: |
      var cities = new[] { (1, "Омск"), (2, "Тула"), (3, "Уфа") };
      var people = new[] { ("Аня", 2), ("Олег", 5), ("Ира", 2), ("Петя", 1) };
      var rows = cities.GroupJoin(people, c => c.Item1, p => p.Item2, (c, list) => $"{c.Item2}:{list.Count()}");
      Console.WriteLine(string.Join(" ", rows));
    answer: "Омск:1 Тула:2 Уфа:0"
    explain: |
      `GroupJoin` даёт каждому городу группу жителей, в том числе пустую — поэтому Уфа есть в результате с нулём. Олега с несуществующим городом нет ни в одной группе.
```

```quiz
id: set-operations
type: output
prompt: Что выведет код?
code: |
  int[] a = { 5, 1, 5, 3 };
  int[] b = { 3, 4, 3 };
  Console.WriteLine(string.Join(",", a.Union(b)));
  Console.WriteLine(string.Join(",", a.Except(b)));
answer: |
  5,1,3,4
  5,1
explain: |
  `Union` выдаёт элементы обеих последовательностей без повторов в порядке первого появления. `Except` — элементы `a`, которых нет в `b`, тоже без повторов.
```

::::

::::practice

```quiz
id: frequency-task
type: code
lang: csharp
prompt: |
  Допишите метод `Frequencies` с помощью LINQ: он возвращает словарь «слово → сколько раз встретилось». Регистр не важен: ключи — слова в нижнем регистре.
starter: |
  public static class WordStats
  {
      public static Dictionary<string, int> Frequencies(string[] words)
      {
      }
  }
tests: |
  var d = WordStats.Frequencies(new[] { "Кот", "пёс", "кот", "КОТ", "ёж" });
  Assert.Equal(3, d.Count);
  Assert.Equal(3, d["кот"]);
  Assert.Equal(1, d["пёс"]);
  Assert.Equal(1, d["ёж"]);
  Assert.Equal(0, WordStats.Frequencies(new string[0]).Count);
solution: |
  public static class WordStats
  {
      public static Dictionary<string, int> Frequencies(string[] words)
      {
          return words
              .GroupBy(w => w.ToLowerInvariant())
              .ToDictionary(g => g.Key, g => g.Count());
      }
  }
explain: |
  `GroupBy` по слову в нижнем регистре собирает одинаковые слова в группы, а `ToDictionary` превращает каждую группу в пару «ключ — количество». Ключи групп уникальны, поэтому повтора ключа не будет.
variants:
  - prompt: |
      Допишите метод `TotalsByCustomer` с помощью LINQ: он возвращает словарь «клиент → сумма его заказов».
    starter: |
      public record Order(string Customer, int Total);

      public static class Sales
      {
          public static Dictionary<string, int> TotalsByCustomer(List<Order> orders)
          {
          }
      }
    tests: |
      var d = Sales.TotalsByCustomer(new List<Order> { new("Анна", 300), new("Борис", 150), new("Анна", 420) });
      Assert.Equal(2, d.Count);
      Assert.Equal(720, d["Анна"]);
      Assert.Equal(150, d["Борис"]);
      Assert.Equal(0, Sales.TotalsByCustomer(new List<Order>()).Count);
    solution: |
      public record Order(string Customer, int Total);

      public static class Sales
      {
          public static Dictionary<string, int> TotalsByCustomer(List<Order> orders)
          {
              return orders
                  .GroupBy(o => o.Customer)
                  .ToDictionary(g => g.Key, g => g.Sum(o => o.Total));
          }
      }
    explain: |
      `ToDictionary(o => o.Customer)` упал бы на втором заказе Анны. Сначала группировка, а агрегат — по каждой группе.
```

```quiz
id: join-task
type: code
lang: csharp
prompt: |
  Допишите метод `Report` с помощью LINQ: для каждого заказа, у которого есть клиент, вернуть строку `"Имя: сумма"`. Заказы с несуществующим клиентом пропустить. Порядок — по номеру заказа (`Order.Id`) по возрастанию.
starter: |
  public record Customer(int Id, string Name);
  public record Order(int Id, int CustomerId, int Total);

  public static class Orders
  {
      public static List<string> Report(List<Customer> customers, List<Order> orders)
      {
      }
  }
tests: |
  var customers = new List<Customer> { new(1, "Анна"), new(2, "Борис"), new(3, "Вера") };
  var orders = new List<Order> { new(12, 1, 420), new(10, 1, 300), new(13, 9, 50), new(11, 2, 150) };
  Assert.Equal(new List<string> { "Анна: 300", "Борис: 150", "Анна: 420" }, Orders.Report(customers, orders));
  Assert.Equal(new List<string>(), Orders.Report(customers, new List<Order>()));
solution: |
  public record Customer(int Id, string Name);
  public record Order(int Id, int CustomerId, int Total);

  public static class Orders
  {
      public static List<string> Report(List<Customer> customers, List<Order> orders)
      {
          return orders
              .OrderBy(o => o.Id)
              .Join(customers, o => o.CustomerId, c => c.Id, (o, c) => $"{c.Name}: {o.Total}")
              .ToList();
      }
  }
explain: |
  `Join` оставляет только заказы с найденным клиентом и сохраняет порядок первой последовательности, поэтому сортировку можно сделать до соединения. Можно и после, если в результат включить `o.Id`.
variants:
  - prompt: |
      Допишите метод `MostExpensive` с помощью LINQ: для каждой категории вернуть строку `"категория: название"` самого дорогого товара в ней. Категории — по алфавиту (`StringComparer.Ordinal`).
    starter: |
      public record Product(string Name, string Category, int Price);

      public static class Catalog
      {
          public static List<string> MostExpensive(List<Product> products)
          {
          }
      }
    tests: |
      var p = new List<Product>
      {
          new("Чай", "напитки", 200), new("Хлеб", "выпечка", 60), new("Кофе", "напитки", 450),
          new("Торт", "выпечка", 900), new("Сок", "напитки", 150),
      };
      Assert.Equal(new List<string> { "выпечка: Торт", "напитки: Кофе" }, Catalog.MostExpensive(p));
      Assert.Equal(new List<string>(), Catalog.MostExpensive(new List<Product>()));
    solution: |
      public record Product(string Name, string Category, int Price);

      public static class Catalog
      {
          public static List<string> MostExpensive(List<Product> products)
          {
              return products
                  .GroupBy(p => p.Category)
                  .OrderBy(g => g.Key, StringComparer.Ordinal)
                  .Select(g => $"{g.Key}: {g.MaxBy(p => p.Price)!.Name}")
                  .ToList();
          }
      }
    explain: |
      Группировка по категории, сортировка групп по ключу и `MaxBy` внутри каждой группы. Группа никогда не бывает пустой, поэтому `MaxBy` всегда находит товар.
```

::::

::::traps

- **`Min`, `Max`, `Average` пустой последовательности** обычных числовых типов бросают исключение; `Sum` и `Count` дают 0.
- **`Max(селектор)` возвращает значение, `MaxBy(селектор)` — элемент.**
- **`ToDictionary` падает на повторе ключа.** Ключи могут повторяться — `GroupBy` или `ToLookup`.
- **`Select` с коллекцией внутри даёт последовательность коллекций**, расплющивает её `SelectMany`.
- **`Join` — внутреннее соединение**: элементы без пары пропадают. Нужны все — `GroupJoin`.
- **`Union`, `Intersect`, `Except`, `Distinct` у обычных классов сравнивают ссылки**, если не переопределены `Equals` и `GetHashCode`; есть `DistinctBy` и другие `...By`.

::::

::::summary

```quiz
id: linq-operators-recall
type: recall
prompt: Какие есть агрегаты LINQ и как они ведут себя на пустой последовательности, как работают GroupBy, SelectMany и Join?
answer: |
  **Агрегаты** (немедленные): `Count`, `Sum`, `Min`, `Max`, `Average`, у всех есть форма с селектором. `MinBy`/`MaxBy` возвращают элемент, а не значение. На пустой последовательности `Count` и `Sum` дают 0, а `Min`/`Max`/`Average` обычных числовых типов бросают `InvalidOperationException` (у nullable — `null`). `Average` целых возвращает `double`. `Aggregate(начало, (acc, x) => ...)` — общая свёртка.
  **Группировка:** `GroupBy(ключ)` даёт группы `IGrouping` с `Key`, каждая — последовательность элементов; обычно дальше `Select` с агрегатом по группе. Порядок групп — по первому появлению ключа. `ToDictionary` требует уникальных ключей, `ToLookup` — «ключ → элементы», по отсутствующему ключу пусто. `SelectMany` расплющивает вложенные коллекции в одну.
  **Соединения:** `Join` — внутреннее соединение по ключам (как `INNER JOIN`), элементы без пары пропадают; `GroupJoin` даёт каждому элементу первой последовательности группу совпадений (основа `LEFT JOIN`); `Zip` — по позиции. `Union`/`Intersect`/`Except` — операции над множествами без повторов, сравнивают через `Equals`/`GetHashCode`.
```

::::

::::test

```quiz
id: test-sum-selector
type: output
part: "Агрегаты"
prompt: Что выведет код?
code: |
  var items = new[] { ("ручка", 3, 20), ("тетрадь", 2, 45), ("ластик", 5, 10) };
  Console.WriteLine(items.Sum(i => i.Item2 * i.Item3));
answer: "200"
explain: |
  Селектор считает стоимость каждой позиции: 60 + 90 + 50 = 200.
variants:
  - code: |
      var items = new[] { ("ручка", 3, 20), ("тетрадь", 2, 45), ("ластик", 5, 10) };
      Console.WriteLine(items.Max(i => i.Item2 * i.Item3));
    answer: "90"
    explain: |
      Селектор считает стоимость каждой позиции: 60, 90 и 50. `Max` возвращает наибольшее значение — 90.
```

```quiz
id: test-average-type
type: output
part: "Агрегаты"
prompt: Что выведет код?
code: |
  int[] marks = { 4, 5, 5, 3 };
  double avg = marks.Average();
  int sum = marks.Sum();
  Console.WriteLine($"{avg * 100} {sum / marks.Length}");
answer: "425 4"
explain: |
  `Average` для `int` возвращает `double` и делит без потери дробной части: 4,25. `sum / marks.Length` — деление двух `int`, нацело.
```

```quiz
id: test-minby
type: choice
part: "Агрегаты"
prompt: Нужно получить самый дешёвый товар целиком (объект Product). Какой вызов подходит лучше всего?
options:
  - "products.MinBy(p => p.Price)"
  - "products.Min(p => p.Price)"
  - "products.OrderBy(p => p.Price).Last()"
  - "products.Select(p => p.Price).First()"
answer: 0
explain: |
  `Min` с селектором вернёт только цену. `MinBy` возвращает элемент с наименьшей ценой за один проход, без сортировки.
```

```quiz
id: test-aggregate
type: output
part: "Агрегаты"
prompt: Что выведет код?
code: |
  int[] digits = { 2, 0, 2, 5 };
  int number = digits.Aggregate(0, (acc, d) => acc * 10 + d);
  Console.WriteLine(number + 1);
answer: "2026"
explain: |
  Свёртка собирает число из цифр: 0 → 2 → 20 → 202 → 2025. Затем прибавляется 1.
```

```quiz
id: test-groupby-select
type: output
part: "Группировка и SelectMany"
prompt: Что выведет код?
code: |
  var sales = new[] { ("чай", 3), ("кофе", 5), ("чай", 4), ("сок", 1), ("кофе", 2) };
  var result = sales
      .GroupBy(s => s.Item1)
      .Select(g => $"{g.Key}:{g.Sum(s => s.Item2)}")
      .OrderBy(s => s);
  Console.WriteLine(string.Join(" ", result));
answer: "кофе:7 сок:1 чай:7"
explain: |
  Группы: чай (3 + 4), кофе (5 + 2), сок (1). Строки отсортированы по алфавиту.
variants:
  - code: |
      var sales = new[] { ("чай", 3), ("кофе", 5), ("чай", 4), ("сок", 1), ("кофе", 2) };
      var result = sales
          .GroupBy(s => s.Item1)
          .Where(g => g.Count() > 1)
          .Select(g => g.Key);
      Console.WriteLine(string.Join(" ", result));
    answer: "чай кофе"
    explain: |
      `Where` после `GroupBy` фильтрует группы: остаются те, где больше одной продажи. Порядок — по первому появлению ключа.
```

```quiz
id: test-lookup-missing
type: choice
part: "Группировка и SelectMany"
prompt: |
  `var byCity = people.ToLookup(p => p.City);` Что вернёт `byCity["Москва"]`, если москвичей нет?
options:
  - "Пустую последовательность"
  - "KeyNotFoundException"
  - "null"
  - "ArgumentException"
answer: 0
explain: |
  В отличие от словаря, `ILookup` по отсутствующему ключу возвращает пустую последовательность — с ней можно сразу работать.
```

```quiz
id: test-selectmany-count
type: output
part: "Группировка и SelectMany"
prompt: Что выведет код?
code: |
  var orders = new[]
  {
      new[] { "хлеб", "молоко" },
      new string[0],
      new[] { "сыр", "хлеб", "чай" },
  };
  Console.WriteLine($"{orders.SelectMany(o => o).Count()} {orders.SelectMany(o => o).Distinct().Count()}");
answer: "5 4"
explain: |
  `SelectMany` склеивает все товары в одну последовательность из 5 элементов, пустой заказ ничего не добавляет. Без повторов — 4: хлеб встречается дважды.
```

```quiz
id: test-groupby-type
type: choice
part: "Группировка и SelectMany"
prompt: Что содержит каждый элемент результата people.GroupBy(p => p.City)?
options:
  - "Ключ Key (город) и всех людей из этого города как последовательность"
  - "Только название города"
  - "Только количество людей в городе"
  - "Первого человека из города"
answer: 0
explain: |
  Группа `IGrouping<string, Person>` — это последовательность людей с дополнительным свойством `Key`. Количество, сумму и т. п. считают уже по группе.
```

```quiz
id: test-join-lost
type: choice
part: "Соединения и операции над множествами"
prompt: Список клиентов соединили со списком заказов через Join. Что произошло с клиентами без заказов?
options:
  - "Их нет в результате: Join оставляет только пары с совпавшими ключами"
  - "Они попали в результат с null вместо заказа"
  - "Join бросил исключение"
  - "Они попали в результат с пустым заказом"
answer: 0
explain: |
  `Join` — внутреннее соединение. Чтобы сохранить всех клиентов, используют `GroupJoin`: он даёт каждому клиенту группу заказов, возможно пустую.
```

```quiz
id: test-zip
type: output
part: "Соединения и операции над множествами"
prompt: Что выведет код?
code: |
  string[] days = { "пн", "вт", "ср", "чт" };
  int[] steps = { 8000, 5000, 12000 };
  Console.WriteLine(string.Join(" ", days.Zip(steps, (d, s) => $"{d}:{s / 1000}")));
answer: "пн:8 вт:5 ср:12"
explain: |
  `Zip` соединяет элементы по позиции и останавливается на конце более короткой последовательности, поэтому четверга нет.
```

```quiz
id: test-intersect
type: output
part: "Соединения и операции над множествами"
prompt: Что выведет код?
code: |
  string[] mine = { "c#", "sql", "git", "sql" };
  string[] job = { "sql", "docker", "c#" };
  Console.WriteLine(string.Join(",", mine.Intersect(job)));
  Console.WriteLine(string.Join(",", job.Except(mine)));
answer: |
  c#,sql
  docker
explain: |
  `Intersect` — общие элементы без повторов в порядке первой последовательности. `Except` — то, что есть в `job` и чего нет в `mine`.
variants:
  - code: |
      string[] mine = { "c#", "sql", "git", "sql" };
      string[] job = { "sql", "docker", "c#" };
      Console.WriteLine(string.Join(",", mine.Union(job)));
      Console.WriteLine(mine.Concat(job).Count());
    answer: |
      c#,sql,git,docker
      7
    explain: |
      `Union` убирает повторы, в том числе внутри одной последовательности. `Concat` просто ставит последовательности подряд — 4 + 3 элемента.
```

```quiz
id: test-distinct-class
type: choice
part: "Соединения и операции над множествами"
prompt: |
  `class User { public string Email { get; set; } }` без переопределённого `Equals`. В списке два разных объекта с одинаковым Email. Что вернёт `users.Distinct().Count()`?
options:
  - "2: обычный класс сравнивается по ссылке, а объекты разные"
  - "1: Distinct сравнивает значения свойств"
  - "0"
  - "Исключение"
answer: 0
explain: |
  `Distinct` использует `Equals` и `GetHashCode`, а у класса без переопределения они сравнивают ссылки. Убрать повторы по email можно через `DistinctBy(u => u.Email)` или сделать `User` записью.
```

```quiz
id: test-iqueryable
type: choice
part: "Соединения и операции над множествами"
level: middle
prompt: Чем методы LINQ для IQueryable<T> отличаются от методов для IEnumerable<T>?
options:
  - "Они принимают деревья выражений, которые провайдер может перевести, например, в SQL"
  - "Они выполняются сразу, а не лениво"
  - "Они не поддерживают Where и Select"
  - "Ничем, это одни и те же методы"
answer: 0
explain: |
  `Where` у `IQueryable<T>` принимает `Expression<Func<T, bool>>` — лямбду в виде данных. Провайдер разбирает её и строит запрос к источнику, например SQL для базы.
```

```quiz
id: test-contains-hashset
type: choice
part: "Соединения и операции над множествами"
level: middle
prompt: |
  `orders.Where(o => bannedIds.Contains(o.CustomerId))` работает медленно: заказов и запрещённых номеров по сто тысяч, `bannedIds` — `List<int>`. Как ускорить?
options:
  - "Один раз превратить bannedIds в HashSet<int>: Contains станет O(1) вместо O(n)"
  - "Заменить Where на Select"
  - "Вызвать ToList() у orders перед Where"
  - "Отсортировать orders"
answer: 0
explain: |
  `List<T>.Contains` — линейный поиск, и он выполняется для каждого заказа. `HashSet<T>` ищет по хешу за константное время.
```

::::
