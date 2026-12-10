---
id: efcore.queries.loading
title: Загрузка связей и N+1
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 2
requires: [efcore.queries.tracking]
quickCheck: [n-plus-one, include-sql, projection-related, cartesian]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-null-nav
type: choice
prompt: "Заказы загружены через db.Orders.ToListAsync(), без Include. Чему равно order.Customer, если ленивая загрузка не настроена?"
options:
  - "null: связанные объекты сами не загружаются"
  - "Покупателю заказа, EF Core загрузит его автоматически"
  - "Будет исключение при обращении"
  - "Пустому объекту Customer"
answer: 0
explain: |
  EF Core загружает только то, что попросили. Навигационное свойство останется `null`, если покупатель не был загружен этим контекстом раньше.
```

::::

::::part Include и способы загрузки

### Навигации не загружаются сами

```csharp
var orders = await db.Orders.ToListAsync();
Console.WriteLine(orders[0].Customer?.Name);  // null
```

В SQL ушёл `SELECT … FROM orders` — про покупателей запрос ничего не знает. Есть три способа получить связанные данные.

### 1. Жадная загрузка: Include

```csharp
var orders = await db.Orders
    .Include(o => o.Customer)
    .Include(o => o.Lines)
        .ThenInclude(l => l.Product)
    .ToListAsync();
```

`Include` добавляет в запрос `JOIN`, и всё приходит **одним запросом**. `ThenInclude` спускается на уровень глубже: строки заказа, а у них — товары. В `Include` можно фильтровать коллекцию: `Include(o => o.Lines.Where(l => l.Quantity > 0))`.

### 2. Явная загрузка

```csharp
var order = await db.Orders.FindAsync(id);
await db.Entry(order!).Collection(o => o.Lines).LoadAsync();
await db.Entry(order!).Reference(o => o.Customer).LoadAsync();
```

Отдельный запрос, когда связь нужна не всегда — например, только при определённом условии.

### 3. Ленивая загрузка

С пакетом `Microsoft.EntityFrameworkCore.Proxies` и `UseLazyLoadingProxies()` навигации, объявленные `virtual`, загружаются **при первом обращении**. Удобно, но запросы становятся невидимыми: каждое обращение к свойству может уйти в базу. Плюс ленивая загрузка не работает после того, как контекст освобождён. В Web API её обычно не используют.

### Связи и уже загруженные объекты

Контекст сам связывает объекты, которые отслеживает: если покупатель 7 уже загружен, то `order.Customer` у его заказов заполнится и без `Include` (fix-up). Полагаться на это не стоит — результат зависит от того, что запрашивали раньше.

```quiz
id: include-sql
type: choice
prompt: "Сколько SQL-запросов выполнит db.Orders.Include(o => o.Customer).ToListAsync() для 100 заказов?"
options:
  - "Один, с JOIN покупателей"
  - "101: заказы и по запросу на каждого покупателя"
  - "Два: заказы и все покупатели"
  - "Сто"
answer: 0
explain: |
  `Include` по ссылке на одну сущность превращается в `JOIN` в том же запросе.
variants:
  - prompt: Чем ThenInclude отличается от Include?
    options:
      - "ThenInclude загружает связь следующего уровня — у объектов, загруженных предыдущим Include"
      - "ThenInclude выполняет отдельный запрос"
      - "Ничем, это синонимы"
      - "ThenInclude загружает связи лениво"
    explain: |
      `Include(o => o.Lines).ThenInclude(l => l.Product)` — строки заказа, а у каждой строки товар.
```

```quiz
id: lazy-quiz
type: choice
prompt: Чем опасна ленивая загрузка?
options:
  - "Обращение к навигации незаметно выполняет запрос, и в цикле их легко набрать сотни"
  - "Она загружает всю базу при старте"
  - "Она не поддерживает PostgreSQL"
  - "Она отключает отслеживание изменений"
answer: 0
explain: |
  Код выглядит как обычное обращение к свойству, а на деле это запрос к базе.
