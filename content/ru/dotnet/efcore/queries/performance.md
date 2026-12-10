---
id: efcore.queries.performance
title: Производительность и сырой SQL
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 3
requires: [efcore.queries.loading]
quickCheck: [execute-update, fromsql-injection, keyset-vs-offset, dapper-when]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-bulk-delete
type: choice
prompt: "Нужно удалить 100 000 устаревших записей журнала. Что не так с загрузкой их через ToList и вызовом RemoveRange + SaveChanges?"
options:
  - "Все строки сначала загружаются в память и отслеживаются, а потом удаляются отдельными командами"
  - "RemoveRange не умеет удалять больше 1000 объектов"
  - "SaveChanges не удаляет строки"
  - "Ничего, это самый быстрый способ"
answer: 0
explain: |
  Для удаления данные из базы вообще не нужны. Одна команда `DELETE … WHERE` сделала бы то же самое без загрузки.
```

::::

::::part Быстрые запросы

### Читайте меньше

Большая часть проблем с производительностью EF Core — лишние данные и лишние запросы. Базовый набор:

- **`AsNoTracking`** для запросов только на чтение.
- **Проекции** `Select` в DTO вместо целых сущностей: меньше столбцов и никакого отслеживания.
- **Фильтр, сортировка и `Take` до выполнения** — чтобы они попали в SQL.
- **Никаких N+1**: `Include`, проекции или пакетная загрузка.
- **Async-методы с `CancellationToken`**, чтобы не держать поток во время ожидания базы.

### Массовые изменения: ExecuteUpdate и ExecuteDelete

С EF Core 7 есть команды, которые выполняются **сразу в базе**, без загрузки и без `SaveChanges`:

```csharp
await db.Logs
    .Where(l => l.CreatedAt < cutoff)
    .ExecuteDeleteAsync(ct);  // DELETE FROM logs WHERE created_at < @cutoff

await db.Products
    .Where(p => p.CategoryId == 5)
    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, p => p.Price * 1.1m), ct);
```

Возвращают число затронутых строк. Важно:

- отслеживаемые объекты в контексте **не обновляются** — в памяти останутся старые значения;
- это отдельная команда, а не часть `SaveChanges`: для атомарности с другими изменениями нужна явная транзакция;
- перехватчики `SaveChanges` и логика в переопределённом `SaveChanges` (аудит, мягкое удаление) **не срабатывают**.

### Пагинация: OFFSET и keyset

`Skip(10000).Take(20)` превращается в `OFFSET 10000 LIMIT 20`, и базе приходится пройти и отбросить 10 000 строк. Чем дальше страница, тем медленнее. К тому же при вставке новых строк между запросами записи «съезжают» между страницами.

**Keyset-пагинация** (по ключу) продолжает с последнего показанного значения:

```csharp
var page = await db.Orders
    .Where(o => o.CreatedAt < lastCreatedAt
             || (o.CreatedAt == lastCreatedAt && o.Id < lastId))
    .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
    .Take(20)
    .ToListAsync(ct);
```

С индексом по `(created_at, id)` каждая страница берётся одинаково быстро. Второй столбец (`Id`) нужен, чтобы порядок был однозначным при одинаковых датах. Минус — нельзя перейти сразу на страницу 500, только «следующая».

```quiz
id: execute-update
type: choice
prompt: "Заказ 42 загружен в контекст со Status = \"new\". Затем выполнили db.Orders.Where(o => o.Id == 42).ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, \"paid\")). Чему равен Status у загруженного объекта?"
options:
  - "\"new\": ExecuteUpdate меняет строку в базе, но не отслеживаемые объекты"
  - "\"paid\": контекст обновится автоматически"
  - "null"
  - "Будет исключение конкурентности"
answer: 0
explain: |
  `ExecuteUpdate` и `ExecuteDelete` работают мимо трекера изменений. Объект в памяти устарел.
variants:
  - prompt: Чем ExecuteDeleteAsync лучше загрузки строк и RemoveRange при удалении тысяч записей?
    options:
      - "Выполняется одной командой DELETE в базе, без загрузки и отслеживания строк"
      - "Он ещё и сохраняет копию удалённых строк"
      - "Он вызывает SaveChanges автоматически"
      - "Ничем, это одно и то же"
    explain: |
      `RemoveRange` требует сначала загрузить объекты, а потом отправляет `DELETE` для каждого.
