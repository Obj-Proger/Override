---
id: aspnet.basics.host-di
title: Хост и внедрение зависимостей
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 2
requires: [aspnet.basics.http]
quickCheck: [lifetimes, captive, dbcontext-lifetime, scope-in-singleton]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-new
type: choice
prompt: Контроллер заказов внутри себя пишет var repo = new SqlOrderRepository("Host=prod;...");. Чем это плохо?
options:
  - "Контроллер жёстко привязан к конкретной базе и строке подключения — его не подменить в тестах и не перенастроить"
  - "Объекты в контроллере создавать запрещено"
  - "new работает медленнее внедрения зависимостей"
  - "Ничем"
answer: 0
explain: |
  Если класс сам создаёт свои зависимости, их нельзя заменить. Внедрение зависимостей передаёт их снаружи — через конструктор.
```

::::

::::part Хост и Program.cs

### Из чего состоит приложение

Приложение ASP.NET Core начинается с `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);

// 1. Регистрация сервисов
builder.Services.AddControllers();
builder.Services.AddScoped<IOrderService, OrderService>();

var app = builder.Build();

// 2. Конвейер обработки запросов
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// 3. Запуск
app.Run();
```

Три этапа:

1. **`CreateBuilder`** создаёт построитель с готовыми настройками: конфигурация (`appsettings.json`, переменные окружения, аргументы), логирование, окружение (`Development`, `Production`). Через `builder.Services` регистрируют сервисы.
2. **`Build`** собирает приложение: после этого список сервисов изменить нельзя. Дальше через `app.Use…` и `app.Map…` настраивают, как обрабатывается запрос.
3. **`Run`** запускает веб-сервер и ждёт запросы, пока приложение не остановят.

### Хост и Kestrel

**Хост** — объект, который владеет всем, что живёт всё время работы приложения: контейнер сервисов, конфигурация, логирование, веб-сервер, фоновые задачи. Он запускает и корректно останавливает их.

Веб-сервер по умолчанию — **Kestrel**: кроссплатформенный и быстрый, он принимает HTTP-соединения и передаёт запросы в конвейер. В продакшене перед ним часто ставят обратный прокси (nginx, балансировщик облака), который занимается TLS и распределением нагрузки.

### Окружение

`builder.Environment.IsDevelopment()` позволяет вести себя по-разному: подробная страница ошибок и Swagger — только в разработке. Окружение задаёт переменная `ASPNETCORE_ENVIRONMENT`, по умолчанию — `Production`.

```quiz
id: build-order
type: choice
prompt: Где в Program.cs регистрируют сервисы, а где настраивают конвейер?
options:
  - "Сервисы — в builder.Services до Build(), конвейер — через app.Use…/app.Map… после Build()"
  - "Всё регистрируется после app.Run()"
  - "Сервисы — после Build(), конвейер — до"
  - "Порядок не важен"
answer: 0
explain: |
  После `Build()` контейнер сервисов собран и закрыт для изменений. `Run()` блокирует поток до остановки приложения, код после него выполнится только при завершении.
variants:
  - prompt: Какое окружение у приложения ASP.NET Core, если переменная ASPNETCORE_ENVIRONMENT не задана?
    options:
      - "Production"
      - "Development"
      - "Staging"
      - "Приложение не запустится"
    answer: 0
    explain: |
      Безопасный выбор по умолчанию: подробные ошибки и инструменты разработчика не включатся случайно на боевом сервере.
```

```quiz
id: kestrel
type: choice
prompt: Что такое Kestrel?
options:
  - "Встроенный веб-сервер ASP.NET Core, который принимает HTTP-соединения"
  - "Контейнер внедрения зависимостей"
  - "Библиотека для работы с базой данных"
  - "Формат файла конфигурации"
answer: 0
explain: |
  Kestrel работает и сам по себе, и за обратным прокси вроде nginx.
```

::::

::::part Внедрение зависимостей

### Проблема

Класс, который сам создаёт свои зависимости (`new SqlOrderRepository(...)`), нельзя протестировать без настоящей базы и нельзя перенастроить без правки кода. Это нарушает принцип инверсии зависимостей из SOLID: класс должен зависеть от абстракции.

### Решение

**Внедрение зависимостей** (Dependency Injection, DI): класс объявляет, что ему нужно, в конструкторе, а создаёт и передаёт зависимости **контейнер**:

```csharp
public class OrderService(IOrderRepository repository, ILogger<OrderService> logger) : IOrderService
{
    public Task<Order?> Get(int id) => repository.Find(id);
}

