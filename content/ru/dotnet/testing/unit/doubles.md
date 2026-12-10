---
id: testing.unit.doubles
title: Заглушки и моки
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 2
requires: [testing.unit.basics]
quickCheck: [stub-vs-mock, why-interface, moq-verify, over-mocking]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-real-email
type: choice
prompt: "OrderService.Place сохраняет заказ в базу и отправляет письмо через SMTP. Что плохого, если юнит-тест вызовет его как есть?"
options:
  - "Тест будет ходить в настоящую базу и слать реальные письма: медленно, нестабильно и с побочными эффектами"
  - "Ничего, так тест точнее"
  - "Тест не скомпилируется"
  - "Письма отправятся только в Release"
answer: 0
explain: |
  Юнит-тест должен быть быстрым и изолированным. Внешние зависимости заменяют подставными объектами.
```

::::

::::part Зачем подменять зависимости

### Зависимость через интерфейс

Чтобы класс можно было протестировать отдельно, его зависимости приходят **снаружи** — через конструктор, — и описаны **интерфейсами**:

```csharp
public interface IEmailSender
{
    Task SendAsync(string to, string text);
}

public class OrderService(IOrderRepository orders, IEmailSender email)
{
    public async Task<int> PlaceAsync(string customerEmail, decimal amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var id = await orders.AddAsync(amount);
        await email.SendAsync(customerEmail, $"Order {id} placed");
        return id;
    }
}
```

В приложении DI-контейнер передаст настоящие реализации. В тесте можно передать **подставные** — тестовые двойники (test doubles). Если бы `OrderService` сам писал `new SmtpEmailSender()`, подменить его было бы нельзя.

### Виды тестовых двойников

| Вид | Что делает | Пример |
|---|---|---|
| **Dummy** | ничего, просто заполняет параметр | `null!` или пустой объект |
| **Stub** (заглушка) | возвращает заранее заданные ответы | репозиторий, который всегда возвращает заказ 42 |
| **Fake** | работающая упрощённая реализация | репозиторий на `Dictionary` вместо базы |
| **Spy** | запоминает вызовы, чтобы потом их проверить | отправитель, который складывает письма в список |
| **Mock** | заранее знает, какие вызовы ожидать, и проверяет их | «`SendAsync` должен быть вызван ровно один раз» |

Главное различие: **stub** управляет тем, что **приходит в** тестируемый код (входные данные), а **mock** проверяет, что тестируемый код **отправил наружу** (вызовы зависимостей). В разговоре «моками» часто называют всё подряд — на собеседовании полезно знать разницу.

### Ручные двойники

Часто проще всего написать двойник руками:

```csharp
public class SpyEmailSender : IEmailSender
{
    public List<(string To, string Text)> Sent { get; } = new();

    public Task SendAsync(string to, string text)
    {
        Sent.Add((to, text));
        return Task.CompletedTask;
    }
}
```

```quiz
id: stub-vs-mock
type: choice
prompt: Чем stub отличается от mock?
options:
  - "Stub отдаёт тестируемому коду заданные данные; mock проверяет, какие вызовы код сделал"
  - "Stub — для синхронного кода, mock — для асинхронного"
  - "Stub создают руками, mock — только через библиотеку"
  - "Ничем, это синонимы"
answer: 0
explain: |
  Stub управляет входом, mock проверяет взаимодействие. Библиотеки вроде Moq умеют и то и другое.
variants:
  - prompt: Репозиторий на Dictionary вместо базы в тестах — это какой вид двойника?
    options:
      - "Fake — работающая упрощённая реализация"
      - "Dummy"
      - "Mock"
      - "Spy"
    explain: |
      Fake ведёт себя как настоящая реализация, но без внешних ресурсов.
```

```quiz
id: why-interface
type: choice
prompt: Класс создаёт зависимость сам — var sender = new SmtpEmailSender(); — внутри метода. Чем это мешает тестам?
options:
  - "Зависимость нельзя подменить: тест всегда будет отправлять настоящие письма"
  - "Ничем"
  - "Такой код не компилируется"
  - "Тест будет работать только с интерфейсами"
