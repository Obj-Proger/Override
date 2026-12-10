---
id: testing.integration.webapp
title: Интеграционные тесты API
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 1
requires: [testing.unit.doubles]
quickCheck: [waf-what, replace-service, real-db, test-data-isolation]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-unit-gap
type: choice
prompt: Все юнит-тесты сервиса заказов зелёные, но POST /orders в работающем приложении возвращает 500. Что юнит-тесты могли не заметить?
options:
  - "Ошибки на стыках: регистрацию в DI, маршрут, привязку JSON, запрос к настоящей базе"
  - "Ничего, юнит-тесты проверяют всё"
  - "Только опечатки в комментариях"
  - "Ошибки компиляции"
answer: 0
explain: |
  Юнит-тесты проверяют части по отдельности. Как части работают вместе, проверяют интеграционные тесты.
```

::::

::::part WebApplicationFactory

### Приложение целиком, но в памяти

**Интеграционный тест** API отправляет настоящий HTTP-запрос в приложение и проверяет ответ. Проходят все слои: middleware, маршрутизация, привязка, валидация, DI, сервисы, база.

Для этого есть пакет `Microsoft.AspNetCore.Mvc.Testing` и класс **`WebApplicationFactory<TEntryPoint>`**. Он запускает приложение **в памяти** на тестовом сервере (`TestServer`) — без настоящего порта и сети — и выдаёт `HttpClient`, который отправляет запросы прямо в конвейер.

```csharp
public class OrdersApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OrdersApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetOrder_Unknown_Returns404()
    {
        var response = await _client.GetAsync("/orders/999999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_Valid_Returns201WithLocation()
    {
        var response = await _client.PostAsJsonAsync("/orders", new { CustomerId = 1, Total = 100m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(100m, order!.Total);
    }
}
```

`Program` — точка входа приложения. С top-level statements класс `Program` создаётся компилятором как `internal`, поэтому в проекте API добавляют `public partial class Program { }` или открывают внутренние типы тестовому проекту (`InternalsVisibleTo`).

### Окружение

Фабрика запускает приложение в окружении **Development**, если не указать иное, — читаются `appsettings.json` и `appsettings.Development.json`. Окружение задают через `builder.UseEnvironment("Testing")` в собственной фабрике.

```quiz
id: waf-what
type: choice
prompt: Что делает WebApplicationFactory<Program>?
options:
  - "Запускает приложение в памяти на тестовом сервере и даёт HttpClient для запросов к нему"
  - "Создаёт моки для всех сервисов приложения"
  - "Разворачивает приложение в Docker"
  - "Генерирует юнит-тесты для контроллеров"
answer: 0
explain: |
  Запрос проходит весь настоящий конвейер, но без сети: `HttpClient` передаёт его прямо в `TestServer`.
variants:
  - prompt: Какие ошибки ловит интеграционный тест через WebApplicationFactory, но не ловят юнит-тесты сервиса?
    options:
      - "Незарегистрированный в DI сервис, неверный маршрут, ошибки привязки и сериализации JSON"
      - "Ошибки в формуле расчёта скидки"
      - "Опечатки в именах локальных переменных"
      - "Никакие"
    explain: |
      Интеграционный тест проверяет, как слои работают вместе.
```

```quiz
id: program-internal
type: choice
prompt: Тестовый проект не видит класс Program из приложения на top-level statements. Почему?
options:
  - "Сгенерированный компилятором Program — internal; помогает public partial class Program { } в проекте API"
  - "Program нельзя использовать в тестах в принципе"
  - "Нужно переименовать Program в Startup"
  - "Тестовый проект должен быть на .NET Framework"
answer: 0
explain: |
  Другой вариант — `InternalsVisibleTo` для тестовой сборки.
```

::::

::::part Подмена сервисов и настроек

### Своя фабрика

Обычно приложение в тестах немного настраивают: другая строка подключения, подменённый отправитель почты, фиксированное время.

```csharp
public class ApiFactory : WebApplicationFactory<Program>
{
    public SpyEmailSender Email { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Db"] = TestDatabase.ConnectionString,
            }));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Email);
        });
    }
}
```

- **`ConfigureTestServices`** выполняется **после** регистраций приложения, поэтому его регистрации побеждают.
- При разрешении одного сервиса DI берёт **последнюю** регистрацию. Но `IEnumerable<IEmailSender>` вернёт все, поэтому старую регистрацию надёжнее удалить: `RemoveAll<T>()`.
- Источник конфигурации, добавленный позже, перекрывает значения из `appsettings.json`.

### Что подменять

Подменяют то, что **за границей системы** и мешает тестам: почту, платёжный шлюз, внешние HTTP-API, время. Собственный код и базу в интеграционном тесте оставляют настоящими — иначе это снова юнит-тест.

### Аутентификация в тестах

Чтобы не получать реальные токены, регистрируют тестовую схему аутентификации — обработчик, который по заголовку запроса создаёт пользователя с нужными ролями. Тогда можно проверить и 401 без заголовка, и 403 для пользователя без роли.

```quiz
id: replace-service
type: choice
prompt: Как в интеграционном тесте заменить настоящий IEmailSender на тестовый?
options:
  - "В ConfigureTestServices удалить регистрацию (RemoveAll<IEmailSender>) и добавить тестовую"
  - "Поменять код Program.cs под тесты"
  - "Через Moq.Setup на WebApplicationFactory"
  - "Это невозможно в интеграционных тестах"
