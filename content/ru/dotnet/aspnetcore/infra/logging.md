---
id: aspnet.infra.logging
title: Логирование
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 2
requires: [aspnet.infra.config]
quickCheck: [log-levels, category-filter, template-vs-interpolation, log-exception]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-console
type: choice
prompt: Ночью у части пользователей не оформлялись заказы. Утром разработчик хочет понять, что случилось. Что ему поможет?
options:
  - "Записи журнала (логи) сервера: какие запросы шли, какие ошибки возникали, с какими данными"
  - "Отладчик, подключённый к production сейчас"
  - "Console.WriteLine, если добавить его сегодня"
  - "Ничего, такие ошибки не расследуются"
answer: 0
explain: |
  Прошлое можно восстановить только по тому, что было записано в момент события. Поэтому логи пишут заранее, а не после инцидента.
```

::::

::::part ILogger и уровни

### Зачем нужен ILogger

`Console.WriteLine` пишет только в консоль, без уровня важности, без времени и без возможности отключить лишнее. В ASP.NET Core логи пишут через абстракцию `ILogger`, а куда они уходят (консоль, файл, система сбора логов), решают **поставщики** (providers) в конфигурации.

```csharp
public class OrderService(ILogger<OrderService> logger)
{
    public void Create(Order order)
    {
        logger.LogInformation("Order {OrderId} created", order.Id);
    }
}
```

`ILogger<T>` уже зарегистрирован в контейнере. Параметр типа задаёт **категорию** — полное имя класса, например `Shop.Orders.OrderService`. По категории логи фильтруют и ищут.

### Уровни

| Уровень | Когда |
|---|---|
| `Trace` (0) | самые подробные детали: значения переменных, шаги алгоритма |
| `Debug` (1) | отладочная информация для разработчика |
| `Information` (2) | обычные события: запрос обработан, заказ создан |
| `Warning` (3) | необычное, но не ошибка: повтор после сбоя, медленный запрос |
| `Error` (4) | операция не удалась: исключение при обработке запроса |
| `Critical` (5) | приложение не может работать: нет базы, кончилось место |
| `None` (6) | не уровень сообщения, а настройка «не писать ничего» |

Для каждого уровня есть метод: `LogDebug`, `LogWarning`, `LogError`… Запись проходит, если её уровень **не ниже** минимального, настроенного для категории.

### Фильтры в конфигурации

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Shop.Payments": "Debug"
    }
  }
}
```

Для категории выбирается правило с **самым длинным совпадающим началом** имени. `Shop.Payments.CardGateway` попадёт под `Shop.Payments` → пишется всё от `Debug`. `Microsoft.AspNetCore.Routing.EndpointMiddleware` — под `Microsoft.AspNetCore` → только от `Warning`. Всё остальное — под `Default`.

Раз это конфигурация, уровень на сервере можно поднять переменной окружения `Logging__LogLevel__Default=Warning` без пересборки. Изменения в `appsettings.json` подхватываются на ходу.

```quiz
id: log-levels
type: choice
prompt: "Для категории настроен минимальный уровень Warning. Какие вызовы попадут в журнал?"
options:
  - "LogWarning, LogError и LogCritical"
  - "Только LogWarning"
  - "LogInformation и выше"
  - "Все, уровень влияет только на цвет"
answer: 0
explain: |
  Минимальный уровень пропускает записи этого уровня и всех более важных.
variants:
  - prompt: "Для категории настроен минимальный уровень Information. Попадёт ли в журнал LogDebug?"
    options:
      - "Нет: Debug менее важен, чем Information"
      - "Да, Debug всегда пишется"
      - "Да, но только в Development"
      - "Только если передано исключение"
    explain: |
      Порядок уровней: Trace < Debug < Information < Warning < Error < Critical. Debug ниже порога.
```