```

```quiz
id: keyset-vs-offset
type: choice
prompt: Почему Skip(100000).Take(20) медленный даже с индексом?
options:
  - "OFFSET заставляет базу пройти и отбросить 100 000 строк перед тем, как вернуть 20"
  - "EF Core загружает все строки и пропускает их в памяти"
  - "Take не переводится в SQL"
  - "Индексы не работают с ORDER BY"
answer: 0
explain: |
  Keyset-пагинация (`WHERE (created_at, id) < (@last…) ORDER BY … LIMIT 20`) сразу переходит к нужному месту по индексу.
variants:
  - prompt: Зачем в keyset-пагинации по дате создания добавляют Id в сортировку и условие?
    options:
      - "Чтобы порядок был однозначным: у нескольких записей может быть одинаковая дата"
      - "Без Id запрос не скомпилируется"
      - "Чтобы EF Core включил отслеживание"
      - "Id нужен только для SQL Server"
    explain: |
      Иначе записи с одинаковой датой на границе страницы могут пропасть или повториться.
```

::::

::::part Сырой SQL

### Когда LINQ не хватает

Иногда нужен SQL, который LINQ не выражает: оконные функции, `FOR UPDATE`, рекурсивные CTE, полнотекстовый поиск. EF Core умеет выполнять сырой SQL.

### FromSql: безопасная интерполяция

```csharp
var orders = await db.Orders
    .FromSql($"SELECT * FROM orders WHERE customer_id = {customerId}")
    .Where(o => o.Total > 100)
    .ToListAsync();
```

Выглядит как интерполяция строки, но это не так. Метод принимает `FormattableString`: текст с местами для значений и **отдельно** сами значения. EF Core превращает каждое `{…}` в параметр `@p0`, а значение отправляет отдельно. SQL-инъекция невозможна. Результат — обычный `IQueryable`: к нему можно дописать `Where`, `Include`.

### FromSqlRaw: строка как есть

```csharp
// УЯЗВИМО: значение вклеено в текст запроса
db.Orders.FromSqlRaw("SELECT * FROM orders WHERE status = '" + status + "'");

// безопасно: явный параметр
db.Orders.FromSqlRaw("SELECT * FROM orders WHERE status = {0}", status);
```

`FromSqlRaw` получает **готовую строку**. Если собрать её конкатенацией или интерполяцией `$"..."` в переменную, значение станет частью SQL. Ввод `' OR '1'='1` вернёт все заказы, а что похуже — удалит таблицу. `FromSqlRaw` нужен, когда меняется сама структура запроса (например, имя столбца сортировки), — и тогда такие части берутся только из белого списка.

### Команды и произвольные результаты

- `db.Database.ExecuteSql($"UPDATE … WHERE id = {id}")` — команда без результата, тоже с параметрами.
- `db.Database.SqlQuery<T>($"SELECT …")` — результат в любой тип, не только в сущность модели.

### Dapper

**Dapper** — микро-ORM: выполняет SQL и раскладывает строки по свойствам объектов, больше ничего. Нет отслеживания, миграций, LINQ.

```csharp
var orders = await connection.QueryAsync<OrderDto>(
    "SELECT id, total FROM orders WHERE customer_id = @CustomerId",
    new { CustomerId = id });
```

Его выбирают для сложных отчётных запросов и горячих путей чтения, где важен полный контроль над SQL. Часто живёт рядом с EF Core: EF Core для записи и типовых запросов, Dapper — для тяжёлого чтения.

```quiz
id: fromsql-injection
type: choice
prompt: "Какой из вызовов уязвим к SQL-инъекции, если name пришёл от пользователя?"
options:
  - "db.Users.FromSqlRaw($\"SELECT * FROM users WHERE name = '{name}'\")"
  - "db.Users.FromSql($\"SELECT * FROM users WHERE name = {name}\")"
  - "db.Users.FromSqlRaw(\"SELECT * FROM users WHERE name = {0}\", name)"
  - "db.Users.Where(u => u.Name == name)"
answer: 0
explain: |
  `FromSqlRaw` получает уже готовую строку: интерполяция вклеила значение в текст. `FromSql` с интерполяцией и `FromSqlRaw` с `{0}` передают значение параметром.