answer: 0
explain: |
  Зависимость, переданная через конструктор и описанная интерфейсом, позволяет в тесте подставить двойник.
```

::::

::::part Moq и NSubstitute

### Двойники из библиотеки

Писать класс-двойник на каждый интерфейс утомительно. Библиотеки создают их на лету. Самые популярные — **Moq** и **NSubstitute**.

```csharp
// Moq
var orders = new Mock<IOrderRepository>();
orders.Setup(r => r.AddAsync(It.IsAny<decimal>())).ReturnsAsync(42);
var email = new Mock<IEmailSender>();

var service = new OrderService(orders.Object, email.Object);
var id = await service.PlaceAsync("ann@example.com", 100m);

Assert.Equal(42, id);
email.Verify(e => e.SendAsync("ann@example.com", "Order 42 placed"), Times.Once());
```

- `Setup(...).Returns(...)` / `ReturnsAsync(...)` — заглушить метод (stub).
- `It.IsAny<T>()`, `It.Is<T>(x => x > 0)` — какие аргументы подходят.
- `.Object` — сам подставной объект для передачи в код.
- `Verify(..., Times.Once())` — проверить вызов (mock). Есть `Times.Never()`, `Times.Exactly(n)`.
- `Setup(...).Throws<TimeoutException>()` — заставить зависимость упасть.
- `SetupSequence(...)` — разные ответы на последовательные вызовы.

То же в NSubstitute выглядит короче:

```csharp
var email = Substitute.For<IEmailSender>();
var orders = Substitute.For<IOrderRepository>();
orders.AddAsync(Arg.Any<decimal>()).Returns(42);
// ...
await email.Received(1).SendAsync("ann@example.com", "Order 42 placed");
```

Методы, которые не настроили, возвращают значения по умолчанию: `0`, `null`, пустую задачу.

### Что можно подменить

Moq и NSubstitute создают наследника во время выполнения, поэтому подменяются **интерфейсы** и `virtual`-методы классов. Статические методы, `sealed`-классы и невиртуальные методы так подменить нельзя — их оборачивают своим интерфейсом.

```quiz
id: moq-verify
type: choice
prompt: "Что проверяет email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never())?"
options:
  - "Что SendAsync не был вызван ни разу, с любыми аргументами"
  - "Что SendAsync никогда не бросает исключений"
  - "Что SendAsync настроен"
  - "Что письмо не пустое"
answer: 0
explain: |
  `Verify` с `Times.Never()` — например, для проверки, что при ошибке валидации письмо не отправляется.
variants:
  - prompt: "Что вернёт метод Mock<IOrderRepository>, который не настраивали через Setup и который возвращает Task<int>?"
    options:
      - "Завершённую задачу со значением 0"
      - "null"
      - "Исключение"
      - "Случайное число"
    explain: |
      По умолчанию Moq возвращает значения по умолчанию, для задач — завершённую задачу с `default`.
```

```quiz
id: mock-static
type: choice
prompt: Код вызывает статический метод File.ReadAllText. Можно ли подменить его через Moq?
options:
  - "Нет: Moq подменяет интерфейсы и виртуальные методы; статику оборачивают своим интерфейсом"
  - "Да, через Mock<File>"
  - "Да, через Setup на статический метод"
  - "Только в Release"
answer: 0
explain: |
  Например, `IFileSystem` с методом `ReadAllText`, а в приложении — реализация, вызывающая `File.ReadAllText`.
