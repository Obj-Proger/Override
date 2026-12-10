---
id: efcore.concurrency.concurrency
title: Транзакции и конкурентность
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 1
requires: [efcore.queries.performance]
quickCheck: [savechanges-tx, lost-update, concurrency-token, retry-strategy]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-lost-update
type: choice
prompt: "Два администратора одновременно открыли карточку товара с ценой 100. Первый сохранил цену 120, второй — 90, не перезагружая карточку. Какая цена останется в базе без защиты от конкурентности?"
options:
  - "90: второе сохранение молча затрёт первое"
  - "120: первое сохранение побеждает"
  - "Будет ошибка при втором сохранении"
  - "Среднее, 105"
answer: 0
explain: |
  Это потерянное обновление: каждый сохраняет свою версию, не зная о чужой. Об изменении первого администратора никто не узнает.
```

::::

::::part Транзакции

### SaveChanges — уже транзакция

Всё, что накопилось в контексте, `SaveChanges` отправляет **в одной транзакции**: три `INSERT` и два `UPDATE` либо применятся все, либо ни один. Для типичного запроса «изменить несколько сущностей и сохранить» явная транзакция не нужна.

### Явная транзакция

Она нужна, когда атомарными должны быть **несколько** операций: два вызова `SaveChanges`, `SaveChanges` вместе с `ExecuteUpdate` или сырым SQL, или чтение, от которого зависит запись.

```csharp
await using var tx = await db.Database.BeginTransactionAsync(ct);

var from = await db.Accounts.SingleAsync(a => a.Id == fromId, ct);
from.Balance -= amount;
await db.SaveChangesAsync(ct);

await db.Accounts
    .Where(a => a.Id == toId)
    .ExecuteUpdateAsync(s => s.SetProperty(a => a.Balance, a => a.Balance + amount), ct);

await tx.CommitAsync(ct);
```

Если до `CommitAsync` вылетит исключение, `await using` освободит транзакцию **без фиксации** — она откатится. Явный `RollbackAsync` нужен, только если вы обработали ошибку и продолжаете работу.

Уровень изоляции задаётся параметром: `BeginTransactionAsync(IsolationLevel.Serializable, ct)`. По умолчанию в PostgreSQL — Read Committed.

### Транзакция и сбои соединения

Npgsql умеет повторять операции при временных сбоях (`EnableRetryOnFailure`). Но повторить половину транзакции нельзя — нужно повторить её **целиком**. Поэтому при включённых повторах явная транзакция оборачивается в стратегию выполнения:

```csharp
var strategy = db.Database.CreateExecutionStrategy();
await strategy.ExecuteAsync(async () =>
{
    await using var tx = await db.Database.BeginTransactionAsync(ct);
    // ... вся работа транзакции ...
    await tx.CommitAsync(ct);
});
```

Без этого EF Core бросит исключение: стратегия с повторами не разрешает транзакции, начатые вне неё. Код внутри лямбды должен быть безопасен для повторного выполнения.

```quiz
id: savechanges-tx
type: choice
prompt: Нужна ли явная транзакция, чтобы добавить заказ и его строки одним вызовом SaveChangesAsync атомарно?
options:
  - "Нет: SaveChanges сам выполняет все команды в одной транзакции"
  - "Да, иначе каждая строка сохранится отдельно"
  - "Да, но только в PostgreSQL"
  - "Нет, потому что EF Core вообще не использует транзакции"
answer: 0
explain: |
  Явная транзакция нужна, когда атомарными должны быть несколько вызовов или `SaveChanges` вместе с другими командами.
variants:
  - prompt: В каком случае явная транзакция действительно нужна?
    options:
      - "Когда два вызова SaveChanges или SaveChanges и ExecuteUpdate должны примениться вместе"
      - "Для каждого вызова SaveChanges"
      - "Для любого запроса на чтение"
      - "Только для удаления"
    explain: |
      Каждая из этих операций по отдельности атомарна, а вместе — нет.
```

```quiz
id: retry-strategy
type: choice
prompt: Включён EnableRetryOnFailure. Почему явную транзакцию оборачивают в strategy.ExecuteAsync?
options:
  - "При сбое повторить можно только всю транзакцию целиком, и стратегия перезапускает весь блок"
  - "Иначе транзакция не откатится"
  - "Стратегия ускоряет транзакцию"
  - "Без неё нельзя выбрать уровень изоляции"
answer: 0
explain: |
  Повтор отдельной команды посреди транзакции после разрыва соединения бессмыслен: транзакция на сервере уже откатилась.