answer: 0
explain: |
  `ConfigureTestServices` выполняется после регистраций приложения, поэтому тестовая регистрация оказывается последней.
variants:
  - prompt: "В DI сначала зарегистрирован SmtpSender, затем в тесте — FakeSender, оба как IEmailSender. Что получит конструктор с параметром IEmailSender?"
    options:
      - "FakeSender — последнюю регистрацию"
      - "SmtpSender — первую регистрацию"
      - "Исключение о неоднозначности"
      - "Оба, по очереди"
    explain: |
      Один сервис разрешается по последней регистрации, а `IEnumerable<IEmailSender>` получит оба. Поэтому старую регистрацию лучше удалить.
```

```quiz
id: what-to-replace
type: choice
prompt: Что обычно подменяют в интеграционных тестах API?
options:
  - "Внешние системы: почту, платёжный шлюз, сторонние HTTP-API, время"
  - "Все собственные сервисы приложения"
  - "Контроллеры"
  - "Ничего не подменяют никогда"
answer: 0
explain: |
  Свой код и база остаются настоящими, иначе тест перестаёт проверять интеграцию.
```

::::

::::part База данных в тестах

### Настоящая база или заменитель

У EF Core есть провайдер `InMemory`, но он **не реляционный**: не проверяет внешние ключи и уникальные индексы, не поддерживает транзакции и сырой SQL, по-другому сравнивает строки. Тест может пройти на нём и упасть на PostgreSQL. SQLite ближе, но это другая СУБД со своим SQL.

Надёжнее всего — **тот же PostgreSQL, что и в production**. Удобнее всего его поднимать через **Testcontainers**: библиотека запускает Docker-контейнер на время тестов.

```csharp
public class DbFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder().WithImage("postgres:18").Build();
    public string ConnectionString => _pg.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _pg.StartAsync();
        // применить миграции к пустой базе
    }

    public Task DisposeAsync() => _pg.DisposeAsync().AsTask();
}
```

`IAsyncLifetime` — асинхронная подготовка и очистка в xUnit. Контейнер запускается один раз на коллекцию тестов: старт занимает секунды.

### Изоляция данных

Тесты не должны зависеть от данных друг друга. Способы:

- **Очистка между тестами**: удалить все строки (с учётом внешних ключей — сначала дочерние таблицы) или `TRUNCATE ... CASCADE`. Библиотека **Respawn** делает это автоматически.
- **Транзакция на тест**: начать транзакцию в начале теста и откатить в конце. Быстро, но не работает, если код сам управляет транзакциями или запрос идёт через другое соединение.
- **Уникальные данные**: каждый тест создаёт свои записи с уникальными ключами и проверяет только их. Позволяет запускать тесты параллельно на одной базе.

:::level middle

### Контрактные и end-to-end тесты

Интеграционный тест проверяет один сервис с его базой. Взаимодействие между сервисами проверяют **контрактными тестами** (Pact): потребитель фиксирует, какие запросы и ответы ожидает, а поставщик проверяет, что выполняет этот контракт. **End-to-end** тесты (Playwright) идут через UI по всей системе — самые медленные и хрупкие, их держат немного, на ключевые сценарии.

### Скорость интеграционных тестов

Дорогое — запуск контейнера и приложения. Их делят: одна фабрика и один контейнер на коллекцию (`ICollectionFixture`), миграции один раз, очистка данных — быстрым `TRUNCATE` или Respawn. Тогда сотни интеграционных тестов проходят за десятки секунд.

```quiz
id: contract-tests
type: choice
prompt: Что проверяет контрактный тест между сервисами?
options:
  - "Что поставщик отвечает на запросы так, как ожидает потребитель, — без запуска обоих сервисов вместе"
  - "Что база соответствует миграциям"
  - "Что UI отображает данные"
  - "Юридический договор между командами"
