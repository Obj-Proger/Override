---
id: efcore.queries.tracking
title: Запросы и отслеживание изменений
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 1
requires: [efcore.basics.dbcontext]
quickCheck: [deferred-execution, client-filter, update-changed-columns, no-tracking]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-tolist-where
type: choice
prompt: "В таблице миллион заказов. Чем плох код db.Orders.ToList().Where(o => o.CustomerId == 7)?"
options:
  - "ToList загрузит в память весь миллион строк, а фильтр выполнится уже в C#"
  - "Ничем, EF Core сам перенесёт Where в SQL"
  - "Код не скомпилируется"
  - "Where после ToList работает только с массивами"
answer: 0
explain: |
  `ToList` выполняет запрос. Всё, что после него, — LINQ to Objects в памяти. Фильтр должен стоять до `ToList`, чтобы попасть в `WHERE`.
```

::::

::::part LINQ и SQL

### Запрос строится, но не выполняется

```csharp
IQueryable<Order> query = db.Orders
    .Where(o => o.CustomerId == 7)
    .OrderByDescending(o => o.CreatedAt);
```

Здесь к базе **никто не обращался**. `IQueryable<T>` хранит описание запроса — дерево выражений. EF Core переводит его в SQL в момент **выполнения**:

- `ToList`/`ToListAsync`, `ToArray`, `ToDictionary`;
- `First`, `Single`, `Count`, `Any`, `Sum`, `Max` — и их `Async`-версии;
- `foreach` по запросу.

Это **отложенное выполнение**. Его плюс — запрос можно собирать по частям:

```csharp
var query = db.Orders.AsQueryable();
if (filter.CustomerId is int id) query = query.Where(o => o.CustomerId == id);
if (filter.From is DateTime from) query = query.Where(o => o.CreatedAt >= from);
var page = await query.OrderBy(o => o.Id).Skip(40).Take(20).ToListAsync(ct);
```

Всё это превратится в **один** SQL-запрос с `WHERE … ORDER BY … LIMIT 20 OFFSET 40`.

Минус — каждое перечисление выполняет запрос заново. Два `foreach` по одному `IQueryable` — два запроса к базе.

### Граница IQueryable / IEnumerable

Методы `IQueryable` переводятся в SQL. Как только запрос становится `IEnumerable` — после `ToList()`, `AsEnumerable()` или передачи в метод с параметром `IEnumerable<T>`, — дальнейшие операции идут **в памяти** над уже загруженными строками.

```csharp
IEnumerable<Order> Recent(IEnumerable<Order> source) => source.Where(o => o.Total > 100);
var list = Recent(db.Orders).ToList();  // загрузит ВСЕ заказы, фильтр — в C#
```

### Что не переводится

Если в `Where` вызван собственный метод C#, EF Core не знает, как выразить его в SQL, и бросает исключение *«The LINQ expression … could not be translated»*. Вычисление на клиенте разрешено только в последнем `Select` (проекции). Решения: переписать условие через переводимые операции или осознанно загрузить данные и отфильтровать в памяти.

### First, Single и Find

| Метод | SQL | Нет строк | Больше одной |
|---|---|---|---|
| `First` | `LIMIT 1` | исключение | берёт первую |
| `FirstOrDefault` | `LIMIT 1` | `null` | берёт первую |
| `Single` | `LIMIT 2` | исключение | исключение |
| `SingleOrDefault` | `LIMIT 2` | `null` | исключение |
| `Find(id)` | по ключу | `null` | — |

`Find` сначала ищет объект среди уже отслеживаемых контекстом и идёт в базу, только если не нашёл.

```quiz
id: deferred-execution
type: choice
prompt: "var q = db.Orders.Where(o => o.Total > 100); var a = q.Count(); var b = q.ToList(); Сколько запросов уйдёт в базу?"
options:
  - "Два: Count и ToList выполняют запрос каждый раз заново"
  - "Один: результат первого кэшируется"
  - "Ноль: запрос выполнится при SaveChanges"
  - "Три: Where, Count и ToList"
answer: 0
explain: |
  `Where` только строит запрос. `Count` выполнит `SELECT COUNT(*)`, а `ToList` — отдельный `SELECT` строк.
variants:
  - prompt: "var q = db.Orders.Where(o => o.Total > 100).OrderBy(o => o.Id); Сколько запросов к базе выполнено после этой строки?"
    options:
      - "Ни одного: IQueryable только описывает запрос"
      - "Один"
      - "Два: Where и OrderBy"
      - "Зависит от числа заказов"
    explain: |
      Выполнение откладывается до перечисления: `ToList`, `First`, `Count`, `foreach`.
```

```quiz
id: client-filter
type: choice
prompt: Метод принимает IEnumerable<Order> и фильтрует его через Where. В него передали db.Orders. Где выполнится фильтр?
options:
  - "В памяти: сначала загрузятся все заказы, потом отфильтруются в C#"
  - "В базе, как обычный WHERE"
  - "Будет исключение"
  - "Фильтр не выполнится"