```

::::

::::part Проблема N+1

### Один запрос превращается в сотню

```csharp
var orders = await db.Orders.ToListAsync();          // 1 запрос
foreach (var order in orders)
{
    var customer = await db.Customers
        .FirstAsync(c => c.Id == order.CustomerId);  // +1 на каждый заказ
    Console.WriteLine($"{order.Id}: {customer.Name}");
}
```

Для 100 заказов это **101 запрос**: один за списком и по одному на каждый элемент. Это и есть **N+1**. На локальной базе незаметно, в production каждый запрос — сетевой круг в несколько миллисекунд, и страница грузится секунды. С ленивой загрузкой то же самое происходит неявно: `order.Customer.Name` в цикле.

### Как найти

- включить логирование SQL (`LogTo(Console.WriteLine)` или категория `Microsoft.EntityFrameworkCore.Database.Command`) и посмотреть, сколько запросов на один HTTP-запрос;
- признак в коде — запрос к базе или ленивая навигация **внутри цикла**.

### Как исправить

1. `Include` — всё одним запросом.
2. Проекция — сразу нужные поля связанных таблиц (следующая часть).
3. Пакетная загрузка — один запрос за всеми связанными по списку ключей:

```csharp
var ids = orders.Select(o => o.CustomerId).Distinct().ToList();
var customers = await db.Customers
    .Where(c => ids.Contains(c.Id))  // WHERE id = ANY(@ids)
    .ToDictionaryAsync(c => c.Id);
```

Итого два запроса при любом числе заказов.

```quiz
id: n-plus-one
type: choice
prompt: Код загружает 50 статей, а в цикле для каждой выполняет запрос за её автором. Сколько запросов уйдёт в базу?
options:
  - "51"
  - "2"
  - "1"
  - "50"
answer: 0
explain: |
  Один запрос за списком и по одному на каждый элемент — классический N+1. Исправляется `Include`, проекцией или одним запросом по списку ключей.
variants:
  - prompt: "Включена ленивая загрузка. Код загружает 20 заказов и в foreach печатает order.Customer.Name. Покупатели у всех заказов разные. Сколько запросов выполнится?"
    options:
      - "21: каждое первое обращение к Customer загружает покупателя отдельно"
      - "1"
      - "2"
      - "20"
    explain: |
      Ленивая загрузка прячет N+1 за обращением к свойству.
```

```quiz
id: batch-quiz
type: choice
prompt: Как загрузить покупателей для списка из 200 заказов, не используя Include, но и без N+1?
options:
  - "Собрать ключи покупателей и выполнить один запрос с Where(c => ids.Contains(c.Id))"
  - "Вызывать Find для каждого заказа"
  - "Включить ленивую загрузку"
  - "Никак, без Include это невозможно"
answer: 0
explain: |
  `Contains` по списку переводится в `WHERE id = ANY(...)` или `IN (...)` — один запрос на всех.
```

::::

::::part Проекции и большие выборки

### Проекция вместо Include

Для чтения чаще всего не нужны целые сущности:

```csharp
var list = await db.Orders
    .Select(o => new OrderDto(
        o.Id,
        o.Customer.Name,
        o.Lines.Count,
        o.Lines.Sum(l => l.Price * l.Quantity)))
    .ToListAsync();
```

EF Core сам построит `JOIN` и подзапросы — `Include` не нужен, навигации внутри `Select` переводятся в SQL. Выбираются только нужные столбцы, объекты не отслеживаются.

### Декартов взрыв

`Include` нескольких **коллекций** одного уровня в одном запросе перемножает строки:

```csharp
db.Orders.Include(o => o.Lines).Include(o => o.Payments)
```

Заказ с 10 строками и 5 платежами вернётся из базы **50 строками** — каждая строка заказа в паре с каждым платежом, а столбцы заказа повторяются в каждой. На больших коллекциях это мегабайты дублей.

### AsSplitQuery

```csharp
db.Orders
    .Include(o => o.Lines)
    .Include(o => o.Payments)
    .AsSplitQuery()
    .ToListAsync();