variants:
  - prompt: "await using var tx = await db.Database.BeginTransactionAsync(); ... — до CommitAsync вылетело исключение. Что станет с изменениями?"
    options:
      - "Откатятся: транзакция освобождается без фиксации"
      - "Зафиксируются при Dispose"
      - "Останутся в подвешенном состоянии до перезапуска"
      - "Зафиксируется то, что успел сохранить SaveChanges"
    explain: |
      Без `Commit` изменения транзакции не применяются. `Dispose` откатывает незавершённую транзакцию.
```

::::

::::part Оптимистичная конкурентность

### Потерянное обновление

Пользователь загрузил запись, подумал минуту и сохранил. За это время кто-то другой её поменял. Без защиты последнее сохранение молча затирает предыдущее. Держать блокировку, пока человек думает, нельзя. Решение — **оптимистичная конкурентность**: не блокировать, а при сохранении проверить, что запись не изменилась.

### Токен конкурентности

У сущности есть свойство-версия. EF Core добавляет его в условие `UPDATE` и `DELETE`:

```sql
UPDATE products SET price = @p0
WHERE id = @p1 AND xmin = @p2  -- версия, прочитанная при загрузке
```

Если кто-то успел изменить строку, версия уже другая, и команда обновит **0 строк**. EF Core видит это и бросает `DbUpdateConcurrencyException`.

В PostgreSQL удобно использовать системный столбец `xmin` — номер транзакции, последней изменившей строку. Он меняется при каждом обновлении сам:

```csharp
public class Product
{
    public int Id { get; set; }
    public decimal Price { get; set; }

    [Timestamp]
    public uint Version { get; set; }  // Npgsql сопоставит с xmin
}
```

Другие варианты: свой столбец-счётчик, который приложение увеличивает при сохранении, или `[ConcurrencyCheck]` на отдельных свойствах — тогда в `WHERE` попадают их старые значения.

### Обработка конфликта

```csharp
try
{
    await db.SaveChangesAsync(ct);
}
catch (DbUpdateConcurrencyException)
{
    return Conflict("Запись изменили. Обновите страницу и повторите.");  // 409
}
```

Что делать дальше — решает бизнес:

- **сообщить пользователю** (409 Conflict) и дать перезагрузить — самый частый вариант;
- **«побеждает клиент»** — перечитать текущую версию из базы (`entry.GetDatabaseValues()`), записать её в `OriginalValues` и сохранить снова;
- **«побеждает база»** — `entry.Reload()` и отбросить свои изменения;
- **слияние** — если менялись разные поля, объединить.

В Web API версию отдают клиенту вместе с данными, а клиент присылает её обратно с изменениями. Перед сохранением её записывают в `OriginalValues` — именно с ней EF Core сравнит строку в базе.

```quiz
id: lost-update
type: choice
prompt: Что делает токен конкурентности при сохранении?
options:
  - "Добавляет старую версию в WHERE у UPDATE и DELETE; если строка изменилась, обновится 0 строк и будет исключение"
  - "Блокирует строку, пока пользователь редактирует её"
  - "Сохраняет все версии строки в отдельной таблице"
  - "Запрещает два одновременных подключения к базе"
answer: 0
explain: |
  Это оптимистичный подход: конфликт обнаруживается при сохранении, а не предотвращается блокировкой.
```

```quiz
id: concurrency-token
type: choice
prompt: Почему в PostgreSQL в качестве версии удобно использовать xmin?
options:
  - "Это системный столбец, который сам меняется при каждом обновлении строки"
  - "Это столбец с датой последнего изменения, его заполняет триггер"
  - "Он хранит число чтений строки"
  - "Его нужно увеличивать вручную"
answer: 0
explain: |
  `xmin` — номер транзакции, создавшей текущую версию строки. Добавлять столбец и следить за ним не нужно.
variants:
  - prompt: Какое исключение бросает SaveChanges, если UPDATE с проверкой версии затронул 0 строк?
    options:
      - "DbUpdateConcurrencyException"
      - "InvalidOperationException"
      - "TimeoutException"
      - "Никакого, SaveChanges вернёт 0"
    explain: |
      EF Core ожидал обновить одну строку. Ноль означает, что строку изменили или удалили.
```

::::

::::part Пессимистичные блокировки

### Когда конфликт нельзя допустить

Оптимистичный подход хорош, когда конфликты редки и их можно показать пользователю. Но бывают операции, где проверка и запись должны идти строго по очереди: списание остатка, выдача последнего места, номер документа. Тогда строку **блокируют** до конца транзакции.

### FOR UPDATE

LINQ не выражает `SELECT … FOR UPDATE`, поэтому используют сырой SQL внутри транзакции:

```csharp
await using var tx = await db.Database.BeginTransactionAsync(ct);