```quiz
id: category-filter
type: choice
prompt: "В Logging:LogLevel заданы Default = Information, Microsoft = Warning, Microsoft.EntityFrameworkCore.Database.Command = Information. Какой минимальный уровень будет у категории Microsoft.EntityFrameworkCore.Database.Command?"
options:
  - "Information — выбирается правило с самым длинным совпадающим началом"
  - "Warning — правило Microsoft важнее"
  - "Information — потому что это Default"
  - "Ошибка конфигурации: правила пересекаются"
answer: 0
explain: |
  Подходят `Microsoft` и `Microsoft.EntityFrameworkCore.Database.Command`; побеждает более длинное. Так включают SQL-запросы EF Core, не включая весь шум фреймворка.
variants:
  - prompt: "В Logging:LogLevel заданы Default = Information, Microsoft = Warning. Какой минимальный уровень будет у категории Microsoft.AspNetCore.Hosting.Diagnostics?"
    options:
      - "Warning — подходит правило Microsoft"
      - "Information — по Default"
      - "Trace — категория не указана явно"
      - "None"
    explain: |
      Имя категории начинается с `Microsoft`, а более длинного подходящего правила нет.
```

::::

::::part Структурное логирование

### Шаблон, а не интерполяция

```csharp
logger.LogInformation("Order {OrderId} paid by {UserId}", order.Id, user.Id);  // так
logger.LogInformation($"Order {order.Id} paid by {user.Id}");                  // не так
```

Первый вызов — **шаблон сообщения** (message template). Плейсхолдеры `{OrderId}` и `{UserId}` заполняются аргументами **по порядку**, а не по имени. Поставщик получает не только готовый текст, но и **свойства**: `OrderId = 42`, `UserId = 7`. В системе сбора логов (Seq, Elasticsearch, Loki) по ним можно искать: «все записи с `OrderId = 42`».

Интерполяция склеивает строку заранее: свойств нет, остаётся только текст. К тому же строка собирается, даже если уровень отключён и запись будет выброшена.

### Исключения

Исключение передают **первым аргументом**, отдельно от шаблона:

```csharp
catch (Exception ex)
{
    logger.LogError(ex, "Payment for order {OrderId} failed", order.Id);
    throw;
}
```

Поставщик запишет тип, сообщение, стек и вложенные исключения. `ex.Message` в шаблоне теряет стек — по нему причину не найти.

### Области (scopes)

Иногда свойство нужно во всех записях участка кода — например, номер заказа на всё время его обработки:

```csharp
using (logger.BeginScope("Processing order {OrderId}", order.Id))
{
    logger.LogInformation("Reserving stock");  // запись получит OrderId
    logger.LogInformation("Charging card");    // и эта тоже
}
```

ASP.NET Core сам открывает область на каждый запрос с `RequestId` и `TraceId` — по ним собирают все записи одного запроса.

### Поставщики и Serilog

Встроенные поставщики: `Console`, `Debug`, `EventSource`, `EventLog` (Windows). На практике часто подключают **Serilog** или **NLog**: они пишут в файлы, Seq, Elasticsearch и умеют форматировать записи как JSON. Код при этом продолжает работать через `ILogger`.

```quiz
id: template-vs-interpolation
type: choice
prompt: Чем logger.LogInformation("User {UserId} logged in", id) лучше, чем logger.LogInformation($"User {id} logged in")?
options:
  - "Значение UserId сохраняется отдельным свойством — по нему можно искать, и строка не собирается, если уровень отключён"
  - "Ничем, результат одинаковый"
  - "Интерполяция не компилируется в методах логирования"
  - "Шаблон быстрее выводится в консоль"
answer: 0
explain: |
  Шаблон даёт структурированную запись со свойствами. Интерполированная строка — просто текст, собранный заранее.
variants:
  - prompt: "Вызов logger.LogInformation(\"Order {Id} for {Customer}\", customer, orderId). Какое значение получит свойство Id?"
    options:
      - "customer — плейсхолдеры заполняются по порядку, а не по имени"
      - "orderId — по совпадению имени"
      - "null"
      - "Будет исключение из-за несовпадения имён"
    explain: |
      Имена в шаблоне — это имена свойств, а значения берутся по позиции. Перепутанный порядок аргументов — частая ошибка.
```

