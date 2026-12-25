---
id: practice.livecoding.review
title: Ревью кода на собеседовании
level: junior
tracks: [backend, fullstack]
minutes: 50
order: 5
requires: [practice.livecoding.classes]
quickCheck: [review-order, async-void-bug, sql-injection, n-plus-one]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-review
type: choice
prompt: "Вам показали метод на 40 строк и попросили «посмотреть, что здесь не так». С чего начать?"
options:
  - "Понять, что метод должен делать, и искать сначала ошибки корректности, потом ресурсы и безопасность, потом производительность и стиль"
  - "С переименования переменных"
  - "Переписать метод целиком по-своему"
  - "С поиска лишних пробелов"
answer: 0
explain: |
  Ревью начинают с самого дорогого: неверный результат или утечка важнее имени переменной.
```

::::

::::part Как проводить ревью вслух

### Формат задачи

Частый формат на собеседовании: на экране код «из проекта», и нужно найти проблемы. Иногда их пять, иногда пятнадцать — ждут не все, а **самые важные** и понятное объяснение.

### Порядок просмотра

Идите от серьёзного к мелкому и называйте уровень проблемы:

1. **Корректность**: неверный результат, исключение на краевом случае, гонка, деление на ноль, `null`.
2. **Ресурсы и надёжность**: незакрытые соединения и файлы, `async void`, блокировка асинхронного кода, проглоченные исключения.
3. **Безопасность**: SQL-инъекция, секреты в коде, персональные данные в логах, отсутствие проверки прав.
4. **Производительность**: N+1 запросов, O(n²) там, где хватит O(n), загрузка лишних данных, нет пагинации.
5. **Читаемость и поддержка**: имена, длинные методы, магические числа, дублирование.

### Как формулировать

Для каждой проблемы — три части: **что** не так, **к чему** приведёт, **как** исправить. «`.Result` на строке 12 может вызвать deadlock в приложении с контекстом синхронизации и блокирует поток пула; нужно сделать метод асинхронным и писать `await`». Так видно, что вы понимаете последствия, а не узнаёте шаблоны.

### Не всё нужно чинить

Хорошее ревью отделяет обязательное от пожеланий: «это ошибка — нужно исправить», «это стоит улучшить», «это вкусовщина». Интервьюер оценит, если вы не тратите время на стиль, пока в коде есть SQL-инъекция.

```quiz
id: review-order
type: choice
prompt: "В коде нашлись: неудачное имя переменной, SQL-запрос собран конкатенацией из ввода пользователя, и цикл O(n²) на списке из 20 элементов. Что назвать первым?"
options:
  - "SQL-инъекцию: это уязвимость безопасности"
  - "Имя переменной"
  - "Цикл O(n²)"
  - "Всё одинаково важно"
answer: 0
explain: |
  На 20 элементах квадратичный цикл незаметен, а инъекция позволяет прочитать или удалить чужие данные.
variants:
  - prompt: "В методе: метод на 60 строк, исключение при пустом списке и магическое число 86400. Что важнее всего?"
    options:
      - "Исключение при пустом списке: метод возвращает ошибку на корректном входе"
      - "Длина метода"
      - "Магическое число"
      - "Всё одинаково важно"
    explain: |
      Ошибка корректности ломает работу; остальное — вопросы поддержки.
```

```quiz
id: review-phrase
type: choice
prompt: "Какая формулировка замечания на ревью лучше?"
options:
  - "«Здесь HttpClient создаётся на каждый запрос — при нагрузке кончатся сокеты; лучше IHttpClientFactory»"
  - "«Плохой код»"
  - "«Я бы сделал по-другому»"
  - "«HttpClient»"
answer: 0
explain: |
  Что, к чему приведёт и как исправить — три части полезного замечания.