```

EF Core выполнит **отдельный запрос на каждую коллекцию** (заказы, строки, платежи) и соберёт граф в памяти. Строк возвращается 1 + 10 + 5 вместо 50. Цена: несколько обращений к базе, и без транзакции с подходящим уровнем изоляции данные между запросами могут измениться. Включить для всего контекста — `UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)`.

:::level middle

### Include и пагинация

`Skip`/`Take` вместе с `Include` коллекции в одном запросе EF Core оборачивает в подзапрос: сначала выбираются заказы страницы, потом к ним присоединяются строки. Без `OrderBy` порядок, а значит и состав страницы, не определён, — EF Core предупреждает об этом. С `AsSplitQuery` сортировка тем более обязательна: каждый запрос должен выбрать те же заказы.

### Глобальные фильтры и Include

Фильтр запросов (`HasQueryFilter`, например «не удалённые») применяется и к связанным данным в `Include`. Если обязательная связь указывает на отфильтрованную сущность, `INNER JOIN` уберёт и основную строку — EF Core предупреждает об этом при построении модели.

```quiz
id: split-consistency
type: choice
prompt: Чем рискует запрос с AsSplitQuery по сравнению с одним большим запросом?
options:
  - "Между отдельными запросами данные могут измениться, и граф окажется несогласованным"
  - "Он всегда медленнее"
  - "Он не поддерживает Include"
  - "Он отключает отслеживание"
answer: 0
explain: |
  Один SQL-запрос видит один снимок данных. Несколько запросов вне транзакции — разные снимки.
```

:::

```quiz
id: projection-related
type: choice
prompt: "Нужен список заказов с именем покупателя. Что выгоднее для чтения?"
options:
  - "Select в DTO с o.Customer.Name — EF Core сам построит JOIN и выберет только нужные столбцы"
  - "Include(o => o.Customer) и маппинг в памяти — проекция не умеет обращаться к навигациям"
  - "Загрузить заказы и покупателей двумя ToList и соединить в C#"
  - "Включить ленивую загрузку"
answer: 0
explain: |
  Навигации внутри `Select` переводятся в SQL. `Include` для этого не нужен, а целые сущности тянут лишние столбцы и отслеживание.
```

```quiz
id: cartesian
type: choice
prompt: Заказ с 8 строками и 3 платежами загружается через Include(o => o.Lines).Include(o => o.Payments) одним запросом. Сколько строк вернёт база для этого заказа?
options:
  - "24"
  - "11"
  - "12"
  - "1"
answer: 0
explain: |
  Две коллекции одного уровня в одном `JOIN` перемножаются: 8 × 3. С `AsSplitQuery` было бы 1 + 8 + 3 строк в трёх запросах.
variants:
  - prompt: Что делает AsSplitQuery?
    options:
      - "Загружает каждую коллекцию из Include отдельным запросом и собирает граф в памяти"
      - "Делит результат на страницы"
      - "Выполняет запрос параллельно на нескольких серверах"
      - "Отключает Include"
    explain: |
      Это убирает декартов взрыв ценой нескольких обращений к базе.
```

::::

::::practice

```quiz
id: batch-task
type: code
lang: csharp
prompt: |
  Допишите `OrderReport.Build`. `FakeDb` считает запросы: `Orders()` — один запрос, `CustomersByIds(ids)` — один запрос за всеми покупателями из списка (неизвестные ключи пропускаются). Верните строки `"<orderId>: <имя покупателя>"` в порядке заказов; если покупателя нет — `"<orderId>: ?"`. Используйте **не больше двух** запросов, ключи в `CustomersByIds` передавайте без повторов.