builder.Services.AddScoped<IOrderRepository, SqlOrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();
```

Когда нужен `IOrderService`, контейнер видит, что `OrderService` требует `IOrderRepository` и `ILogger`, создаёт их (а при необходимости — и их зависимости) и вызывает конструктор. В тесте вместо `SqlOrderRepository` передают заглушку.

Получить сервис можно:

- в **конструкторе** контроллера или сервиса — основной способ;
- параметром обработчика minimal API: `app.MapGet("/orders/{id}", (int id, IOrderService service) => …)`;
- через `HttpContext.RequestServices` или `IServiceProvider.GetService` — это **Service Locator**, его избегают: зависимости класса становятся не видны из конструктора.

### Несколько реализаций

Если один интерфейс зарегистрирован дважды, `GetService<IFoo>()` вернёт **последнюю** регистрацию, а запрос `IEnumerable<IFoo>` — все по порядку. Методы `TryAdd…` регистрируют сервис, только если его ещё нет, — так делают библиотеки, чтобы не затирать ваши настройки.

```quiz
id: di-why
type: multi
prompt: Что даёт внедрение зависимостей через конструктор?
options:
  - "В тестах можно передать заглушку вместо настоящей реализации"
  - "Реализацию можно заменить в одном месте регистрации, не меняя классы"
  - "Зависимости класса видны по его конструктору"
  - "Программа автоматически становится быстрее"
answer: [0, 1, 2]
explain: |
  DI — про слабую связанность и тестируемость, а не про скорость.
```

```quiz
id: last-wins
type: choice
prompt: "Зарегистрировано: AddSingleton<INotifier, EmailNotifier>() и затем AddSingleton<INotifier, SmsNotifier>(). Что получит конструктор с параметром INotifier?"
options:
  - "SmsNotifier — последнюю регистрацию"
  - "EmailNotifier — первую регистрацию"
  - "Ошибку: две регистрации"
  - "Случайную из двух"
answer: 0
explain: |
  Одиночное разрешение берёт последнюю регистрацию. Параметр `IEnumerable<INotifier>` получил бы обе в порядке регистрации.
variants:
  - prompt: "Зарегистрировано: AddSingleton<INotifier, EmailNotifier>() и затем TryAddSingleton<INotifier, SmsNotifier>(). Что получит конструктор с параметром INotifier?"
    options:
      - "EmailNotifier: TryAdd не регистрирует, если сервис уже есть"
      - "SmsNotifier"
      - "Ошибку"
      - "Оба через запятую"
    answer: 0
    explain: |
      `TryAdd…` добавляет регистрацию, только если для этого типа ещё ничего нет.
```

::::

::::part Время жизни сервисов

### Три варианта

| Время жизни | Сколько экземпляров | Пример |
|---|---|---|
| **Singleton** | один на всё приложение | кеш в памяти, конфигурация, `HttpClient`-фабрика |
| **Scoped** | один на **область** — в веб-приложении на один HTTP-запрос | `DbContext`, единица работы, данные текущего пользователя |
| **Transient** | новый при каждом запросе к контейнеру | лёгкие сервисы без состояния |

```csharp
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<AppDbContext>();
builder.Services.AddTransient<IEmailBuilder, EmailBuilder>();
```

Внутри одного HTTP-запроса все, кто просит scoped-сервис, получают **один и тот же** экземпляр; следующий запрос получит новый. Singleton должен быть **потокобезопасным**: его одновременно используют все запросы.

### DbContext — scoped

`DbContext` отслеживает загруженные объекты и не потокобезопасен. Как singleton он копил бы объекты бесконечно и ломался бы от параллельных запросов; как transient разные сервисы одного запроса получили бы разные контексты и не смогли бы сохранить изменения одной транзакцией. Поэтому `AddDbContext` регистрирует его как scoped.

### Захваченная зависимость

Главная ошибка — **сервис с долгим временем жизни зависит от сервиса с коротким**:

```csharp
builder.Services.AddSingleton<ReportCache>();  // ReportCache(AppDbContext db)
builder.Services.AddScoped<AppDbContext>();
```

Singleton создаётся один раз и **навсегда захватывает** тот `DbContext`, который получил при создании. Все запросы приложения будут ходить через один контекст первого запроса — с утечкой памяти и ошибками параллельного доступа. Это **captive dependency**.

Правило: зависимость должна жить **не меньше** зависимого: singleton → только singleton; scoped → singleton или scoped; transient → любые.

В окружении Development контейнер проверяет области (`ValidateScopes`) и бросает исключение, если scoped-сервис запрашивается из singleton или из корневого контейнера.

### Scoped-сервис из singleton

Если singleton (например, фоновая служба) действительно должен работать с базой, он создаёт область сам:

```csharp
public class Cleaner(IServiceScopeFactory scopes)
{
    public async Task Run()
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // ... работа с db
    }  // область закрыта — контекст освобождён
}
```

### Освобождение

Контейнер сам вызывает `Dispose` у созданных им объектов, реализующих `IDisposable`: scoped и transient — при закрытии области (в конце запроса), singleton — при остановке приложения. Вызывать `Dispose` у внедрённого сервиса вручную нельзя: им могут пользоваться другие.

```quiz
id: lifetimes
type: choice
prompt: Сервис зарегистрирован как Scoped. Два класса внутри одного HTTP-запроса получают его через конструктор. Что они получат?
options:
  - "Один и тот же экземпляр"
  - "Разные экземпляры"
  - "Один экземпляр на всё приложение"
  - "Ошибку"