```

::::

::::part Типичные ошибки C#

### Асинхронность

- **`async void`** — исключение из такого метода нельзя поймать снаружи, и оно роняет процесс; вызывающий код не может дождаться завершения. Допустим только для обработчиков событий.
- **`.Result` и `.Wait()`** — блокируют поток; в приложениях с контекстом синхронизации (WinForms, WPF, старый ASP.NET) — deadlock. Решение — `await` по всей цепочке.
- **Нет `CancellationToken`** в долгих операциях — запрос, который клиент отменил, продолжает нагружать сервер.
- **Задача без `await`** («запустил и забыл») — ошибки теряются.

### Ресурсы

- **`IDisposable` без `using`** — соединения, файлы, `CancellationTokenSource` с таймером.
- **`new HttpClient()` на каждый запрос** — сокеты остаются в `TIME_WAIT`, при нагрузке они кончаются. Нужен один долгоживущий клиент или `IHttpClientFactory`.
- **Подписка на событие без отписки** у долгоживущего источника — утечка памяти.

### Исключения

- **`catch (Exception) { }`** — ошибка проглочена, данные могут быть в неверном состоянии, а в логах пусто.
- **`throw ex;`** вместо `throw;` — теряется исходный стек вызовов.
- **Исключения для обычного потока управления** (парсинг через `try { int.Parse } catch`) — дорого и запутанно; есть `TryParse`.

### Данные и логика

- **`double` для денег**, `==` для чисел с плавающей точкой.
- **`DateTime.Now`** в бизнес-логике и хранении — нужно UTC и внедрённые часы.
- **Изменяемое `static`-состояние** — общие данные между запросами и потоками, гонки.
- **Изменение коллекции во время `foreach`** — `InvalidOperationException`.
- **Повторное перечисление `IEnumerable`** — запрос выполняется несколько раз.
- **Сравнение строк без `StringComparison`** — зависимость от культуры.

```quiz
id: async-void-bug
type: find-bug
prompt: "Метод сохраняет отчёт. Иногда приложение падает целиком, хотя вызов обёрнут в try/catch. В какой строке причина?"
code: |
  public async void SaveReport(Report report)
  {
      var json = JsonSerializer.Serialize(report);
      await File.WriteAllTextAsync(report.Path, json);
  }

  try
  {
      SaveReport(report);
  }
  catch (IOException e)
  {
      logger.LogError(e, "Не удалось сохранить");
  }
answer: 1
explain: |
  `async void` нельзя дождаться: `try` заканчивается раньше, чем запись в файл, а исключение после `await` уходит в контекст синхронизации и роняет процесс. Нужно `async Task` и `await SaveReport(report)`.
variants:
  - prompt: "Контроллер ASP.NET под нагрузкой начинает отвечать очень медленно, хотя процессор почти свободен. В какой строке проблема?"
    code: |
      [HttpGet("{id}")]
      public IActionResult Get(int id)
      {
          var user = _repository.FindAsync(id).Result;
          if (user is null)
              return NotFound();
          return Ok(user);
      }
    answer: 4
    explain: |
      `.Result` блокирует поток пула на всё время запроса к базе. Под нагрузкой потоки кончаются, и новые запросы ждут в очереди. Нужно `async Task<IActionResult>` и `await`.
```

```quiz
id: swallow-bug
type: find-bug
prompt: "Метод списывает деньги и пишет запись в журнал. Иногда деньги списаны, а записи нет, и в логах ничего. В какой строке главная проблема?"
code: |
  public void Charge(Account account, decimal amount)
  {
      account.Balance -= amount;
      try
      {
          _journal.Write(account.Id, amount);
      }
      catch (Exception)
      {
      }
  }
answer: [8, 9, 10]
explain: |
  Пустой `catch (Exception)` прячет ошибку журнала: состояние уже изменено, а никто об этом не узнает. Нужно хотя бы логировать и пробросить (`throw;`), а лучше делать списание и запись в одной транзакции.
```

```quiz
id: throw-ex
type: choice
prompt: "Чем плох catch (Exception ex) { _log.Error(ex); throw ex; }?"
options:
  - "throw ex сбрасывает стек вызовов на эту строку; нужно throw;"
  - "Нельзя логировать исключения"
  - "throw ex не компилируется"
  - "Ничем"
answer: 0
explain: |
  С `throw;` в логах и выше по стеку видно, где ошибка возникла на самом деле.