answer: 0
explain: |
  Потребитель описывает ожидания (контракт), поставщик проверяет себя по нему в своём конвейере.
```

:::

```quiz
id: real-db
type: choice
prompt: Почему провайдер EF Core InMemory плохо подходит для интеграционных тестов?
options:
  - "Он не реляционный: не проверяет ограничения, не поддерживает транзакции и SQL — тест может пройти, а на PostgreSQL код упадёт"
  - "Он медленнее PostgreSQL"
  - "Он не поддерживает LINQ"
  - "Он требует Docker"
answer: 0
explain: |
  Надёжнее та же СУБД, что и в production, например через Testcontainers.
variants:
  - prompt: Что делает библиотека Testcontainers?
    options:
      - "Запускает на время тестов Docker-контейнеры с настоящими зависимостями — PostgreSQL, Redis, брокером"
      - "Подменяет базу данных моком"
      - "Генерирует тестовые данные"
      - "Запускает тесты параллельно в контейнерах CI"
    explain: |
      Тест получает строку подключения к настоящему PostgreSQL той же версии, что в production.
```

```quiz
id: test-data-isolation
type: choice
prompt: Тест A создаёт заказ, тест B проверяет, что список заказов пуст. Иногда B падает. Как исправить?
options:
  - "Изолировать данные: очищать базу между тестами или проверять только свои уникальные записи"
  - "Запускать B первым"
  - "Добавить задержку в B"
  - "Объединить A и B в один тест"
answer: 0
explain: |
  Тесты не должны зависеть от порядка запуска и данных друг друга.
```

::::

::::practice

```quiz
id: cleanup-task
type: code
lang: csharp
prompt: |
  Допишите `Cleanup.DeleteOrder` — как Respawn выбирает порядок очистки таблиц. Дано: список таблиц и внешние ключи `(Child, Parent)` — «в `Child` есть ссылка на `Parent`». Удалять строки можно из таблицы, на которую **больше никто не ссылается** среди ещё не очищенных. Верните порядок удаления; если подходят несколько таблиц, первой берите меньшую по `StringComparer.Ordinal`. Ссылка таблицы на саму себя не мешает её очистке. Если порядок невозможен (цикл), бросьте `InvalidOperationException("Cycle")`.
starter: |
  public static class Cleanup
  {
      public static List<string> DeleteOrder(List<string> tables, List<(string Child, string Parent)> foreignKeys)
      {
      }
  }