```

::::

::::part Хорошие и плохие моки

### Не мокайте всё подряд

Тест, где каждый вызов зависимостей проверен через `Verify`, повторяет реализацию строка в строку. Любой рефакторинг — поменяли порядок вызовов, объединили два запроса в один — ломает тест, хотя поведение не изменилось.

Правила:

- **Проверяйте результат и состояние**, где это возможно: что вернул метод, что появилось в fake-репозитории.
- **`Verify` — для побочных эффектов наружу**, которые не видны иначе: отправлено письмо, опубликовано событие, вызван внешний API.
- **Не мокайте то, чем не владеете.** Подменять `DbContext` или `HttpClient` по-честному сложно, и такой мок легко «врёт»: тест проходит, а на реальной системе код падает. Для них лучше своя обёртка или интеграционный тест.
- **Не мокайте значения**: DTO, записи и простые классы создают как есть.

### Время, случайность, окружение

Скрытые зависимости тоже подменяют:

- время — `TimeProvider` (в тестах `FakeTimeProvider` из `Microsoft.Extensions.TimeProvider.Testing`, который можно двигать вперёд);
- случайность — передать `Random` с фиксированным seed или свой интерфейс;
- `HttpClient` — подставить свой `HttpMessageHandler`, который возвращает заданный ответ.

:::level middle

### Classical и London school

Два подхода к юнит-тестам:

- **Классический** (Detroit): «юнит» — это поведение, а не класс. Настоящие объекты используются, где возможно; подменяются только внешние и медленные зависимости. Тесты устойчивее к рефакторингу.
- **Лондонский** (mockist): «юнит» — один класс, все его зависимости — моки. Точно локализует ошибку, но тесты сильнее завязаны на реализацию.

На практике в .NET чаще ближе к классическому подходу, а моки берут для границ системы.

### AutoFixture

Чтобы не заполнять вручную объекты с десятком полей, используют генераторы тестовых данных: AutoFixture или Bogus. Важно, чтобы данные, влияющие на проверяемое поведение, задавались в тесте явно.

```quiz
id: london-classical
type: choice
prompt: Чем классический подход к юнит-тестам отличается от лондонского?
options:
  - "Классический использует настоящие объекты и подменяет только внешние зависимости; лондонский мокает все зависимости класса"
  - "Классический не использует Assert"
  - "Лондонский запрещает моки"
  - "Это названия тестовых фреймворков"
answer: 0
explain: |
  Классические тесты устойчивее к рефакторингу, лондонские точнее указывают место ошибки.
```

:::

```quiz
id: over-mocking
type: choice
prompt: После рефакторинга, который не изменил поведение, упали двадцать тестов с ошибкой «Expected invocation on the mock once, but was 0 times». В чём вероятная проблема тестов?
options:
  - "Они проверяют детали реализации через Verify, а не результат"
  - "В Moq ошибка"
  - "Рефакторинг всегда ломает тесты"
  - "Нужно добавить Times.AtLeastOnce"
answer: 0
explain: |
  Тест должен падать, когда меняется поведение, а не устройство кода. `Verify` оставляют для значимых побочных эффектов.
variants:
  - prompt: В каком случае Verify действительно уместен?
    options:
      - "Проверить, что при оформлении заказа отправлено письмо покупателю"
      - "Проверить, что метод сначала вызвал GetById, а потом Update"
      - "Проверить, что геттер свойства DTO вызывался"
      - "Всегда, для каждой зависимости"
    explain: |
      Письмо — побочный эффект наружу, который иначе не увидеть. Порядок внутренних вызовов — деталь реализации.
```

```quiz
id: mock-dbcontext
type: choice
prompt: Почему подмена DbContext через Moq — плохая идея?
options:
  - "Мок не переводит LINQ в SQL и не ведёт себя как база: тест может пройти, а реальный запрос упасть"
  - "DbContext нельзя создать в тестах"
  - "Moq не работает с EF Core из-за лицензии"
  - "Это медленнее настоящей базы"
answer: 0
explain: |
  Для кода работы с данными лучше интеграционный тест с настоящим PostgreSQL или своя обёртка-репозиторий, которую уже можно подменять.
```

::::

::::practice

```quiz
id: service-task
type: code
lang: csharp
prompt: |
  Допишите `OrderService.Place`. Зависимости приходят через конструктор. `Place(email, amount)`: если `amount <= 0` — бросить `ArgumentOutOfRangeException` и **ничего не сохранять и не отправлять**; иначе сохранить заказ через `IOrderRepository.Add(amount)` (он возвращает id), отправить письмо `"Order <id> placed"` на `email` через `IEmailSender.Send` и вернуть id. Если отправка письма бросила `TimeoutException`, заказ остаётся сохранённым, а метод всё равно возвращает id. В тестах используются готовые `InMemoryOrders` (fake) и `SpySender` (spy).
