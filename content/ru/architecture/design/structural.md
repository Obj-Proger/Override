---
id: arch.design.structural
title: Порождающие и структурные паттерны
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 2
requires: [arch.design.layers]
quickCheck: [singleton-di, builder-why, decorator-vs-inheritance, adapter-purpose]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-patterns
type: choice
prompt: Коллега говорит «оберни репозиторий декоратором с кэшем». Зачем вообще нужны названия паттернов?
options:
  - "Это общий словарь: одно слово заменяет объяснение целого решения"
  - "Без них код не скомпилируется"
  - "Это требование .NET"
  - "Они делают код быстрее"
answer: 0
explain: |
  Паттерн — типовое решение повторяющейся задачи. Название позволяет быстро договориться, не рисуя схему.
```

::::

::::part Порождающие паттерны

### Задача: создание объектов

Порождающие паттерны отвечают на вопрос «кто и как создаёт объект». В .NET многие из них уже встроены в DI-контейнер, поэтому важно понимать не только классические схемы, но и как то же самое делается сегодня.

### Singleton

**Одиночка** — у класса ровно один экземпляр на всё приложение.

```csharp
public sealed class Clock
{
    public static Clock Instance { get; } = new();
    private Clock() { }
}
```

Классическая реализация через статическое свойство — глобальное состояние: её нельзя подменить в тестах, и зависимость не видна по конструктору. Сегодня то же получают через DI: `services.AddSingleton<IClock, SystemClock>()`. Объект по-прежнему один, но приходит через конструктор и подменяется в тестах.

Если singleton всё же статический и создаётся лениво, используют `Lazy<T>` — он потокобезопасен по умолчанию.

### Factory Method и фабрики

**Фабрика** прячет выбор конкретного класса:

```csharp
public interface INotifier { Task SendAsync(string to, string text); }

public class NotifierFactory(IServiceProvider services)
{
    public INotifier Create(string channel) => channel switch
    {
        "email" => services.GetRequiredService<EmailNotifier>(),
        "sms" => services.GetRequiredService<SmsNotifier>(),
        _ => throw new ArgumentException($"Unknown channel: {channel}"),
    };
}
```

Код, которому нужен отправитель, не знает про конкретные классы. Классический **Factory Method** — то же, но выбор делают наследники через виртуальный метод `Create()`. **Abstract Factory** создаёт семейство связанных объектов (например, клиент и сериализатор для одного провайдера).

В .NET встречается часто: `IHttpClientFactory`, `ILoggerFactory`, `IDbContextFactory<T>`. В DI фабрику можно зарегистрировать делегатом: `services.AddScoped<INotifier>(sp => ...)`. С .NET 8 есть и **keyed services**: `AddKeyedScoped<INotifier, SmsNotifier>("sms")` и `[FromKeyedServices("sms")]`.

### Builder

**Строитель** собирает сложный объект по шагам, а в конце проверяет и выдаёт готовый:

```csharp
var app = WebApplication.CreateBuilder(args);  // builder
app.Services.AddControllers();
var host = app.Build();                        // готовый объект
```

Builder полезен, когда у объекта много необязательных параметров, когда важен порядок шагов или когда готовый объект должен быть неизменяемым. В .NET: `StringBuilder`, `WebApplicationBuilder`, `UriBuilder`, `DbContextOptionsBuilder`, а в тестах — «строители тестовых данных» (`new OrderBuilder().WithLines(3).Paid().Build()`).

```quiz
id: singleton-di
type: choice
prompt: Чем services.AddSingleton<IClock, SystemClock>() лучше статического Clock.Instance?
options:
  - "Объект так же один, но приходит через конструктор и подменяется в тестах"
  - "Он создаёт новый объект на каждый запрос"
  - "Статический singleton не компилируется"
  - "Ничем, это одно и то же"
answer: 0
explain: |
  Статический доступ скрывает зависимость и делает её глобальной. Через DI зависимость явная.
variants:
  - prompt: Какой встроенный тип делает ленивую и потокобезопасную инициализацию единственного экземпляра?
    options:
      - "Lazy<T>"
      - "Task<T>"
      - "Nullable<T>"
      - "WeakReference<T>"
    explain: |
      `new Lazy<T>(() => ...)` создаст объект при первом обращении к `Value`, и только один раз даже при одновременных обращениях.