starter: |
  public record Order(int Id, int CustomerId);
  public record Customer(int Id, string Name);

  public class FakeDb
  {
      private readonly List<Order> _orders;
      private readonly List<Customer> _customers;

      public FakeDb(List<Order> orders, List<Customer> customers)
      {
          _orders = orders;
          _customers = customers;
      }

      public int Queries { get; private set; }
      public List<int> LastIds { get; private set; } = new();

      public List<Order> Orders()
      {
          Queries++;
          return _orders.ToList();
      }

      public List<Customer> CustomersByIds(List<int> ids)
      {
          Queries++;
          LastIds = ids.ToList();
          return _customers.Where(c => ids.Contains(c.Id)).ToList();
      }
  }

  public static class OrderReport
  {
      public static List<string> Build(FakeDb db)
      {
      }
  }
tests: |
  var orders = new List<Order>();
  for (int i = 1; i <= 100; i++) orders.Add(new Order(i, i % 3 == 0 ? 99 : i % 5));
  var db = new FakeDb(orders, new List<Customer>
  {
      new(0, "Zoe"), new(1, "Ann"), new(2, "Bob"), new(3, "Cid"), new(4, "Dan"),
  });

  var lines = OrderReport.Build(db);
  Assert.Equal(100, lines.Count);
  Assert.Equal("1: Ann", lines[0]);
  Assert.Equal("3: ?", lines[2]);
  Assert.Equal("5: Zoe", lines[4]);
  Assert.Equal("100: Zoe", lines[99]);
  Assert.True(db.Queries <= 2);
  Assert.Equal(db.LastIds.Distinct().Count(), db.LastIds.Count);

  var empty = new FakeDb(new List<Order>(), new List<Customer>());
  Assert.Equal(new List<string>(), OrderReport.Build(empty));
  Assert.True(empty.Queries <= 2);
solution: |
  public record Order(int Id, int CustomerId);
  public record Customer(int Id, string Name);

  public class FakeDb
  {
      private readonly List<Order> _orders;
      private readonly List<Customer> _customers;

      public FakeDb(List<Order> orders, List<Customer> customers)
      {
          _orders = orders;
          _customers = customers;
      }

      public int Queries { get; private set; }
      public List<int> LastIds { get; private set; } = new();

      public List<Order> Orders()
      {
          Queries++;
          return _orders.ToList();
      }

      public List<Customer> CustomersByIds(List<int> ids)
      {
          Queries++;
          LastIds = ids.ToList();
          return _customers.Where(c => ids.Contains(c.Id)).ToList();
      }
  }

  public static class OrderReport
  {
      public static List<string> Build(FakeDb db)
      {
          var orders = db.Orders();
          var ids = orders.Select(o => o.CustomerId).Distinct().ToList();
          var names = db.CustomersByIds(ids).ToDictionary(c => c.Id, c => c.Name);
          return orders
              .Select(o => $"{o.Id}: {(names.TryGetValue(o.CustomerId, out var n) ? n : "?")}")
              .ToList();
      }
  }
explain: |
  Вместо запроса на каждый заказ — один запрос за всеми нужными покупателями и словарь для поиска в памяти. Число запросов больше не зависит от числа заказов: так работает пакетная загрузка и так `AsSplitQuery` загружает коллекции.