starter: |
  public interface IOrderRepository
  {
      int Add(decimal amount);
  }

  public interface IEmailSender
  {
      void Send(string to, string text);
  }

  public class InMemoryOrders : IOrderRepository
  {
      public Dictionary<int, decimal> Saved { get; } = new();
      public int Add(decimal amount)
      {
          var id = Saved.Count + 1;
          Saved[id] = amount;
          return id;
      }
  }

  public class SpySender : IEmailSender
  {
      public List<string> Sent { get; } = new();
      public bool Fail { get; set; }
      public void Send(string to, string text)
      {
          if (Fail) throw new TimeoutException();
          Sent.Add($"{to}: {text}");
      }
  }

  public class OrderService
  {
      public OrderService(IOrderRepository orders, IEmailSender email)
      {
      }

      public int Place(string email, decimal amount)
      {
      }
  }
tests: |
  var orders = new InMemoryOrders();
  var sender = new SpySender();
  var service = new OrderService(orders, sender);

  Assert.Equal(1, service.Place("ann@example.com", 100m));
  Assert.Equal(100m, orders.Saved[1]);
  Assert.Equal(new List<string> { "ann@example.com: Order 1 placed" }, sender.Sent);

  Assert.Throws<ArgumentOutOfRangeException>(() => service.Place("bob@example.com", 0m));
  Assert.Equal(1, orders.Saved.Count);
  Assert.Equal(1, sender.Sent.Count);

  sender.Fail = true;
  Assert.Equal(2, service.Place("cid@example.com", 50m));
  Assert.Equal(50m, orders.Saved[2]);
  Assert.Equal(1, sender.Sent.Count);
solution: |
  public interface IOrderRepository
  {
      int Add(decimal amount);
  }

  public interface IEmailSender
  {
      void Send(string to, string text);
  }

  public class InMemoryOrders : IOrderRepository
  {
      public Dictionary<int, decimal> Saved { get; } = new();
      public int Add(decimal amount)
      {
          var id = Saved.Count + 1;
          Saved[id] = amount;
          return id;
      }
  }

  public class SpySender : IEmailSender
  {
      public List<string> Sent { get; } = new();
      public bool Fail { get; set; }
      public void Send(string to, string text)
      {
          if (Fail) throw new TimeoutException();
          Sent.Add($"{to}: {text}");
      }
  }

  public class OrderService
  {
      private readonly IOrderRepository _orders;
      private readonly IEmailSender _email;

      public OrderService(IOrderRepository orders, IEmailSender email)
      {
          _orders = orders;
          _email = email;
      }

      public int Place(string email, decimal amount)
      {
          if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
          var id = _orders.Add(amount);
          try
          {
              _email.Send(email, $"Order {id} placed");
          }
          catch (TimeoutException)
          {
              // письмо можно отправить позже; заказ уже сохранён
          }
          return id;
      }
  }
explain: |
  Fake-репозиторий позволяет проверить состояние (что сохранено), spy — побочный эффект (что отправлено), а флаг `Fail` превращает его в заглушку, которая падает. Всё это возможно только потому, что зависимости приходят через конструктор как интерфейсы.