answer: 0
explain: |
  Scoped — один экземпляр на область, а область в веб-приложении — это один запрос. Следующий запрос получит новый экземпляр.
variants:
  - prompt: Сервис зарегистрирован как Transient. Два класса внутри одного HTTP-запроса получают его через конструктор. Что они получат?
    options:
      - "Разные экземпляры"
      - "Один и тот же экземпляр"
      - "Один экземпляр на всё приложение"
      - "Ошибку"
    answer: 0
    explain: |
      Transient создаётся заново при каждом обращении к контейнеру.
```

```quiz
id: captive
type: choice
prompt: Singleton-сервис принимает в конструкторе AppDbContext, зарегистрированный как Scoped. Что не так?
options:
  - "Singleton навсегда захватит один экземпляр контекста — его будут использовать все запросы параллельно"
  - "Ничего, контейнер создаст новый контекст для каждого запроса"
  - "Singleton будет пересоздаваться на каждый запрос"
  - "Так быстрее, это рекомендуемый подход"
answer: 0
explain: |
  Это захваченная зависимость: короткоживущий сервис живёт столько же, сколько долгоживущий. В Development контейнер бросит исключение при проверке областей.
variants:
  - prompt: Какие зависимости допустимы для сервиса с временем жизни Scoped?
    options:
      - "Singleton и Scoped"
      - "Только Transient"
      - "Любые, включая другие области"
      - "Только Singleton"
    answer: 0
    explain: |
      Зависимость должна жить не меньше зависимого. Transient в scoped тоже работает, но экземпляр проживёт всю область.
```

```quiz
id: dbcontext-lifetime
type: choice
prompt: Почему DbContext регистрируют как Scoped, а не как Singleton?
options:
  - "Он не потокобезопасен и накапливает отслеживаемые объекты; один контекст на запрос — то, что нужно"
  - "Singleton нельзя использовать с базами данных"
  - "Scoped работает быстрее"
  - "Так требует PostgreSQL"
answer: 0
explain: |
  Контекст на запрос даёт единицу работы: все изменения запроса сохраняются одним `SaveChanges`, а после запроса контекст освобождается.
```

```quiz
id: scope-in-singleton
type: choice
prompt: Фоновая служба (singleton) раз в минуту чистит старые записи через DbContext. Как правильно получить контекст?
options:
  - "Внедрить IServiceScopeFactory, на каждую итерацию создавать область и брать контекст из неё"
  - "Внедрить DbContext в конструктор службы"
  - "Зарегистрировать DbContext как singleton"
  - "Создать контекст через new один раз при запуске"
answer: 0
explain: |
  Своя область на каждую итерацию даёт свежий контекст, который освобождается при закрытии области.
```

:::level middle

### Keyed services

С .NET 8 можно зарегистрировать несколько реализаций под ключами: `AddKeyedSingleton<INotifier, SmsNotifier>("sms")` и получить нужную через атрибут `[FromKeyedServices("sms")] INotifier notifier`.

### Ловушки

- **Transient `IDisposable` из корневого контейнера**: если разрешать его из корня (не из области), контейнер хранит ссылку до остановки приложения — утечка.
- **Тяжёлые конструкторы**: контейнер вызывает конструкторы при каждом разрешении, в них не ходят в сеть и базу.
- **Циклические зависимости**: A требует B, B требует A — контейнер бросит исключение при разрешении.

```quiz
id: keyed
type: choice
level: middle
prompt: Как в .NET 8+ получить конкретную из нескольких реализаций INotifier, зарегистрированных под ключами?
options:
  - "Параметром с атрибутом [FromKeyedServices(\"sms\")]"
  - "Через IEnumerable<INotifier> и индекс"
  - "Это невозможно"
  - "Через new SmsNotifier()"