answer: 0
explain: |
  Вызов через `IEnumerable<T>` выбирает `Enumerable.Where` вместо `Queryable.Where`. Чтобы фильтр попал в SQL, параметр должен быть `IQueryable<T>`.
variants:
  - prompt: "В Where вызывается собственный метод IsVip(o.Customer). Что сделает EF Core при выполнении запроса?"
    options:
      - "Бросит исключение: выражение нельзя перевести в SQL"
      - "Выполнит метод внутри PostgreSQL"
      - "Тихо загрузит все строки и отфильтрует в памяти"
      - "Проигнорирует условие"
    explain: |
      Начиная с EF Core 3, непереводимые условия в `Where` — ошибка, а не тихая загрузка всей таблицы. Вычисление на клиенте разрешено только в финальной проекции.
```

::::

::::part Отслеживание изменений

### Как EF Core узнаёт, что сохранить

Объекты, полученные запросом, по умолчанию **отслеживаются**: контекст запоминает их и делает **снимок** исходных значений. При `SaveChanges` он сравнивает текущие значения со снимком (`DetectChanges`) и для изменённых объектов генерирует `UPDATE` **только изменённых столбцов**:

```csharp
var order = await db.Orders.FirstAsync(o => o.Id == 42);  // отслеживается, снимок
order.Status = "shipped";
await db.SaveChangesAsync();                              // UPDATE orders SET status = 'shipped' WHERE id = 42
```

Никаких вызовов `Update` для этого не нужно.

### Состояния сущности

| Состояние | Что значит | При SaveChanges |
|---|---|---|
| `Added` | новый объект (`db.Add`) | `INSERT` |
| `Unchanged` | загружен, не менялся | ничего |
| `Modified` | есть изменённые свойства | `UPDATE` изменённых столбцов |
| `Deleted` | помечен на удаление (`db.Remove`) | `DELETE` |
| `Detached` | контекст о нём не знает | ничего |

После успешного `SaveChanges` добавленные и изменённые становятся `Unchanged` (снимок обновляется), удалённые — `Detached`. Ключи, сгенерированные базой, записываются в свойства: после `Add` и `SaveChanges` у объекта уже есть `Id`.

`SaveChanges` выполняет все команды **в одной транзакции**: либо сохраняется всё, либо ничего.

### Одна строка — один объект

Внутри одного контекста строка с данным ключом представлена **одним** объектом (identity resolution). Два запроса, вернувшие заказ 42, вернут один и тот же экземпляр. Причём если объект уже отслеживается, повторный запрос **не перезаписывает** его текущие значения данными из базы.

### Отключённые сущности

В Web API объект приходит из JSON, контекст о нём ничего не знает. Варианты:

```csharp
// 1. Загрузить и перенести поля (рекомендуется)
var order = await db.Orders.FindAsync(id);
if (order is null) return NotFound();
order.Status = dto.Status;
await db.SaveChangesAsync();

// 2. Прикрепить как изменённый целиком
db.Update(entityFromJson);  // UPDATE всех столбцов
```

`Update` помечает изменёнными **все** свойства: пустые поля из запроса затрут данные, а клиент сможет поменять то, что не должен (overposting). Первый вариант — лишний `SELECT`, но безопаснее.

```quiz
id: update-changed-columns
type: choice
prompt: "Заказ загружен через db.Orders.FirstAsync(...), у него поменяли только Status, затем вызвали SaveChangesAsync(). Какой SQL выполнится?"
options:
  - "UPDATE только столбца status для этого заказа"
  - "UPDATE всех столбцов заказа"
  - "Ничего: нужно вызвать db.Update(order)"
  - "DELETE и INSERT заказа"
answer: 0
explain: |
  Отслеживаемый объект сравнивается со снимком, и в `UPDATE` попадают только изменённые свойства.
variants:
  - prompt: "Объект order пришёл из JSON и прикреплён через db.Update(order), затем вызван SaveChangesAsync(). Какой SQL выполнится?"
    options:
      - "UPDATE всех столбцов заказа: Update помечает изменёнными все свойства"
      - "UPDATE только изменённых столбцов"
      - "INSERT нового заказа"
      - "Ничего"
    explain: |
      Снимка исходных значений нет, поэтому EF Core не знает, что именно поменялось, и обновляет всё.
```

```quiz
id: states-quiz
type: choice
prompt: "var o = new Order(); db.Add(o); db.Remove(o); await db.SaveChangesAsync(); Что уйдёт в базу?"
options:
  - "Ничего: объект Added после Remove становится Detached"
  - "INSERT, затем DELETE"
  - "Только DELETE"
  - "Исключение"
answer: 0
explain: |
  Объекта ещё нет в базе, поэтому удалять нечего: контекст просто перестаёт его отслеживать.
```

::::

::::part AsNoTracking

### Когда отслеживание не нужно

Большинство запросов в API — только чтение: показать список, отдать карточку. Отслеживание для них — лишняя работа: снимок значений, регистрация в контексте, поиск дубликатов, а затем `DetectChanges`, который перебирает все отслеживаемые объекты.

```csharp
var orders = await db.Orders
    .AsNoTracking()
    .Where(o => o.CustomerId == id)
    .ToListAsync(ct);