variants:
  - prompt: |
      Допишите `CallLog` — основу самописного мока. `Record(method, args)` запоминает вызов: имя метода и аргументы. `Count(method)` — сколько раз вызывался метод. `Count(method, args)` — сколько раз с **этими** аргументами (сравнение по порядку через `object.Equals`). `Verify(method, times)` бросает `InvalidOperationException` с сообщением `"Expected <method> to be called <times> time(s), but was <actual>"`, если число вызовов другое. `VerifyNoOtherCalls(params string[] verified)` бросает `InvalidOperationException("Unexpected call: <method>")` для первого записанного вызова метода, которого нет в списке.
    starter: |
      public class CallLog
      {
          public void Record(string method, params object?[] args)
          {
          }

          public int Count(string method)
          {
          }

          public int Count(string method, params object?[] args)
          {
          }

          public void Verify(string method, int times)
          {
          }

          public void VerifyNoOtherCalls(params string[] verified)
          {
          }
      }
    tests: |
      var log = new CallLog();
      log.Record("Send", "ann@example.com", "Order 1 placed");
      log.Record("Send", "bob@example.com", "Order 2 placed");
      log.Record("Add", 100m);

      Assert.Equal(2, log.Count("Send"));
      Assert.Equal(1, log.Count("Send", "ann@example.com", "Order 1 placed"));
      Assert.Equal(0, log.Count("Send", "ann@example.com", "Order 2 placed"));
      Assert.Equal(1, log.Count("Add", 100m));
      Assert.Equal(0, log.Count("Remove"));

      log.Verify("Send", 2);
      var e = Assert.Throws<InvalidOperationException>(() => log.Verify("Add", 2));
      Assert.Equal("Expected Add to be called 2 time(s), but was 1", e.Message);
      log.Verify("Remove", 0);

      log.VerifyNoOtherCalls("Send", "Add");
      var e2 = Assert.Throws<InvalidOperationException>(() => log.VerifyNoOtherCalls("Send"));
      Assert.Equal("Unexpected call: Add", e2.Message);
    solution: |
      public class CallLog
      {
          private readonly List<(string Method, object?[] Args)> _calls = new();

          public void Record(string method, params object?[] args) => _calls.Add((method, args));

          public int Count(string method) => _calls.Count(c => c.Method == method);

          public int Count(string method, params object?[] args) =>
              _calls.Count(c => c.Method == method
                  && c.Args.Length == args.Length
                  && c.Args.Zip(args).All(p => Equals(p.First, p.Second)));

          public void Verify(string method, int times)
          {
              var actual = Count(method);
              if (actual != times)
                  throw new InvalidOperationException($"Expected {method} to be called {times} time(s), but was {actual}");
          }

          public void VerifyNoOtherCalls(params string[] verified)
          {
              foreach (var call in _calls)
                  if (!verified.Contains(call.Method))
                      throw new InvalidOperationException($"Unexpected call: {call.Method}");
          }
      }
    explain: |
      Внутри Moq и NSubstitute устроены похоже: подставной объект записывает каждый вызов с аргументами, а `Verify`/`Received` ищут подходящие записи. `VerifyNoOtherCalls` делает тест строже — и тем сильнее привязывает его к реализации.
```

```quiz
id: retry-task
type: code
lang: csharp
prompt: |
  Допишите `Retry.Execute` — повтор операции при временных сбоях. Вызывать `action` до `attempts` раз: если она бросила `TimeoutException`, попробовать снова; после последней неудачной попытки — пробросить её исключение. Любое другое исключение пробрасывается сразу, без повторов. Перед каждым повтором (не перед первой попыткой) вызывать `onRetry(номер следующей попытки)`. В тестах вместо настоящей операции — заглушки с заданной последовательностью ответов.
starter: |
  public static class Retry
  {
      public static T Execute<T>(Func<T> action, int attempts, Action<int> onRetry)
      {
      }
  }
tests: |
  int calls = 0;
  var retries = new List<int>();
  int FailTwice()
  {
      calls++;
      if (calls <= 2) throw new TimeoutException();
      return 42;
  }
  Assert.Equal(42, Retry.Execute(FailTwice, 3, retries.Add));
  Assert.Equal(3, calls);
  Assert.Equal(new List<int> { 2, 3 }, retries);

  calls = 0;
  retries.Clear();
  int AlwaysTimeout() { calls++; throw new TimeoutException("down"); }
  var e = Assert.Throws<TimeoutException>(() => Retry.Execute(AlwaysTimeout, 3, retries.Add));
  Assert.Equal("down", e.Message);
  Assert.Equal(3, calls);
  Assert.Equal(new List<int> { 2, 3 }, retries);

  calls = 0;
  retries.Clear();
  int BadInput() { calls++; throw new ArgumentException("bad"); }
  Assert.Throws<ArgumentException>(() => Retry.Execute(BadInput, 5, retries.Add));
  Assert.Equal(1, calls);
  Assert.Equal(0, retries.Count);

  Assert.Equal("ok", Retry.Execute(() => "ok", 1, retries.Add));