tests: |
  var tables = new List<string> { "customers", "order_lines", "orders", "products", "audit" };
  var fks = new List<(string, string)>
  {
      ("orders", "customers"),
      ("order_lines", "orders"),
      ("order_lines", "products"),
  };
  Assert.Equal(new List<string> { "audit", "order_lines", "orders", "customers", "products" },
      Cleanup.DeleteOrder(tables, fks));

  var tree = new List<(string, string)> { ("categories", "categories") };
  Assert.Equal(new List<string> { "categories" }, Cleanup.DeleteOrder(new List<string> { "categories" }, tree));

  var cycle = new List<(string, string)> { ("a", "b"), ("b", "a") };
  Assert.Throws<InvalidOperationException>(() => Cleanup.DeleteOrder(new List<string> { "a", "b", "c" }, cycle));

  Assert.Equal(new List<string>(), Cleanup.DeleteOrder(new List<string>(), new List<(string, string)>()));
solution: |
  public static class Cleanup
  {
      public static List<string> DeleteOrder(List<string> tables, List<(string Child, string Parent)> foreignKeys)
      {
          var left = new SortedSet<string>(tables, StringComparer.Ordinal);
          var result = new List<string>();
          while (left.Count > 0)
          {
              var next = left.FirstOrDefault(t => !foreignKeys.Any(fk =>
                  fk.Parent == t && fk.Child != t && left.Contains(fk.Child)));
              if (next is null) throw new InvalidOperationException("Cycle");
              result.Add(next);
              left.Remove(next);
          }
          return result;
      }
  }
explain: |
  Это топологическая сортировка: сначала дочерние таблицы, потом родительские, иначе `DELETE` из `orders` нарушит внешний ключ в `order_lines`. Respawn строит такой граф по системному каталогу PostgreSQL. При цикле внешних ключей остаётся `TRUNCATE ... CASCADE` или временное отключение проверок.
variants:
  - prompt: |
      Допишите `Seeder.InsertOrder` — порядок вставки тестовых данных. Дано: список таблиц и внешние ключи `(Child, Parent)`. Вставлять строки в таблицу можно, только когда **все её родители уже заполнены** (ссылка на саму себя не мешает). Если подходят несколько таблиц, первой берите меньшую по `StringComparer.Ordinal`. Если порядок невозможен, бросьте `InvalidOperationException("Cycle")`.
    starter: |
      public static class Seeder
      {
          public static List<string> InsertOrder(List<string> tables, List<(string Child, string Parent)> foreignKeys)
          {
          }
      }
    tests: |
      var tables = new List<string> { "order_lines", "orders", "customers", "products" };
      var fks = new List<(string, string)>
      {
          ("orders", "customers"),
          ("order_lines", "orders"),
          ("order_lines", "products"),
      };
      Assert.Equal(new List<string> { "customers", "orders", "products", "order_lines" },
          Seeder.InsertOrder(tables, fks));

      Assert.Equal(new List<string> { "employees" },
          Seeder.InsertOrder(new List<string> { "employees" }, new List<(string, string)> { ("employees", "employees") }));

      Assert.Throws<InvalidOperationException>(() => Seeder.InsertOrder(
          new List<string> { "a", "b" }, new List<(string, string)> { ("a", "b"), ("b", "a") }));
    solution: |
      public static class Seeder
      {
          public static List<string> InsertOrder(List<string> tables, List<(string Child, string Parent)> foreignKeys)
          {
              var left = new SortedSet<string>(tables, StringComparer.Ordinal);
              var result = new List<string>();
              while (left.Count > 0)
              {
                  var next = left.FirstOrDefault(t => !foreignKeys.Any(fk =>
                      fk.Child == t && fk.Parent != t && left.Contains(fk.Parent)));
                  if (next is null) throw new InvalidOperationException("Cycle");
                  result.Add(next);
                  left.Remove(next);
              }
              return result;
          }
      }
    explain: |
      Порядок вставки обратен порядку удаления: сначала родители, потом дочерние. Для самоссылок (сотрудник → руководитель) сначала вставляют строки без ссылки, затем остальные.