variants:
  - prompt: |
      Допишите `GraphBuilder.Build` — сборку графа из плоского результата `JOIN`, как делает EF Core для `Include` коллекции. Каждая строка `Row` — заказ и одна его строка; у заказа без строк `LineId` и `Product` равны `null`. Верните заказы в порядке первого появления, у каждого — строки в порядке появления, без повторов по `LineId` (строки дублируются, когда в запросе есть ещё одна коллекция).
    starter: |
      public record Row(int OrderId, string Customer, int? LineId, string? Product);
      public record Line(int Id, string Product);

      public class OrderNode
      {
          public int Id { get; init; }
          public string Customer { get; init; } = "";
          public List<Line> Lines { get; } = new();
      }

      public static class GraphBuilder
      {
          public static List<OrderNode> Build(List<Row> rows)
          {
          }
      }
    tests: |
      var rows = new List<Row>
      {
          new(2, "Bob", 20, "Milk"),
          new(1, "Ann", 10, "Tea"),
          new(2, "Bob", 21, "Bread"),
          new(1, "Ann", 10, "Tea"),
          new(3, "Cid", null, null),
          new(2, "Bob", 20, "Milk"),
          new(1, "Ann", 11, "Cake"),
      };
      var orders = GraphBuilder.Build(rows);
      Assert.Equal(new List<int> { 2, 1, 3 }, orders.Select(o => o.Id).ToList());
      Assert.Equal("Bob", orders[0].Customer);
      Assert.Equal(new List<string> { "Milk", "Bread" }, orders[0].Lines.Select(l => l.Product).ToList());
      Assert.Equal(new List<int> { 10, 11 }, orders[1].Lines.Select(l => l.Id).ToList());
      Assert.Equal(0, orders[2].Lines.Count);
      Assert.Equal(0, GraphBuilder.Build(new List<Row>()).Count);
    solution: |
      public record Row(int OrderId, string Customer, int? LineId, string? Product);
      public record Line(int Id, string Product);

      public class OrderNode
      {
          public int Id { get; init; }
          public string Customer { get; init; } = "";
          public List<Line> Lines { get; } = new();
      }

      public static class GraphBuilder
      {
          public static List<OrderNode> Build(List<Row> rows)
          {
              var result = new List<OrderNode>();
              var byId = new Dictionary<int, OrderNode>();
              var seen = new Dictionary<int, HashSet<int>>();
              foreach (var r in rows)
              {
                  if (!byId.TryGetValue(r.OrderId, out var order))
                  {
                      order = new OrderNode { Id = r.OrderId, Customer = r.Customer };
                      byId[r.OrderId] = order;
                      seen[r.OrderId] = new HashSet<int>();
                      result.Add(order);
                  }
                  if (r.LineId is int lineId && seen[r.OrderId].Add(lineId))
                      order.Lines.Add(new Line(lineId, r.Product ?? ""));
              }
              return result;
          }
      }
    explain: |
      `JOIN` повторяет столбцы заказа в каждой строке, поэтому EF Core собирает граф по ключам: один объект на заказ и уникальные дочерние элементы. `LEFT JOIN` даёт заказ без строк с `null` в столбцах строки. Дубли при двух коллекциях — тот самый декартов взрыв.
```

```quiz
id: rows-task
type: code
lang: csharp
prompt: |
  Допишите `RowEstimate` — сравнение одного запроса с `Include` двух коллекций и `AsSplitQuery`. На вход — список заказов, у каждого число строк `Lines` и платежей `Payments`. `SingleQuery`: заказ даёт `max(1, Lines) · max(1, Payments)` строк (`LEFT JOIN` возвращает заказ и без дочерних). `SplitQuery`: сумма — по строке на заказ, плюс все строки, плюс все платежи. Оба метода возвращают `long`.
starter: |
  public record OrderShape(int Lines, int Payments);

  public static class RowEstimate
  {
      public static long SingleQuery(List<OrderShape> orders)
      {
      }

      public static long SplitQuery(List<OrderShape> orders)
      {
      }
  }
tests: |
  var orders = new List<OrderShape> { new(10, 5), new(0, 0), new(3, 0), new(0, 4) };
  Assert.Equal(58L, RowEstimate.SingleQuery(orders));
  Assert.Equal(26L, RowEstimate.SplitQuery(orders));

  var big = new List<OrderShape>();
  for (int i = 0; i < 1000; i++) big.Add(new OrderShape(100_000, 100_000));
  Assert.Equal(10_000_000_000_000L, RowEstimate.SingleQuery(big));
  Assert.Equal(200_001_000L, RowEstimate.SplitQuery(big));
  Assert.Equal(0L, RowEstimate.SingleQuery(new List<OrderShape>()));