```

```quiz
id: builder-why
type: choice
prompt: Когда уместен паттерн «Строитель»?
options:
  - "Когда у объекта много необязательных параметров или его нужно собрать по шагам и проверить в конце"
  - "Когда объект должен быть один на приложение"
  - "Когда нужно обернуть чужой интерфейс"
  - "Всегда вместо конструктора"
answer: 0
explain: |
  Конструктор с десятью параметрами, половина из которых `null`, читать трудно. Builder даёт именованные шаги и проверку в `Build()`.
variants:
  - prompt: Что делает фабрика?
    options:
      - "Прячет выбор и создание конкретного класса за общим интерфейсом"
      - "Гарантирует один экземпляр"
      - "Добавляет поведение к объекту"
      - "Сохраняет объект в базу"
    explain: |
      Вызывающий код получает `INotifier` и не знает, что за ним `SmsNotifier`.
```

::::

::::part Структурные паттерны

### Задача: как объекты складываются вместе

### Adapter

**Адаптер** приводит чужой интерфейс к нужному вам. Типичный случай — сторонняя библиотека или старый код:

```csharp
// чужое API: копейки и коды ошибок
public class LegacyBank
{
    public int Pay(long cents, string currency) => 0;
}

// ваш интерфейс
public interface IPaymentGateway { PaymentResult Charge(decimal amount); }

public class LegacyBankAdapter(LegacyBank bank) : IPaymentGateway
{
    public PaymentResult Charge(decimal amount)
    {
        var code = bank.Pay((long)(amount * 100), "RUB");
        return code == 0 ? PaymentResult.Ok() : PaymentResult.Fail($"Bank error {code}");
    }
}
```

Остальной код работает с `IPaymentGateway` и ничего не знает про банк. Сменить банк — написать новый адаптер.

### Decorator

**Декоратор** реализует тот же интерфейс, что и оборачиваемый объект, и добавляет к нему поведение, передавая вызовы дальше:

```csharp
public class CachedProducts(IProductRepository inner, IMemoryCache cache) : IProductRepository
{
    public async Task<Product?> GetAsync(int id) =>
        await cache.GetOrCreateAsync($"product:{id}", _ => inner.GetAsync(id));
}
```

Кэш, логирование, повторы, метрики добавляются **без изменения** исходного класса и комбинируются: `Logging(Cached(Repository))`. Это открытость/закрытость (OCP) на практике. Наследование так не умеет: для каждой комбинации пришлось бы делать свой подкласс.

В ASP.NET Core тот же принцип — middleware и `DelegatingHandler` у `HttpClient`. Стандартный DI декораторы напрямую не регистрирует; помогает библиотека Scrutor (`services.Decorate<IProductRepository, CachedProducts>()`).

### Proxy

**Заместитель** выглядит как настоящий объект, но управляет доступом к нему: откладывает создание (ленивая загрузка), проверяет права, ходит по сети. Ленивые навигации EF Core — прокси: обращение к свойству загружает данные. Клиент gRPC — прокси к удалённому сервису. Отличие от декоратора — в цели: декоратор **добавляет** поведение, прокси **контролирует доступ**.

### Facade

**Фасад** — простой интерфейс к сложной подсистеме. Метод `CheckoutService.Checkout(cart)` за кулисами резервирует товар, списывает деньги, создаёт заказ и отправляет письмо. Вызывающему коду не нужно знать все шаги.

### Composite

**Компоновщик** позволяет работать с деревом объектов так же, как с одним: у папки и файла общий интерфейс `Size()`, и папка просто суммирует размеры детей. Примеры — меню, дерево категорий, правила валидации, составленные из других правил.

```quiz
id: decorator-vs-inheritance
type: choice
prompt: Нужно добавить к репозиторию кэш, логирование и повторы в разных комбинациях. Почему декоратор лучше наследования?
options:
  - "Декораторы комбинируются оборачиванием, а наследованием понадобился бы подкласс на каждую комбинацию"
  - "Наследование в C# запрещено для репозиториев"
  - "Декоратор быстрее"
  - "Декоратор не требует интерфейса"
answer: 0
explain: |
  Каждый декоратор отвечает за одно и не меняет исходный класс.
variants:
  - prompt: Какой механизм ASP.NET Core устроен по принципу декоратора?
    options:
      - "Конвейер middleware: каждый компонент оборачивает следующий"
      - "Привязка моделей"
      - "Маршрутизация по атрибутам"
      - "Конфигурация appsettings.json"
    explain: |
      Middleware делает что-то до и после вызова `next`, не меняя остальные компоненты. Так же устроены `DelegatingHandler` у `HttpClient`.