var item = await db.Stock
    .FromSql($"SELECT * FROM stock WHERE product_id = {id} FOR UPDATE")
    .SingleAsync(ct);

if (item.Quantity < qty) return Conflict();
item.Quantity -= qty;
await db.SaveChangesAsync(ct);
await tx.CommitAsync(ct);
```

Второй запрос с `FOR UPDATE` к той же строке **ждёт**, пока первая транзакция не завершится, и прочитает уже обновлённое значение.

### Атомарная команда

Часто блокировка вообще не нужна: проверку можно встроить в саму команду.

```csharp
var updated = await db.Stock
    .Where(s => s.ProductId == id && s.Quantity >= qty)
    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Quantity, x => x.Quantity - qty), ct);
if (updated == 0) return Conflict();
```

Одна команда `UPDATE` атомарна: две одновременные не спишут больше, чем есть.

:::level middle

### Serializable и повтор

На уровне Serializable PostgreSQL сам находит конфликтующие транзакции и прерывает одну из них с ошибкой сериализации (SQLSTATE `40001`). Такую транзакцию нужно **повторить целиком** — стратегия выполнения Npgsql считает эту ошибку временной и умеет повторять. Блокировок в коде нет, но код транзакции обязан быть повторяемым.

### Блокировки и длинные транзакции

Транзакция с `FOR UPDATE` держит блокировку и соединение до `Commit`. Внешний HTTP-вызов, ожидание пользователя или тяжёлые вычисления внутри неё — путь к очередям ожидания и исчерпанию пула соединений. Блокировки берут как можно позже и в одном порядке во всех транзакциях, чтобы не получить взаимную блокировку.

```quiz
id: serializable-retry
type: choice
prompt: Транзакция на уровне Serializable упала с ошибкой сериализации (40001). Что правильно сделать?
options:
  - "Повторить всю транзакцию с начала"
  - "Повторить только последнюю команду"
  - "Снизить уровень изоляции до Read Uncommitted"
  - "Игнорировать: данные всё равно сохранились"
answer: 0
explain: |
  PostgreSQL откатил транзакцию, чтобы сохранить сериализуемость. Её чтения могли устареть, поэтому повторяется всё.
```

:::

```quiz
id: for-update
type: choice
prompt: Две транзакции одновременно выполняют SELECT ... FOR UPDATE одной строки остатка. Что произойдёт со второй?
options:
  - "Будет ждать, пока первая не завершится, и прочитает уже обновлённое значение"
  - "Прочитает старое значение и продолжит"
  - "Сразу получит ошибку"
  - "Заблокирует первую"
answer: 0
explain: |
  `FOR UPDATE` берёт блокировку строки до конца транзакции. Другие желающие заблокировать её же стоят в очереди.
variants:
  - prompt: "Как списать товар без явной блокировки, но и без перерасхода?"
    options:
      - "Одним UPDATE с условием quantity >= qty и проверкой числа обновлённых строк"
      - "Прочитать остаток, проверить в C# и сохранить через SaveChanges"
      - "Включить AsNoTracking"
      - "Никак, без FOR UPDATE это невозможно"
    explain: |
      Проверка и изменение в одной команде атомарны. Ноль обновлённых строк — товара не хватило.
```

```quiz
id: optimistic-vs-pessimistic
type: choice
prompt: Когда оптимистичная конкурентность подходит лучше пессимистичной блокировки?
options:
  - "Когда конфликты редки, а между чтением и сохранением проходит много времени — например, пользователь редактирует форму"
  - "Когда десятки запросов в секунду меняют одну и ту же строку"
  - "Когда конфликт недопустим ни при каких условиях"
  - "Никогда"
answer: 0
explain: |
  Держать блокировку, пока человек думает, нельзя. А при частых конфликтах оптимистичный подход превращается в бесконечные повторы.
```

::::

::::practice

```quiz
id: versioned-task
type: code
lang: csharp
prompt: |
  Допишите `VersionedStore` — модель оптимистичной конкурентности. `Insert(id, value)` создаёт запись с версией 1. `Get(id)` возвращает `(Value, Version)` или бросает `KeyNotFoundException`. `Update(id, value, expectedVersion)` — как `UPDATE … WHERE id = @id AND version = @expected`: если записи нет или версия не совпадает, бросает `ConcurrencyException`, иначе записывает значение, увеличивает версию на 1 и возвращает новую. `Delete(id, expectedVersion)` — удаляет при совпадении версии, иначе `ConcurrencyException`.
starter: |
  public class ConcurrencyException : Exception
  {
      public ConcurrencyException(string message) : base(message) { }
  }

  public class VersionedStore
  {
      public void Insert(int id, string value)
      {
      }

      public (string Value, int Version) Get(int id)
      {
      }

      public int Update(int id, string value, int expectedVersion)
      {
      }

      public void Delete(int id, int expectedVersion)
      {
      }
  }