```

`AsNoTracking`:

- быстрее и экономнее по памяти, особенно на больших выборках;
- изменения таких объектов `SaveChanges` **не увидит**;
- нет identity resolution: одна и та же строка в результатах даст разные объекты (для `Include` есть `AsNoTrackingWithIdentityResolution`).

Можно сделать поведением по умолчанию для контекста (`UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)`) и включать отслеживание явно через `AsTracking()`.

### Проекции

Ещё лучше для чтения — выбирать только нужные столбцы сразу в DTO:

```csharp
var list = await db.Orders
    .Where(o => o.CustomerId == id)
    .Select(o => new OrderListItem(o.Id, o.CreatedAt, o.Total))
    .ToListAsync(ct);
```

В SQL попадут только три столбца, а результат не отслеживается — это не сущности.

:::level middle

### Цена DetectChanges

`DetectChanges` вызывается автоматически в `SaveChanges` и в ряде других методов и сравнивает **все** отслеживаемые объекты со снимками. Контекст с десятками тысяч объектов (импорт в цикле одним контекстом) замедляется квадратично. Решения: сохранять пачками и очищать контекст (`ChangeTracker.Clear()`), использовать новый контекст на пачку, а для массовых операций — `ExecuteUpdate`/`ExecuteDelete` или `COPY`.

### Явное управление состоянием

`db.Entry(order).State = EntityState.Modified` помечает объект изменённым целиком; `db.Entry(order).Property(o => o.Status).IsModified = true` — только одно свойство. Это позволяет обновить отключённую сущность без лишнего `SELECT` и без перезаписи всех столбцов.

```quiz
id: detect-changes-cost
type: choice
prompt: Импорт 100 000 строк одним контекстом с db.Add и SaveChanges на каждой строке становится всё медленнее. В чём причина?
options:
  - "Контекст отслеживает всё больше объектов, и DetectChanges при каждом SaveChanges перебирает их все"
  - "PostgreSQL замедляется после 10 000 вставок"
  - "SaveChanges каждый раз пересоздаёт соединение"
  - "Add копирует всю таблицу в память"
answer: 0
explain: |
  Работы на каждый вызов становится всё больше. Помогает сохранение пачками с `ChangeTracker.Clear()` или новым контекстом на пачку.
```

:::

```quiz
id: no-tracking
type: choice
prompt: Список заказов загружен с AsNoTracking(), у одного заказа поменяли Status и вызвали SaveChangesAsync(). Что произойдёт?
options:
  - "Ничего не сохранится: контекст не отслеживает эти объекты"
  - "Изменение сохранится как обычно"
  - "Будет исключение"
  - "Сохранятся все заказы списка"
answer: 0
explain: |
  `AsNoTracking` — для чтения. Чтобы сохранить изменения, объект нужно загрузить с отслеживанием или прикрепить к контексту.
variants:
  - prompt: Для каких запросов AsNoTracking подходит лучше всего?
    options:
      - "Только для чтения: списки и карточки, которые не будут меняться и сохраняться"
      - "Для запросов перед изменением и SaveChanges"
      - "Для удаления строк"
      - "Ни для каких, это устаревший метод"
    explain: |
      Без отслеживания нет снимков и регистрации объектов — запрос быстрее и потребляет меньше памяти.
```

```quiz
id: projection-select
type: choice
prompt: Чем Select(o => new OrderListItem(o.Id, o.Total)) лучше загрузки целых сущностей для списка?
options:
  - "В SQL попадают только нужные столбцы, а результат не отслеживается"
  - "Ничем, EF Core всё равно выбирает все столбцы"
  - "Только тем, что DTO удобнее сериализовать"
  - "Select всегда выполняется в памяти"
answer: 0
explain: |
  Проекция сокращает и объём данных из базы, и работу контекста.
```

::::

::::practice

```quiz
id: tracker-task
type: code
lang: csharp
prompt: |
  Допишите `MiniTracker` — модель отслеживания изменений. Сущность — словарь «свойство → значение» с ключом `id`. `Attach(id, values)` начинает отслеживание как `Unchanged`, запоминает **копию** значений (снимок) и возвращает сам словарь `values`. `Add(id, values)` — состояние `Added`. `Remove(id)`: для `Added` — перестать отслеживать, иначе — `Deleted`. `State(id)`: `"Added"`, `"Deleted"`, `"Modified"` (если есть значения, отличные от снимка, по `object.Equals`), `"Unchanged"`, или `"Detached"` для неизвестных. `SaveChanges()` возвращает команды в порядке начала отслеживания: `"INSERT <id>"`, `"UPDATE <id> SET <столбцы через запятую и пробел, по алфавиту Ordinal>"`, `"DELETE <id>"`; неизменённые не дают команд. После сохранения добавленные и изменённые становятся `Unchanged` с новым снимком, удалённые перестают отслеживаться.