```

```quiz
id: adapter-purpose
type: choice
prompt: Сторонняя библиотека отправки SMS имеет неудобный интерфейс. Как изолировать её от остального кода?
options:
  - "Адаптер: свой интерфейс ISmsSender и класс, переводящий его вызовы в вызовы библиотеки"
  - "Наследоваться от класса библиотеки"
  - "Вызывать библиотеку напрямую везде"
  - "Скопировать код библиотеки в проект"
answer: 0
explain: |
  Смена провайдера тогда затронет один класс, а в тестах можно подставить свою реализацию `ISmsSender`.
variants:
  - prompt: Чем прокси отличается от декоратора?
    options:
      - "Прокси контролирует доступ к объекту (лениво создаёт, проверяет права, ходит по сети), декоратор добавляет поведение"
      - "Прокси не реализует интерфейс объекта"
      - "Декоратор всегда сетевой"
      - "Ничем"
    explain: |
      Устроены они похоже — тот же интерфейс и ссылка на настоящий объект, — но решают разные задачи.
```

::::

::::part Паттерны в .NET и антипаттерны

### Где вы уже их используете

| Паттерн | В .NET |
|---|---|
| Builder | `WebApplication.CreateBuilder`, `StringBuilder`, `DbContextOptionsBuilder` |
| Factory | `IHttpClientFactory`, `ILoggerFactory`, `IDbContextFactory<T>` |
| Singleton | `AddSingleton`, `TimeProvider.System` |
| Decorator | middleware, `DelegatingHandler`, `BufferedStream` над `Stream` |
| Adapter | `StreamReader` над `Stream`, `TextWriter` над консолью |
| Proxy | ленивые навигации EF Core, клиенты gRPC |
| Facade | `File.ReadAllText` (поток, кодировка, буфер — за одним методом) |
| Iterator | `IEnumerable<T>` и `yield return` |

### Service Locator — антипаттерн

**Service Locator** — получение зависимостей «изнутри» метода: `var repo = serviceProvider.GetService<IOrderRepository>()`. Зависимость не видна по конструктору, её легко забыть зарегистрировать, а ошибка проявится только во время выполнения. Исключения — фабрики и composition root, где это и есть их работа.

### Не стоит применять паттерны ради паттернов

Интерфейс с единственной реализацией, фабрика для объекта без вариантов, абстрактная фабрика «на будущее» — усложнение без пользы. Паттерн нужен, когда есть задача, которую он решает: несколько реализаций, сочетание поведений, чужой интерфейс.

:::level middle

### Captive dependency

Singleton, который получил в конструктор scoped-сервис (например, `DbContext`), держит его вечно: тот же контекст используют все запросы одновременно, а это не потокобезопасно. Это **захваченная зависимость**. В Development DI проверяет это (`ValidateScopes`) и бросает исключение при старте. Если singleton нужен scoped-сервис, он создаёт область сам: `IServiceScopeFactory.CreateScope()`.

### Фабрика DbContext в singleton

Фоновые сервисы и singleton-ы получают `IDbContextFactory<AppDbContext>` и создают контекст на одну операцию: `await using var db = await factory.CreateDbContextAsync()`.

```quiz
id: captive-dependency
type: choice
prompt: Singleton-сервис принимает в конструкторе AppDbContext (scoped). Чем это опасно?
options:
  - "Один и тот же контекст будут использовать все запросы одновременно, а DbContext не потокобезопасен и копит отслеживаемые объекты"
  - "Ничем, DI создаст новый контекст на каждый вызов"
  - "Singleton не может иметь параметров конструктора"
  - "Это ускорит работу"
answer: 0
explain: |
  Это захваченная зависимость. Решение — `IServiceScopeFactory` или `IDbContextFactory<T>` и контекст на операцию.
```

:::

```quiz
id: service-locator
type: choice
prompt: Почему вызов serviceProvider.GetService<IOrderRepository>() внутри метода сервиса считают антипаттерном?
options:
  - "Зависимость скрыта: её не видно по конструктору, а отсутствие регистрации обнаружится только во время выполнения"
  - "GetService очень медленный"
  - "Так нельзя получить интерфейс"
  - "Это запрещено компилятором"
answer: 0
explain: |
  Это Service Locator. Явные параметры конструктора лучше документируют класс и проще подменяются в тестах.
```

```quiz
id: pattern-in-dotnet
type: choice
prompt: Какой паттерн реализует IHttpClientFactory?
options:
  - "Фабрику: создаёт настроенные HttpClient и управляет их обработчиками"
  - "Декоратор"
  - "Наблюдатель"
  - "Адаптер"