tests: |
  var store = new VersionedStore();
  store.Insert(1, "price=100");
  var (value, v1) = store.Get(1);
  Assert.Equal("price=100", value);
  Assert.Equal(1, v1);

  var adminA = store.Get(1);
  var adminB = store.Get(1);
  Assert.Equal(2, store.Update(1, "price=120", adminA.Version));
  Assert.Throws<ConcurrencyException>(() => store.Update(1, "price=90", adminB.Version));
  Assert.Equal("price=120", store.Get(1).Value);

  var fresh = store.Get(1);
  Assert.Equal(3, store.Update(1, "price=90", fresh.Version));

  Assert.Throws<ConcurrencyException>(() => store.Delete(1, 2));
  store.Delete(1, 3);
  Assert.Throws<KeyNotFoundException>(() => store.Get(1));
  Assert.Throws<ConcurrencyException>(() => store.Update(1, "x", 3));
  Assert.Throws<ConcurrencyException>(() => store.Delete(1, 3));
solution: |
  public class ConcurrencyException : Exception
  {
      public ConcurrencyException(string message) : base(message) { }
  }

  public class VersionedStore
  {
      private readonly Dictionary<int, (string Value, int Version)> _rows = new();

      public void Insert(int id, string value) => _rows.Add(id, (value, 1));

      public (string Value, int Version) Get(int id) =>
          _rows.TryGetValue(id, out var row) ? row : throw new KeyNotFoundException($"Row {id} not found");

      public int Update(int id, string value, int expectedVersion)
      {
          if (!_rows.TryGetValue(id, out var row) || row.Version != expectedVersion)
              throw new ConcurrencyException($"Row {id} was changed or deleted");
          var next = row.Version + 1;
          _rows[id] = (value, next);
          return next;
      }

      public void Delete(int id, int expectedVersion)
      {
          if (!_rows.TryGetValue(id, out var row) || row.Version != expectedVersion)
              throw new ConcurrencyException($"Row {id} was changed or deleted");
          _rows.Remove(id);
      }
  }
explain: |
  Второй администратор сохранял с версией 1, а в базе уже 2 — `UPDATE` с условием на версию не нашёл бы строку. EF Core видит «0 строк обновлено» и бросает `DbUpdateConcurrencyException`. Правильная реакция — перечитать запись и решить, что делать с конфликтом.
variants:
  - prompt: |
      Допишите `Merge.ThreeWay` — слияние при конфликте конкурентности. `original` — значения, которые клиент загрузил; `mine` — что он хочет сохранить; `database` — текущие значения в базе. Все три словаря содержат одни и те же ключи. Для каждого поля: если клиент его не менял — берётся значение из базы; если менял только клиент — его значение; если менялись оба и пришли к одному значению — оно; если оба поменяли по-разному — поле попадает в конфликты, а в результат идёт значение из базы. Верните `MergeResult` с объединёнными значениями и списком конфликтующих полей в порядке Ordinal.
    starter: |
      public record MergeResult(Dictionary<string, string> Values, List<string> Conflicts);

      public static class Merge
      {
          public static MergeResult ThreeWay(
              Dictionary<string, string> original,
              Dictionary<string, string> mine,
              Dictionary<string, string> database)
          {
          }
      }
    tests: |
      var original = new Dictionary<string, string> { ["price"] = "100", ["name"] = "Tea", ["stock"] = "5", ["color"] = "red" };
      var mine     = new Dictionary<string, string> { ["price"] = "120", ["name"] = "Tea", ["stock"] = "7", ["color"] = "blue" };
      var database = new Dictionary<string, string> { ["price"] = "100", ["name"] = "Green tea", ["stock"] = "3", ["color"] = "blue" };

      var r = Merge.ThreeWay(original, mine, database);
      Assert.Equal("120", r.Values["price"]);
      Assert.Equal("Green tea", r.Values["name"]);
      Assert.Equal("3", r.Values["stock"]);
      Assert.Equal("blue", r.Values["color"]);
      Assert.Equal(new List<string> { "stock" }, r.Conflicts);

      var same = Merge.ThreeWay(original, original, original);
      Assert.Equal(0, same.Conflicts.Count);
      Assert.Equal("Tea", same.Values["name"]);
    solution: |
      public record MergeResult(Dictionary<string, string> Values, List<string> Conflicts);

      public static class Merge
      {
          public static MergeResult ThreeWay(
              Dictionary<string, string> original,
              Dictionary<string, string> mine,
              Dictionary<string, string> database)
          {
              var values = new Dictionary<string, string>();
              var conflicts = new List<string>();
              foreach (var key in original.Keys)
              {
                  var o = original[key];
                  var m = mine[key];
                  var d = database[key];
                  bool iChanged = m != o;
                  bool theyChanged = d != o;
                  if (!iChanged) values[key] = d;
                  else if (!theyChanged || m == d) values[key] = m;
                  else
                  {
                      values[key] = d;
                      conflicts.Add(key);
                  }
              }
              conflicts.Sort(StringComparer.Ordinal);
              return new MergeResult(values, conflicts);
          }
      }
    explain: |
      В EF Core три набора значений дают `entry.OriginalValues`, `entry.CurrentValues` и `entry.GetDatabaseValues()`. Изменения разных полей сливаются без вопросов, а настоящий конфликт — одно поле, разные новые значения — показывают пользователю.