starter: |
  public class MiniTracker
  {
      public Dictionary<string, object?> Attach(int id, Dictionary<string, object?> values)
      {
      }

      public void Add(int id, Dictionary<string, object?> values)
      {
      }

      public void Remove(int id)
      {
      }

      public string State(int id)
      {
      }

      public List<string> SaveChanges()
      {
      }
  }
tests: |
  var t = new MiniTracker();
  var a = t.Attach(1, new Dictionary<string, object?> { ["status"] = "new", ["total"] = 100m, ["note"] = null });
  var b = t.Attach(2, new Dictionary<string, object?> { ["status"] = "new", ["total"] = 50m });
  t.Attach(3, new Dictionary<string, object?> { ["status"] = "new" });
  Assert.Equal("Unchanged", t.State(1));

  a["total"] = 120m;
  a["status"] = "paid";
  b["status"] = "new";
  t.Remove(3);
  t.Add(4, new Dictionary<string, object?> { ["status"] = "new" });
  t.Add(5, new Dictionary<string, object?> { ["status"] = "new" });
  t.Remove(5);

  Assert.Equal("Modified", t.State(1));
  Assert.Equal("Unchanged", t.State(2));
  Assert.Equal("Deleted", t.State(3));
  Assert.Equal("Added", t.State(4));
  Assert.Equal("Detached", t.State(5));
  Assert.Equal("Detached", t.State(99));

  Assert.Equal(new List<string> { "UPDATE 1 SET status, total", "DELETE 3", "INSERT 4" }, t.SaveChanges());
  Assert.Equal("Unchanged", t.State(1));
  Assert.Equal("Unchanged", t.State(4));
  Assert.Equal("Detached", t.State(3));
  Assert.Equal(new List<string>(), t.SaveChanges());

  a["note"] = "gift";
  Assert.Equal(new List<string> { "UPDATE 1 SET note" }, t.SaveChanges());
solution: |
  public class MiniTracker
  {
      private sealed class Entry
      {
          public int Id;
          public Dictionary<string, object?> Values = new();
          public Dictionary<string, object?> Snapshot = new();
          public string Kind = "Unchanged";
      }

      private readonly List<Entry> _entries = new();

      private Entry? Find(int id) => _entries.FirstOrDefault(e => e.Id == id);

      public Dictionary<string, object?> Attach(int id, Dictionary<string, object?> values)
      {
          _entries.Add(new Entry { Id = id, Values = values, Snapshot = new Dictionary<string, object?>(values) });
          return values;
      }

      public void Add(int id, Dictionary<string, object?> values)
      {
          _entries.Add(new Entry { Id = id, Values = values, Kind = "Added" });
      }

      public void Remove(int id)
      {
          var e = Find(id);
          if (e is null) return;
          if (e.Kind == "Added") _entries.Remove(e);
          else e.Kind = "Deleted";
      }

      private List<string> Changed(Entry e) =>
          e.Values.Keys
              .Where(k => !e.Snapshot.TryGetValue(k, out var old) || !Equals(old, e.Values[k]))
              .OrderBy(k => k, StringComparer.Ordinal)
              .ToList();

      public string State(int id)
      {
          var e = Find(id);
          if (e is null) return "Detached";
          if (e.Kind != "Unchanged") return e.Kind;
          return Changed(e).Count > 0 ? "Modified" : "Unchanged";
      }

      public List<string> SaveChanges()
      {
          var commands = new List<string>();
          foreach (var e in _entries)
          {
              if (e.Kind == "Added") commands.Add($"INSERT {e.Id}");
              else if (e.Kind == "Deleted") commands.Add($"DELETE {e.Id}");
              else
              {
                  var changed = Changed(e);
                  if (changed.Count > 0) commands.Add($"UPDATE {e.Id} SET {string.Join(", ", changed)}");
              }
          }

          _entries.RemoveAll(e => e.Kind == "Deleted");
          foreach (var e in _entries)
          {
              e.Kind = "Unchanged";
              e.Snapshot = new Dictionary<string, object?>(e.Values);
          }
          return commands;
      }
  }
explain: |
  Так работает трекер EF Core: снимок при загрузке, сравнение при `SaveChanges`, `UPDATE` только изменённых столбцов. Присвоение того же значения (`status = "new"`) изменением не считается, а снимок обновляется после сохранения — поэтому повторный `SaveChanges` ничего не делает.