solution: |
  public record OrderShape(int Lines, int Payments);

  public static class RowEstimate
  {
      public static long SingleQuery(List<OrderShape> orders)
      {
          long total = 0;
          foreach (var o in orders)
              total += (long)Math.Max(1, o.Lines) * Math.Max(1, o.Payments);
          return total;
      }

      public static long SplitQuery(List<OrderShape> orders)
      {
          long total = 0;
          foreach (var o in orders)
              total += 1L + o.Lines + o.Payments;
          return total;
      }
  }
explain: |
  Одна коллекция растит число строк линейно, две — перемножаются. Обратите внимание на `(long)` перед умножением: `100 000 · 100 000` не помещается в `int`.
variants:
  - prompt: |
      Допишите `QueryLog.FindNPlusOne` — поиск N+1 в журнале SQL одного HTTP-запроса. Шаблон запроса — текст, в котором каждое число заменено на `?` (число — подряд идущие цифры). Верните шаблоны, которые встретились **не меньше** `threshold` раз, в порядке первого появления, в виде `"<шаблон> x<число повторов>"`.
    starter: |
      public static class QueryLog
      {
          public static List<string> FindNPlusOne(List<string> log, int threshold)
          {
          }
      }
    tests: |
      var log = new List<string>
      {
          "SELECT * FROM orders WHERE created_at > '2026'",
          "SELECT * FROM customers WHERE id = 7",
          "SELECT * FROM lines WHERE order_id = 1",
          "SELECT * FROM customers WHERE id = 12",
          "SELECT * FROM lines WHERE order_id = 2",
          "SELECT * FROM customers WHERE id = 7",
          "SELECT count(*) FROM orders",
      };
      Assert.Equal(new List<string>
      {
          "SELECT * FROM customers WHERE id = ? x3",
          "SELECT * FROM lines WHERE order_id = ? x2",
      }, QueryLog.FindNPlusOne(log, 2));
      Assert.Equal(new List<string> { "SELECT * FROM customers WHERE id = ? x3" }, QueryLog.FindNPlusOne(log, 3));
      Assert.Equal(new List<string>(), QueryLog.FindNPlusOne(new List<string>(), 2));
    solution: |
      public static class QueryLog
      {
          public static List<string> FindNPlusOne(List<string> log, int threshold)
          {
              var order = new List<string>();
              var counts = new Dictionary<string, int>();
              foreach (var sql in log)
              {
                  var shape = Normalize(sql);
                  if (counts.TryGetValue(shape, out var c)) counts[shape] = c + 1;
                  else { counts[shape] = 1; order.Add(shape); }
              }
              return order.Where(s => counts[s] >= threshold).Select(s => $"{s} x{counts[s]}").ToList();
          }

          private static string Normalize(string sql)
          {
              var sb = new System.Text.StringBuilder();
              for (int i = 0; i < sql.Length; i++)
              {
                  if (char.IsAsciiDigit(sql[i]))
                  {
                      sb.Append('?');
                      while (i + 1 < sql.Length && char.IsAsciiDigit(sql[i + 1])) i++;
                  }
                  else sb.Append(sql[i]);
              }
              return sb.ToString();
          }
      }
    explain: |
      Так N+1 ищут на практике: одинаковый запрос с разными параметрами повторяется десятки раз за один HTTP-запрос. EF Core и так отправляет значения параметрами, поэтому в его журнале шаблоны видны сразу.