```

```quiz
id: httpclient-bug
type: choice
prompt: "Что не так с кодом using var client = new HttpClient(); внутри метода, который вызывается на каждый входящий запрос?"
options:
  - "При нагрузке кончаются сокеты: закрытые соединения какое-то время висят в TIME_WAIT; нужен общий клиент или IHttpClientFactory"
  - "HttpClient нельзя освобождать"
  - "using не работает с HttpClient"
  - "Всё правильно"
answer: 0
explain: |
  `HttpClient` рассчитан на повторное использование. Фабрика ещё и следит за обновлением DNS.
```

::::

::::part Ошибки на стыке с базой и вебом

### SQL-инъекция

Запрос, собранный из пользовательского ввода конкатенацией или интерполяцией, позволяет ввести `' OR 1=1 --` и изменить смысл запроса. Исправление — **параметры**: `WHERE name = @name` и значение отдельно. EF Core и Dapper параметризуют сами (`FromSqlInterpolated`, анонимный объект в Dapper); опасны `FromSqlRaw` с интерполяцией и ручной `SqlCommand` со склейкой строк.

### N+1

Список заказов загружается одним запросом, а потом в цикле для каждого заказа — запрос клиента. 100 заказов — 101 запрос. Исправление: `Include`, проекция `Select` с нужными полями или один запрос с `WHERE id IN (...)` и словарь.

### Лишние данные

- `ToList()` до `Where` — фильтр выполняется в памяти после загрузки всей таблицы.
- Нет пагинации у списка, который растёт.
- `SELECT *` / загрузка сущностей целиком ради двух полей — лучше проекция.
- Трекинг EF для данных только на чтение — `AsNoTracking()`.

### Транзакции и согласованность

Две связанные записи (списание и зачисление, заказ и его строки) без транзакции — при ошибке между ними данные останутся наполовину изменёнными. «Прочитать — проверить — записать» без блокировки или проверки версии — гонка (два запроса одновременно продали последний товар).

### Безопасность веба

- Секреты (строки подключения, ключи) в коде и в репозитории — их место в секретах окружения.
- Пароли и персональные данные в логах.
- Нет проверки, что ресурс принадлежит текущему пользователю: `GET /orders/{id}` отдаёт чужой заказ, если просто подставить другой `id`.
- Ошибка отдаёт клиенту стек вызовов.

:::level middle

### Ревью под нагрузкой

Вопросы middle-уровня на ревью — про поведение в продакшене: что будет при 1000 запросов в секунду, при недоступной зависимости, при повторной доставке сообщения. Хорошие замечания: «нет таймаута на внешний вызов», «повтор без идемпотентности создаст двойное списание», «кэш без ограничения размера», «запрос без индекса по полю фильтра».

```quiz
id: retry-idempotent
type: choice
prompt: "Метод оплаты при ошибке сети повторяет запрос к платёжному сервису три раза. Какое главное замечание?"
options:
  - "Без ключа идемпотентности повтор может списать деньги дважды, если первый запрос дошёл, а ответ потерялся"
  - "Три повтора — слишком мало"
  - "Повторы нельзя делать никогда"
  - "Нужно повторять без задержки"
answer: 0
explain: |
  Ошибка сети не означает, что операция не выполнилась. Ключ идемпотентности позволяет сервису распознать повтор.
```

:::

```quiz
id: sql-injection
type: find-bug
prompt: "Метод ищет пользователей по имени. В какой строке уязвимость?"
code: |
  public async Task<List<User>> FindAsync(string name)
  {
      await using var connection = new NpgsqlConnection(_connectionString);
      var sql = $"SELECT id, name FROM users WHERE name = '{name}'";
      var users = await connection.QueryAsync<User>(sql);
      return users.ToList();
  }
answer: 4
explain: |
  Ввод пользователя вставлен в текст запроса. Имя `x' OR '1'='1` вернёт всех пользователей. Нужно `WHERE name = @name` и `QueryAsync<User>(sql, new { name })`.
variants:
  - prompt: "Метод EF Core удаляет заказы клиента. В какой строке уязвимость?"
    code: |
      public Task<int> DeleteForCustomer(string customerCode)
      {
          return _db.Database.ExecuteSqlRawAsync(
              $"DELETE FROM orders WHERE customer_code = '{customerCode}'");
      }
    answer: 4
    explain: |
      `ExecuteSqlRawAsync` с интерполированной строкой получает уже склеенный текст. Нужно `ExecuteSqlInterpolatedAsync` (или `ExecuteSqlAsync`) — они превращают интерполяцию в параметры — или явные параметры.
```