variants:
  - prompt: |
      Допишите `TrackingSession` — модель идентичности объектов в контексте. `db(id)` — запрос к базе: каждый вызов — новый объект `Product` или `null`. `Find(id)`: если объект с таким `Id` уже отслеживается — вернуть его **без** обращения к базе; иначе загрузить, начать отслеживать и вернуть. `Query(id)`: **всегда** обращается к базе; если объект с таким ключом уже отслеживается — вернуть отслеживаемый экземпляр, не меняя его значений; иначе начать отслеживать загруженный. `QueryNoTracking(id)`: всегда обращается к базе и возвращает загруженный объект, не отслеживая его.
    starter: |
      public class Product
      {
          public int Id { get; set; }
          public decimal Price { get; set; }
      }

      public class TrackingSession
      {
          public TrackingSession(Func<int, Product?> db)
          {
          }

          public Product? Find(int id)
          {
          }

          public Product? Query(int id)
          {
          }

          public Product? QueryNoTracking(int id)
          {
          }
      }
    tests: |
      var prices = new Dictionary<int, decimal> { [1] = 100m, [2] = 50m };
      int calls = 0;
      Product? Db(int id)
      {
          calls++;
          return prices.TryGetValue(id, out var p) ? new Product { Id = id, Price = p } : null;
      }

      var s = new TrackingSession(Db);
      var first = s.Find(1);
      Assert.Equal(1, calls);
      Assert.True(ReferenceEquals(first, s.Find(1)));
      Assert.Equal(1, calls);

      first!.Price = 90m;
      prices[1] = 120m;
      var again = s.Query(1);
      Assert.Equal(2, calls);
      Assert.True(ReferenceEquals(first, again));
      Assert.Equal(90m, again!.Price);

      var detached = s.QueryNoTracking(1);
      Assert.Equal(3, calls);
      Assert.False(ReferenceEquals(first, detached));
      Assert.Equal(120m, detached!.Price);

      var two = s.Query(2);
      Assert.True(ReferenceEquals(two, s.Find(2)));
      Assert.Equal(4, calls);

      Assert.Null(s.Find(7));
      Assert.Null(s.Find(7));
      Assert.Equal(6, calls);
    solution: |
      public class Product
      {
          public int Id { get; set; }
          public decimal Price { get; set; }
      }

      public class TrackingSession
      {
          private readonly Func<int, Product?> _db;
          private readonly Dictionary<int, Product> _tracked = new();

          public TrackingSession(Func<int, Product?> db)
          {
              _db = db;
          }

          public Product? Find(int id)
          {
              if (_tracked.TryGetValue(id, out var existing))
                  return existing;
              return Track(_db(id));
          }

          public Product? Query(int id)
          {
              var loaded = _db(id);
              if (loaded is null) return null;
              if (_tracked.TryGetValue(id, out var existing))
                  return existing;
              return Track(loaded);
          }

          public Product? QueryNoTracking(int id) => _db(id);

          private Product? Track(Product? p)
          {
              if (p is not null)
                  _tracked[p.Id] = p;
              return p;
          }
      }
    explain: |
      `Find` экономит запрос, если объект уже в контексте. Обычный запрос ходит в базу всегда, но возвращает уже отслеживаемый экземпляр и **не обновляет** его значения. Поэтому долгоживущий контекст показывает устаревшие данные, а `AsNoTracking` всегда отдаёт свежие.
```

```quiz
id: first-single-task
type: code
lang: csharp
prompt: |
  Допишите `Pick` — модель методов `First`, `FirstOrDefault`, `Single`, `SingleOrDefault`. Каждый метод читает последовательность не дальше, чем нужно: `First*` — не больше одного элемента (как `LIMIT 1`), `Single*` — не больше двух (как `LIMIT 2`). Нет элементов: `First` и `Single` бросают `InvalidOperationException("Sequence contains no elements")`, `*OrDefault` возвращают `default`. Больше одного элемента: `Single` и `SingleOrDefault` бросают `InvalidOperationException("Sequence contains more than one element")`. Не используйте одноимённые методы LINQ.
starter: |
  public static class Pick
  {
      public static T First<T>(IEnumerable<T> source)
      {
      }

      public static T? FirstOrDefault<T>(IEnumerable<T> source)
      {
      }

      public static T Single<T>(IEnumerable<T> source)
      {
      }

      public static T? SingleOrDefault<T>(IEnumerable<T> source)
      {
      }
  }
tests: |
  int read = 0;
  IEnumerable<int> Rows(params int[] values)
  {
      foreach (var v in values) { read++; yield return v; }
  }

  read = 0;
  Assert.Equal(5, Pick.First(Rows(5, 6, 7)));
  Assert.Equal(1, read);

  read = 0;
  Assert.Equal(0, Pick.FirstOrDefault(Rows()));
  Assert.Equal(0, read);

  read = 0;
  Assert.Equal(9, Pick.Single(Rows(9)));
  Assert.Equal(1, read);

  read = 0;
  var e1 = Assert.Throws<InvalidOperationException>(() => Pick.Single(Rows(1, 2, 3, 4)));
  Assert.Equal("Sequence contains more than one element", e1.Message);
  Assert.Equal(2, read);

  var e2 = Assert.Throws<InvalidOperationException>(() => Pick.First(Rows()));
  Assert.Equal("Sequence contains no elements", e2.Message);
  Assert.Throws<InvalidOperationException>(() => Pick.Single(Rows()));
  Assert.Null(Pick.SingleOrDefault(new List<string>()));
  Assert.Throws<InvalidOperationException>(() => Pick.SingleOrDefault(Rows(1, 2)));
  Assert.Equal("a", Pick.SingleOrDefault(new List<string> { "a" }));