```quiz
id: log-exception
type: choice
prompt: Как правильно записать в журнал пойманное исключение?
options:
  - "logger.LogError(ex, \"Import of file {File} failed\", file)"
  - "logger.LogError(\"Import failed: \" + ex.Message)"
  - "logger.LogError($\"Import failed: {ex}\")"
  - "Console.WriteLine(ex)"
answer: 0
explain: |
  Перегрузка с исключением первым аргументом сохраняет тип, стек и вложенные исключения отдельно от сообщения, а шаблон даёт свойства.
```

::::

::::part Логи в production

### Что нельзя писать в журнал

Логи читают многие: разработчики, поддержка, системы сбора. Они хранятся долго и копируются. Поэтому в них **не пишут**:

- пароли, токены, ключи API, cookie сессии;
- полные номера карт и данные документов;
- лишние персональные данные (телефоны, адреса), если без них можно обойтись.

Опасный случай — запись целого объекта запроса: вместе с полями заказа туда уедет пароль или токен. Пишите идентификаторы, а не объекты.

### Сколько писать

Мало логов — нечем расследовать. Слишком много — дорого хранить и невозможно найти нужное. Ориентир:

- `Information` — ключевые бизнес-события и границы операций;
- `Warning` — то, на что стоит посмотреть, но работа продолжилась;
- `Error` — каждая неудача, с исключением;
- `Debug`/`Trace` — включаются временно для нужной категории.

### Связь записей

Один запрос порождает десятки записей в разных классах, а в микросервисах — в разных сервисах. Их связывает `TraceId`: ASP.NET Core добавляет его в область каждого запроса и передаёт дальше в исходящих HTTP-запросах. Тот же `traceId` удобно отдавать клиенту в ответе об ошибке.

:::level middle

### LoggerMessage и производительность

Каждый вызов `LogInformation(template, args)` разбирает шаблон (с кэшем) и упаковывает значимые аргументы в `object[]`. В горячем коде это заметно. Генератор исходного кода создаёт быстрый метод заранее:

```csharp
public static partial class Log
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information,
        Message = "Order {OrderId} created")]
    public static partial void OrderCreated(ILogger logger, int orderId);
}

Log.OrderCreated(logger, order.Id);
```

Метод проверяет `IsEnabled` до любой работы, не упаковывает аргументы и не разбирает шаблон во время выполнения. Для дорогих вычислений ради лога есть и ручная проверка `if (logger.IsEnabled(LogLevel.Debug)) { … }`.

### Логи, метрики, трассировка

Логи отвечают на вопрос «что случилось». Для «сколько и как быстро» нужны **метрики** (число запросов, время ответа), для «где тормозит запрос, прошедший через пять сервисов» — **распределённая трассировка**. Стандарт сбора всех трёх — OpenTelemetry.

```quiz
id: logger-message
type: choice
prompt: Что даёт атрибут [LoggerMessage] на partial-методе?
options:
  - "Генерирует метод логирования без разбора шаблона и упаковки аргументов во время выполнения, с проверкой IsEnabled"
  - "Отправляет запись по почте"
  - "Шифрует запись"
  - "Делает запись асинхронной"
answer: 0
explain: |
  Код метода создаётся при компиляции. Это заметно ускоряет логирование в часто вызываемом коде.
```

:::

```quiz
id: log-secrets
type: choice
prompt: "При ошибке входа разработчик пишет logger.LogWarning(\"Login failed: {@Request}\", request), где request — объект с полями Email и Password. Что здесь не так?"
options:
  - "В журнал уйдёт пароль: писать нужно только безопасные поля, например Email"
  - "Ничего, Warning — подходящий уровень"
  - "Объекты нельзя передавать в шаблон"
  - "Нужно было использовать LogCritical"
answer: 0
explain: |
  Логи читают многие и хранят долго. Секреты и пароли туда не пишут — даже неправильные: часто это почти верный пароль пользователя.
```