```quiz
id: n-plus-one
type: find-bug
prompt: "Страница списка заказов открывается несколько секунд. В какой строке причина?"
code: |
  var orders = await _db.Orders
      .Where(o => o.Date >= from)
      .ToListAsync();
  var rows = new List<OrderRow>();
  foreach (var order in orders)
  {
      var customer = await _db.Customers.FindAsync(order.CustomerId);
      rows.Add(new OrderRow(order.Id, customer!.Name, order.Total));
  }
answer: 7
explain: |
  Для каждого заказа — отдельный запрос клиента: N+1. Лучше одна проекция: `_db.Orders.Where(...).Select(o => new OrderRow(o.Id, o.Customer.Name, o.Total))`.
```

```quiz
id: tolist-early
type: choice
prompt: "Что не так с _db.Orders.ToList().Where(o => o.CustomerId == id)?"
options:
  - "ToList() загружает всю таблицу в память, а фильтр выполняется уже в приложении"
  - "Where нельзя вызывать после ToList"
  - "Ничего, это одно и то же"
  - "ToList() удаляет данные"
answer: 0
explain: |
  Фильтр должен быть до материализации, чтобы попасть в SQL как `WHERE`.
```

```quiz
id: idor
type: choice
prompt: "Метод GET /api/orders/{id} проверяет, что пользователь вошёл, и возвращает заказ по id. Чего не хватает?"
options:
  - "Проверки, что заказ принадлежит текущему пользователю: иначе можно перебрать чужие заказы по id"
  - "Кэширования"
  - "Логирования id"
  - "Ничего"
answer: 0
explain: |
  Аутентификация отвечает «кто это», авторизация — «можно ли ему этот ресурс».
```

::::

::::practice