```

```quiz
id: tx-task
type: code
lang: csharp
prompt: |
  Допишите `MiniTransaction` — модель транзакции над хранилищем `Dictionary<string, int>`. Изменения буферизуются: `Set(key, value)` и `Delete(key)` не трогают хранилище до `Commit`. `Get(key)` внутри транзакции видит свои изменения (удалённый ключ — `null`), иначе читает хранилище. `Commit()` применяет все изменения разом. `Rollback()` отбрасывает их. После `Commit` или `Rollback` любые операции, включая повторный `Commit`, бросают `InvalidOperationException`. `Dispose()` без `Commit` равносилен откату, а после завершения ничего не делает.
starter: |
  public class MiniTransaction : IDisposable
  {
      public MiniTransaction(Dictionary<string, int> store)
      {
      }

      public int? Get(string key)
      {
      }

      public void Set(string key, int value)
      {
      }

      public void Delete(string key)
      {
      }

      public void Commit()
      {
      }

      public void Rollback()
      {
      }

      public void Dispose()
      {
      }
  }
tests: |
  var store = new Dictionary<string, int> { ["alice"] = 100, ["bob"] = 50, ["old"] = 1 };

  using (var tx = new MiniTransaction(store))
  {
      tx.Set("alice", tx.Get("alice")!.Value - 30);
      tx.Set("bob", tx.Get("bob")!.Value + 30);
      tx.Delete("old");
      Assert.Equal(70, tx.Get("alice"));
      Assert.Null(tx.Get("old"));
      Assert.Equal(100, store["alice"]);
      tx.Commit();
      Assert.Throws<InvalidOperationException>(() => tx.Set("x", 1));
      Assert.Throws<InvalidOperationException>(() => tx.Commit());
  }
  Assert.Equal(70, store["alice"]);
  Assert.Equal(80, store["bob"]);
  Assert.False(store.ContainsKey("old"));

  try
  {
      using var tx = new MiniTransaction(store);
      tx.Set("alice", 0);
      tx.Delete("bob");
      throw new TimeoutException();
  }
  catch (TimeoutException) { }
  Assert.Equal(70, store["alice"]);
  Assert.Equal(80, store["bob"]);

  var t2 = new MiniTransaction(store);
  t2.Delete("alice");
  t2.Set("alice", 5);
  t2.Set("carol", 9);
  t2.Rollback();
  Assert.Throws<InvalidOperationException>(() => t2.Get("alice"));
  t2.Dispose();
  Assert.False(store.ContainsKey("carol"));

  var t3 = new MiniTransaction(store);
  t3.Delete("alice");
  t3.Set("alice", 5);
  t3.Commit();
  Assert.Equal(5, store["alice"]);
solution: |
  public class MiniTransaction : IDisposable
  {
      private readonly Dictionary<string, int> _store;
      private readonly Dictionary<string, int?> _changes = new();
      private bool _done;

      public MiniTransaction(Dictionary<string, int> store)
      {
          _store = store;
      }

      private void EnsureActive()
      {
          if (_done) throw new InvalidOperationException("The transaction has completed");
      }

      public int? Get(string key)
      {
          EnsureActive();
          if (_changes.TryGetValue(key, out var changed)) return changed;
          return _store.TryGetValue(key, out var v) ? v : null;
      }

      public void Set(string key, int value)
      {
          EnsureActive();
          _changes[key] = value;
      }

      public void Delete(string key)
      {
          EnsureActive();
          _changes[key] = null;
      }

      public void Commit()
      {
          EnsureActive();
          foreach (var (key, value) in _changes)
          {
              if (value is int v) _store[key] = v;
              else _store.Remove(key);
          }
          _done = true;
      }

      public void Rollback()
      {
          EnsureActive();
          _changes.Clear();
          _done = true;
      }

      public void Dispose()
      {
          if (_done) return;
          _changes.Clear();
          _done = true;
      }
  }