```quiz
id: trace-id-logs
type: choice
prompt: Как найти все записи журнала, относящиеся к одному HTTP-запросу?
options:
  - "По TraceId (или RequestId) — ASP.NET Core добавляет их в область каждого запроса"
  - "По времени записи с точностью до секунды"
  - "По имени категории"
  - "Никак, записи не связаны"
answer: 0
explain: |
  Все записи, сделанные во время обработки запроса, получают его идентификаторы из области.
```

::::

::::practice

```quiz
id: filter-task
type: code
lang: csharp
prompt: |
  Допишите `LogFilter.IsEnabled` — так ASP.NET Core решает, писать ли запись. `rules` — правила из `Logging:LogLevel`: ключ — начало имени категории или `"Default"`. Выбирается правило с самым длинным ключом, с которого начинается категория (без учёта регистра); если такого нет — `"Default"`; если нет и его — минимальный уровень `Information`. Запись проходит, если её уровень не ниже минимального. Уровень `None` в правиле отключает категорию целиком; запись с уровнем `None` не пишется никогда.
starter: |
  public enum LogLevel { Trace, Debug, Information, Warning, Error, Critical, None }

  public static class LogFilter
  {
      public static bool IsEnabled(Dictionary<string, LogLevel> rules, string category, LogLevel level)
      {
      }
  }
tests: |
  var rules = new Dictionary<string, LogLevel>
  {
      ["Default"] = LogLevel.Information,
      ["Microsoft"] = LogLevel.Warning,
      ["Microsoft.EntityFrameworkCore.Database.Command"] = LogLevel.Information,
      ["Shop.Payments"] = LogLevel.Debug,
      ["Noisy"] = LogLevel.None,
  };
  Assert.True(LogFilter.IsEnabled(rules, "Shop.Orders.OrderService", LogLevel.Information));
  Assert.False(LogFilter.IsEnabled(rules, "Shop.Orders.OrderService", LogLevel.Debug));
  Assert.True(LogFilter.IsEnabled(rules, "Shop.Payments.CardGateway", LogLevel.Debug));
  Assert.False(LogFilter.IsEnabled(rules, "Microsoft.AspNetCore.Routing", LogLevel.Information));
  Assert.True(LogFilter.IsEnabled(rules, "Microsoft.AspNetCore.Routing", LogLevel.Error));
  Assert.True(LogFilter.IsEnabled(rules, "microsoft.entityframeworkcore.database.command", LogLevel.Information));
  Assert.False(LogFilter.IsEnabled(rules, "Noisy.Worker", LogLevel.Critical));
  Assert.False(LogFilter.IsEnabled(rules, "Shop.Orders.OrderService", LogLevel.None));

  var empty = new Dictionary<string, LogLevel>();
  Assert.True(LogFilter.IsEnabled(empty, "Any", LogLevel.Information));
  Assert.False(LogFilter.IsEnabled(empty, "Any", LogLevel.Debug));
solution: |
  public enum LogLevel { Trace, Debug, Information, Warning, Error, Critical, None }

  public static class LogFilter
  {
      public static bool IsEnabled(Dictionary<string, LogLevel> rules, string category, LogLevel level)
      {
          if (level == LogLevel.None)
              return false;

          string? best = null;
          foreach (var key in rules.Keys)
          {
              if (key == "Default") continue;
              if (category.StartsWith(key, StringComparison.OrdinalIgnoreCase) && (best is null || key.Length > best.Length))
                  best = key;
          }

          LogLevel min;
          if (best is not null) min = rules[best];
          else if (rules.TryGetValue("Default", out var d)) min = d;
          else min = LogLevel.Information;

          return min != LogLevel.None && level >= min;
      }
  }
explain: |
  Самое длинное совпадение позволяет включить подробные логи для узкой категории (SQL-запросы EF Core, платёжный модуль), не включая шум всего фреймворка. Так как правила — обычная конфигурация, их можно менять переменными окружения без пересборки.
variants:
  - prompt: |
      Допишите `ScopedLogger` — модель областей логирования. `BeginScope(name, value)` открывает область и возвращает `IDisposable`, который её закрывает. Области вкладываются. `Log(message)` добавляет в `Lines` строку: все открытые области от внешней к внутренней в виде `[name=value]`, затем пробел и сообщение; без областей — только сообщение. Повторный `Dispose` той же области ничего не делает.
    starter: |
      public class ScopedLogger
      {
          public List<string> Lines { get; } = new();

          public IDisposable BeginScope(string name, object value)
          {
          }

          public void Log(string message)
          {
          }
      }
    tests: |
      var log = new ScopedLogger();
      log.Log("start");
      using (log.BeginScope("RequestId", "r1"))
      {
          log.Log("request");
          var order = log.BeginScope("OrderId", 42);
          log.Log("reserve");
          order.Dispose();
          order.Dispose();
          log.Log("done");
      }
      log.Log("end");
      Assert.Equal(new List<string>
      {
          "start",
          "[RequestId=r1] request",
          "[RequestId=r1][OrderId=42] reserve",
          "[RequestId=r1] done",
          "end",
      }, log.Lines);
    solution: |
      public class ScopedLogger
      {
          private readonly List<string> _scopes = new();

          public List<string> Lines { get; } = new();

          public IDisposable BeginScope(string name, object value)
          {
              var text = $"[{name}={value}]";
              _scopes.Add(text);
              return new Scope(this, text);
          }

          public void Log(string message)
          {
              Lines.Add(_scopes.Count == 0 ? message : string.Concat(_scopes) + " " + message);
          }

          private sealed class Scope(ScopedLogger owner, string text) : IDisposable
          {
              private bool _disposed;

              public void Dispose()
              {
                  if (_disposed) return;
                  _disposed = true;
                  owner._scopes.Remove(text);
              }
          }
      }
    explain: |
      Область — это свойства, которые автоматически прикрепляются ко всем записям внутри `using`. ASP.NET Core так добавляет `RequestId` и `TraceId` к каждой записи запроса, и по ним потом собирают всю историю запроса.
```