answer: 0
explain: |
  А `DelegatingHandler`, которые она подключает к клиенту, — это декораторы.
```

::::

::::practice

```quiz
id: decorator-task
type: code
lang: csharp
prompt: |
  Допишите декоратор `CachedPrices : IPriceSource`. Он оборачивает другой `IPriceSource`. `Get(sku)` возвращает цену из кэша, а при промахе берёт её у внутреннего источника и кэширует. `null` (товара нет) **не кэшируется**. `Invalidate(sku)` убирает запись из кэша. `Hits` и `Misses` — счётчики попаданий и промахов. Внутренний источник в тестах считает свои вызовы.
starter: |
  public interface IPriceSource
  {
      decimal? Get(string sku);
  }

  public class CountingSource : IPriceSource
  {
      public Dictionary<string, decimal> Prices { get; } = new();
      public int Calls { get; private set; }
      public decimal? Get(string sku)
      {
          Calls++;
          return Prices.TryGetValue(sku, out var p) ? p : null;
      }
  }

  public class CachedPrices : IPriceSource
  {
      public CachedPrices(IPriceSource inner)
      {
      }

      public int Hits { get; private set; }
      public int Misses { get; private set; }

      public decimal? Get(string sku)
      {
      }

      public void Invalidate(string sku)
      {
      }
  }
tests: |
  var source = new CountingSource();
  source.Prices["tea"] = 100m;
  var cached = new CachedPrices(source);

  Assert.Equal(100m, cached.Get("tea"));
  Assert.Equal(100m, cached.Get("tea"));
  Assert.Equal(1, source.Calls);
  Assert.Equal(1, cached.Hits);
  Assert.Equal(1, cached.Misses);

  Assert.Null(cached.Get("cake"));
  Assert.Null(cached.Get("cake"));
  Assert.Equal(3, source.Calls);

  source.Prices["tea"] = 120m;
  Assert.Equal(100m, cached.Get("tea"));
  cached.Invalidate("tea");
  Assert.Equal(120m, cached.Get("tea"));
  Assert.Equal(4, source.Calls);

  IPriceSource asInterface = cached;
  Assert.Equal(120m, asInterface.Get("tea"));
  Assert.Equal(4, source.Calls);
solution: |
  public interface IPriceSource
  {
      decimal? Get(string sku);
  }

  public class CountingSource : IPriceSource
  {
      public Dictionary<string, decimal> Prices { get; } = new();
      public int Calls { get; private set; }
      public decimal? Get(string sku)
      {
          Calls++;
          return Prices.TryGetValue(sku, out var p) ? p : null;
      }
  }

  public class CachedPrices : IPriceSource
  {
      private readonly IPriceSource _inner;
      private readonly Dictionary<string, decimal> _cache = new();

      public CachedPrices(IPriceSource inner)
      {
          _inner = inner;
      }

      public int Hits { get; private set; }
      public int Misses { get; private set; }

      public decimal? Get(string sku)
      {
          if (_cache.TryGetValue(sku, out var cached))
          {
              Hits++;
              return cached;
          }

          Misses++;
          var price = _inner.Get(sku);
          if (price is decimal p) _cache[sku] = p;
          return price;
      }

      public void Invalidate(string sku) => _cache.Remove(sku);
  }
explain: |
  Декоратор реализует тот же интерфейс, поэтому вызывающий код не замечает подмены, а `CountingSource` о кэше ничего не знает. Тест с ценой 120 показывает главную проблему любого кэша — устаревшие данные: без `Invalidate` кэш продолжает отдавать старую цену.