```quiz
id: query-task
type: code
lang: csharp
prompt: |
  На ревью нашли SQL-инъекцию: фильтр списка пользователей собирался конкатенацией. Допишите метод `Build`: он строит текст запроса с параметрами и словарь значений. Базовый запрос — `SELECT id, name FROM users`. Если задано `name` (не `null` и не пустое) — условие `name = @name`; если задано `minAge` — `age >= @minAge`. Условия соединяются `AND` после одного `WHERE`; без условий `WHERE` нет. В конце всегда ` ORDER BY id`. Значения кладутся только в словарь, в тексте их быть не должно.
starter: |
  public static class UserQuery
  {
      public static (string Sql, Dictionary<string, object> Parameters) Build(string? name, int? minAge)
      {
      }
  }
tests: |
  var (sql, p) = UserQuery.Build("Ann", 18);
  Assert.Equal("SELECT id, name FROM users WHERE name = @name AND age >= @minAge ORDER BY id", sql);
  Assert.Equal("Ann", p["name"]);
  Assert.Equal(18, p["minAge"]);
  var evil = UserQuery.Build("x' OR '1'='1", null);
  Assert.Equal("SELECT id, name FROM users WHERE name = @name ORDER BY id", evil.Sql);
  Assert.Equal("x' OR '1'='1", evil.Parameters["name"]);
  Assert.Equal(1, evil.Parameters.Count);
  var age = UserQuery.Build(null, 30);
  Assert.Equal("SELECT id, name FROM users WHERE age >= @minAge ORDER BY id", age.Sql);
  var all = UserQuery.Build("", null);
  Assert.Equal("SELECT id, name FROM users ORDER BY id", all.Sql);
  Assert.Equal(0, all.Parameters.Count);
solution: |
  public static class UserQuery
  {
      public static (string Sql, Dictionary<string, object> Parameters) Build(string? name, int? minAge)
      {
          var conditions = new List<string>();
          var parameters = new Dictionary<string, object>();
          if (!string.IsNullOrEmpty(name))
          {
              conditions.Add("name = @name");
              parameters["name"] = name;
          }
          if (minAge is int age)
          {
              conditions.Add("age >= @minAge");
              parameters["minAge"] = age;
          }

          var sql = new StringBuilder("SELECT id, name FROM users");
          if (conditions.Count > 0)
              sql.Append(" WHERE ").Append(string.Join(" AND ", conditions));
          sql.Append(" ORDER BY id");
          return (sql.ToString(), parameters);
      }
  }
explain: |
  В тексте запроса — только имена параметров, значения передаются отдельно, и драйвер не даст им стать частью SQL. Условия копятся в список и склеиваются `AND`, поэтому не нужен трюк `WHERE 1=1` и не бывает висящего `AND`.
variants:
  - prompt: |
      На ревью нашли ошибки в постраничном выводе: страницы нумеровались с нуля и с единицы вперемешку, а `size = 100000` грузил всю таблицу. Допишите метод `Page`: он возвращает элементы страницы `page` (нумерация с 1) размером `size`, общее число страниц и признак, есть ли следующая. `page < 1` или `size < 1` — `ArgumentOutOfRangeException`. `size` больше 100 ограничивается 100. Страница за пределами данных — пустой список (не ошибка).
    starter: |
      public static class Paging
      {
          public static (List<int> Items, int TotalPages, bool HasNext) Page(IReadOnlyList<int> all, int page, int size)
          {
          }
      }
    tests: |
      var data = Enumerable.Range(1, 25).ToList();
      var first = Paging.Page(data, 1, 10);
      Assert.Equal(Enumerable.Range(1, 10).ToList(), first.Items);
      Assert.Equal(3, first.TotalPages);
      Assert.True(first.HasNext);
      var last = Paging.Page(data, 3, 10);
      Assert.Equal(new List<int> { 21, 22, 23, 24, 25 }, last.Items);
      Assert.False(last.HasNext);
      Assert.Equal(new List<int>(), Paging.Page(data, 4, 10).Items);
      var capped = Paging.Page(Enumerable.Range(1, 250).ToList(), 1, 100_000);
      Assert.Equal(100, capped.Items.Count);
      Assert.Equal(3, capped.TotalPages);
      Assert.Equal(0, Paging.Page(new List<int>(), 1, 10).TotalPages);
      Assert.Throws<ArgumentOutOfRangeException>(() => Paging.Page(data, 0, 10));
      Assert.Throws<ArgumentOutOfRangeException>(() => Paging.Page(data, 1, 0));
    solution: |
      public static class Paging
      {
          private const int MaxSize = 100;

          public static (List<int> Items, int TotalPages, bool HasNext) Page(IReadOnlyList<int> all, int page, int size)
          {
              ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
              ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
              size = Math.Min(size, MaxSize);

              int totalPages = (all.Count + size - 1) / size;
              var items = all.Skip((page - 1) * size).Take(size).ToList();
              return (items, totalPages, page < totalPages);
          }
      }
    explain: |
      Пропуск — `(page - 1) * size`, потому что страницы с единицы. Число страниц — деление с округлением вверх: `(count + size - 1) / size`. Ограничение размера защищает сервер от запроса «всё сразу». В базе тот же расчёт превращается в `LIMIT`/`OFFSET` (или keyset-пагинацию для больших таблиц).
```