solution: |
  public static class Retry
  {
      public static T Execute<T>(Func<T> action, int attempts, Action<int> onRetry)
      {
          for (int attempt = 1; ; attempt++)
          {
              try
              {
                  return action();
              }
              catch (TimeoutException) when (attempt < attempts)
              {
                  onRetry(attempt + 1);
              }
          }
      }
  }
explain: |
  Фильтр `when (attempt < attempts)` пропускает исключение последней попытки наружу без `throw;`, а другие типы исключений вообще не ловятся. Заглушка со счётчиком — то же, что `SetupSequence` в Moq: первые вызовы падают, следующий успешен. Без подмены такую логику пришлось бы проверять, роняя настоящий сервер.
variants:
  - prompt: |
      Допишите `StubSequence<T>` — аналог `SetupSequence` из Moq. `Returns(value)` добавляет в очередь ответ, `Throws(exception)` — исключение; оба возвращают `this` для цепочки. `Next()` выдаёт ответы по порядку: значение возвращает, исключение бросает. Когда очередь кончилась, `Next()` повторяет **последний** ответ. Если ответов не задано, `Next()` возвращает `default`. `Calls` — сколько раз вызывался `Next()`.
    starter: |
      public class StubSequence<T>
      {
          public int Calls { get; private set; }

          public StubSequence<T> Returns(T value)
          {
          }

          public StubSequence<T> Throws(Exception exception)
          {
          }

          public T? Next()
          {
          }
      }
    tests: |
      var stub = new StubSequence<int>()
          .Throws(new TimeoutException())
          .Returns(1)
          .Returns(2);
      Assert.Throws<TimeoutException>(() => stub.Next());
      Assert.Equal(1, stub.Next());
      Assert.Equal(2, stub.Next());
      Assert.Equal(2, stub.Next());
      Assert.Equal(4, stub.Calls);

      var failing = new StubSequence<string>().Returns("a").Throws(new InvalidOperationException("x"));
      Assert.Equal("a", failing.Next());
      Assert.Throws<InvalidOperationException>(() => failing.Next());
      Assert.Throws<InvalidOperationException>(() => failing.Next());

      var empty = new StubSequence<string>();
      Assert.Null(empty.Next());
      Assert.Equal(1, empty.Calls);
    solution: |
      public class StubSequence<T>
      {
          private readonly List<(T? Value, Exception? Error)> _answers = new();
          private int _position;

          public int Calls { get; private set; }

          public StubSequence<T> Returns(T value)
          {
              _answers.Add((value, null));
              return this;
          }

          public StubSequence<T> Throws(Exception exception)
          {
              _answers.Add((default, exception));
              return this;
          }

          public T? Next()
          {
              Calls++;
              if (_answers.Count == 0) return default;
              var (value, error) = _answers[Math.Min(_position, _answers.Count - 1)];
              _position++;
              if (error is not null) throw error;
              return value;
          }
      }
    explain: |
      Последовательность ответов нужна для сценариев «упало, потом получилось»: ретраи, переподключения, кэш. Повтор последнего ответа избавляет от необходимости описывать каждый вызов.