answer: 0
explain: |
  Ключ задаётся при регистрации `AddKeyed…` и указывается при внедрении.
```

:::

::::

::::practice

```quiz
id: captive-task
type: code
lang: csharp
prompt: |
  Допишите метод `Find`: по описанию регистраций найдите захваченные зависимости — сервис зависит **напрямую** от сервиса с более коротким временем жизни (Singleton живёт дольше Scoped, Scoped — дольше Transient). Верните строки вида `"ReportCache -> AppDbContext"` в порядке регистраций и их зависимостей. Зависимости, которых нет среди регистраций, пропускайте.
starter: |
  public enum Lifetime { Singleton, Scoped, Transient }

  public record Registration(string Name, Lifetime Lifetime, string[] Dependencies);

  public static class ScopeValidator
  {
      public static List<string> Find(List<Registration> services)
      {
      }
  }
tests: |
  var services = new List<Registration>
  {
      new("ReportCache", Lifetime.Singleton, new[] { "AppDbContext", "IClock" }),
      new("AppDbContext", Lifetime.Scoped, new[] { "IOptions" }),
      new("IClock", Lifetime.Singleton, new string[0]),
      new("OrderService", Lifetime.Scoped, new[] { "AppDbContext", "EmailBuilder", "IClock" }),
      new("EmailBuilder", Lifetime.Transient, new[] { "IClock" }),
      new("Metrics", Lifetime.Singleton, new[] { "EmailBuilder", "ILogger" }),
  };
  Assert.Equal(new List<string> { "ReportCache -> AppDbContext", "OrderService -> EmailBuilder", "Metrics -> EmailBuilder" }, ScopeValidator.Find(services));
  Assert.Equal(0, ScopeValidator.Find(new List<Registration> { new("A", Lifetime.Transient, new[] { "B" }), new("B", Lifetime.Singleton, new string[0]) }).Count);
solution: |
  public enum Lifetime { Singleton, Scoped, Transient }

  public record Registration(string Name, Lifetime Lifetime, string[] Dependencies);

  public static class ScopeValidator
  {
      public static List<string> Find(List<Registration> services)
      {
          var lifetimes = services.ToDictionary(s => s.Name, s => s.Lifetime);
          var result = new List<string>();
          foreach (var service in services)
              foreach (var dependency in service.Dependencies)
                  if (lifetimes.TryGetValue(dependency, out var lifetime) && lifetime > service.Lifetime)
                      result.Add($"{service.Name} -> {dependency}");
          return result;
      }
  }
explain: |
  Значения перечисления идут по возрастанию «короткости»: `Singleton = 0`, `Scoped = 1`, `Transient = 2`. Захват — когда у зависимости значение больше, чем у зависимого. Встроенная проверка ASP.NET Core ловит только scoped в singleton, а transient в singleton тоже фактически становится singleton.