variants:
  - prompt: |
      Допишите адаптер `LegacyBankAdapter : IPaymentGateway` над готовым `LegacyBank`. `Charge(amount)`: сумма в рублях переводится в копейки с округлением до копейки (`MidpointRounding.AwayFromZero`); сумма `<= 0` — `PaymentResult(false, "invalid amount")` без вызова банка. Банк возвращает код: `0` — `PaymentResult(true, "ok")`; `51` — `PaymentResult(false, "insufficient funds")`; любой другой — `PaymentResult(false, "bank error <код>")`. Если банк бросил `TimeoutException`, вернуть `PaymentResult(false, "timeout")`.
    starter: |
      public record PaymentResult(bool Success, string Message);

      public interface IPaymentGateway
      {
          PaymentResult Charge(decimal amount);
      }

      public class LegacyBank
      {
          public List<long> Requests { get; } = new();
          public Func<long, int> Respond { get; set; } = _ => 0;
          public int Pay(long cents, string currency)
          {
              Requests.Add(cents);
              return Respond(cents);
          }
      }

      public class LegacyBankAdapter : IPaymentGateway
      {
          public LegacyBankAdapter(LegacyBank bank)
          {
          }

          public PaymentResult Charge(decimal amount)
          {
          }
      }
    tests: |
      var bank = new LegacyBank();
      IPaymentGateway gateway = new LegacyBankAdapter(bank);

      Assert.Equal(new PaymentResult(true, "ok"), gateway.Charge(10.005m));
      Assert.Equal(1001L, bank.Requests[0]);

      bank.Respond = cents => cents > 5000 ? 51 : 7;
      Assert.Equal(new PaymentResult(false, "insufficient funds"), gateway.Charge(100m));
      Assert.Equal(new PaymentResult(false, "bank error 7"), gateway.Charge(1m));

      bank.Respond = _ => throw new TimeoutException();
      Assert.Equal(new PaymentResult(false, "timeout"), gateway.Charge(1m));

      var before = bank.Requests.Count;
      Assert.Equal(new PaymentResult(false, "invalid amount"), gateway.Charge(0m));
      Assert.Equal(before, bank.Requests.Count);
    solution: |
      public record PaymentResult(bool Success, string Message);

      public interface IPaymentGateway
      {
          PaymentResult Charge(decimal amount);
      }

      public class LegacyBank
      {
          public List<long> Requests { get; } = new();
          public Func<long, int> Respond { get; set; } = _ => 0;
          public int Pay(long cents, string currency)
          {
              Requests.Add(cents);
              return Respond(cents);
          }
      }

      public class LegacyBankAdapter : IPaymentGateway
      {
          private readonly LegacyBank _bank;

          public LegacyBankAdapter(LegacyBank bank)
          {
              _bank = bank;
          }

          public PaymentResult Charge(decimal amount)
          {
              if (amount <= 0) return new PaymentResult(false, "invalid amount");
              var cents = (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);
              try
              {
                  return _bank.Pay(cents, "RUB") switch
                  {
                      0 => new PaymentResult(true, "ok"),
                      51 => new PaymentResult(false, "insufficient funds"),
                      var code => new PaymentResult(false, $"bank error {code}"),
                  };
              }
              catch (TimeoutException)
              {
                  return new PaymentResult(false, "timeout");
              }
          }
      }
    explain: |
      Адаптер прячет все особенности чужого API: копейки, коды ошибок, исключения. Остальной код видит понятный `PaymentResult`, а замена банка ограничится новым адаптером.
```

```quiz
id: builder-task
type: code
lang: csharp
prompt: |
  Допишите `EmailBuilder` — строитель неизменяемого письма. Методы `To(address)`, `Cc(address)`, `Subject(text)`, `Body(text)` возвращают `this`. Адреса без учёта регистра не повторяются: повтор в `To` или `Cc` пропускается, а адрес, который уже есть в `To`, не добавляется в `Cc`; сохраняется написание первого вхождения. Повторный `Subject` или `Body` заменяет значение. `Build()` проверяет: нет получателей в `To` — `InvalidOperationException("No recipients")`; пустая или пробельная тема — `InvalidOperationException("No subject")`. Тело по умолчанию — пустая строка. После `Build()` дальнейшие изменения строителя не меняют уже выданное письмо.
starter: |
  public record Email(IReadOnlyList<string> To, IReadOnlyList<string> Cc, string Subject, string Body);

  public class EmailBuilder
  {
      public EmailBuilder To(string address)
      {
      }

      public EmailBuilder Cc(string address)
      {
      }

      public EmailBuilder Subject(string text)
      {
      }

      public EmailBuilder Body(string text)
      {
      }

      public Email Build()
      {
      }
  }