variants:
  - prompt: Почему db.Orders.FromSql($"... WHERE id = {id}") безопасен, хотя похож на интерполяцию строки?
    options:
      - "Метод принимает FormattableString и превращает каждое значение в параметр запроса"
      - "EF Core экранирует кавычки в строке"
      - "Он не безопасен"
      - "PostgreSQL сам проверяет запрос на инъекции"
    explain: |
      Текст и значения передаются раздельно: в SQL попадает `@p0`, а значение уходит отдельно.
```

```quiz
id: dapper-when
type: choice
prompt: Что Dapper делает, а чего не делает?
options:
  - "Выполняет SQL и сопоставляет столбцы со свойствами; не отслеживает изменения и не строит SQL из LINQ"
  - "Строит SQL из LINQ и отслеживает изменения, как EF Core"
  - "Создаёт миграции схемы"
  - "Заменяет драйвер Npgsql"
answer: 0
explain: |
  Это тонкий слой над ADO.NET: SQL пишете вы, Dapper только раскладывает результат по объектам.
variants:
  - prompt: Когда к EF Core в проекте имеет смысл добавить Dapper?
    options:
      - "Для сложных отчётных или очень частых запросов чтения, где нужен полный контроль над SQL"
      - "Для всех операций записи"
      - "Для миграций"
      - "Никогда, они несовместимы"
    explain: |
      Они спокойно живут вместе и могут работать через одно соединение.
```

::::

::::part Тонкая настройка

### Пул контекстов

`AddDbContextPool<AppDbContext>(...)` вместо `AddDbContext` переиспользует экземпляры контекста: после запроса контекст сбрасывается и возвращается в пул. Экономит выделения памяти на каждый запрос. Ограничение: контекст не должен хранить своё состояние в полях — оно переживёт возврат в пул.

### Пул соединений

Npgsql по умолчанию держит пул соединений с PostgreSQL: «закрытое» соединение на самом деле возвращается в пул. Размер задаётся в строке подключения (`Maximum Pool Size`, по умолчанию 100). Если запросы держат соединения слишком долго, новые ждут свободного и падают по таймауту.

:::level middle

### Компилированные запросы

Перед первым выполнением EF Core переводит дерево выражений в SQL и кэширует результат по форме запроса. Для очень частых запросов можно убрать даже поиск в кэше:

```csharp
private static readonly Func<AppDbContext, int, Task<Order?>> ById =
    EF.CompileAsyncQuery((AppDbContext db, int id) =>
        db.Orders.FirstOrDefault(o => o.Id == id));

var order = await ById(db, 42);
```

Выигрыш заметен только на горячих путях. Важно: если вклеивать в запрос **константы** вместо переменных, каждая новая константа — новая форма запроса, новый перевод и новая запись в кэше. Переменные в лямбдах EF Core и так передаёт параметрами.

### Логирование и анализ

`LogTo(Console.WriteLine, LogLevel.Information)` и `EnableSensitiveDataLogging()` (только в разработке — в логах окажутся значения) показывают SQL. `ToQueryString()` возвращает SQL запроса без выполнения. Дальше — `EXPLAIN ANALYZE` в PostgreSQL.

```quiz
id: compiled-query
type: choice
prompt: Что даёт EF.CompileAsyncQuery?
options:
  - "Перевод LINQ в SQL выполняется один раз, а вызовы пропускают даже поиск в кэше запросов"
  - "Запрос выполняется внутри PostgreSQL как хранимая процедура"
  - "Результат запроса кэшируется в памяти"
  - "Запрос выполняется без соединения"
answer: 0
explain: |
  Кэшируется перевод, а не данные: каждый вызов всё равно идёт в базу.
```

:::

```quiz
id: context-pool
type: choice
prompt: Чем AddDbContextPool отличается от AddDbContext?
options:
  - "Экземпляры контекста переиспользуются между запросами вместо создания новых"
  - "Контекст становится singleton и общим для всех потоков"
  - "Открывает пул соединений к базе, которого иначе нет"
  - "Включает компилированные запросы"
answer: 0
explain: |
  Контекст по-прежнему один на запрос, но после запроса сбрасывается и возвращается в пул, а не создаётся заново.
```

```quiz
id: pool-exhaust
type: choice
prompt: Под нагрузкой запросы к базе начали падать с таймаутом получения соединения, хотя PostgreSQL не загружен. Вероятная причина?
options:
  - "Пул соединений исчерпан: код слишком долго держит соединения, и новые ждут свободного"
  - "Слишком много индексов"
  - "Не включён AsNoTracking"
  - "Контекст зарегистрирован как scoped"