```

```quiz
id: registry-task
type: code
lang: csharp
prompt: |
  Допишите `Registry` — модель регистраций DI и `ConfigureTestServices`. `Add(service, implementation)` добавляет регистрацию в конец. `Resolve(service)` возвращает реализацию **последней** регистрации сервиса или бросает `InvalidOperationException($"No service for {service}")`. `ResolveAll(service)` — все реализации в порядке регистрации. `RemoveAll(service)` удаляет все регистрации сервиса. `Replace(service, implementation)` — удалить все и добавить новую. `ConfigureTestServices(Action<Registry>)` запоминает действие, а `Build()` применяет все запомненные действия **после** регистраций приложения и возвращает `this`.
starter: |
  public class Registry
  {
      public Registry Add(string service, string implementation)
      {
      }

      public string Resolve(string service)
      {
      }

      public List<string> ResolveAll(string service)
      {
      }

      public void RemoveAll(string service)
      {
      }

      public void Replace(string service, string implementation)
      {
      }

      public void ConfigureTestServices(Action<Registry> configure)
      {
      }

      public Registry Build()
      {
      }
  }
tests: |
  var r = new Registry();
  r.ConfigureTestServices(s => s.Add("IEmailSender", "SpyEmailSender"));
  r.Add("IEmailSender", "SmtpEmailSender").Add("IClock", "SystemClock").Add("IHandler", "AuditHandler");
  r.ConfigureTestServices(s => s.Replace("IClock", "FixedClock"));
  r.Add("IHandler", "MetricsHandler");
  r.Build();

  Assert.Equal("SpyEmailSender", r.Resolve("IEmailSender"));
  Assert.Equal(new List<string> { "SmtpEmailSender", "SpyEmailSender" }, r.ResolveAll("IEmailSender"));
  Assert.Equal("FixedClock", r.Resolve("IClock"));
  Assert.Equal(new List<string> { "FixedClock" }, r.ResolveAll("IClock"));
  Assert.Equal(new List<string> { "AuditHandler", "MetricsHandler" }, r.ResolveAll("IHandler"));

  r.RemoveAll("IHandler");
  Assert.Equal(new List<string>(), r.ResolveAll("IHandler"));
  var e = Assert.Throws<InvalidOperationException>(() => r.Resolve("IHandler"));
  Assert.Equal("No service for IHandler", e.Message);
solution: |
  public class Registry
  {
      private readonly List<(string Service, string Implementation)> _items = new();
      private readonly List<Action<Registry>> _testActions = new();

      public Registry Add(string service, string implementation)
      {
          _items.Add((service, implementation));
          return this;
      }

      public string Resolve(string service)
      {
          for (int i = _items.Count - 1; i >= 0; i--)
              if (_items[i].Service == service) return _items[i].Implementation;
          throw new InvalidOperationException($"No service for {service}");
      }

      public List<string> ResolveAll(string service) =>
          _items.Where(x => x.Service == service).Select(x => x.Implementation).ToList();

      public void RemoveAll(string service) => _items.RemoveAll(x => x.Service == service);

      public void Replace(string service, string implementation)
      {
          RemoveAll(service);
          Add(service, implementation);
      }

      public void ConfigureTestServices(Action<Registry> configure) => _testActions.Add(configure);

      public Registry Build()
      {
          foreach (var action in _testActions) action(this);
          _testActions.Clear();
          return this;
      }
  }
explain: |
  Тест на почту показывает ловушку: простое `Add` побеждает при `Resolve`, но настоящий отправитель остаётся в `ResolveAll` — любой код, который берёт все реализации, по-прежнему отправит настоящее письмо. Поэтому в `ConfigureTestServices` пишут `RemoveAll` и затем `Add`.