solution: |
  public static class Pick
  {
      public static T First<T>(IEnumerable<T> source)
      {
          using var e = source.GetEnumerator();
          if (!e.MoveNext()) throw new InvalidOperationException("Sequence contains no elements");
          return e.Current;
      }

      public static T? FirstOrDefault<T>(IEnumerable<T> source)
      {
          using var e = source.GetEnumerator();
          return e.MoveNext() ? e.Current : default;
      }

      public static T Single<T>(IEnumerable<T> source)
      {
          using var e = source.GetEnumerator();
          if (!e.MoveNext()) throw new InvalidOperationException("Sequence contains no elements");
          var value = e.Current;
          if (e.MoveNext()) throw new InvalidOperationException("Sequence contains more than one element");
          return value;
      }

      public static T? SingleOrDefault<T>(IEnumerable<T> source)
      {
          using var e = source.GetEnumerator();
          if (!e.MoveNext()) return default;
          var value = e.Current;
          if (e.MoveNext()) throw new InvalidOperationException("Sequence contains more than one element");
          return value;
      }
  }
explain: |
  `Single` гарантирует, что результат ровно один, поэтому ему нужно проверить наличие второго — EF Core генерирует `LIMIT 2`. Если уникальность гарантирует ключ или уникальный индекс, `First` дешевле и честнее говорит о намерении «первый подходящий».
variants:
  - prompt: |
      Допишите `QueryBuilder` — модель того, как цепочка вызовов `IQueryable` превращается в один SQL. `Where(condition, value)` добавляет условие; плейсхолдер `?` в условии заменяется на `@p<n>`, где `n` — номер параметра (с 0), а значение добавляется в `Parameters`. Условия соединяются через ` AND `. `OrderBy(column)` и `OrderByDescending(column)` добавляют сортировку (`<column>` или `<column> DESC`), несколько сортировок — через `, `. `Skip(n)` и `Take(n)` задают `OFFSET` и `LIMIT`. Методы возвращают `this`. `ToSql()`: `SELECT * FROM <table>`, затем ` WHERE …`, ` ORDER BY …`, ` LIMIT n`, ` OFFSET n` — только заданные части, в этом порядке.
    starter: |
      public class QueryBuilder
      {
          public QueryBuilder(string table)
          {
          }

          public List<object?> Parameters { get; } = new();

          public QueryBuilder Where(string condition, object? value)
          {
          }

          public QueryBuilder OrderBy(string column)
          {
          }

          public QueryBuilder OrderByDescending(string column)
          {
          }

          public QueryBuilder Skip(int count)
          {
          }

          public QueryBuilder Take(int count)
          {
          }

          public string ToSql()
          {
          }
      }
    tests: |
      var q = new QueryBuilder("orders")
          .Where("customer_id = ?", 7)
          .Where("created_at >= ?", "2026-01-01")
          .OrderByDescending("created_at")
          .OrderBy("id")
          .Skip(40)
          .Take(20);
      Assert.Equal("SELECT * FROM orders WHERE customer_id = @p0 AND created_at >= @p1 ORDER BY created_at DESC, id LIMIT 20 OFFSET 40", q.ToSql());
      Assert.Equal(new List<object?> { 7, "2026-01-01" }, q.Parameters);

      Assert.Equal("SELECT * FROM customers", new QueryBuilder("customers").ToSql());
      Assert.Equal("SELECT * FROM orders LIMIT 1", new QueryBuilder("orders").Take(1).ToSql());
      Assert.Equal("SELECT * FROM orders WHERE total > @p0 OFFSET 10", new QueryBuilder("orders").Skip(10).Where("total > ?", 100m).ToSql());
    solution: |
      public class QueryBuilder
      {
          private readonly string _table;
          private readonly List<string> _where = new();
          private readonly List<string> _order = new();
          private int? _skip, _take;

          public QueryBuilder(string table)
          {
              _table = table;
          }

          public List<object?> Parameters { get; } = new();

          public QueryBuilder Where(string condition, object? value)
          {
              _where.Add(condition.Replace("?", "@p" + Parameters.Count));
              Parameters.Add(value);
              return this;
          }

          public QueryBuilder OrderBy(string column)
          {
              _order.Add(column);
              return this;
          }

          public QueryBuilder OrderByDescending(string column)
          {
              _order.Add(column + " DESC");
              return this;
          }

          public QueryBuilder Skip(int count)
          {
              _skip = count;
              return this;
          }

          public QueryBuilder Take(int count)
          {
              _take = count;
              return this;
          }

          public string ToSql()
          {
              var sql = "SELECT * FROM " + _table;
              if (_where.Count > 0) sql += " WHERE " + string.Join(" AND ", _where);
              if (_order.Count > 0) sql += " ORDER BY " + string.Join(", ", _order);
              if (_take is int take) sql += " LIMIT " + take;
              if (_skip is int skip) sql += " OFFSET " + skip;
              return sql;
          }
      }
    explain: |
      Каждый вызов `Where` или `OrderBy` у `IQueryable` только дописывает описание запроса, и SQL строится один раз — при выполнении. Значения уходят параметрами, а не вклеиваются в текст: так нет SQL-инъекций, и PostgreSQL может переиспользовать план запроса.