answer: 0
explain: |
  Частые причины — долгие транзакции, синхронные блокировки внутри них, утечка контекстов или соединений.
```

::::

::::practice

```quiz
id: param-task
type: code
lang: csharp
prompt: |
  Допишите `SqlParams.Build` — как `FromSql` превращает `FormattableString` в параметризованный запрос. Каждый аргумент становится `@p<n>` (номер по порядку аргументов, с 0), значения возвращаются отдельно. Используйте `sql.Format` (текст с `{0}`, `{1}`…) и `sql.GetArguments()`. Один и тот же аргумент может встречаться в тексте несколько раз — номер у него один. Спецификаторы формата вида `{0:N2}` в SQL не нужны: заменяйте и их на параметр.
starter: |
  public record SqlCommand(string Text, List<object?> Parameters);

  public static class SqlParams
  {
      public static SqlCommand Build(FormattableString sql)
      {
      }
  }
tests: |
  var name = "x' OR '1'='1";
  var cmd = SqlParams.Build($"SELECT * FROM users WHERE name = {name} AND age > {18}");
  Assert.Equal("SELECT * FROM users WHERE name = @p0 AND age > @p1", cmd.Text);
  Assert.Equal(new List<object?> { name, 18 }, cmd.Parameters);

  var empty = SqlParams.Build($"SELECT 1");
  Assert.Equal("SELECT 1", empty.Text);
  Assert.Equal(0, empty.Parameters.Count);

  var fs = System.Runtime.CompilerServices.FormattableStringFactory.Create("UPDATE t SET a = {0}, b = {1:N2} WHERE a <> {0}", 5, 1.5m);
  var upd = SqlParams.Build(fs);
  Assert.Equal("UPDATE t SET a = @p0, b = @p1 WHERE a <> @p0", upd.Text);
  Assert.Equal(new List<object?> { 5, 1.5m }, upd.Parameters);

  var withNull = SqlParams.Build($"SELECT {null}, {"{}"}");
  Assert.Equal("SELECT @p0, @p1", withNull.Text);
  Assert.Equal(new List<object?> { null, "{}" }, withNull.Parameters);
solution: |
  public record SqlCommand(string Text, List<object?> Parameters);

  public static class SqlParams
  {
      public static SqlCommand Build(FormattableString sql)
      {
          var format = sql.Format;
          var sb = new System.Text.StringBuilder();
          for (int i = 0; i < format.Length; i++)
          {
              char c = format[i];
              if (c == '{' && i + 1 < format.Length && format[i + 1] == '{') { sb.Append('{'); i++; continue; }
              if (c == '}' && i + 1 < format.Length && format[i + 1] == '}') { sb.Append('}'); i++; continue; }
              if (c == '{')
              {
                  int end = format.IndexOf('}', i);
                  var inner = format.Substring(i + 1, end - i - 1);
                  int cut = inner.IndexOfAny(new[] { ':', ',' });
                  var index = cut >= 0 ? inner.Substring(0, cut) : inner;
                  sb.Append("@p").Append(index.Trim());
                  i = end;
                  continue;
              }
              sb.Append(c);
          }
          return new SqlCommand(sb.ToString(), sql.GetArguments().ToList());
      }
  }
explain: |
  Компилятор сам разделяет интерполированную строку на шаблон и значения, если параметр метода — `FormattableString`. Значения в текст SQL не попадают, поэтому строка с кавычками остаётся просто данными. Если же сначала сохранить `$"..."` в переменную `string`, разделение уже потеряно.