```quiz
id: average-task
type: code
lang: csharp
prompt: |
  На ревью метода среднего чека нашли три ошибки: целочисленное деление (`sum / count` у `int`), исключение на пустом списке и учёт отменённых заказов. Допишите метод `AverageCheck`: среднее `Total` по заказам со статусом не `Cancelled`, округлённое до 2 знаков (`MidpointRounding.AwayFromZero`). Если подходящих заказов нет — `0`. `null` вместо списка — `ArgumentNullException`.
starter: |
  public enum Status { New, Paid, Cancelled }

  public record Order(decimal Total, Status Status);

  public static class Stats
  {
      public static decimal AverageCheck(IEnumerable<Order> orders)
      {
      }
  }
tests: |
  var orders = new List<Order> { new(10m, Status.Paid), new(15m, Status.New), new(1000m, Status.Cancelled), new(0.01m, Status.Paid) };
  Assert.Equal(8.34m, Stats.AverageCheck(orders));
  Assert.Equal(2.5m, Stats.AverageCheck(new List<Order> { new(2m, Status.Paid), new(3m, Status.Paid) }));
  Assert.Equal(0m, Stats.AverageCheck(new List<Order>()));
  Assert.Equal(0m, Stats.AverageCheck(new List<Order> { new(5m, Status.Cancelled) }));
  Assert.Equal(0.01m, Stats.AverageCheck(new List<Order> { new(0.005m, Status.Paid) }));
  Assert.Throws<ArgumentNullException>(() => Stats.AverageCheck(null!));
solution: |
  public enum Status { New, Paid, Cancelled }

  public record Order(decimal Total, Status Status);

  public static class Stats
  {
      public static decimal AverageCheck(IEnumerable<Order> orders)
      {
          ArgumentNullException.ThrowIfNull(orders);
          decimal sum = 0;
          int count = 0;
          foreach (var order in orders)
          {
              if (order.Status == Status.Cancelled)
                  continue;
              sum += order.Total;
              count++;
          }
          return count == 0 ? 0 : Math.Round(sum / count, 2, MidpointRounding.AwayFromZero);
      }
  }
explain: |
  `decimal` делит без потери дробной части. Пустой набор после фильтра — отдельная ветка, иначе деление на ноль. Один проход вместо `Where(...).Average()` заодно избегает `InvalidOperationException`, который `Average` бросает на пустой последовательности. По умолчанию `Math.Round` использует банковское округление (`0.005` → `0.00`), поэтому режим указан явно.
variants:
  - prompt: |
      На ревью нашли, что метод слияния настроек менял исходный словарь и падал на `null`-значениях. Допишите метод `Merge`: он возвращает **новый** словарь — копию `defaults`, поверх которой применены `overrides`. Если значение в `overrides` равно `null`, ключ удаляется из результата. Ключи сравниваются без учёта регистра. Исходные словари не меняются.
    starter: |
      public static class Settings
      {
          public static Dictionary<string, string> Merge(IReadOnlyDictionary<string, string> defaults, IReadOnlyDictionary<string, string?> overrides)
          {
          }
      }
    tests: |
      var defaults = new Dictionary<string, string> { ["Theme"] = "light", ["Lang"] = "ru", ["Page"] = "20" };
      var overrides = new Dictionary<string, string?> { ["theme"] = "dark", ["Page"] = null, ["Zoom"] = "120" };
      var result = Settings.Merge(defaults, overrides);
      Assert.Equal("dark", result["THEME"]);
      Assert.Equal("ru", result["lang"]);
      Assert.False(result.ContainsKey("Page"));
      Assert.Equal("120", result["Zoom"]);
      Assert.Equal(3, result.Count);
      Assert.Equal("light", defaults["Theme"]);
      Assert.Equal(3, defaults.Count);
    solution: |
      public static class Settings
      {
          public static Dictionary<string, string> Merge(IReadOnlyDictionary<string, string> defaults, IReadOnlyDictionary<string, string?> overrides)
          {
              var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
              foreach (var (key, value) in defaults)
                  result[key] = value;
              foreach (var (key, value) in overrides)
              {
                  if (value is null)
                      result.Remove(key);
                  else
                      result[key] = value;
              }
              return result;
          }
      }
    explain: |
      Новый словарь с `OrdinalIgnoreCase` решает и регистр, и неизменность входа. Значение `"theme"` перезаписывает `"Theme"`, потому что компаратор считает ключи равными. `null` трактуется как «удалить».
```

::::

::::traps

- **Порядок ревью**: корректность → ресурсы → безопасность → производительность → стиль.
- **Замечание без последствий** («плохо») не показывает понимания.
- **`async void`, `.Result`, пустой `catch`, `throw ex`** — классика ревью C#.
- **`new HttpClient()` на запрос** — исчерпание сокетов.
- **SQL из строк** — инъекция; `FromSqlRaw`/`ExecuteSqlRaw` с интерполяцией тоже.
- **N+1** и **`ToList()` до `Where`**.
- **Нет проверки владельца ресурса** — чужие данные по `id`.
- **`Math.Round` по умолчанию банковский**.

::::

::::summary