variants:
  - prompt: |
      Допишите `LayeredConfig` — модель источников конфигурации. `Add(values)` добавляет слой; более поздний слой перекрывает ранние. Ключи сравниваются без учёта регистра, а в ключах слоя `__` означает `:` (как в переменных окружения: `ConnectionStrings__Db` → `ConnectionStrings:Db`). `Get(key)` возвращает значение из последнего слоя, где ключ есть, или `null`. Значение `null` в слое тоже перекрывает предыдущие. `Section(prefix)` возвращает словарь ключей вида `<prefix>:<остаток>` с итоговыми значениями: ключ — остаток в том написании, в каком он встретился впервые, ключи в порядке Ordinal без учёта регистра.
    starter: |
      public class LayeredConfig
      {
          public LayeredConfig Add(Dictionary<string, string?> values)
          {
          }

          public string? Get(string key)
          {
          }

          public SortedDictionary<string, string?> Section(string prefix)
          {
          }
      }
    tests: |
      var config = new LayeredConfig()
          .Add(new Dictionary<string, string?>
          {
              ["ConnectionStrings:Db"] = "Host=prod",
              ["Email:Host"] = "smtp.example.com",
              ["Email:Port"] = "587",
          })
          .Add(new Dictionary<string, string?>
          {
              ["connectionstrings__db"] = "Host=localhost;Database=test",
              ["Email:Port"] = null,
          });

      Assert.Equal("Host=localhost;Database=test", config.Get("ConnectionStrings:Db"));
      Assert.Equal("smtp.example.com", config.Get("EMAIL:HOST"));
      Assert.Null(config.Get("Email:Port"));
      Assert.Null(config.Get("Missing"));

      var email = config.Section("Email");
      Assert.Equal(new List<string> { "Host", "Port" }, email.Keys.ToList());
      Assert.Equal("smtp.example.com", email["Host"]);
      Assert.Null(email["Port"]);
    solution: |
      public class LayeredConfig
      {
          private readonly Dictionary<string, string?> _values = new(StringComparer.OrdinalIgnoreCase);
          private readonly Dictionary<string, string> _spelling = new(StringComparer.OrdinalIgnoreCase);

          public LayeredConfig Add(Dictionary<string, string?> values)
          {
              foreach (var (rawKey, value) in values)
              {
                  var key = rawKey.Replace("__", ":");
                  _values[key] = value;
                  _spelling.TryAdd(key, key);
              }
              return this;
          }

          public string? Get(string key) => _values.TryGetValue(key, out var value) ? value : null;

          public SortedDictionary<string, string?> Section(string prefix)
          {
              var result = new SortedDictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
              var start = prefix + ":";
              foreach (var (key, value) in _values)
              {
                  if (!key.StartsWith(start, StringComparison.OrdinalIgnoreCase)) continue;
                  var rest = _spelling[key].Substring(start.Length);
                  result[rest] = value;
              }
              return result;
          }
      }
    explain: |
      Так работает конфигурация ASP.NET Core: `appsettings.json`, затем `appsettings.{Environment}.json`, переменные окружения, аргументы командной строки — каждый следующий источник перекрывает предыдущие. В тестах `AddInMemoryCollection` добавляется последним и подменяет строку подключения.