explain: |
  Так ведёт себя `IDbContextTransaction`: изменения видны внутри транзакции, применяются при `Commit`, а `Dispose` без `Commit` откатывает. Поэтому шаблон `await using var tx = …; …; await tx.CommitAsync();` безопасен — исключение до фиксации ничего не оставит в базе.
variants:
  - prompt: |
      Допишите `SavepointTransaction` — транзакцию с точками сохранения над `Dictionary<string, int>`. `Set(key, value)` буферизует изменение, `Get(key)` видит буфер, иначе хранилище, иначе `null`. `Save(name)` запоминает текущее состояние буфера под именем (повторное имя перезаписывает точку). `RollbackTo(name)` возвращает буфер к состоянию точки; точки, созданные **после** неё, удаляются, сама точка остаётся. Неизвестное имя — `InvalidOperationException`. `Commit()` записывает буфер в хранилище.
    starter: |
      public class SavepointTransaction
      {
          public SavepointTransaction(Dictionary<string, int> store)
          {
          }

          public int? Get(string key)
          {
          }

          public void Set(string key, int value)
          {
          }

          public void Save(string name)
          {
          }

          public void RollbackTo(string name)
          {
          }

          public void Commit()
          {
          }
      }
    tests: |
      var store = new Dictionary<string, int> { ["a"] = 1 };
      var tx = new SavepointTransaction(store);
      tx.Set("a", 2);
      tx.Save("s1");
      tx.Set("a", 3);
      tx.Set("b", 10);
      tx.Save("s2");
      tx.Set("c", 20);

      tx.RollbackTo("s1");
      Assert.Equal(2, tx.Get("a"));
      Assert.Null(tx.Get("b"));
      Assert.Throws<InvalidOperationException>(() => tx.RollbackTo("s2"));

      tx.Set("d", 4);
      tx.RollbackTo("s1");
      Assert.Null(tx.Get("d"));
      Assert.Throws<InvalidOperationException>(() => tx.RollbackTo("nope"));

      tx.Set("e", 5);
      tx.Commit();
      Assert.Equal(2, store["a"]);
      Assert.Equal(5, store["e"]);
      Assert.False(store.ContainsKey("b"));
      Assert.False(store.ContainsKey("d"));
    solution: |
      public class SavepointTransaction
      {
          private readonly Dictionary<string, int> _store;
          private Dictionary<string, int> _buffer = new();
          private readonly List<(string Name, Dictionary<string, int> State)> _points = new();

          public SavepointTransaction(Dictionary<string, int> store)
          {
              _store = store;
          }

          public int? Get(string key)
          {
              if (_buffer.TryGetValue(key, out var v)) return v;
              return _store.TryGetValue(key, out var s) ? s : null;
          }

          public void Set(string key, int value) => _buffer[key] = value;

          public void Save(string name)
          {
              _points.RemoveAll(p => p.Name == name);
              _points.Add((name, new Dictionary<string, int>(_buffer)));
          }

          public void RollbackTo(string name)
          {
              int index = _points.FindIndex(p => p.Name == name);
              if (index < 0) throw new InvalidOperationException($"No savepoint '{name}'");
              _points.RemoveRange(index + 1, _points.Count - index - 1);
              _buffer = new Dictionary<string, int>(_points[index].State);
          }

          public void Commit()
          {
              foreach (var (key, value) in _buffer) _store[key] = value;
              _buffer.Clear();
              _points.Clear();
          }
      }
    explain: |
      В EF Core это `tx.CreateSavepointAsync("name")` и `tx.RollbackToSavepointAsync("name")`, в SQL — `SAVEPOINT` и `ROLLBACK TO SAVEPOINT`. Откат к точке отменяет только часть работы, транзакция продолжается. EF Core и сам ставит точку перед `SaveChanges` внутри явной транзакции, чтобы при ошибке откатить только этот вызов.