tests: |
  var builder = new EmailBuilder()
      .To("ann@example.com")
      .Cc("ANN@example.com")
      .To("bob@example.com")
      .Cc("cid@example.com")
      .To("Bob@Example.com")
      .Cc("cid@example.com")
      .Subject("Draft")
      .Subject("Order 42 placed");
  var email = builder.Build();

  Assert.Equal(new List<string> { "ann@example.com", "bob@example.com" }, email.To.ToList());
  Assert.Equal(new List<string> { "cid@example.com" }, email.Cc.ToList());
  Assert.Equal("Order 42 placed", email.Subject);
  Assert.Equal("", email.Body);

  builder.To("dan@example.com").Body("changed");
  Assert.Equal(2, email.To.Count);
  Assert.Equal("", email.Body);
  Assert.Equal(3, builder.Build().To.Count);

  var e1 = Assert.Throws<InvalidOperationException>(() => new EmailBuilder().Subject("x").Build());
  Assert.Equal("No recipients", e1.Message);
  var e2 = Assert.Throws<InvalidOperationException>(() => new EmailBuilder().To("a@b.c").Subject("  ").Build());
  Assert.Equal("No subject", e2.Message);
solution: |
  public record Email(IReadOnlyList<string> To, IReadOnlyList<string> Cc, string Subject, string Body);

  public class EmailBuilder
  {
      private readonly List<string> _to = new();
      private readonly List<string> _cc = new();
      private string _subject = "";
      private string _body = "";

      private bool Has(string address) =>
          _to.Concat(_cc).Any(a => string.Equals(a, address, StringComparison.OrdinalIgnoreCase));

      public EmailBuilder To(string address)
      {
          if (!_to.Any(a => string.Equals(a, address, StringComparison.OrdinalIgnoreCase)))
          {
              _cc.RemoveAll(a => string.Equals(a, address, StringComparison.OrdinalIgnoreCase));
              _to.Add(address);
          }
          return this;
      }

      public EmailBuilder Cc(string address)
      {
          if (!Has(address)) _cc.Add(address);
          return this;
      }

      public EmailBuilder Subject(string text)
      {
          _subject = text;
          return this;
      }

      public EmailBuilder Body(string text)
      {
          _body = text;
          return this;
      }

      public Email Build()
      {
          if (_to.Count == 0) throw new InvalidOperationException("No recipients");
          if (string.IsNullOrWhiteSpace(_subject)) throw new InvalidOperationException("No subject");
          return new Email(_to.ToList().AsReadOnly(), _cc.ToList().AsReadOnly(), _subject, _body);
      }
  }
explain: |
  Строитель копит изменения и проверяет их один раз в `Build()`, а письмо получает **копии** списков — поэтому дальнейшие вызовы строителя его не меняют. Без копирования письмо разделяло бы список со строителем и «менялось» бы задним числом.
variants:
  - prompt: |
      Допишите `NotifierFactory` — фабрику с регистрацией создателей. `Register(channel, creator)` запоминает функцию, создающую `INotifier`; повторная регистрация того же канала (без учёта регистра) заменяет создателя. `Create(channel)` вызывает создателя **при каждом** вызове (новый объект) или бросает `ArgumentException($"Unknown channel: {channel}")`. `Channels` — зарегистрированные каналы в нижнем регистре, по алфавиту (Ordinal).
    starter: |
      public interface INotifier
      {
          string Send(string to, string text);
      }

      public class EmailNotifier : INotifier
      {
          public string Send(string to, string text) => $"email to {to}: {text}";
      }

      public class SmsNotifier : INotifier
      {
          public string Send(string to, string text) => $"sms to {to}: {text}";
      }

      public class NotifierFactory
      {
          public void Register(string channel, Func<INotifier> creator)
          {
          }

          public INotifier Create(string channel)
          {
          }

          public List<string> Channels => throw new NotImplementedException();
      }
    tests: |
      var factory = new NotifierFactory();
      factory.Register("Email", () => new EmailNotifier());
      factory.Register("sms", () => new EmailNotifier());
      factory.Register("SMS", () => new SmsNotifier());

      Assert.Equal("sms to +7900: hi", factory.Create("sms").Send("+7900", "hi"));
      Assert.Equal("email to ann: hi", factory.Create("EMAIL").Send("ann", "hi"));
      Assert.False(ReferenceEquals(factory.Create("email"), factory.Create("email")));
      Assert.Equal(new List<string> { "email", "sms" }, factory.Channels);

      var e = Assert.Throws<ArgumentException>(() => factory.Create("push"));
      Assert.Equal("Unknown channel: push", e.Message);
    solution: |
      public interface INotifier
      {
          string Send(string to, string text);
      }

      public class EmailNotifier : INotifier
      {
          public string Send(string to, string text) => $"email to {to}: {text}";
      }

      public class SmsNotifier : INotifier
      {
          public string Send(string to, string text) => $"sms to {to}: {text}";
      }

      public class NotifierFactory
      {
          private readonly Dictionary<string, Func<INotifier>> _creators = new(StringComparer.OrdinalIgnoreCase);

          public void Register(string channel, Func<INotifier> creator) => _creators[channel] = creator;

          public INotifier Create(string channel) =>
              _creators.TryGetValue(channel, out var creator)
                  ? creator()
                  : throw new ArgumentException($"Unknown channel: {channel}");

          public List<string> Channels =>
              _creators.Keys.Select(k => k.ToLowerInvariant()).OrderBy(k => k, StringComparer.Ordinal).ToList();
      }
    explain: |
      Вызывающий код зависит только от `INotifier` и имени канала. Новый канал — одна регистрация, без правки `switch` по всему проекту. Keyed services в DI с .NET 8 решают ту же задачу встроенными средствами.