```

::::

::::traps

- **Зависимость, созданная через `new` внутри метода, не подменяется** — нужна передача через конструктор и интерфейс.
- **Stub управляет входом, mock проверяет вызовы**; «моком» часто называют всё.
- **Moq/NSubstitute подменяют интерфейсы и `virtual`**; статику и `sealed` — нет.
- **Ненастроенный метод мока возвращает `default`**, а не бросает исключение.
- **Избыток `Verify` привязывает тест к реализации.**
- **Не мокайте `DbContext` и `HttpClient` напрямую** — обёртка или интеграционный тест.
- **Время и случайность — тоже зависимости.**

::::

::::summary

```quiz
id: doubles-recall
type: recall
prompt: Как подменять зависимости в юнит-тестах и как не переусердствовать?
answer: |
  **Основа:** зависимости через конструктор и интерфейсы — тогда в тесте можно передать двойник.
  **Виды:** dummy (заполнитель), stub (заданные ответы — вход), fake (рабочая упрощённая реализация), spy (запоминает вызовы), mock (ожидаемые вызовы — проверка выхода).
  **Moq:** `new Mock<I>()`, `Setup(...).Returns/ReturnsAsync/Throws`, `SetupSequence`, `It.IsAny/It.Is`, `.Object`, `Verify(..., Times.Once/Never/Exactly)`. NSubstitute: `Substitute.For<I>()`, `.Returns`, `Received(n)`. Ненастроенное — `default`. Подменяются интерфейсы и `virtual`.
  **Правила:** проверять результат и состояние; `Verify` — для побочных эффектов наружу; не мокать то, чем не владеете (`DbContext`, `HttpClient`) и значения; время — `TimeProvider`/`FakeTimeProvider`, `HttpClient` — свой `HttpMessageHandler`.
  **Middle:** классическая школа (настоящие объекты, подмена границ) против лондонской (мок всех зависимостей); AutoFixture/Bogus для данных.
```

::::

::::test

```quiz
id: test-spy
type: choice
part: "Зачем подменять зависимости"
prompt: Двойник IEmailSender складывает все отправленные письма в список, который тест потом проверяет. Как называется такой двойник?
options:
  - "Spy"
  - "Dummy"
  - "Stub"
  - "Fake"
answer: 0
explain: |
  Spy запоминает вызовы, чтобы тест мог их проверить после действия.
```

```quiz
id: test-stub-purpose
type: choice
part: "Зачем подменять зависимости"
prompt: Для чего в тесте используют stub репозитория, который всегда возвращает заказ со статусом «отменён»?
options:
  - "Чтобы поставить тестируемый код в нужную ситуацию — проверить его поведение для отменённого заказа"
  - "Чтобы проверить, что репозиторий вызывался"
  - "Чтобы ускорить базу данных"
  - "Чтобы проверить SQL-запрос"
answer: 0
explain: |
  Stub управляет входными данными тестируемого кода.
```

```quiz
id: test-ctor-injection
type: choice
part: "Зачем подменять зависимости"
prompt: Какой способ получения зависимости делает класс проще всего тестируемым?
options:
  - "Интерфейс в параметрах конструктора"
  - "Статическое поле с реализацией"
  - "new конкретного класса внутри метода"
  - "Service Locator, вызываемый в методе"
answer: 0
explain: |
  Явные зависимости в конструкторе видно сразу, и тест передаёт в них двойники.
```

```quiz
id: test-dummy
type: choice
part: "Зачем подменять зависимости"
prompt: Конструктор требует ILogger, но в проверяемом сценарии он не используется. Что передать в тесте?
options:
  - "Dummy — например, NullLogger<T>.Instance"
  - "Настоящий логгер в файл"
  - "Mock с Verify на каждый вызов"
  - "Ничего, конструктор вызывать не нужно"
answer: 0
explain: |
  Dummy только заполняет параметр. Для логгеров в .NET готов `NullLogger`.
```

```quiz
id: test-moq-setup
type: choice
part: "Moq и NSubstitute"
prompt: "Как в Moq заставить IPaymentGateway.Charge бросить TimeoutException при любом аргументе?"
options:
  - "gateway.Setup(g => g.Charge(It.IsAny<decimal>())).Throws<TimeoutException>()"
  - "gateway.Verify(g => g.Charge(It.IsAny<decimal>()), Times.Never())"
  - "gateway.Object.Charge(0) = throw new TimeoutException()"
  - "Это возможно только в NSubstitute"
answer: 0
explain: |
  `Setup` описывает поведение двойника, `Verify` — проверяет вызовы после действия.