```

::::

::::traps

- **`IQueryable` выполняется при перечислении**, и каждый раз заново.
- **После `ToList()`/`AsEnumerable()` или через параметр `IEnumerable<T>` — всё в памяти.**
- **Непереводимый метод в `Where` — исключение**, а не тихая загрузка.
- **`Single` — `LIMIT 2` и исключение при дубликатах; `First` — `LIMIT 1`.**
- **Отслеживаемому объекту не нужен `Update`**: `SaveChanges` сам найдёт изменения.
- **`Update` пишет все столбцы** — риск затереть данные и overposting.
- **`AsNoTracking`-объекты не сохраняются.**
- **Повторный запрос не обновляет уже отслеживаемый объект.**

::::

::::summary

```quiz
id: tracking-recall
type: recall
prompt: Как EF Core выполняет запросы и отслеживает изменения?
answer: |
  **Запросы:** `IQueryable` — описание (дерево выражений), SQL при выполнении (`ToList`, `First`, `Count`, `Any`, `foreach`; Async-версии с токеном), каждый раз заново; запрос собирается по частям. После `ToList`/`AsEnumerable`/параметра `IEnumerable` — в памяти. Непереводимое в `Where` — исключение; клиентское вычисление — только в финальном `Select`. `First` — `LIMIT 1`, `Single` — `LIMIT 2`; `Find` сначала смотрит в контекст.
  **Отслеживание:** снимок при загрузке → `DetectChanges` в `SaveChanges` → `UPDATE` изменённых столбцов. Состояния Added/Unchanged/Modified/Deleted/Detached; после сохранения — Unchanged, сгенерированные ключи записаны. `SaveChanges` — одна транзакция. Identity resolution: одна строка — один объект, повторный запрос не перезаписывает значения.
  **Отключённые:** загрузить и перенести поля (безопасно) или `Update` (все столбцы, overposting).
  **Чтение:** `AsNoTracking` (быстрее, не сохраняется), проекции `Select` в DTO.
  **Middle:** цена `DetectChanges` на больших контекстах, `ChangeTracker.Clear()`, `Entry(...).Property(...).IsModified`.
```

::::

::::test

```quiz
id: test-execute-points
type: choice
part: "LINQ и SQL"
prompt: Какой из вызовов выполняет запрос к базе?
options:
  - "AnyAsync()"
  - "Where(...)"
  - "OrderBy(...)"
  - "Select(...)"
answer: 0
explain: |
  `Where`, `OrderBy`, `Select` только дописывают запрос. `Any`, `Count`, `First`, `ToList` выполняют его.
```

```quiz
id: test-compose
type: choice
part: "LINQ и SQL"
prompt: "Код добавляет к db.Orders условия Where в зависимости от фильтров, затем вызывает Skip(20).Take(10).ToListAsync(). Сколько SQL-запросов выполнится?"
options:
  - "Один, со всеми условиями, LIMIT и OFFSET"
  - "По одному на каждый Where"
  - "Два: выборка и подсчёт"
  - "Зависит от числа фильтров"
answer: 0
explain: |
  Запрос собирается по частям и выполняется один раз при `ToListAsync`.
```

```quiz
id: test-asenumerable
type: choice
part: "LINQ и SQL"
prompt: "db.Orders.AsEnumerable().Where(o => o.Total > 100).Take(5).ToList() — что уйдёт в базу?"
options:
  - "SELECT всех заказов без условия; фильтр и Take выполнятся в памяти"
  - "SELECT с WHERE total > 100 LIMIT 5"
  - "SELECT с LIMIT 5"
  - "Ничего, AsEnumerable отменяет запрос"
answer: 0
explain: |
  После `AsEnumerable` начинается LINQ to Objects. Правда, чтение строк остановится, когда `Take` наберёт пять, но условие в базу не попадёт.
```

```quiz
id: test-single-limit
type: choice
part: "LINQ и SQL"
prompt: Какой LIMIT EF Core добавит к запросу с SingleOrDefaultAsync?
options:
  - "LIMIT 2 — чтобы проверить, что строка не больше одной"
  - "LIMIT 1"
  - "Никакого"
  - "LIMIT 100"
answer: 0
explain: |
  Если вернутся две строки, `SingleOrDefault` бросит исключение.
```

```quiz
id: test-find
type: choice
part: "LINQ и SQL"
prompt: Чем db.Orders.Find(42) отличается от db.Orders.FirstOrDefault(o => o.Id == 42)?
options:
  - "Find сначала ищет среди отслеживаемых объектов и может вообще не обращаться к базе"
  - "Ничем"
  - "Find всегда выполняет два запроса"
  - "Find работает только с AsNoTracking"