```quiz
id: template-task
type: code
lang: csharp
prompt: |
  Допишите `MessageTemplate.Render` — разбор шаблона сообщения. Плейсхолдер `{Name}` заменяется очередным аргументом из `args` (по порядку, а не по имени), а в `properties` записывается `Name → аргумент`. `null` выводится как `(null)`. `{{` и `}}` выводятся как одиночные фигурные скобки и плейсхолдерами не считаются. Число плейсхолдеров всегда равно числу аргументов. Числа выводятся через `ToString()` (в тестах только целые).
starter: |
  public static class MessageTemplate
  {
      public static string Render(string template, object?[] args, Dictionary<string, object?> properties)
      {
      }
  }
tests: |
  var props = new Dictionary<string, object?>();
  Assert.Equal("Order 42 paid by 7", MessageTemplate.Render("Order {OrderId} paid by {UserId}", new object?[] { 42, 7 }, props));
  Assert.Equal(42, (int)props["OrderId"]!);
  Assert.Equal(7, (int)props["UserId"]!);

  var swapped = new Dictionary<string, object?>();
  Assert.Equal("Order bob for 5", MessageTemplate.Render("Order {Id} for {Customer}", new object?[] { "bob", 5 }, swapped));
  Assert.Equal("bob", (string)swapped["Id"]!);

  var nulls = new Dictionary<string, object?>();
  Assert.Equal("User (null) logged in", MessageTemplate.Render("User {Name} logged in", new object?[] { null }, nulls));
  Assert.True(nulls.ContainsKey("Name"));
  Assert.Null(nulls["Name"]);

  var braces = new Dictionary<string, object?>();
  Assert.Equal("Json {\"id\":3} saved", MessageTemplate.Render("Json {{\"id\":{Id}}} saved", new object?[] { 3 }, braces));
  Assert.Equal(1, braces.Count);

  Assert.Equal("plain", MessageTemplate.Render("plain", new object?[0], new Dictionary<string, object?>()));
solution: |
  using System.Text;

  public static class MessageTemplate
  {
      public static string Render(string template, object?[] args, Dictionary<string, object?> properties)
      {
          var sb = new StringBuilder();
          int next = 0;
          for (int i = 0; i < template.Length; i++)
          {
              char c = template[i];
              if (c == '{' && i + 1 < template.Length && template[i + 1] == '{')
              {
                  sb.Append('{');
                  i++;
              }
              else if (c == '}' && i + 1 < template.Length && template[i + 1] == '}')
              {
                  sb.Append('}');
                  i++;
              }
              else if (c == '{')
              {
                  int end = template.IndexOf('}', i);
                  string name = template.Substring(i + 1, end - i - 1);
                  object? value = args[next++];
                  properties[name] = value;
                  sb.Append(value?.ToString() ?? "(null)");
                  i = end;
              }
              else
              {
                  sb.Append(c);
              }
          }
          return sb.ToString();
      }
  }
explain: |
  Так `ILogger` превращает шаблон в текст и набор свойств. Имена плейсхолдеров — только имена свойств: значения берутся по позиции, поэтому перепутанный порядок аргументов даёт неверные свойства без всякой ошибки.
variants:
  - prompt: |
      Допишите `LogSanitizer.Sanitize`: он возвращает новый словарь свойств записи, безопасный для журнала. Значение свойства, в имени которого есть `password`, `token` или `secret` (без учёта регистра), заменяется на `"***"`. Свойство `Email` со строкой вида `имя@домен` превращается в первый символ имени, `***` и `@домен` (`anna@mail.ru` → `a***@mail.ru`); строка без `@` — в `"***"`. Остальные свойства копируются как есть. Исходный словарь не меняется.
    starter: |
      public static class LogSanitizer
      {
          public static Dictionary<string, object?> Sanitize(Dictionary<string, object?> properties)
          {
          }
      }
    tests: |
      var source = new Dictionary<string, object?>
      {
          ["UserId"] = 7,
          ["Password"] = "qwerty",
          ["AccessToken"] = "eyJhbGci",
          ["ClientSecret"] = null,
          ["Email"] = "anna@mail.ru",
          ["Path"] = "/login",
      };
      var safe = LogSanitizer.Sanitize(source);
      Assert.Equal(7, (int)safe["UserId"]!);
      Assert.Equal("***", (string)safe["Password"]!);
      Assert.Equal("***", (string)safe["AccessToken"]!);
      Assert.Equal("***", (string)safe["ClientSecret"]!);
      Assert.Equal("a***@mail.ru", (string)safe["Email"]!);
      Assert.Equal("/login", (string)safe["Path"]!);
      Assert.Equal("qwerty", (string)source["Password"]!);

      var odd = LogSanitizer.Sanitize(new Dictionary<string, object?> { ["Email"] = "broken", ["passwordHash"] = "x" });
      Assert.Equal("***", (string)odd["Email"]!);
      Assert.Equal("***", (string)odd["passwordHash"]!);
    solution: |
      public static class LogSanitizer
      {
          private static readonly string[] Sensitive = { "password", "token", "secret" };

          public static Dictionary<string, object?> Sanitize(Dictionary<string, object?> properties)
          {
              var result = new Dictionary<string, object?>();
              foreach (var (name, value) in properties)
              {
                  if (Sensitive.Any(s => name.Contains(s, StringComparison.OrdinalIgnoreCase)))
                      result[name] = "***";
                  else if (name == "Email" && value is string email)
                      result[name] = MaskEmail(email);
                  else
                      result[name] = value;
              }
              return result;
          }

          private static string MaskEmail(string email)
          {
              int at = email.IndexOf('@');
              return at <= 0 ? "***" : email[0] + "***" + email.Substring(at);
          }
      }
    explain: |
      Маскировка на уровне свойств — страховка на случай, если кто-то всё-таки передаст секрет в шаблон. Основное правило остаётся прежним: не передавать в журнал объекты целиком и секреты вообще.
```