```

```quiz
id: test-moq-object
type: choice
part: "Moq и NSubstitute"
prompt: Что передают в конструктор тестируемого класса при использовании Moq?
options:
  - "mock.Object — сам подставной объект, реализующий интерфейс"
  - "mock — объект Mock<T>"
  - "typeof(T)"
  - "new T()"
answer: 0
explain: |
  `Mock<T>` — это «пульт управления» двойником, а `.Object` — сам двойник.
```

```quiz
id: test-nsub-received
type: choice
part: "Moq и NSubstitute"
prompt: Что делает email.Received(1).SendAsync("ann@example.com", Arg.Any<string>()) в NSubstitute?
options:
  - "Проверяет, что SendAsync был вызван ровно один раз с этим адресом и любым текстом"
  - "Настраивает ответ метода"
  - "Вызывает SendAsync один раз"
  - "Отправляет письмо"
answer: 0
explain: |
  Это аналог `Verify(..., Times.Once())` в Moq.
```

```quiz
id: test-sealed
type: choice
part: "Moq и NSubstitute"
prompt: Почему Moq не может подменить невиртуальный метод обычного класса?
options:
  - "Moq создаёт наследника во время выполнения, а переопределить можно только virtual-методы"
  - "Это ограничение лицензии"
  - "Moq работает только со структурами"
  - "Может, если вызвать Setup дважды"
answer: 0
explain: |
  Поэтому зависимости описывают интерфейсами.
```

```quiz
id: test-state-vs-interaction
type: choice
part: "Хорошие и плохие моки"
prompt: Метод добавляет товар в корзину. Что лучше проверить в тесте?
options:
  - "Что в корзине появился товар с нужным количеством"
  - "Что внутри вызвался приватный метод Recalculate"
  - "Что метод List.Add вызывался один раз"
  - "Порядок внутренних вызовов"
answer: 0
explain: |
  Результат и состояние переживают рефакторинг, детали реализации — нет.
```

```quiz
id: test-httpclient
type: choice
part: "Хорошие и плохие моки"
prompt: Как в юнит-тесте подменить ответ внешнего HTTP-API для кода, использующего HttpClient?
options:
  - "Создать HttpClient со своим HttpMessageHandler, который возвращает заданный HttpResponseMessage"
  - "Mock<HttpClient> и Setup на GetAsync"
  - "Выключить сеть на время теста"
  - "Это невозможно"
answer: 0
explain: |
  `GetAsync` и подобные методы `HttpClient` не виртуальные, а весь трафик идёт через обработчик — его и подменяют.
```

```quiz
id: test-fake-time
type: choice
part: "Хорошие и плохие моки"
prompt: Как протестировать, что кэш истекает через 10 минут, не дожидаясь 10 минут?
options:
  - "Передать в кэш TimeProvider и в тесте сдвинуть FakeTimeProvider вперёд на 10 минут"
  - "Thread.Sleep на 10 минут"
  - "Поменять системное время на машине"
  - "Это не тестируется"
answer: 0
explain: |
  Управляемое время делает такие тесты мгновенными и детерминированными.
```

```quiz
id: test-london
type: choice
part: "Хорошие и плохие моки"
level: middle
prompt: В каком подходе к юнит-тестам все зависимости тестируемого класса заменяются моками?
options:
  - "В лондонской (mockist) школе"
  - "В классической (Detroit) школе"
  - "В TDD"
  - "В интеграционном тестировании"
answer: 0
explain: |
  Классическая школа подменяет только внешние и медленные зависимости.
```

```quiz
id: test-autofixture
type: choice
part: "Хорошие и плохие моки"
level: middle
prompt: Тест использует AutoFixture и проверяет скидку для VIP-клиента. Что нужно задать явно?
options:
  - "Признак VIP и сумму — то, что влияет на проверяемое поведение"
  - "Ничего, AutoFixture всё заполнит"
  - "Все поля объекта"
  - "Только Id"
answer: 0
explain: |
  Случайно сгенерированные значения, влияющие на результат, делают тест непредсказуемым.
```

::::