variants:
  - prompt: |
      Допишите метод `FindCycle`: контейнер не может создать сервисы с циклической зависимостью (A требует B, B требует A). По словарю «сервис → его зависимости» найдите любой цикл и верните путь, начиная и заканчивая одним сервисом, например `["A", "B", "C", "A"]`. Обходите сервисы и зависимости в порядке словаря и массивов. Если циклов нет — верните пустой список. Зависимости, которых нет среди ключей, считайте листьями.
    starter: |
      public static class CycleFinder
      {
          public static List<string> FindCycle(Dictionary<string, string[]> graph)
          {
          }
      }
    tests: |
      var cyclic = new Dictionary<string, string[]>
      {
          ["Api"] = new[] { "Orders" },
          ["Orders"] = new[] { "Repo", "Billing" },
          ["Repo"] = new[] { "Db" },
          ["Billing"] = new[] { "Invoices" },
          ["Invoices"] = new[] { "Orders" },
      };
      Assert.Equal(new List<string> { "Orders", "Billing", "Invoices", "Orders" }, CycleFinder.FindCycle(cyclic));
      var self = new Dictionary<string, string[]> { ["A"] = new[] { "A" } };
      Assert.Equal(new List<string> { "A", "A" }, CycleFinder.FindCycle(self));
      var plain = new Dictionary<string, string[]> { ["A"] = new[] { "B", "C" }, ["B"] = new[] { "C" }, ["C"] = new string[0] };
      Assert.Equal(0, CycleFinder.FindCycle(plain).Count);
    solution: |
      public static class CycleFinder
      {
          public static List<string> FindCycle(Dictionary<string, string[]> graph)
          {
              var done = new HashSet<string>();
              var path = new List<string>();
              foreach (var start in graph.Keys)
              {
                  var cycle = Visit(start, graph, done, path);
                  if (cycle.Count > 0)
                      return cycle;
              }
              return new List<string>();
          }

          private static List<string> Visit(string node, Dictionary<string, string[]> graph, HashSet<string> done, List<string> path)
          {
              int index = path.IndexOf(node);
              if (index >= 0)
                  return path.Skip(index).Append(node).ToList();
              if (done.Contains(node) || !graph.ContainsKey(node))
                  return new List<string>();

              path.Add(node);
              foreach (var next in graph[node])
              {
                  var cycle = Visit(next, graph, done, path);
                  if (cycle.Count > 0)
                      return cycle;
              }
              path.RemoveAt(path.Count - 1);
              done.Add(node);
              return new List<string>();
          }
      }
    explain: |
      Обход в глубину хранит текущий путь. Если очередной сервис уже есть в пути — найден цикл: от его первого появления до конца пути и снова он. Полностью обойденные сервисы запоминаются, чтобы не проверять их повторно. Так же контейнер сообщает о цикле при разрешении.
```

```quiz
id: container-task
type: code
lang: csharp
prompt: |
  Допишите мини-контейнер с временами жизни. `Add<T>` регистрирует фабрику для типа `T`. `CreateScope` создаёт область, а `MiniScope.Get<T>` возвращает: для Singleton — один экземпляр на весь контейнер, для Scoped — один экземпляр на область, для Transient — новый при каждом вызове. Незарегистрированный тип — `InvalidOperationException`. Можно добавлять поля и конструкторы.
starter: |
  public enum Lifetime { Singleton, Scoped, Transient }

  public class MiniContainer
  {
      public void Add<T>(Lifetime lifetime, Func<T> factory) where T : class
      {
      }

      public MiniScope CreateScope()
      {
      }
  }

  public class MiniScope
  {
      public T Get<T>() where T : class
      {
      }
  }
tests: |
  int created = 0;
  var c = new MiniContainer();
  c.Add(Lifetime.Singleton, () => new List<int> { ++created });
  c.Add(Lifetime.Scoped, () => new Stack<int>());
  c.Add(Lifetime.Transient, () => new Queue<int>());
  var s1 = c.CreateScope();
  var s2 = c.CreateScope();
  Assert.True(ReferenceEquals(s1.Get<List<int>>(), s2.Get<List<int>>()));
  Assert.Equal(1, created);
  Assert.True(ReferenceEquals(s1.Get<Stack<int>>(), s1.Get<Stack<int>>()));
  Assert.False(ReferenceEquals(s1.Get<Stack<int>>(), s2.Get<Stack<int>>()));
  Assert.False(ReferenceEquals(s1.Get<Queue<int>>(), s1.Get<Queue<int>>()));
  Assert.Throws<InvalidOperationException>(() => s1.Get<HashSet<int>>());
solution: |
  public enum Lifetime { Singleton, Scoped, Transient }

  public class MiniContainer
  {
      internal readonly Dictionary<Type, (Lifetime Lifetime, Func<object> Factory)> Registrations = new();
      internal readonly Dictionary<Type, object> Singletons = new();

      public void Add<T>(Lifetime lifetime, Func<T> factory) where T : class
      {
          Registrations[typeof(T)] = (lifetime, factory);
      }

      public MiniScope CreateScope() => new MiniScope(this);
  }

  public class MiniScope
  {
      private readonly MiniContainer _container;
      private readonly Dictionary<Type, object> _scoped = new();

      public MiniScope(MiniContainer container) => _container = container;

      public T Get<T>() where T : class
      {
          if (!_container.Registrations.TryGetValue(typeof(T), out var registration))
              throw new InvalidOperationException($"{typeof(T).Name} is not registered.");

          var cache = registration.Lifetime switch
          {
              Lifetime.Singleton => _container.Singletons,
              Lifetime.Scoped => _scoped,
              _ => null,
          };
          if (cache is null)
              return (T)registration.Factory();

          if (!cache.TryGetValue(typeof(T), out var instance))
              cache[typeof(T)] = instance = registration.Factory();
          return (T)instance;
      }
  }