::::

::::traps

- **Уровень пропускает себя и всё важнее**: Warning → Warning, Error, Critical.
- **Правило категории — самое длинное совпадающее начало**, иначе `Default`.
- **Шаблон, а не интерполяция**: свойства для поиска и никакой работы при отключённом уровне.
- **Плейсхолдеры заполняются по позиции**, имена — только имена свойств.
- **Исключение — первым аргументом**, а не `ex.Message` в тексте.
- **Никаких паролей, токенов и объектов запроса целиком.**

::::

::::summary

```quiz
id: logging-recall
type: recall
prompt: Как устроено логирование в ASP.NET Core и как писать логи правильно?
answer: |
  **ILogger<T>** из контейнера; категория — полное имя типа. Поставщики (Console, Debug, EventSource; Serilog/NLog) решают, куда уходят записи.
  **Уровни:** Trace < Debug < Information < Warning < Error < Critical; `None` — отключить. Запись проходит, если уровень ≥ минимального.
  **Фильтры:** `Logging:LogLevel` — `Default` и начала категорий, побеждает самое длинное совпадение; меняются конфигурацией без пересборки.
  **Структурно:** шаблон `"Order {OrderId}"` + аргументы по порядку → текст и свойства для поиска; не интерполяция. Исключение — первым аргументом `LogError(ex, ...)`. `BeginScope` — свойства для всех записей участка; на запрос есть `RequestId`, `TraceId`.
  **Production:** без паролей, токенов, карт, лишних персональных данных; идентификаторы вместо объектов; Information — бизнес-события, Error — каждая неудача с исключением.
  **Middle:** `[LoggerMessage]` (генерация, без упаковки, проверка `IsEnabled`); логи/метрики/трассировка, OpenTelemetry.
```