answer: 0
explain: |
  `FirstOrDefault` всегда выполняет SQL-запрос, `Find` — только если объекта с этим ключом в контексте нет.
```

```quiz
id: test-generated-key
type: choice
part: "Отслеживание изменений"
prompt: "var o = new Order { Total = 10 }; db.Add(o); await db.SaveChangesAsync(); Чему равен o.Id после этого?"
options:
  - "Значению, сгенерированному базой"
  - "0"
  - "null"
  - "-1"
answer: 0
explain: |
  EF Core читает сгенерированный ключ (`RETURNING id`) и записывает его в объект.
```

```quiz
id: test-transaction
type: choice
part: "Отслеживание изменений"
prompt: SaveChanges должен выполнить 3 INSERT и 2 UPDATE, и второй UPDATE нарушает ограничение. Что окажется в базе?
options:
  - "Ничего из этих изменений: SaveChanges выполняет всё в одной транзакции"
  - "3 INSERT и первый UPDATE"
  - "Только INSERT"
  - "Всё, кроме второго UPDATE"
answer: 0
explain: |
  `SaveChanges` — атомарная операция: при ошибке транзакция откатывается целиком.
```

```quiz
id: test-same-instance
type: choice
part: "Отслеживание изменений"
prompt: В одном контексте дважды выполнили запрос, вернувший заказ 42. Что можно сказать об объектах?
options:
  - "Это один и тот же экземпляр"
  - "Это два разных объекта с одинаковыми данными"
  - "Второй запрос бросит исключение"
  - "Второй объект будет пустым"
answer: 0
explain: |
  Контекст гарантирует: одна строка — один отслеживаемый объект (identity resolution).
```

```quiz
id: test-stale
type: choice
part: "Отслеживание изменений"
prompt: Заказ загружен в контекст. Другой процесс изменил его в базе. Тот же контекст снова выполняет запрос этого заказа. Какие значения будут у объекта?
options:
  - "Прежние: уже отслеживаемый объект не перезаписывается результатами запроса"
  - "Новые из базы"
  - "Смесь старых и новых"
  - "Будет исключение конкурентности"
answer: 0
explain: |
  Поэтому контекст должен жить недолго. Получить свежие значения можно через `Reload()`, новый контекст или `AsNoTracking`.
```

```quiz
id: test-dto-update
type: choice
part: "Отслеживание изменений"
prompt: Почему для PUT в Web API безопаснее загрузить сущность и перенести в неё поля DTO, чем вызвать db.Update(entityFromJson)?
options:
  - "Update перезапишет все столбцы, включая те, что клиент не должен менять или не прислал"
  - "Update не сохраняет изменения"
  - "Update работает только с AsNoTracking"
  - "Загрузка сущности быстрее, чем Update"
answer: 0
explain: |
  Перенос полей явно перечисляет, что можно менять. Цена — один лишний `SELECT`.
```

```quiz
id: test-no-tracking-identity
type: choice
part: "AsNoTracking"
prompt: Запрос с AsNoTracking и Include возвращает 10 заказов одного покупателя. Сколько объектов Customer будет создано?
options:
  - "10 — без отслеживания нет identity resolution"
  - "1"
  - "0"
  - "11"
answer: 0
explain: |
  Если нужен один объект на строку без отслеживания, есть `AsNoTrackingWithIdentityResolution`.
```

```quiz
id: test-default-notracking
type: choice
part: "AsNoTracking"
prompt: Как сделать запросы контекста неотслеживаемыми по умолчанию?
options:
  - "UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking) в настройке контекста; отслеживание — через AsTracking()"
  - "Это невозможно"
  - "Вызвать ChangeTracker.Clear() один раз при старте"
  - "Зарегистрировать контекст как singleton"
answer: 0
explain: |
  Так удобно в сервисах, где почти все запросы только читают данные.
```

```quiz
id: test-clear
type: choice
part: "AsNoTracking"
level: middle
prompt: Зачем при пакетном импорте вызывают ChangeTracker.Clear() после каждого SaveChanges?
options:
  - "Чтобы контекст не копил отслеживаемые объекты и DetectChanges не замедлялся"
  - "Чтобы откатить транзакцию"
  - "Чтобы удалить строки из базы"
  - "Чтобы закрыть соединение"
answer: 0
explain: |
  Сохранённые объекты больше не нужны контексту, а их отслеживание стоит памяти и времени.
```

```quiz
id: test-is-modified
type: choice
part: "AsNoTracking"
level: middle
prompt: Как обновить у отключённого заказа только столбец status, не загружая его и не перезаписывая остальные столбцы?
options:
  - "db.Attach(order); db.Entry(order).Property(o => o.Status).IsModified = true; SaveChanges"
  - "db.Update(order)"
  - "db.Add(order)"
  - "Только загрузив заказ заранее"
answer: 0
explain: |
  `Attach` прикрепляет объект как `Unchanged`, а флаг `IsModified` включает в `UPDATE` один столбец. Для массовых обновлений есть ещё `ExecuteUpdate`.
```

::::