```

::::

::::traps

- **`SaveChanges` уже атомарен**; явная транзакция — для нескольких операций.
- **`Dispose` без `Commit` — откат.**
- **С `EnableRetryOnFailure` явная транзакция — только внутри `strategy.ExecuteAsync`**, и код должен быть повторяемым.
- **Без токена конкурентности последнее сохранение молча затирает предыдущее.**
- **`DbUpdateConcurrencyException` = 0 строк обновлено** — решить: 409, клиент побеждает, база побеждает, слияние.
- **В Web API версия ходит к клиенту и обратно** и записывается в `OriginalValues`.
- **`FOR UPDATE` — только внутри транзакции** и держит блокировку до её конца.
- **Проверка в C# + `SaveChanges` — гонка**; атомарный `UPDATE … WHERE quantity >= @qty` — нет.

::::

::::summary

```quiz
id: concurrency-recall
type: recall
prompt: Как в EF Core работать с транзакциями и одновременными изменениями?
answer: |
  **Транзакции:** `SaveChanges` — одна транзакция. Явная (`BeginTransactionAsync`, уровень изоляции параметром) — для нескольких `SaveChanges`, `ExecuteUpdate`, сырого SQL; `await using` + `CommitAsync`, `Dispose` без коммита откатывает. С `EnableRetryOnFailure` — внутри `CreateExecutionStrategy().ExecuteAsync`, весь блок повторяем.
  **Оптимистичная:** токен (`xmin` через `[Timestamp] uint`, свой счётчик, `[ConcurrencyCheck]`) в `WHERE` у UPDATE/DELETE; 0 строк → `DbUpdateConcurrencyException`. Реакция: 409, client wins (`GetDatabaseValues` → `OriginalValues`), database wins (`Reload`), слияние. В API версия идёт клиенту и обратно.
  **Пессимистичная:** `FromSql(... FOR UPDATE)` в транзакции — вторая ждёт. Часто лучше атомарный `UPDATE` с условием и проверкой числа строк.
  **Выбор:** редкие конфликты и долгое редактирование — оптимистичная; горячая строка и недопустимый конфликт — блокировка или атомарная команда.
  **Middle:** Serializable + ошибка 40001 → повтор всей транзакции; блокировки позже и в одном порядке, без внешних вызовов внутри транзакции.
```

::::

::::test

```quiz
id: test-two-savechanges
type: choice
part: "Транзакции"
prompt: Код вызывает SaveChangesAsync дважды без явной транзакции, и второй вызов падает. Что окажется в базе?
options:
  - "Изменения первого вызова: каждый SaveChanges — своя транзакция"
  - "Ничего: оба вызова откатятся"
  - "Изменения обоих вызовов"
  - "Только изменения второго"
answer: 0
explain: |
  Чтобы оба вызова применились или не применились вместе, нужна общая явная транзакция.
```

```quiz
id: test-isolation-param
type: choice
part: "Транзакции"
prompt: Как начать транзакцию EF Core с уровнем изоляции Serializable?
options:
  - "db.Database.BeginTransactionAsync(IsolationLevel.Serializable)"
  - "db.SaveChangesAsync(IsolationLevel.Serializable)"
  - "Только сырым SQL SET TRANSACTION"
  - "UseSerializable() при настройке контекста"
answer: 0
explain: |
  Без параметра используется уровень базы по умолчанию — в PostgreSQL это Read Committed.
```

```quiz
id: test-strategy-error
type: choice
part: "Транзакции"
prompt: С включённым EnableRetryOnFailure код вызывает BeginTransactionAsync напрямую, вне стратегии выполнения. Что произойдёт?
options:
  - "EF Core бросит исключение: стратегия с повторами требует выполнять транзакцию через ExecuteAsync"
  - "Транзакция будет работать без повторов"
  - "Транзакция повторится автоматически"
  - "Ничего особенного"
answer: 0
explain: |
  Стратегия не может повторить половину транзакции, поэтому требует, чтобы вся транзакция была внутри повторяемого блока.
```

```quiz
id: test-retry-idempotent
type: choice
part: "Транзакции"
prompt: Почему код внутри strategy.ExecuteAsync должен быть безопасен для повторного выполнения?
options:
  - "При временном сбое стратегия выполнит весь блок заново"
  - "Он выполняется параллельно в нескольких потоках"
  - "Стратегия всегда выполняет блок дважды"
  - "Это требование только для чтения"
answer: 0
explain: |
  Например, отправка письма внутри блока может уйти дважды, а изменения объектов в памяти — примениться повторно.
```

```quiz
id: test-xmin-config
type: choice
part: "Оптимистичная конкурентность"
prompt: Как в Npgsql сделать токеном конкурентности системный столбец xmin?
options:
  - "Объявить свойство uint с атрибутом [Timestamp] (или IsRowVersion())"
  - "Добавить столбец xmin в миграцию"
  - "Включить AsNoTracking"
  - "Это невозможно"
answer: 0
explain: |
  Npgsql сопоставит такое свойство с `xmin`. Добавлять столбец не нужно — он есть у каждой строки.
```

```quiz
id: test-concurrency-check
type: choice
part: "Оптимистичная конкурентность"
prompt: Что делает атрибут [ConcurrencyCheck] на свойстве Price?
options:
  - "Добавляет исходное значение Price в WHERE при UPDATE и DELETE"
  - "Запрещает менять Price"
  - "Блокирует строку при чтении"
  - "Увеличивает Price при каждом сохранении"