::::

::::test

```quiz
id: test-category
type: choice
part: "ILogger и уровни"
prompt: Какой будет категория у логгера ILogger<OrderService> из пространства имён Shop.Orders?
options:
  - "Shop.Orders.OrderService"
  - "OrderService"
  - "ILogger"
  - "Default"
answer: 0
explain: |
  Категория — полное имя типа-параметра. По ней настраиваются фильтры.
```

```quiz
id: test-level-order
type: choice
part: "ILogger и уровни"
prompt: Какой уровень важнее (выше), чем Warning?
options:
  - "Error"
  - "Information"
  - "Debug"
  - "Trace"
answer: 0
explain: |
  Порядок: Trace, Debug, Information, Warning, Error, Critical.
```

```quiz
id: test-retry-level
type: choice
part: "ILogger и уровни"
prompt: Запрос к внешнему сервису упал по таймауту, но повторная попытка прошла успешно. Какой уровень подходит для записи о первом сбое?
options:
  - "Warning — необычно, но работа продолжилась"
  - "Critical"
  - "Trace"
  - "Error — операция не удалась"
answer: 0
explain: |
  Операция в итоге выполнена, поэтому это не Error. Но частые повторы — повод посмотреть, поэтому и не Information.
```

```quiz
id: test-env-level
type: choice
part: "ILogger и уровни"
prompt: Как на сервере временно понизить порог логирования до Debug без пересборки?
options:
  - "Задать переменную окружения Logging__LogLevel__Default=Debug (или поменять appsettings.json)"
  - "Только пересобрать приложение с другим кодом"
  - "Вызвать logger.SetLevel(Debug) в каждом классе"
  - "Никак, уровень задаётся при компиляции"
answer: 0
explain: |
  Фильтры логирования — часть конфигурации и подчиняются её слоям.
```

```quiz
id: test-positional
type: choice
part: "Структурное логирование"
prompt: "Вызов logger.LogInformation(\"Moved {From} -> {To}\", to, from). Что окажется в свойстве From?"
options:
  - "Значение переменной to"
  - "Значение переменной from"
  - "null"
  - "Ошибка компиляции"
answer: 0
explain: |
  Плейсхолдеры заполняются по позиции: первый аргумент — в первый плейсхолдер.
```