```quiz
id: review-recall
type: recall
prompt: Как проводить ревью кода на собеседовании и что искать?
answer: |
  **Порядок:** понять назначение; корректность (краевые случаи, `null`, деление на ноль, гонки) → ресурсы и надёжность → безопасность → производительность → читаемость. Формулировка: что, к чему приведёт, как исправить; отделять обязательное от пожеланий.
  **C#:** `async void`, `.Result`/`.Wait()`, нет `CancellationToken`, задачи без `await`; `IDisposable` без `using`, `new HttpClient()` на запрос, события без отписки; пустой `catch`, `throw ex`, исключения вместо `TryParse`; `double` для денег, `DateTime.Now`, изменяемый `static`, изменение коллекции в `foreach`, повторное перечисление, строки без `StringComparison`.
  **База и веб:** SQL-инъекция (параметры; осторожно с `*Raw`), N+1 (`Include`/проекция), `ToList()` до фильтра, нет пагинации, нет транзакции, «прочитать — проверить — записать» без блокировки, секреты в коде, персональные данные в логах, нет проверки владельца ресурса.
  **Middle:** таймауты, идемпотентность повторов, ограниченные кэши, индексы.
```

::::

::::test

```quiz
id: test-first-look
type: choice
part: "Как проводить ревью вслух"
prompt: "Что проверить в первую очередь при ревью незнакомого метода?"
options:
  - "Делает ли он то, что должен, на обычных и краевых входах"
  - "Соответствие стилю команды"
  - "Количество комментариев"
  - "Длину строк"
answer: 0
explain: |
  Красивый код, который возвращает неверный результат, бесполезен.
```

```quiz
id: test-severity
type: choice
part: "Как проводить ревью вслух"
prompt: "Зачем на ревью отделять «нужно исправить» от «можно улучшить»?"
options:
  - "Чтобы автор сначала исправил то, что ломает работу, и не тратил время на вкусовщину"
  - "Это не нужно"
  - "Чтобы замечаний было больше"
  - "Так требует Git"
answer: 0
explain: |
  Ясный приоритет — признак опытного ревьюера.
```

```quiz
id: test-explain
type: choice
part: "Как проводить ревью вслух"
prompt: "Какое объяснение проблемы `.Result` на собеседовании сильнее?"
options:
  - "«Блокирует поток пула на время ожидания; под нагрузкой потоки кончаются, а с контекстом синхронизации возможен deadlock; нужно await»"
  - "«.Result писать нельзя»"
  - "«Так не принято»"
  - "«Это устарело»"
answer: 0
explain: |
  Причина и последствия показывают понимание, а не заученный запрет.
```

```quiz
id: test-async-void-ok
type: choice
part: "Типичные ошибки C#"
prompt: "Где async void допустим?"
options:
  - "В обработчиках событий, где сигнатура задана делегатом void"
  - "В любом методе сервиса"
  - "В контроллерах"
  - "Нигде и никогда"
answer: 0
explain: |
  И даже там исключения стоит ловить внутри обработчика.
```

```quiz
id: test-throw
type: choice
part: "Типичные ошибки C#"
prompt: "Как правильно пробросить пойманное исключение дальше после логирования?"
options:
  - "throw;"
  - "throw ex;"
  - "throw new Exception(ex.Message);"
  - "return;"
answer: 0
explain: |
  `throw;` сохраняет исходный стек. Новое исключение уместно, только если в него передать исходное как `InnerException`.
```

```quiz
id: test-static-state
type: choice
part: "Типичные ошибки C#"
prompt: "В веб-сервисе есть static List<string> _lastErrors, в который пишут все запросы. Какие проблемы?"
options:
  - "Гонки при одновременной записи из разных потоков и бесконечный рост памяти"
  - "Никаких"
  - "static нельзя использовать в C#"
  - "Список будет пустым"
answer: 0
explain: |
  `List<T>` не потокобезопасен, а статическое поле живёт весь процесс.
```