```

::::

::::traps

- **Юнит-тесты не проверяют стыки** — DI, маршруты, JSON, SQL.
- **`Program` на top-level statements — `internal`**: `public partial class Program { }`.
- **`ConfigureTestServices` идёт после регистраций приложения**, но без `RemoveAll` старая реализация остаётся в `IEnumerable<T>`.
- **Свой код и базу в интеграционном тесте не подменяют** — только внешние системы.
- **EF Core InMemory — не реляционная база**: тест может «пройти» ошибку.
- **Тесты не должны зависеть от данных друг друга.**
- **Очищать таблицы — от дочерних к родительским.**

::::

::::summary

```quiz
id: integration-recall
type: recall
prompt: Как писать интеграционные тесты для ASP.NET Core API?
answer: |
  **Зачем:** проверить стыки — middleware, маршруты, привязку, валидацию, DI, SQL.
  **WebApplicationFactory<Program>:** приложение в памяти на `TestServer`, `CreateClient()` — `HttpClient` без сети; `IClassFixture`; `public partial class Program {}`; окружение Development по умолчанию, `UseEnvironment`.
  **Своя фабрика:** `ConfigureWebHost` → `ConfigureAppConfiguration` (`AddInMemoryCollection` перекрывает appsettings), `ConfigureTestServices` (после регистраций приложения; `RemoveAll<T>` + `Add`). Подменять внешние системы (почта, платежи, HTTP-API, время); тестовая схема аутентификации.
  **База:** не EF InMemory (не реляционная), а тот же PostgreSQL через Testcontainers (`IAsyncLifetime`, контейнер на коллекцию, миграции один раз). Изоляция: очистка (Respawn, от дочерних таблиц к родительским, `TRUNCATE CASCADE`), транзакция на тест, уникальные данные.
  **Middle:** контрактные тесты (Pact), end-to-end (Playwright) — немного; скорость за счёт общих фикстур.
```

::::

::::test

```quiz
id: test-testserver
type: choice
part: "WebApplicationFactory"
prompt: Открывает ли WebApplicationFactory настоящий сетевой порт?
options:
  - "Нет: HttpClient из CreateClient передаёт запросы прямо в TestServer в памяти"
  - "Да, всегда порт 5000"
  - "Да, случайный порт"
  - "Только в Release"
answer: 0
explain: |
  Поэтому тесты не конфликтуют за порты и работают быстро.
```

```quiz
id: test-class-fixture-waf
type: choice
part: "WebApplicationFactory"
prompt: Зачем WebApplicationFactory подключают через IClassFixture, а не создают в каждом тесте?
options:
  - "Запуск приложения дорогой; фабрика создаётся один раз на все тесты класса"
  - "Иначе тест не скомпилируется"
  - "IClassFixture включает параллельность"
  - "Фабрику нельзя создать через new"
answer: 0
explain: |
  Конструктор тестового класса вызывается для каждого теста, фикстура — один раз.
```

```quiz
id: test-status-check
type: choice
part: "WebApplicationFactory"
prompt: Что разумно проверить в интеграционном тесте POST /orders с корректными данными?
options:
  - "Статус 201, заголовок Location и содержимое ответа"
  - "Только что не было исключения"
  - "Что вызвался конкретный метод репозитория"
  - "Время ответа меньше 1 мс"
answer: 0
explain: |
  Интеграционный тест проверяет наблюдаемое снаружи поведение API.
```

```quiz
id: test-env
type: choice
part: "WebApplicationFactory"
prompt: В каком окружении WebApplicationFactory запускает приложение, если его не задать?
options:
  - "Development"
  - "Production"
  - "Testing"
  - "Staging"
answer: 0
explain: |
  Своё окружение задают через `builder.UseEnvironment(...)` в `ConfigureWebHost`.
```

```quiz
id: test-config-override
type: choice
part: "Подмена сервисов и настроек"
prompt: Как в тестах заменить строку подключения из appsettings.json?
options:
  - "Добавить в ConfigureAppConfiguration источник AddInMemoryCollection с нужным значением — он перекроет предыдущие"
  - "Отредактировать appsettings.json перед запуском тестов"
  - "Через Moq на IConfiguration"
  - "Только через переменные окружения CI"
answer: 0
explain: |
  Источники конфигурации применяются по порядку, последний побеждает.
```

```quiz
id: test-ienumerable
type: choice
part: "Подмена сервисов и настроек"
prompt: В тесте добавили FakeSender без удаления SmtpSender. Сервис рассылки получает IEnumerable<IEmailSender> и шлёт через все. Что произойдёт?
options:
  - "Письма уйдут и через FakeSender, и через настоящий SmtpSender"
  - "Только через FakeSender"
  - "Только через SmtpSender"
  - "Исключение при старте"