variants:
  - prompt: |
      Допишите `KeysetPager` — пагинацию по ключу для заказов, отсортированных по `CreatedAt` по убыванию, а при равенстве — по `Id` по убыванию. `Page(orders, after, size)`: если `after` равен `null` — первые `size` заказов; иначе — первые `size` заказов, идущих **строго после** курсора `after` в этом порядке. Курсор — пара `(CreatedAt, Id)` последнего заказа предыдущей страницы. `NextCursor(page)` возвращает курсор последнего элемента или `null` для пустой страницы. Входной список не отсортирован.
    starter: |
      public record Order(int Id, DateTime CreatedAt);
      public record Cursor(DateTime CreatedAt, int Id);

      public static class KeysetPager
      {
          public static List<Order> Page(List<Order> orders, Cursor? after, int size)
          {
          }

          public static Cursor? NextCursor(List<Order> page)
          {
          }
      }
    tests: |
      var d1 = new DateTime(2026, 1, 1);
      var d2 = new DateTime(2026, 1, 2);
      var d3 = new DateTime(2026, 1, 3);
      var all = new List<Order>
      {
          new(1, d1), new(5, d3), new(2, d2), new(4, d2), new(3, d2), new(6, d1),
      };

      var p1 = KeysetPager.Page(all, null, 2);
      Assert.Equal(new List<int> { 5, 4 }, p1.Select(o => o.Id).ToList());
      var c1 = KeysetPager.NextCursor(p1);
      Assert.Equal(new Cursor(d2, 4), c1);

      var p2 = KeysetPager.Page(all, c1, 2);
      Assert.Equal(new List<int> { 3, 2 }, p2.Select(o => o.Id).ToList());

      all.Add(new Order(7, d3));
      var p3 = KeysetPager.Page(all, KeysetPager.NextCursor(p2), 2);
      Assert.Equal(new List<int> { 6, 1 }, p3.Select(o => o.Id).ToList());

      var p4 = KeysetPager.Page(all, KeysetPager.NextCursor(p3), 2);
      Assert.Equal(0, p4.Count);
      Assert.Null(KeysetPager.NextCursor(p4));
    solution: |
      public record Order(int Id, DateTime CreatedAt);
      public record Cursor(DateTime CreatedAt, int Id);

      public static class KeysetPager
      {
          public static List<Order> Page(List<Order> orders, Cursor? after, int size)
          {
              IEnumerable<Order> query = orders;
              if (after is not null)
                  query = query.Where(o => o.CreatedAt < after.CreatedAt
                                        || (o.CreatedAt == after.CreatedAt && o.Id < after.Id));
              return query
                  .OrderByDescending(o => o.CreatedAt)
                  .ThenByDescending(o => o.Id)
                  .Take(size)
                  .ToList();
          }

          public static Cursor? NextCursor(List<Order> page) =>
              page.Count == 0 ? null : new Cursor(page[^1].CreatedAt, page[^1].Id);
      }
    explain: |
      Условие «строго после курсора» с вторым столбцом делает порядок однозначным. Новый заказ, добавленный между запросами, не сдвигает уже показанные — с `Skip` заказ 2 попал бы на третью страницу повторно.
```

```quiz
id: mapper-task
type: code
lang: csharp
prompt: |
  Допишите `RowMapper.Map<T>` — то, что делает Dapper. Строка результата — словарь «имя столбца → значение». Имя столбца в snake_case переводится в имя свойства PascalCase (`customer_id` → `CustomerId`). Найдите у типа `T` публичное свойство экземпляра с таким именем и запишите значение. Значение `null` оставляет свойство по умолчанию. Если свойства нет — столбец пропускается. Если тип значения не совпадает с типом свойства, используйте `Convert.ChangeType(value, тип, System.Globalization.CultureInfo.InvariantCulture)`. У `T` есть конструктор без параметров.
starter: |
  public class OrderRow
  {
      public int Id { get; set; }
      public int CustomerId { get; set; }
      public decimal Total { get; set; }
      public string? Status { get; set; }
      public long ItemsCount { get; set; }
  }

  public static class RowMapper
  {
      public static T Map<T>(Dictionary<string, object?> row) where T : new()
      {
      }

      public static string ToPascal(string column)
      {
      }
  }
tests: |
  Assert.Equal("CustomerId", RowMapper.ToPascal("customer_id"));
  Assert.Equal("Id", RowMapper.ToPascal("id"));
  Assert.Equal("ItemsCount", RowMapper.ToPascal("items_count"));

  var o = RowMapper.Map<OrderRow>(new Dictionary<string, object?>
  {
      ["id"] = 42,
      ["customer_id"] = 7,
      ["total"] = 99.5m,
      ["status"] = null,
      ["items_count"] = 3,
      ["unknown_column"] = "x",
  });
  Assert.Equal(42, o.Id);
  Assert.Equal(7, o.CustomerId);
  Assert.Equal(99.5m, o.Total);
  Assert.Null(o.Status);
  Assert.Equal(3L, o.ItemsCount);

  var p = RowMapper.Map<OrderRow>(new Dictionary<string, object?> { ["status"] = "paid", ["total"] = 10.25 });
  Assert.Equal("paid", p.Status);
  Assert.Equal(10.25m, p.Total);
  Assert.Equal(0, p.Id);