```

::::

::::traps

- **Навигации не загружаются сами**: без `Include`, явной или ленивой загрузки там `null`.
- **Запрос в цикле — N+1**: 1 запрос за списком + N за связями.
- **Ленивая загрузка прячет N+1** за обращением к свойству.
- **Проекции не нужен `Include`**: навигации внутри `Select` переводятся в SQL.
- **Две коллекции в одном `Include`-запросе перемножают строки** — `AsSplitQuery`.
- **Split query — несколько снимков данных** и обязательная сортировка при пагинации.

::::

::::summary

```quiz
id: loading-recall
type: recall
prompt: Как EF Core загружает связанные данные и как избежать N+1?
answer: |
  **Способы:** жадная `Include`/`ThenInclude` (JOIN одним запросом, можно фильтровать коллекцию); явная `Entry(...).Collection/Reference(...).Load`; ленивая (прокси, `virtual`, запрос при обращении — незаметные запросы, не работает после освобождения контекста). Fix-up связывает уже отслеживаемые объекты.
  **N+1:** запрос за списком + по запросу на элемент (в цикле или ленивой навигацией). Искать по логам SQL. Лечить `Include`, проекцией или одним запросом по списку ключей (`Contains` → `ANY`).
  **Проекции:** `Select` в DTO с навигациями — JOIN строится сам, только нужные столбцы, без отслеживания.
  **Декартов взрыв:** несколько коллекций одного уровня перемножают строки → `AsSplitQuery` (запрос на коллекцию; разные снимки данных, нужна сортировка).
  **Middle:** Include + Skip/Take — подзапрос, обязательный OrderBy; глобальные фильтры действуют и в Include.
```

::::

::::test

```quiz
id: test-no-include
type: choice
part: "Include и способы загрузки"
prompt: Как получить заказы вместе с их строками и товарами в каждой строке одним запросом?
options:
  - "Include(o => o.Lines).ThenInclude(l => l.Product)"
  - "Include(o => o.Product)"
  - "ThenInclude(o => o.Lines).Include(l => l.Product)"
  - "AsNoTracking()"
answer: 0
explain: |
  `ThenInclude` продолжает цепочку от коллекции, указанной в предыдущем `Include`.
```

```quiz
id: test-explicit
type: choice
part: "Include и способы загрузки"
prompt: Что делает db.Entry(order).Collection(o => o.Lines).Load()?
options:
  - "Отдельным запросом загружает строки уже полученного заказа"
  - "Удаляет строки заказа"
  - "Включает ленивую загрузку"
  - "Сбрасывает изменения строк"
answer: 0
explain: |
  Это явная загрузка: связь подгружается, только когда она действительно понадобилась.
```

```quiz
id: test-lazy-disposed
type: choice
part: "Include и способы загрузки"
prompt: Включена ленивая загрузка. Заказ получен в методе, контекст освобождён, затем код обращается к order.Lines. Что произойдёт?
options:
  - "Ошибка: ленивая загрузка требует живого контекста"
  - "Строки загрузятся как обычно"
  - "Вернётся пустая коллекция без запроса, это гарантировано"
  - "Контекст создастся заново автоматически"
answer: 0
explain: |
  Прокси загружает связь через контекст, который его создал. После `Dispose` загружать нечем.
```

```quiz
id: test-fixup
type: choice
part: "Include и способы загрузки"
prompt: В контексте уже отслеживается покупатель 7. Затем без Include загружены его заказы. Чему равно order.Customer?
options:
  - "Отслеживаемому покупателю 7: контекст сам связывает загруженные объекты"
  - "null, потому что не было Include"
  - "Новому объекту покупателя"
  - "Будет исключение"
answer: 0
explain: |
  Это fix-up. Полагаться на него не стоит: результат зависит от того, что этот контекст загружал раньше.
```

```quiz
id: test-n1-count
type: choice
part: "Проблема N+1"
prompt: Метод получает 30 пользователей и в цикле для каждого выполняет запрос его последних заказов. Сколько запросов будет?
options:
  - "31"
  - "1"
  - "2"
  - "60"
answer: 0
explain: |
  Один запрос за пользователями и 30 за заказами — N+1.
```

```quiz
id: test-n1-detect
type: choice
part: "Проблема N+1"
prompt: Как проще всего заметить N+1 в работающем приложении?
options:
  - "Включить логирование SQL-команд EF Core и посчитать запросы на один HTTP-запрос"
  - "Посмотреть на размер базы"
  - "Посмотреть на число таблиц в модели"
  - "Никак, только профилировщиком памяти"
answer: 0
explain: |
  Десятки одинаковых запросов с разными параметрами на один вызов API — верный признак.