```quiz
id: test-interpolation-cost
type: choice
part: "Структурное логирование"
prompt: |
  Уровень Debug отключён. Выполнится ли форматирование строки в вызове logger.LogDebug($"State: {Dump(state)}")?
options:
  - "Да: интерполированная строка (и вызов Dump) вычисляется до вызова метода, затем запись выбрасывается"
  - "Нет, логгер не вычисляет аргументы отключённых уровней"
  - "Нет, компилятор удаляет такие вызовы"
  - "Только в Development"
answer: 0
explain: |
  Аргументы вычисляются до вызова. С шаблоном и отдельными аргументами строка не собирается, а для дорогих вычислений есть проверка `IsEnabled`.
```

```quiz
id: test-scope
type: choice
part: "Структурное логирование"
prompt: Что делает using (logger.BeginScope("Batch {BatchId}", id)) { ... }?
options:
  - "Прикрепляет свойство BatchId ко всем записям внутри блока"
  - "Создаёт новый файл журнала"
  - "Временно отключает логирование"
  - "Записывает одно сообщение при выходе из блока"
answer: 0
explain: |
  Область — способ не повторять одно и то же свойство в каждом вызове.
```

```quiz
id: test-serilog
type: choice
part: "Структурное логирование"
prompt: Проект переходит с консольного поставщика на Serilog с записью в Seq. Что нужно поменять в классах, которые пишут логи через ILogger<T>?
options:
  - "Ничего: меняется только настройка поставщиков при старте"
  - "Заменить ILogger на Serilog.ILogger во всех классах"
  - "Переписать шаблоны в формат Serilog"
  - "Убрать все вызовы LogDebug"
answer: 0
explain: |
  Код зависит от абстракции `ILogger`, а куда уходят записи, решает конфигурация.
```

```quiz
id: test-no-token
type: choice
part: "Логи в production"
prompt: Что из этого можно писать в журнал при обработке входа пользователя?
options:
  - "Идентификатор пользователя и результат входа"
  - "Введённый пароль"
  - "Выданный токен доступа"
  - "Cookie сессии"
answer: 0
explain: |
  Пароли, токены и cookie позволяют войти под пользователем. Журнал читают многие, а хранится он долго.
```

```quiz
id: test-too-much
type: choice
part: "Логи в production"
prompt: Чем плохо писать каждую строку обработки на уровне Information в production?
options:
  - "Журнал станет дорогим в хранении, а нужные записи будет трудно найти"
  - "Ничем, больше — всегда лучше"
  - "Information нельзя использовать в production"
  - "Поставщики не умеют писать больше 1000 строк"
answer: 0
explain: |
  Подробности выносят на Debug/Trace и включают временно для нужной категории.
```

```quiz
id: test-traceid-services
type: choice
part: "Логи в production"
prompt: Запрос прошёл через три сервиса. Как связать их записи в журналах?
options:
  - "По общему TraceId, который передаётся в исходящих HTTP-запросах"
  - "По совпадению текста сообщений"
  - "По IP-адресу сервера"
  - "Никак, у каждого сервиса свой журнал"
answer: 0
explain: |
  Идентификатор трассировки передаётся заголовком `traceparent` и попадает в области всех сервисов.
```

```quiz
id: test-loggermessage
type: choice
part: "Логи в production"
level: middle
prompt: Почему в часто вызываемом коде используют методы с атрибутом [LoggerMessage] вместо logger.LogInformation(template, args)?
options:
  - "Они не упаковывают аргументы в object[] и не разбирают шаблон во время выполнения"
  - "Только они умеют писать в файл"
  - "LogInformation устарел и удалён"
  - "Они пишут записи в другой поток"
answer: 0
explain: |
  Генератор создаёт метод при компиляции: проверка `IsEnabled` и запись без лишних выделений памяти.
```

```quiz
id: test-metrics
type: choice
part: "Логи в production"
level: middle
prompt: Нужно знать среднее время ответа API за последний час. Что для этого подходит лучше логов?
options:
  - "Метрики — числовые показатели, собираемые и агрегируемые во времени"
  - "Трассировка исключений"
  - "Уровень Critical"
  - "BeginScope"
answer: 0
explain: |
  Логи описывают отдельные события, а метрики — агрегаты: число запросов, время ответа, процент ошибок.
```

::::