solution: |
  public class OrderRow
  {
      public int Id { get; set; }
      public int CustomerId { get; set; }
      public decimal Total { get; set; }
      public string? Status { get; set; }
      public long ItemsCount { get; set; }
  }

  public static class RowMapper
  {
      public static T Map<T>(Dictionary<string, object?> row) where T : new()
      {
          var result = new T();
          foreach (var (column, value) in row)
          {
              if (value is null) continue;
              var prop = typeof(T).GetProperty(ToPascal(column), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
              if (prop is null || !prop.CanWrite) continue;
              var target = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
              var converted = target.IsInstanceOfType(value)
                  ? value
                  : Convert.ChangeType(value, target, System.Globalization.CultureInfo.InvariantCulture);
              prop.SetValue(result, converted);
          }
          return result;
      }

      public static string ToPascal(string column) =>
          string.Concat(column
              .Split('_', StringSplitOptions.RemoveEmptyEntries)
              .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));
  }
explain: |
  Dapper сопоставляет столбцы со свойствами по имени (с опцией `MatchNamesWithUnderscores` — и snake_case). Чтобы не платить за рефлексию на каждой строке, он один раз генерирует код маппинга для типа и кэширует его.
variants:
  - prompt: |
      Допишите `QueryCache` — модель кэша переведённых запросов EF Core. Запрос описывается шаблоном с местами для значений. `Translate(shape)` переводит шаблон в SQL; этот перевод дорогой, поэтому `QueryCache` должен вызывать функцию перевода **один раз на каждую уникальную форму**. `Run(shape)` возвращает SQL из кэша, переводя при первом обращении. Кэш ограничен `capacity` формами: при переполнении вытесняется форма, к которой дольше всего не обращались (LRU). `Count` — число форм в кэше.
    starter: |
      public class QueryCache
      {
          public QueryCache(int capacity, Func<string, string> translate)
          {
          }

          public int Count => 0;

          public string Run(string shape)
          {
          }
      }
    tests: |
      int translations = 0;
      string Translate(string shape)
      {
          translations++;
          return "SQL:" + shape;
      }

      var cache = new QueryCache(2, Translate);
      Assert.Equal("SQL:orders by id", cache.Run("orders by id"));
      Assert.Equal("SQL:orders by id", cache.Run("orders by id"));
      Assert.Equal(1, translations);

      cache.Run("customers by id");
      cache.Run("orders by id");
      cache.Run("lines by order");
      Assert.Equal(3, translations);
      Assert.Equal(2, cache.Count);

      cache.Run("orders by id");
      Assert.Equal(3, translations);
      cache.Run("customers by id");
      Assert.Equal(4, translations);

      int n = 0;
      var big = new QueryCache(100, s => { n++; return s; });
      for (int i = 0; i < 1000; i++) big.Run("q" + (i % 50));
      Assert.Equal(50, n);
    solution: |
      public class QueryCache
      {
          private readonly int _capacity;
          private readonly Func<string, string> _translate;
          private readonly Dictionary<string, LinkedListNode<(string Shape, string Sql)>> _map = new();
          private readonly LinkedList<(string Shape, string Sql)> _order = new();

          public QueryCache(int capacity, Func<string, string> translate)
          {
              _capacity = capacity;
              _translate = translate;
          }

          public int Count => _map.Count;

          public string Run(string shape)
          {
              if (_map.TryGetValue(shape, out var node))
              {
                  _order.Remove(node);
                  _order.AddFirst(node);
                  return node.Value.Sql;
              }

              var sql = _translate(shape);
              if (_map.Count >= _capacity)
              {
                  var last = _order.Last!;
                  _order.RemoveLast();
                  _map.Remove(last.Value.Shape);
              }
              _map[shape] = _order.AddFirst((shape, sql));
              return sql;
          }
      }
    explain: |
      Кэш EF Core хранит перевод по форме запроса, а значения переменных идут параметрами — поэтому разные `id` используют одну запись. Если вклеивать константы, каждая создаёт новую форму, кэш переполняется, и перевод выполняется снова и снова.