```

```quiz
id: test-contains
type: choice
part: "Проблема N+1"
prompt: Во что EF Core для PostgreSQL переводит Where(c => ids.Contains(c.Id)), где ids — список в памяти?
options:
  - "В условие по списку значений: id = ANY(@ids) или IN (...)"
  - "В отдельный запрос на каждый элемент"
  - "Ни во что: фильтр выполнится в памяти"
  - "В JOIN с временной таблицей на диске"
answer: 0
explain: |
  Поэтому пакетная загрузка обходится одним запросом.
```

```quiz
id: test-projection-nav
type: choice
part: "Проекции и большие выборки"
prompt: "db.Orders.Select(o => new { o.Id, o.Customer.Name }).ToListAsync() без Include. Что будет с именем покупателя?"
options:
  - "Оно будет заполнено: EF Core добавит JOIN сам"
  - "null, потому что нет Include"
  - "Исключение"
  - "Покупатель загрузится лениво"
answer: 0
explain: |
  Внутри проекции навигации переводятся в SQL. `Include` влияет только на загрузку целых сущностей.
```

```quiz
id: test-cartesian-cause
type: choice
part: "Проекции и большие выборки"
prompt: Почему Include двух коллекций одного уровня в одном запросе может вернуть огромное число строк?
options:
  - "JOIN двух коллекций даёт все пары их элементов для каждого родителя"
  - "EF Core загружает коллекции дважды"
  - "PostgreSQL не умеет JOIN по двум таблицам"
  - "Include отключает WHERE"
answer: 0
explain: |
  10 строк и 10 платежей — уже 100 строк результата на один заказ, и столбцы заказа повторяются в каждой.
```

```quiz
id: test-split-count
type: choice
part: "Проекции и большие выборки"
prompt: Сколько SQL-запросов выполнит db.Orders.Include(o => o.Lines).Include(o => o.Payments).AsSplitQuery().ToList()?
options:
  - "Три: заказы, строки, платежи"
  - "Один"
  - "Два"
  - "По одному на каждый заказ"
answer: 0
explain: |
  По запросу на основную выборку и на каждую коллекцию — независимо от числа заказов.
```

```quiz
id: test-one-to-one-include
type: choice
part: "Проекции и большие выборки"
prompt: Есть ли декартов взрыв у db.Orders.Include(o => o.Customer).Include(o => o.Lines)?
options:
  - "Нет: покупатель у заказа один, умножения не происходит"
  - "Да, всегда при двух Include"
  - "Да, если покупателей больше одного"
  - "Нет, потому что Include всегда выполняет отдельные запросы"
answer: 0
explain: |
  Перемножаются только коллекции. Ссылка на одну сущность добавляет столбцы, но не строки.
```

```quiz
id: test-paging-order
type: choice
part: "Проекции и большие выборки"
level: middle
prompt: Почему запрос с Include коллекции, Skip/Take и AsSplitQuery обязан иметь OrderBy?
options:
  - "Каждый из отдельных запросов должен выбрать те же строки страницы, а без сортировки порядок не определён"
  - "Без OrderBy EF Core не умеет генерировать LIMIT"
  - "OrderBy включает отслеживание"
  - "Это требование только SQL Server"
answer: 0
explain: |
  Без детерминированной сортировки запрос строк может получить заказы другой страницы.
```

```quiz
id: test-filter-include
type: choice
part: "Проекции и большие выборки"
level: middle
prompt: "У Customer задан глобальный фильтр !IsDeleted. Обязательная связь Order → Customer, запрос db.Orders.Include(o => o.Customer). Что будет с заказами удалённых покупателей?"
options:
  - "Они пропадут из результата: INNER JOIN с отфильтрованным покупателем убирает строку заказа"
  - "Они вернутся с Customer = null"
  - "Они вернутся с удалённым покупателем"
  - "Будет исключение"
answer: 0
explain: |
  Фильтр действует и на `Include`. EF Core предупреждает о таком сочетании при построении модели.
```

::::