explain: |
  Разница между временами жизни — только в том, где кешируется экземпляр: singleton — в контейнере, scoped — в области, transient — нигде. Отсюда и захваченная зависимость: singleton, созданный из области, держит её scoped-объекты, пока жив контейнер.
variants:
  - prompt: |
      Допишите мини-контейнер с временами жизни и освобождением. `Add<T>` регистрирует фабрику, `MiniScope.Get<T>` возвращает: Singleton — один экземпляр на контейнер, Scoped — один на область, Transient — новый при каждом вызове. `MiniScope.Dispose` вызывает `Dispose` у всех созданных **этой областью** scoped и transient объектов, реализующих `IDisposable`, в порядке, **обратном** созданию. Singleton область не освобождает. Можно добавлять поля и конструкторы.
    starter: |
      public enum Lifetime { Singleton, Scoped, Transient }

      public class Tracked : IDisposable
      {
          public static List<string> Log { get; } = new();
          public string Name { get; }
          public Tracked(string name) => Name = name;
          public void Dispose() => Log.Add(Name);
      }

      public class Shared : Tracked { public Shared() : base("shared") { } }
      public class PerScope : Tracked { public PerScope() : base("scoped") { } }
      public class Each : Tracked { private static int _n; public Each() : base("each" + ++_n) { } }

      public class MiniContainer
      {
          public void Add<T>(Lifetime lifetime, Func<T> factory) where T : class
          {
          }

          public MiniScope CreateScope()
          {
          }
      }

      public class MiniScope : IDisposable
      {
          public T Get<T>() where T : class
          {
          }

          public void Dispose()
          {
          }
      }
    tests: |
      var c = new MiniContainer();
      c.Add(Lifetime.Singleton, () => new Shared());
      c.Add(Lifetime.Scoped, () => new PerScope());
      c.Add(Lifetime.Transient, () => new Each());
      var scope = c.CreateScope();
      var single = scope.Get<Shared>();
      Assert.True(ReferenceEquals(scope.Get<PerScope>(), scope.Get<PerScope>()));
      scope.Get<Each>();
      scope.Get<Each>();
      scope.Dispose();
      Assert.Equal(new List<string> { "each2", "each1", "scoped" }, Tracked.Log);
      var other = c.CreateScope();
      Assert.True(ReferenceEquals(single, other.Get<Shared>()));
      Assert.Throws<InvalidOperationException>(() => other.Get<Tracked>());
    solution: |
      public enum Lifetime { Singleton, Scoped, Transient }

      public class Tracked : IDisposable
      {
          public static List<string> Log { get; } = new();
          public string Name { get; }
          public Tracked(string name) => Name = name;
          public void Dispose() => Log.Add(Name);
      }

      public class Shared : Tracked { public Shared() : base("shared") { } }
      public class PerScope : Tracked { public PerScope() : base("scoped") { } }
      public class Each : Tracked { private static int _n; public Each() : base("each" + ++_n) { } }

      public class MiniContainer
      {
          internal readonly Dictionary<Type, (Lifetime Lifetime, Func<object> Factory)> Registrations = new();
          internal readonly Dictionary<Type, object> Singletons = new();

          public void Add<T>(Lifetime lifetime, Func<T> factory) where T : class
          {
              Registrations[typeof(T)] = (lifetime, factory);
          }

          public MiniScope CreateScope() => new MiniScope(this);
      }

      public class MiniScope : IDisposable
      {
          private readonly MiniContainer _container;
          private readonly Dictionary<Type, object> _scoped = new();
          private readonly List<IDisposable> _created = new();

          public MiniScope(MiniContainer container) => _container = container;

          public T Get<T>() where T : class
          {
              if (!_container.Registrations.TryGetValue(typeof(T), out var registration))
                  throw new InvalidOperationException($"{typeof(T).Name} is not registered.");

              if (registration.Lifetime == Lifetime.Singleton)
              {
                  if (!_container.Singletons.TryGetValue(typeof(T), out var single))
                      _container.Singletons[typeof(T)] = single = registration.Factory();
                  return (T)single;
              }

              if (registration.Lifetime == Lifetime.Scoped && _scoped.TryGetValue(typeof(T), out var existing))
                  return (T)existing;

              var instance = registration.Factory();
              if (registration.Lifetime == Lifetime.Scoped)
                  _scoped[typeof(T)] = instance;
              if (instance is IDisposable disposable)
                  _created.Add(disposable);
              return (T)instance;
          }

          public void Dispose()
          {
              for (int i = _created.Count - 1; i >= 0; i--)
                  _created[i].Dispose();
              _created.Clear();
          }
      }
    explain: |
      Область запоминает всё, что создала сама, и освобождает в обратном порядке — как вложенные `using`: то, что создано позже, может зависеть от созданного раньше. Singleton принадлежит контейнеру и освобождается только при его остановке.