```

::::

::::traps

- **`ExecuteUpdate`/`ExecuteDelete` — мимо трекера и `SaveChanges`**: объекты в памяти устаревают, аудит в `SaveChanges` не срабатывает.
- **`OFFSET` на дальних страницах медленный** — keyset с однозначной сортировкой.
- **`FromSqlRaw` + интерполяция/конкатенация = SQL-инъекция.** `FromSql($"…")` — параметры.
- **Сохранённая в `string` интерполяция теряет параметры.**
- **Пул контекстов: никакого состояния в полях контекста.**
- **Долгие транзакции исчерпывают пул соединений.**
- **`EnableSensitiveDataLogging` — только в разработке.**

::::

::::summary

```quiz
id: performance-recall
type: recall
prompt: Как ускорить работу EF Core и когда писать SQL самому?
answer: |
  **Чтение:** `AsNoTracking`, проекции в DTO, фильтр/сортировка/`Take` до выполнения, без N+1, async с токеном.
  **Массовые изменения:** `ExecuteUpdate`/`ExecuteDelete` — одна команда в базе, возвращают число строк; трекер не обновляется, `SaveChanges`-логика не срабатывает, для атомарности — явная транзакция.
  **Пагинация:** `OFFSET` проходит пропущенные строки и сдвигается при вставках; keyset — `WHERE (date, id) < (последние)` + индекс + однозначная сортировка, без перехода на произвольную страницу.
  **Сырой SQL:** `FromSql($"…")` — `FormattableString`, значения параметрами, результат компонуется LINQ; `FromSqlRaw` — готовая строка, конкатенация = инъекция, структуру — только из белого списка; `ExecuteSql`, `SqlQuery<T>`.
  **Dapper:** SQL + маппинг строк в объекты, без трекинга/LINQ/миграций; для тяжёлого чтения рядом с EF Core.
  **Пулы:** `AddDbContextPool` (без состояния в полях), пул соединений Npgsql (`Maximum Pool Size`, исчерпание из-за долгих операций).
  **Middle:** `EF.CompileAsyncQuery`, кэш запросов по форме (константы плодят формы), `LogTo`, `ToQueryString`, `EnableSensitiveDataLogging` только в разработке.
```

::::

::::test

```quiz
id: test-filter-before
type: choice
part: "Быстрые запросы"
prompt: "Какой код выберет из базы только 10 строк?"
options:
  - "db.Orders.OrderBy(o => o.Id).Take(10).ToListAsync()"
  - "db.Orders.ToList().OrderBy(o => o.Id).Take(10)"
  - "db.Orders.AsEnumerable().Take(10).ToList()"
  - "Все три одинаково"
answer: 0
explain: |
  `Take` попадает в SQL как `LIMIT`, только если стоит до выполнения запроса и до перехода к `IEnumerable`.
```

```quiz
id: test-execute-returns
type: choice
part: "Быстрые запросы"
prompt: Что возвращает ExecuteDeleteAsync?
options:
  - "Число удалённых строк"
  - "Список удалённых объектов"
  - "Ничего"
  - "true или false"
answer: 0
explain: |
  Как и `ExecuteUpdateAsync`: число затронутых строк.
```

```quiz
id: test-execute-savechanges
type: choice
part: "Быстрые запросы"
prompt: В переопределённом SaveChanges реализовано мягкое удаление (вместо DELETE ставится IsDeleted). Что сделает ExecuteDeleteAsync?
options:
  - "Удалит строки физически: SaveChanges не вызывается"
  - "Поставит IsDeleted, как SaveChanges"
  - "Бросит исключение"
  - "Ничего не сделает"
answer: 0
explain: |
  Массовые команды выполняются сразу в базе и обходят всю логику `SaveChanges`.
```

```quiz
id: test-offset-shift
type: choice
part: "Быстрые запросы"
prompt: Пользователь листает ленту через Skip/Take по 20, сортировка — новые сверху. Пока он читал первую страницу, добавились 3 новые записи. Что он увидит на второй?
options:
  - "3 записи с конца первой страницы повторятся"
  - "Всё корректно, без повторов"
  - "3 записи пропадут"
  - "Ошибку"
answer: 0
explain: |
  Новые записи сдвинули всё вниз, и `OFFSET 20` начинается на 3 позиции раньше прежнего. Keyset-пагинация от этого защищена.
```

```quiz
id: test-fromsql-compose
type: choice
part: "Сырой SQL"
prompt: Можно ли к db.Orders.FromSql($"SELECT * FROM orders WHERE ...") дописать .Where(...).OrderBy(...)?
options:
  - "Да: результат — IQueryable, и EF Core обернёт сырой SQL в подзапрос"
  - "Нет, после FromSql доступен только ToList"
  - "Да, но Where выполнится в памяти"
  - "Только Where, но не OrderBy"