answer: 0
explain: |
  `IEnumerable<T>` получает все регистрации. Поэтому перед заменой — `RemoveAll<T>()`.
```

```quiz
id: test-auth
type: choice
part: "Подмена сервисов и настроек"
prompt: Как в интеграционных тестах проверять защищённые эндпоинты, не получая настоящие токены?
options:
  - "Зарегистрировать тестовую схему аутентификации, которая создаёт пользователя по заголовку запроса"
  - "Отключить [Authorize] в коде"
  - "Хранить в тестах токен production"
  - "Такие эндпоинты не тестируют"
answer: 0
explain: |
  Так можно проверить и 401 без пользователя, и 403 для пользователя без нужной роли.
```

```quiz
id: test-dont-replace
type: choice
part: "Подмена сервисов и настроек"
prompt: Почему в интеграционном тесте не стоит подменять собственный OrderService моком?
options:
  - "Тогда тест перестанет проверять, как работает настоящий код вместе с базой и API"
  - "Moq не работает в интеграционных тестах"
  - "OrderService нельзя зарегистрировать дважды"
  - "Это замедлит тест"
answer: 0
explain: |
  Подменяют только внешние системы за границей приложения.
```

```quiz
id: test-inmemory-fk
type: choice
part: "База данных в тестах"
prompt: Тест удаляет покупателя, у которого есть заказы, и ожидает ошибку внешнего ключа. С провайдером EF Core InMemory он падает — ошибки нет. Почему?
options:
  - "InMemory не реляционный и не проверяет внешние ключи"
  - "Внешние ключи проверяются только в Release"
  - "Ошибка в EF Core"
  - "Нужно вызвать SaveChanges дважды"
answer: 0
explain: |
  Это пример того, как InMemory скрывает реальные ошибки. Нужен настоящий PostgreSQL.
```

```quiz
id: test-async-lifetime
type: choice
part: "База данных в тестах"
prompt: Зачем фикстура с Testcontainers реализует IAsyncLifetime?
options:
  - "Чтобы асинхронно запустить контейнер в InitializeAsync и остановить в DisposeAsync"
  - "Чтобы тесты выполнялись асинхронно"
  - "Чтобы контейнер жил вечно"
  - "Это обязательный интерфейс всех фикстур"
answer: 0
explain: |
  В конструкторе нельзя `await`, а запуск контейнера асинхронный.
```

```quiz
id: test-rollback-limit
type: choice
part: "База данных в тестах"
prompt: Когда изоляция «транзакция на тест с откатом в конце» не работает?
options:
  - "Когда код сам управляет транзакциями или запрос API идёт через другое соединение"
  - "Когда в тесте больше одного Assert"
  - "Когда тесты асинхронные"
  - "Всегда работает"
answer: 0
explain: |
  В интеграционном тесте API запрос обрабатывается своим контекстом и соединением, и тестовая транзакция его не охватывает.
```

```quiz
id: test-truncate
type: choice
part: "База данных в тестах"
level: middle
prompt: Как ускорить набор из сотен интеграционных тестов с PostgreSQL в контейнере?
options:
  - "Один контейнер и одна фабрика на коллекцию, миграции один раз, между тестами — быстрая очистка данных"
  - "Новый контейнер на каждый тест"
  - "Заменить PostgreSQL на InMemory"
  - "Убрать проверки из тестов"
answer: 0
explain: |
  Дорогие операции делаются один раз, дешёвая очистка — между тестами.
```

```quiz
id: test-e2e
type: choice
part: "База данных в тестах"
level: middle
prompt: Почему end-to-end тестов через UI держат немного?
options:
  - "Они медленные, хрупкие и при падении плохо указывают на причину"
  - "Их нельзя автоматизировать"
  - "Они не находят ошибок"
  - "Они запрещены в CI"
answer: 0
explain: |
  Их оставляют для ключевых пользовательских сценариев, остальное покрывают юнит- и интеграционными тестами.
```

::::