```

::::

::::traps

- **Сервисы — до `Build()`**, конвейер — после.
- **Scoped в веб-приложении — один экземпляр на запрос.**
- **Singleton не должен зависеть от scoped и transient** — захваченная зависимость.
- **DbContext — scoped**; из singleton — через `IServiceScopeFactory.CreateScope()`.
- **Singleton должен быть потокобезопасным.**
- **Две регистрации одного интерфейса** — побеждает последняя; `IEnumerable<T>` — все.
- **Внедрённый сервис не освобождают вручную** — это делает контейнер.
- **Service Locator** (`GetService` внутри класса) прячет зависимости.

::::

::::summary

```quiz
id: host-di-recall
type: recall
prompt: Как устроены хост ASP.NET Core и внедрение зависимостей?
answer: |
  **Program.cs:** `CreateBuilder` (конфигурация, логирование, окружение) → `builder.Services.Add…` → `Build()` → конвейер `app.Use…/Map…` → `Run()`. Хост владеет сервисами, конфигурацией, Kestrel и фоновыми задачами. Окружение — `ASPNETCORE_ENVIRONMENT`, по умолчанию Production.
  **DI:** зависимости через конструктор (или параметры minimal API), контейнер строит граф. Зачем: тестируемость, замена реализаций, видимые зависимости. Service Locator — антипаттерн. Две регистрации — последняя; `IEnumerable<T>` — все; `TryAdd`.
  **Время жизни:** Singleton (один на приложение, потокобезопасный), Scoped (один на запрос — DbContext), Transient (новый каждый раз).
  **Captive dependency:** долгоживущий захватывает короткоживущего; правило — зависимость живёт не меньше; ValidateScopes в Development. Из singleton — `IServiceScopeFactory.CreateScope()`.
  **Dispose:** контейнер освобождает scoped/transient в конце области, singleton — при остановке.
  **Middle:** keyed services (`AddKeyed…`, `[FromKeyedServices]`); transient IDisposable из корня — утечка; циклы зависимостей.
```

::::

::::test

```quiz
id: test-builder
type: choice
part: "Хост и Program.cs"
prompt: Что происходит при вызове builder.Build()?
options:
  - "Собирается приложение и контейнер сервисов; регистрировать сервисы после этого нельзя"
  - "Запускается веб-сервер"
  - "Компилируется проект"
  - "Применяются миграции базы"
answer: 0
explain: |
  Веб-сервер запускает `app.Run()`. После `Build()` настраивают конвейер обработки запросов.
```

```quiz
id: test-host
type: choice
part: "Хост и Program.cs"
prompt: За что отвечает хост приложения?
options:
  - "Владеет сервисами, конфигурацией, логированием, веб-сервером и фоновыми задачами, запускает и останавливает их"
  - "Только за маршрутизацию запросов"
  - "Только за подключение к базе данных"
  - "За компиляцию Razor-страниц"
answer: 0
explain: |
  Хост — общий каркас приложения. Он же корректно останавливает фоновые задачи при завершении.
```

```quiz
id: test-env
type: choice
part: "Хост и Program.cs"
prompt: Зачем проверять builder.Environment.IsDevelopment()?
options:
  - "Чтобы включать подробные ошибки, Swagger и другие инструменты только в разработке"
  - "Чтобы ускорить приложение в продакшене"
  - "Чтобы определить операционную систему"
  - "Без этой проверки приложение не запустится"
answer: 0
explain: |
  Подробная страница исключений на боевом сервере раскрыла бы внутренности приложения.
```

```quiz
id: test-ctor-injection
type: choice
part: "Внедрение зависимостей"
prompt: Как контейнер понимает, какие зависимости нужны классу OrderService?
options:
  - "По параметрам его конструктора"
  - "По полям с атрибутом [Inject]"
  - "По имени класса"
  - "Из файла appsettings.json"
answer: 0
explain: |
  Контейнер берёт конструктор, разрешает каждый параметр по типу и вызывает его.