answer: 0
explain: |
  Сырой SQL становится основой запроса, остальное по-прежнему переводится в SQL.
```

```quiz
id: test-string-var
type: choice
part: "Сырой SQL"
prompt: "var sql = $\"SELECT * FROM users WHERE name = '{name}'\"; db.Users.FromSqlRaw(sql); Что не так?"
options:
  - "Интерполяция уже вклеила значение в строку — это SQL-инъекция"
  - "FromSqlRaw не принимает переменные"
  - "Ничего, EF Core параметризует такую строку"
  - "Нужно вызвать ToString()"
answer: 0
explain: |
  Как только `$"..."` сохранили в `string`, шаблон и значения уже склеены. Безопасно — `FromSql($"... {name}")` прямо в вызове.
```

```quiz
id: test-dynamic-order
type: choice
part: "Сырой SQL"
prompt: Имя столбца для ORDER BY приходит из параметра запроса. Как безопасно подставить его в сырой SQL?
options:
  - "Сверить со списком разрешённых столбцов и только тогда вставить в текст"
  - "Передать как параметр @p0"
  - "Экранировать кавычки"
  - "Это безопасно и так"
answer: 0
explain: |
  Параметром можно передать значение, но не имя столбца: структура запроса — только из белого списка.
```

```quiz
id: test-sqlquery
type: choice
part: "Сырой SQL"
prompt: Как получить результат сырого SQL в тип, который не является сущностью модели?
options:
  - "db.Database.SqlQuery<T>($\"SELECT ...\")"
  - "db.Set<T>().FromSql(...)"
  - "Это невозможно без Dapper"
  - "db.Database.ExecuteSql(...)"
answer: 0
explain: |
  `ExecuteSql` — для команд без результата, `FromSql` — для сущностей модели.
```

```quiz
id: test-dapper-tracking
type: choice
part: "Сырой SQL"
prompt: Объект получен через Dapper, у него поменяли свойство. Как изменение попадёт в базу?
options:
  - "Только отдельной командой UPDATE: Dapper не отслеживает объекты"
  - "Автоматически при закрытии соединения"
  - "При вызове SaveChanges у любого контекста"
  - "Dapper сохранит его сам"
answer: 0
explain: |
  Dapper — это SQL и маппинг. Изменения пишутся явным SQL.
```

```quiz
id: test-pool-state
type: choice
part: "Тонкая настройка"
prompt: Почему с AddDbContextPool контекст не должен хранить данные пользователя в своих полях?
options:
  - "Экземпляр переиспользуется, и значение из одного запроса окажется в другом"
  - "Поля контекста запрещены компилятором"
  - "Пул очищает поля и бросает исключение"
  - "Это ограничение только для PostgreSQL"
answer: 0
explain: |
  Пул сбрасывает отслеживание и состояние EF Core, но не ваши поля.
```

```quiz
id: test-conn-pool
type: choice
part: "Тонкая настройка"
prompt: Что на самом деле происходит при закрытии соединения Npgsql с включённым пулом?
options:
  - "Соединение возвращается в пул и переиспользуется следующим запросом"
  - "TCP-соединение с сервером разрывается"
  - "PostgreSQL завершает процесс сервера"
  - "Ничего, соединение остаётся занятым"
answer: 0
explain: |
  Поэтому открывать и закрывать соединения на каждую операцию дёшево.
```

```quiz
id: test-constants
type: choice
part: "Тонкая настройка"
level: middle
prompt: Код строит запрос, вклеивая каждое значение id в дерево выражений как константу. Чем это плохо?
options:
  - "Каждое значение даёт новую форму запроса: новый перевод в SQL и новая запись в кэше"
  - "Константы не переводятся в SQL"
  - "Запрос будет выполнен в памяти"
  - "Ничем"
answer: 0
explain: |
  Переменные из замыкания EF Core передаёт параметрами, и все значения используют один перевод.
```

```quiz
id: test-to-query-string
type: choice
part: "Тонкая настройка"
level: middle
prompt: Как увидеть SQL конкретного запроса, не выполняя его?
options:
  - "Вызвать ToQueryString() у IQueryable"
  - "Вызвать ToString() у DbContext"
  - "Включить AsNoTracking"
  - "Только через логи PostgreSQL"
answer: 0
explain: |
  Удобно в отладке и тестах. Для всех запросов — `LogTo` при настройке контекста.
```

::::