```

::::

::::traps

- **Статический singleton — глобальное состояние**; в .NET — `AddSingleton`.
- **Singleton со scoped-зависимостью — захваченная зависимость.**
- **Декоратор и прокси устроены одинаково, но цели разные**: добавить поведение или контролировать доступ.
- **Декораторы комбинируются, наследование — нет.**
- **Service Locator прячет зависимости** — только в фабриках и composition root.
- **Builder должен выдавать неизменяемый результат** и проверять его в `Build()`.
- **Паттерн — под задачу**, не «на будущее».

::::

::::summary

```quiz
id: structural-recall
type: recall
prompt: Какие порождающие и структурные паттерны нужно знать и как они выглядят в .NET?
answer: |
  **Singleton:** один экземпляр; статический — глобальное состояние, в .NET — `AddSingleton`; ленивая инициализация — `Lazy<T>`.
  **Factory / Factory Method / Abstract Factory:** скрыть выбор класса; `IHttpClientFactory`, `ILoggerFactory`, `IDbContextFactory`, регистрация делегатом, keyed services.
  **Builder:** пошаговая сборка, проверка в `Build()`, неизменяемый результат; `WebApplicationBuilder`, `StringBuilder`, строители тестовых данных.
  **Adapter:** чужой интерфейс → свой (изоляция библиотек и старого кода).
  **Decorator:** тот же интерфейс + поведение (кэш, логи, повторы), комбинируется; middleware, `DelegatingHandler`, Scrutor `Decorate`.
  **Proxy:** контроль доступа (ленивые навигации EF, gRPC-клиент). **Facade:** простой вход в подсистему. **Composite:** дерево как один объект.
  **Антипаттерны:** Service Locator, паттерны «на будущее».
  **Middle:** captive dependency (singleton держит scoped), `IServiceScopeFactory`, `IDbContextFactory` в singleton и фоновых сервисах.
```

::::

::::test

```quiz
id: test-singleton-problem
type: choice
part: "Порождающие паттерны"
prompt: Главная проблема классического статического singleton в тестах?
options:
  - "Его нельзя подменить, и он переносит состояние между тестами"
  - "Он не компилируется в тестовом проекте"
  - "Он создаётся заново в каждом тесте"
  - "Он медленный"
answer: 0
explain: |
  Глобальное состояние делает тесты зависимыми друг от друга. Через DI singleton подменяется.
```

```quiz
id: test-abstract-factory
type: choice
part: "Порождающие паттерны"
prompt: Что создаёт абстрактная фабрика?
options:
  - "Семейство связанных объектов, которые должны подходить друг другу"
  - "Ровно один объект"
  - "Абстрактные классы"
  - "Копию существующего объекта"
answer: 0
explain: |
  Например, клиент, сериализатор и обработчик ошибок для одного провайдера облака.
```

```quiz
id: test-keyed
type: choice
part: "Порождающие паттерны"
prompt: Как в DI .NET 8 зарегистрировать две реализации INotifier и получать нужную по имени?
options:
  - "Keyed services: AddKeyedScoped<INotifier, SmsNotifier>(\"sms\") и [FromKeyedServices(\"sms\")]"
  - "Это невозможно"
  - "Зарегистрировать обе и надеяться на последнюю"
  - "Через статический словарь"
answer: 0
explain: |
  До .NET 8 то же делали фабрикой или делегатом.
```

```quiz
id: test-builder-dotnet
type: choice
part: "Порождающие паттерны"
prompt: Какой тип в ASP.NET Core — пример паттерна «Строитель»?
options:
  - "WebApplicationBuilder"
  - "HttpContext"
  - "IActionResult"
  - "ControllerBase"