```quiz
id: test-dispose
type: find-bug
part: "Типичные ошибки C#"
prompt: "Метод читает первую строку файла. При частых вызовах файл остаётся заблокированным. В какой строке проблема?"
code: |
  public static string FirstLine(string path)
  {
      var reader = new StreamReader(path);
      return reader.ReadLine() ?? "";
  }
answer: 3
explain: |
  `StreamReader` не освобождается, и файл остаётся открытым до сборки мусора. Нужно `using var reader = ...`.
```

```quiz
id: test-tryparse
type: choice
part: "Типичные ошибки C#"
prompt: "Что лучше для проверки, что строка — число: try { int.Parse(s) } catch { } или int.TryParse(s, out var n)?"
options:
  - "TryParse: без исключений для обычной ситуации, быстрее и понятнее"
  - "try/catch: он надёжнее"
  - "Одинаково"
  - "Convert.ToInt32 в try/catch"
answer: 0
explain: |
  Исключения — для исключительных ситуаций; неверный ввод пользователя — обычная.
```

```quiz
id: test-parameters
type: choice
part: "Ошибки на стыке с базой и вебом"
prompt: "Как исправить SQL-инъекцию в запросе $\"... WHERE email = '{email}'\" для Dapper?"
options:
  - "WHERE email = @email и передать new { email } вторым аргументом"
  - "Заменить одинарные кавычки на двойные"
  - "Удалить из email пробелы"
  - "Обернуть запрос в транзакцию"
answer: 0
explain: |
  Ручное экранирование ненадёжно; параметры передают значение отдельно от текста запроса.
```

```quiz
id: test-n1-count
type: input
part: "Ошибки на стыке с базой и вебом"
prompt: "Загружено 50 заказов одним запросом, затем в цикле для каждого заказа — отдельный запрос его клиента. Сколько всего запросов к базе?"
answer: "51"
explain: |
  1 + N: отсюда название проблемы N+1.
```

```quiz
id: test-transaction
type: choice
part: "Ошибки на стыке с базой и вебом"
prompt: "Перевод денег: метод уменьшает баланс одного счёта и сохраняет, затем увеличивает баланс другого и сохраняет. Что не так?"
options:
  - "Нет общей транзакции: при ошибке между сохранениями деньги исчезнут"
  - "Нужно сначала увеличить, потом уменьшить"
  - "Слишком много кода"
  - "Всё правильно"
answer: 0
explain: |
  Связанные изменения сохраняют атомарно — одним `SaveChanges` или в явной транзакции.
```

```quiz
id: test-secret
type: choice
part: "Ошибки на стыке с базой и вебом"
prompt: "В appsettings.json в репозитории лежит пароль от боевой базы. Что сказать на ревью?"
options:
  - "Секрет нужно убрать из репозитория и сменить, а хранить в секретах окружения или хранилище секретов"
  - "Ничего, репозиторий закрытый"
  - "Зашифровать файл base64"
  - "Переименовать файл"
answer: 0
explain: |
  Пароль уже в истории Git, поэтому его нужно сменить, а не только удалить из файла.
```

```quiz
id: test-timeout
type: choice
part: "Ошибки на стыке с базой и вебом"
level: middle
prompt: "Сервис вызывает внешний API без таймаута. К чему это приведёт, когда API начнёт отвечать очень медленно?"
options:
  - "Запросы будут копиться и держать ресурсы, сервис сам станет медленным или недоступным"
  - "Ни к чему, HttpClient всё решит"
  - "Запросы сразу завершатся ошибкой"
  - "API ускорится"
answer: 0
explain: |
  Таймаут и circuit breaker ограничивают влияние медленной зависимости. У `HttpClient` таймаут по умолчанию — 100 секунд.
```

```quiz
id: test-unbounded-cache
type: choice
part: "Ошибки на стыке с базой и вебом"
level: middle
prompt: "Сервис кэширует ответы в static ConcurrentDictionary<string, Response> по URL запроса без удаления. Главное замечание?"
options:
  - "Кэш растёт без ограничений (URL с разными параметрами бесконечны) — утечка памяти; нужны срок жизни и лимит размера"
  - "ConcurrentDictionary медленный"
  - "Ключ должен быть int"
  - "Кэш не нужен"
answer: 0
explain: |
  `IMemoryCache` с `SizeLimit` и сроками жизни решает это из коробки.
```

::::