```

```quiz
id: test-locator
type: choice
part: "Внедрение зависимостей"
prompt: Почему вызов serviceProvider.GetService<IRepo>() внутри методов класса считают антипаттерном?
options:
  - "Зависимости класса не видны в конструкторе, их сложнее подменить в тестах"
  - "GetService очень медленный"
  - "GetService не работает в ASP.NET Core"
  - "Так нельзя получить singleton"
answer: 0
explain: |
  Это Service Locator. Явные параметры конструктора честно показывают, что нужно классу.
```

```quiz
id: test-enumerable
type: choice
part: "Внедрение зависимостей"
prompt: Для INotifier зарегистрированы три реализации. Что получит конструктор с параметром IEnumerable<INotifier>?
options:
  - "Все три в порядке регистрации"
  - "Только последнюю"
  - "Только первую"
  - "Ошибку"
answer: 0
explain: |
  Так реализуют «разослать во все каналы»: перебрать все зарегистрированные реализации.
```

```quiz
id: test-singleton-thread
type: choice
part: "Время жизни сервисов"
prompt: Что обязательно для сервиса со временем жизни Singleton, хранящего состояние?
options:
  - "Потокобезопасность: его одновременно используют все запросы"
  - "Реализация IDisposable"
  - "Конструктор без параметров"
  - "Ничего особенного"
answer: 0
explain: |
  Запросы обрабатываются параллельно, и все они работают с одним экземпляром.
```

```quiz
id: test-scope-meaning
type: choice
part: "Время жизни сервисов"
prompt: Что считается областью (scope) для scoped-сервисов в веб-приложении ASP.NET Core?
options:
  - "Один HTTP-запрос"
  - "Одна сессия пользователя"
  - "Всё время работы приложения"
  - "Один вызов метода"
answer: 0
explain: |
  Фреймворк создаёт область в начале обработки запроса и закрывает её в конце, освобождая scoped-сервисы.
```

```quiz
id: test-captive-rule
type: choice
part: "Время жизни сервисов"
prompt: Какая регистрация приводит к захваченной зависимости?
options:
  - "Singleton CacheService зависит от Scoped UserContext"
  - "Scoped OrderService зависит от Singleton IClock"
  - "Transient EmailBuilder зависит от Scoped AppDbContext"
  - "Scoped OrderService зависит от Scoped AppDbContext"
answer: 0
explain: |
  Singleton живёт дольше scoped-зависимости и удержит её экземпляр навсегда.
```

```quiz
id: test-dispose
type: choice
part: "Время жизни сервисов"
prompt: Когда контейнер вызывает Dispose у scoped-сервиса, реализующего IDisposable?
options:
  - "При закрытии области — в конце HTTP-запроса"
  - "Никогда, это нужно делать вручную"
  - "Сразу после вызова конструктора"
  - "При остановке приложения"
answer: 0
explain: |
  Singleton освобождается при остановке приложения, scoped и transient — в конце своей области.
```

```quiz
id: test-validate-scopes
type: choice
part: "Время жизни сервисов"
prompt: Почему ошибка «Cannot consume scoped service from singleton» появляется при запуске в Development, а в Production приложение стартует?
options:
  - "Проверка областей ValidateScopes по умолчанию включена только в окружении Development"
  - "В Production scoped-сервисы становятся singleton"
  - "В Production DI не используется"
  - "Это ошибка самого .NET"
answer: 0
explain: |
  Ошибка в конфигурации есть в обоих окружениях. Development просто сообщает о ней сразу.
```

```quiz
id: test-transient-root
type: choice
part: "Время жизни сервисов"
level: middle
prompt: Почему transient-сервис, реализующий IDisposable, нельзя постоянно разрешать из корневого контейнера (app.Services)?
options:
  - "Корневой контейнер хранит ссылки на созданные им disposable-объекты до остановки приложения — утечка памяти"
  - "Корневой контейнер не умеет создавать transient"
  - "Сервис станет singleton"
  - "Будет брошено исключение"
answer: 0
explain: |
  Контейнер обязан освободить то, что создал, поэтому помнит такие объекты. Для корня это значит — до конца работы приложения.
```

```quiz
id: test-keyed
type: choice
part: "Время жизни сервисов"
level: middle
prompt: Чем keyed services лучше IEnumerable<INotifier> для выбора конкретной реализации?
options:
  - "Нужная реализация выбирается по ключу при внедрении, без перебора и проверки типов"
  - "Они быстрее в 100 раз"
  - "Только они поддерживают singleton"
  - "Ничем"
answer: 0
explain: |
  `[FromKeyedServices("sms")]` прямо указывает, какая регистрация нужна.
```

::::