answer: 0
explain: |
  Если кто-то изменил цену, условие не совпадёт, и `SaveChanges` бросит `DbUpdateConcurrencyException`.
```

```quiz
id: test-409
type: choice
part: "Оптимистичная конкурентность"
prompt: Какой HTTP-статус обычно возвращает API, когда сохранение не удалось из-за изменения записи другим пользователем?
options:
  - "409 Conflict"
  - "404 Not Found"
  - "500 Internal Server Error"
  - "401 Unauthorized"
answer: 0
explain: |
  Клиент может перечитать запись и повторить изменение.
```

```quiz
id: test-client-version
type: choice
part: "Оптимистичная конкурентность"
prompt: "PUT в Web API: сущность загружается заново, и в неё переносятся поля DTO. Как сделать, чтобы проверка конкурентности сравнивала с версией, которую видел клиент?"
options:
  - "Отдать версию клиенту и при сохранении записать присланную версию в OriginalValues токена"
  - "Ничего не делать: свежезагруженная сущность уже содержит нужную версию"
  - "Вызвать Reload перед сохранением"
  - "Использовать AsNoTracking"
answer: 0
explain: |
  Свежезагруженная сущность содержит текущую версию из базы, и проверка всегда пройдёт. Сравнивать нужно с версией, на которой клиент основывал правку.
```

```quiz
id: test-database-wins
type: choice
part: "Оптимистичная конкурентность"
prompt: Что означает стратегия «побеждает база» при обработке DbUpdateConcurrencyException?
options:
  - "Отбросить свои изменения и перечитать сущность из базы (Reload)"
  - "Сохранить свои изменения поверх чужих"
  - "Удалить запись"
  - "Повторять сохранение до успеха"
answer: 0
explain: |
  «Побеждает клиент» — наоборот: записать текущие значения базы в `OriginalValues` и сохранить свои.
```

```quiz
id: test-check-then-act
type: choice
part: "Пессимистичные блокировки"
prompt: "Код читает остаток, проверяет if (stock.Quantity >= qty) и уменьшает его через SaveChanges. Что может пойти не так при двух одновременных заказах?"
options:
  - "Оба прочитают одно значение, оба пройдут проверку, и товара спишется больше, чем было"
  - "Ничего, SaveChanges выполняется в транзакции"
  - "Второй заказ всегда получит DbUpdateConcurrencyException"
  - "PostgreSQL сам отклонит второй заказ"
answer: 0
explain: |
  Транзакция `SaveChanges` не защищает чтение, сделанное до неё. Нужна блокировка, токен конкурентности или атомарный `UPDATE` с условием.
```

```quiz
id: test-for-update-tx
type: choice
part: "Пессимистичные блокировки"
prompt: Зачем SELECT ... FOR UPDATE выполнять внутри явной транзакции?
options:
  - "Блокировка держится до конца транзакции; без неё запрос — отдельная транзакция, и блокировка снимется сразу"
  - "Иначе FOR UPDATE не скомпилируется"
  - "Транзакция ускоряет блокировку"
  - "Это не нужно"
answer: 0
explain: |
  Смысл в том, чтобы удерживать строку между чтением и записью.
```

```quiz
id: test-lock-order
type: choice
part: "Пессимистичные блокировки"
level: middle
prompt: Две транзакции переводят деньги навстречу друг другу и блокируют счета FOR UPDATE в порядке «откуда, куда». Чем это грозит и как исправить?
options:
  - "Взаимной блокировкой; блокировать счета всегда в одном порядке, например по возрастанию id"
  - "Потерянным обновлением; убрать FOR UPDATE"
  - "Ничем: PostgreSQL выполнит их по очереди"
  - "Ошибкой сериализации; повысить уровень изоляции"
answer: 0
explain: |
  Каждая держит один счёт и ждёт другой. Единый порядок взятия блокировок исключает цикл ожидания.
```

```quiz
id: test-long-tx
type: choice
part: "Пессимистичные блокировки"
level: middle
prompt: Внутри транзакции с FOR UPDATE вызывается внешний платёжный сервис, отвечающий до 10 секунд. Чем это плохо?
options:
  - "Строка и соединение заняты всё это время: другие запросы ждут, пул соединений исчерпывается"
  - "Ничем, внешний вызов не связан с базой"
  - "PostgreSQL прервёт транзакцию через секунду"
  - "Платёж будет выполнен дважды"
answer: 0
explain: |
  Внешние вызовы выносят за пределы транзакции, а сами транзакции держат как можно короче.
```

::::