answer: 0
explain: |
  Его настраивают по шагам (сервисы, конфигурация, логирование), а `Build()` выдаёт готовое приложение.
```

```quiz
id: test-decorator-def
type: choice
part: "Структурные паттерны"
prompt: Что обязательно для декоратора?
options:
  - "Реализовать тот же интерфейс, что и оборачиваемый объект, и передавать ему вызовы"
  - "Наследоваться от оборачиваемого класса"
  - "Быть статическим классом"
  - "Иметь только один метод"
answer: 0
explain: |
  Поэтому декоратор подставляется везде, где ожидается исходный интерфейс.
```

```quiz
id: test-facade
type: choice
part: "Структурные паттерны"
prompt: CheckoutService.Checkout(cart) внутри резервирует товар, списывает деньги, создаёт заказ и отправляет письмо. Какой это паттерн?
options:
  - "Фасад"
  - "Адаптер"
  - "Синглтон"
  - "Компоновщик"
answer: 0
explain: |
  Простой вход в сложную подсистему.
```

```quiz
id: test-composite
type: choice
part: "Структурные паттерны"
prompt: Правило валидации AllOf состоит из других правил и само является правилом. Какой это паттерн?
options:
  - "Компоновщик (Composite)"
  - "Прокси"
  - "Фабрика"
  - "Строитель"
answer: 0
explain: |
  Составной объект и простой объект имеют общий интерфейс, и составной делегирует детям.
```

```quiz
id: test-proxy-ef
type: choice
part: "Структурные паттерны"
prompt: Ленивые навигации EF Core — пример какого паттерна?
options:
  - "Прокси: объект-заместитель загружает данные при первом обращении"
  - "Декоратор"
  - "Фасад"
  - "Строитель"
answer: 0
explain: |
  EF Core создаёт наследника сущности, который перехватывает обращение к `virtual`-свойству.
```

```quiz
id: test-scrutor
type: choice
part: "Паттерны в .NET и антипаттерны"
prompt: Как удобно зарегистрировать декоратор в стандартном DI .NET?
options:
  - "Через библиотеку Scrutor: services.Decorate<IRepo, CachedRepo>()"
  - "AddDecorator — встроенный метод"
  - "Зарегистрировать оба класса как IRepo"
  - "Это невозможно"
answer: 0
explain: |
  Без библиотеки — регистрацией делегатом, который создаёт внутренний объект и оборачивает его.
```

```quiz
id: test-locator-ok
type: choice
part: "Паттерны в .NET и антипаттерны"
prompt: Где обращение к IServiceProvider напрямую допустимо?
options:
  - "В фабриках и в composition root, где создание объектов — их прямая задача"
  - "В любом сервисе"
  - "В доменных сущностях"
  - "Нигде и никогда"
answer: 0
explain: |
  В остальном коде зависимости должны быть видны по конструктору.
```

```quiz
id: test-premature
type: choice
part: "Паттерны в .NET и антипаттерны"
prompt: Для класса с единственной реализацией и без планов на другие создали интерфейс, фабрику и абстрактную фабрику. Как это оценить?
options:
  - "Лишнее усложнение: паттерны без задачи, которую они решают"
  - "Отличная архитектура"
  - "Обязательно по SOLID"
  - "Требование C#"
answer: 0
explain: |
  Интерфейс может быть оправдан ради тестов, но фабрики без вариантов — нет.
```

```quiz
id: test-validate-scopes
type: choice
part: "Паттерны в .NET и антипаттерны"
level: middle
prompt: Приложение в Development падает при старте с ошибкой «Cannot consume scoped service from singleton». Что произошло?
options:
  - "DI с ValidateScopes обнаружил singleton, который зависит от scoped-сервиса"
  - "Сервис зарегистрирован дважды"
  - "Отсутствует строка подключения"
  - "Ошибка в компиляторе"
answer: 0
explain: |
  В Production проверка по умолчанию выключена, и ошибка проявилась бы позже — общим контекстом у всех запросов.
```

```quiz
id: test-scope-factory
type: choice
part: "Паттерны в .NET и антипаттерны"
level: middle
prompt: Фоновому сервису (singleton) нужен scoped-репозиторий. Как правильно его получить?
options:
  - "Через IServiceScopeFactory: создать область на операцию и взять репозиторий из неё"
  - "Принять репозиторий в конструктор"
  - "Сделать репозиторий singleton"
  - "Создать через new"
answer: 0
explain: |
  Область живёт одну операцию, и её `Dispose` освобождает контекст.
```

::::
