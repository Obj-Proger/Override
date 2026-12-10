---
id: aspnet.webapi.errors
title: Обработка ошибок и ProblemDetails
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 3
requires: [aspnet.webapi.binding, csharp.exceptions.exceptions]
quickCheck: [unhandled-500, problem-fields, handler-order, conflict-code]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-stack
type: choice
prompt: Сервис упал с NullReferenceException, и API вернуло клиенту полный стек вызовов с именами классов и строкой подключения из сообщения. Что здесь плохо?
options:
  - "Наружу ушли подробности устройства сервера — это помогает атакующему; клиенту хватит кода 500 и идентификатора для поиска в логах"
  - "Ничего, клиенту полезно знать причину"
  - "Плохо только то, что стек длинный"
  - "Нужно было вернуть 200 с пустым телом"
answer: 0
explain: |
  Стек, имена классов и тем более строки подключения — внутренняя информация. Подробности пишутся в лог на сервере, а клиент получает общий ответ и `traceId`, по которому разработчик найдёт запись.
```

::::

::::part Исключения в веб-приложении

### Что происходит с необработанным исключением

Обработчик бросил исключение, и никто его не поймал. Сервер не падает: Kestrel ловит исключение на границе запроса, пишет его в лог и отвечает **500 Internal Server Error** с пустым телом. Остальные запросы продолжают обслуживаться.

Пустой ответ неудобен клиенту: непонятно, что случилось и что сообщить в поддержку. Поэтому в начало конвейера ставят обработчик ошибок.

### Страница разработчика и UseExceptionHandler

В окружении `Development` включена **страница исключений разработчика**: стек, заголовки, маршрут — всё, что помогает отладке. В .NET 8+ `WebApplication` включает её сама.

В production подробности показывать нельзя. Там работает `UseExceptionHandler`:

```csharp
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();  // первым звеном конвейера
app.UseStatusCodePages();   // тела для пустых ответов 4xx/5xx
```

`UseExceptionHandler` оборачивает остальной конвейер в `try/catch`. Если ниже вылетело исключение, он пишет его в лог, очищает ответ и формирует новый — по умолчанию 500 в формате ProblemDetails. Стоит первым, потому что ловит исключения только тех звеньев, которые идут **после** него.

Есть и старый вариант с путём: `app.UseExceptionHandler("/error")` — запрос перезапускается на конечную точку `/error`, и ответ формирует она.

Ответ уже начал уходить клиенту (заголовки отправлены) — заменить его нельзя. Тогда обработчик только пишет лог, а соединение обрывается.

### IExceptionHandler

Разные исключения хочется превращать в разные ответы: «не найдено» — 404, «конфликт» — 409. Для этого в .NET 8 появился `IExceptionHandler`:

```csharp
public sealed class NotFoundHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not NotFoundException nf)
            return false;  // не моё — пусть решает следующий

        context.Response.StatusCode = 404;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = 404,
            Title = "Not Found",
            Detail = nf.Message,
        }, ct);
        return true;  // обработано, дальше не идём
    }
}

builder.Services.AddExceptionHandler<NotFoundHandler>();
builder.Services.AddExceptionHandler<ConflictHandler>();
```

Обработчики вызываются **в порядке регистрации**. Первый, вернувший `true`, завершает обработку. Если все вернули `false`, срабатывает ответ по умолчанию — 500.

### Исключение или ожидаемая ошибка

Исключение — для ситуаций, которых в нормальной работе быть не должно: база недоступна, ошибка в коде. «Заказ не найден» или «товар закончился» — обычные исходы операции. Их можно возвращать результатом:

```csharp
public Result Cancel(int orderId)
{
    var order = repo.Find(orderId);
    if (order is null) return Result.Fail(Error.NotFound);
    if (order.Shipped) return Result.Fail(Error.AlreadyShipped);
    order.Cancel();
    return Result.Ok();
}
```

Такой код честно показывает в сигнатуре, что операция может не получиться, и не тратит время на исключения. Многие команды при этом бросают «доменные» исключения (`NotFoundException`) и переводят их в коды в одном `IExceptionHandler` — тоже рабочий подход, если он принят во всём проекте.

```quiz
id: unhandled-500
type: choice
prompt: В production без UseExceptionHandler обработчик запроса бросил исключение. Что произойдёт?
options:
  - "Исключение попадёт в лог, клиент получит 500, остальные запросы продолжат обслуживаться"
  - "Процесс сервера завершится"
  - "Клиент получит 200 с текстом исключения"
  - "Запрос повторится автоматически"
answer: 0
explain: |
  Сервер ловит исключение на границе запроса: один упавший запрос не роняет приложение. Но тело ответа будет пустым — поэтому и нужен обработчик ошибок.
variants:
  - prompt: В production обработчик запроса бросил исключение уже после того, как заголовки ответа ушли клиенту. Что может сделать UseExceptionHandler?
    options:
      - "Только записать ошибку в лог — заменить начатый ответ нельзя, соединение оборвётся"
      - "Заменить ответ на 500 с ProblemDetails"
      - "Перезапустить запрос с начала"
      - "Отправить клиенту второй ответ"
    explain: |
      Заголовки и статус уже отправлены, отозвать их невозможно. Обработчик проверяет `Response.HasStarted` и в этом случае только логирует.
```

```quiz
id: handler-order
type: choice
prompt: "Зарегистрированы AddExceptionHandler<NotFoundHandler>() и затем AddExceptionHandler<FallbackHandler>(). FallbackHandler всегда возвращает true и пишет 500. Вылетело NotFoundException, NotFoundHandler его обрабатывает. Какой код получит клиент?"
options:
  - "404 — первый обработчик вернул true, следующий не вызывается"
  - "500 — последний обработчик перезаписывает ответ"
  - "Оба ответа подряд"
  - "Порядок вызова обработчиков случайный"
answer: 0
explain: |
  Обработчики вызываются в порядке регистрации до первого `true`.
variants:
  - prompt: "Зарегистрированы AddExceptionHandler<FallbackHandler>() и затем AddExceptionHandler<NotFoundHandler>(). FallbackHandler всегда возвращает true и пишет 500. Вылетело NotFoundException. Какой код получит клиент?"
    options:
      - "500 — первым вызван FallbackHandler, он вернул true, и до NotFoundHandler дело не дошло"
      - "404 — выбирается самый подходящий обработчик"
      - "Оба ответа подряд"
      - "Порядок вызова обработчиков случайный"
    explain: |
      Порядок регистрации важен: общий обработчик ставят последним.
```

::::

::::part ProblemDetails

### Единый формат ошибок

Если каждый обработчик сочиняет свой формат ошибки — `{ "error": "..." }`, `{ "message": "..." }`, просто текст, — клиенту приходится разбирать их все. Стандарт **RFC 9457** (раньше RFC 7807) задаёт общий формат — **ProblemDetails**:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "detail": "Order 42 was not found.",
  "instance": "/api/orders/42",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

| Поле | Что значит |
|---|---|
| `type` | ссылка-идентификатор вида ошибки |
| `title` | краткое описание вида ошибки, одинаковое для всех её случаев |
| `status` | HTTP-код (дублирует статус ответа) |
| `detail` | описание этого конкретного случая |
| `instance` | адрес запроса, где случилась ошибка |
| остальные | **расширения**: `traceId`, `errors` и любые свои поля |

Тип содержимого — `application/problem+json`.

### Откуда берётся ProblemDetails

- `AddProblemDetails()` подключает службу `IProblemDetailsService`. После этого `UseExceptionHandler` и `UseStatusCodePages` пишут ответы в этом формате.
- В minimal API — `Results.Problem(...)` и `Results.ValidationProblem(errors)`; в контроллере — `Problem(...)` и `ValidationProblem(...)`.
- Контроллер с `[ApiController]` сам превращает `NotFound()`, `BadRequest()` и ошибки привязки в ProblemDetails.

```csharp
app.MapGet("/orders/{id:int}", (int id, OrderStore store) =>
    store.Find(id) is { } order
        ? Results.Ok(order)
        : Results.Problem(
            statusCode: 404,
            title: "Not Found",
            detail: $"Order {id} was not found."));
```

### Ошибки валидации

Для ошибок полей есть наследник — `ValidationProblemDetails`. У него расширение `errors`: имя поля → массив сообщений.

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": ["The Email field is not a valid e-mail address."],
    "Items[1].Qty": ["Qty must be between 1 and 100."]
  }
}
```

### traceId

`traceId` связывает ответ клиенту с записями в логе. Пользователь присылает его в поддержку, разработчик ищет по нему все записи запроса. Добавить своё поле во все ответы можно настройкой:

```csharp
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
});
```

```quiz
id: problem-fields
type: choice
prompt: В каком поле ProblemDetails описание конкретного случая — например, «Order 42 was not found.»?
options:
  - "detail"
  - "title"
  - "type"
  - "instance"
answer: 0
explain: |
  `title` одинаков для всех ошибок этого вида («Not Found»), а `detail` описывает именно этот случай. `instance` — адрес запроса, `type` — идентификатор вида ошибки.
variants:
  - prompt: Где в ответе ValidationProblemDetails клиент найдёт, какие поля заполнены неверно?
    options:
      - "В расширении errors: имя поля → массив сообщений"
      - "В поле title через запятую"
      - "В заголовке ответа X-Errors"
      - "В поле instance"
    explain: |
      `errors` — словарь, ключ — имя поля (для коллекций с индексом, `Items[1].Qty`), значение — массив сообщений.
```

```quiz
id: problem-content-type
type: input
prompt: Какой тип содержимого (Content-Type) у ответа в формате ProblemDetails в JSON?
answer: ["application/problem+json", "application/problem+json; charset=utf-8"]
explain: |
  Отдельный тип позволяет клиенту понять по заголовку, что в теле — описание ошибки в стандартном формате.
```

::::

::::part Коды состояния ошибок

### Какой код вернуть

Код ошибки говорит клиенту, кто виноват и стоит ли повторять:

| Код | Когда |
|---|---|
| 400 Bad Request | запрос некорректен: не разобран JSON, не прошла валидация |
| 401 Unauthorized | клиент не аутентифицирован: нет токена или он недействителен |
| 403 Forbidden | клиент известен, но прав на действие нет |
| 404 Not Found | ресурса нет |
| 409 Conflict | запрос противоречит текущему состоянию: заказ уже отправлен, версия устарела, логин занят |
| 422 Unprocessable Content | запрос понятен, но нарушает бизнес-правило (некоторые API используют вместо 400 или 409) |
| 429 Too Many Requests | превышен лимит запросов |
| 500 Internal Server Error | ошибка на сервере |
| 503 Service Unavailable | сервис временно недоступен (перегрузка, обслуживание) |

4xx — виноват клиент: повторять тот же запрос бессмысленно. 5xx — проблема сервера: запрос можно повторить позже (для идемпотентных методов).

### Перевод исходов в коды

Сервис не должен знать про HTTP. Он возвращает исход операции, а слой API переводит его в код одним местом:

```csharp
static IResult ToHttp(Result r) => r.Error switch
{
    null                 => Results.NoContent(),
    Error.NotFound       => Results.Problem(statusCode: 404, title: "Not Found"),
    Error.AlreadyShipped => Results.Problem(statusCode: 409, title: "Conflict"),
    _                    => Results.Problem(statusCode: 500),
};
```

### Что нельзя отдавать клиенту

В ответ 500 не попадают сообщение исключения, стек, SQL-запросы, пути на сервере. Исключение пишется в лог целиком, а клиенту уходит общий `title` и `traceId`. Это правило для production; в `Development` подробности показывает страница разработчика.

:::level middle

### Отмена запроса клиентом

Клиент закрыл вкладку — `HttpContext.RequestAborted` отменяется, и `await` в обработчике бросает `OperationCanceledException`. Это не ошибка сервера: логировать её как Error и отвечать 500 бессмысленно (клиента уже нет). Её отфильтровывают отдельно — например, `IExceptionHandler`, который при `RequestAborted.IsCancellationRequested` пишет лог уровня Information и ставит код 499 (неофициальный «клиент закрыл запрос»).

### Код по типу исключения

В .NET 9 у `ExceptionHandlerOptions` есть `StatusCodeSelector` — функция «исключение → код», если нужно только поменять статус без своего обработчика:

```csharp
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex switch
    {
        TimeoutException => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError,
    },
});
```

### Фильтры исключений в MVC

В контроллерах есть ещё `IExceptionFilter` — он ловит исключения только из действий и других фильтров MVC, но не из middleware. Для единой обработки во всём приложении предпочитают `UseExceptionHandler` с `IExceptionHandler`.

```quiz
id: aborted-request
type: choice
prompt: "Клиент оборвал долгий запрос, и в обработчике вылетело OperationCanceledException из-за HttpContext.RequestAborted. Как это правильно обработать?"
options:
  - "Не считать ошибкой сервера: записать в лог на низком уровне и не тратить силы на ответ"
  - "Записать как Error и вернуть 500"
  - "Повторить запрос на сервере"
  - "Вернуть 400"
answer: 0
explain: |
  Клиента уже нет, ответ никто не прочитает. Логирование таких случаев как ошибок только засоряет мониторинг.
```

:::

```quiz
id: conflict-code
type: choice
prompt: Клиент пытается отменить заказ, который уже отправлен. Какой код ответа подходит лучше всего?
options:
  - "409 Conflict"
  - "404 Not Found"
  - "500 Internal Server Error"
  - "401 Unauthorized"
answer: 0
explain: |
  Запрос корректен, заказ существует, но текущее состояние не позволяет действие — это конфликт. 500 означал бы ошибку сервера, а сервер работает правильно.
variants:
  - prompt: Клиент регистрируется с логином, который уже занят. Какой код ответа подходит лучше всего?
    explain: |
      Запрос корректен, но противоречит текущему состоянию данных — логин уже занят. Это 409; 500 означал бы ошибку сервера.
```

```quiz
id: retry-5xx
type: choice
prompt: Клиент получил на GET-запрос 503 Service Unavailable. Что разумно сделать?
options:
  - "Повторить запрос позже — проблема на стороне сервера и может пройти"
  - "Исправить запрос — он некорректен"
  - "Заново войти в систему"
  - "Больше никогда не обращаться к этому адресу"
answer: 0
explain: |
  5xx — проблема сервера, идемпотентный запрос можно повторить с паузой. 4xx — проблема в самом запросе, его повтор без изменений даст тот же результат.
```

::::

::::practice

```quiz
id: problem-task
type: code
lang: csharp
prompt: |
  Допишите метод `Map`: он превращает исключение в `Problem`, как это делает глобальный обработчик ошибок. `NotFoundException` → 404, `Title = "Not Found"`, `Detail` — сообщение исключения. `ConflictException` → 409, `Title = "Conflict"`, `Detail` — сообщение. `ValidationException` → 400, `Title = "One or more validation errors occurred."`, `Detail = null`, в `Extensions["errors"]` — словарь `Errors` исключения. Любое другое исключение → 500, `Title = "An error occurred while processing your request."`, `Detail = null` (подробности наружу не отдаются). Во всех случаях `Extensions["traceId"] = traceId`.
starter: |
  public class NotFoundException(string message) : Exception(message);
  public class ConflictException(string message) : Exception(message);
  public class ValidationException(Dictionary<string, string[]> errors) : Exception("Validation failed.")
  {
      public Dictionary<string, string[]> Errors { get; } = errors;
  }

  public class Problem
  {
      public int Status { get; set; }
      public string Title { get; set; } = "";
      public string? Detail { get; set; }
      public Dictionary<string, object> Extensions { get; } = new();
  }

  public static class ProblemMapper
  {
      public static Problem Map(Exception ex, string traceId)
      {
      }
  }
tests: |
  var nf = ProblemMapper.Map(new NotFoundException("Order 42 was not found."), "t1");
  Assert.Equal(404, nf.Status);
  Assert.Equal("Not Found", nf.Title);
  Assert.Equal("Order 42 was not found.", nf.Detail);
  Assert.Equal("t1", (string)nf.Extensions["traceId"]);

  var cf = ProblemMapper.Map(new ConflictException("Order 7 is already shipped."), "t2");
  Assert.Equal(409, cf.Status);
  Assert.Equal("Conflict", cf.Title);
  Assert.Equal("Order 7 is already shipped.", cf.Detail);

  var errs = new Dictionary<string, string[]> { ["Email"] = new[] { "Email is invalid." } };
  var v = ProblemMapper.Map(new ValidationException(errs), "t3");
  Assert.Equal(400, v.Status);
  Assert.Equal("One or more validation errors occurred.", v.Title);
  Assert.Null(v.Detail);
  Assert.True(ReferenceEquals(errs, v.Extensions["errors"]));
  Assert.Equal("t3", (string)v.Extensions["traceId"]);

  var boom = ProblemMapper.Map(new InvalidOperationException("Connection string: Host=db;Password=secret"), "t4");
  Assert.Equal(500, boom.Status);
  Assert.Equal("An error occurred while processing your request.", boom.Title);
  Assert.Null(boom.Detail);
  Assert.Equal(1, boom.Extensions.Count);
  Assert.Equal("t4", (string)boom.Extensions["traceId"]);
solution: |
  public class NotFoundException(string message) : Exception(message);
  public class ConflictException(string message) : Exception(message);
  public class ValidationException(Dictionary<string, string[]> errors) : Exception("Validation failed.")
  {
      public Dictionary<string, string[]> Errors { get; } = errors;
  }

  public class Problem
  {
      public int Status { get; set; }
      public string Title { get; set; } = "";
      public string? Detail { get; set; }
      public Dictionary<string, object> Extensions { get; } = new();
  }

  public static class ProblemMapper
  {
      public static Problem Map(Exception ex, string traceId)
      {
          var problem = ex switch
          {
              NotFoundException => new Problem { Status = 404, Title = "Not Found", Detail = ex.Message },
              ConflictException => new Problem { Status = 409, Title = "Conflict", Detail = ex.Message },
              ValidationException => new Problem { Status = 400, Title = "One or more validation errors occurred." },
              _ => new Problem { Status = 500, Title = "An error occurred while processing your request." },
          };
          if (ex is ValidationException ve)
              problem.Extensions["errors"] = ve.Errors;
          problem.Extensions["traceId"] = traceId;
          return problem;
      }
  }
explain: |
  Ожидаемые ошибки переводятся в 4xx с понятным `detail`, а неожиданные — в 500 без подробностей: сообщение исключения может содержать строки подключения, пути и SQL. Полное исключение при этом пишется в лог, а `traceId` связывает ответ с записью в логе.
variants:
  - prompt: |
      Допишите обработчики и метод `ExceptionPipeline.Handle` — модель `IExceptionHandler`. `Handle` вызывает обработчики по порядку; первый, вернувший `true`, заполнил `response`, и обработка заканчивается. Если ни один не вернул `true` — `Status = 500`, `Title = "An error occurred while processing your request."`. `KeyNotFoundHandler` обрабатывает `KeyNotFoundException`: 404, `Title = "Not Found"`, `Detail` — сообщение. `TimeoutHandler` обрабатывает `TimeoutException`: 503, `Title = "Service Unavailable"`, `Detail = null`. Остальные исключения обработчики пропускают, не трогая `response`.
    starter: |
      public class ProblemResponse
      {
          public int Status { get; set; }
          public string Title { get; set; } = "";
          public string? Detail { get; set; }
      }

      public interface IErrorHandler
      {
          bool TryHandle(Exception ex, ProblemResponse response);
      }

      public class KeyNotFoundHandler : IErrorHandler
      {
          public bool TryHandle(Exception ex, ProblemResponse response)
          {
          }
      }

      public class TimeoutHandler : IErrorHandler
      {
          public bool TryHandle(Exception ex, ProblemResponse response)
          {
          }
      }

      public static class ExceptionPipeline
      {
          public static ProblemResponse Handle(List<IErrorHandler> handlers, Exception ex)
          {
          }
      }
    tests: |
      var handlers = new List<IErrorHandler> { new KeyNotFoundHandler(), new TimeoutHandler() };

      var nf = ExceptionPipeline.Handle(handlers, new KeyNotFoundException("User 5 was not found."));
      Assert.Equal(404, nf.Status);
      Assert.Equal("Not Found", nf.Title);
      Assert.Equal("User 5 was not found.", nf.Detail);

      var to = ExceptionPipeline.Handle(handlers, new TimeoutException("db timeout"));
      Assert.Equal(503, to.Status);
      Assert.Equal("Service Unavailable", to.Title);
      Assert.Null(to.Detail);

      var other = ExceptionPipeline.Handle(handlers, new InvalidOperationException("secret"));
      Assert.Equal(500, other.Status);
      Assert.Equal("An error occurred while processing your request.", other.Title);
      Assert.Null(other.Detail);

      var untouched = new ProblemResponse();
      Assert.False(new TimeoutHandler().TryHandle(new KeyNotFoundException("x"), untouched));
      Assert.Equal(0, untouched.Status);

      var none = ExceptionPipeline.Handle(new List<IErrorHandler>(), new KeyNotFoundException("x"));
      Assert.Equal(500, none.Status);
    solution: |
      public class ProblemResponse
      {
          public int Status { get; set; }
          public string Title { get; set; } = "";
          public string? Detail { get; set; }
      }

      public interface IErrorHandler
      {
          bool TryHandle(Exception ex, ProblemResponse response);
      }

      public class KeyNotFoundHandler : IErrorHandler
      {
          public bool TryHandle(Exception ex, ProblemResponse response)
          {
              if (ex is not KeyNotFoundException)
                  return false;
              response.Status = 404;
              response.Title = "Not Found";
              response.Detail = ex.Message;
              return true;
          }
      }

      public class TimeoutHandler : IErrorHandler
      {
          public bool TryHandle(Exception ex, ProblemResponse response)
          {
              if (ex is not TimeoutException)
                  return false;
              response.Status = 503;
              response.Title = "Service Unavailable";
              return true;
          }
      }

      public static class ExceptionPipeline
      {
          public static ProblemResponse Handle(List<IErrorHandler> handlers, Exception ex)
          {
              var response = new ProblemResponse();
              foreach (var handler in handlers)
              {
                  if (handler.TryHandle(ex, response))
                      return response;
              }
              response.Status = 500;
              response.Title = "An error occurred while processing your request.";
              return response;
          }
      }
    explain: |
      Каждый обработчик отвечает за свой вид исключений и возвращает `false` для чужих — так их легко добавлять, не трогая остальные. Общий ответ 500 срабатывает, только когда никто не взялся.
```

```quiz
id: result-task
type: code
lang: csharp
prompt: |
  Допишите два метода без исключений. `OrderService.Cancel(order, now)`: `order == null` → `Error.NotFound`; уже отправлен (`Shipped`) → `Error.AlreadyShipped`; уже отменён (`Cancelled`) → `Error.AlreadyCancelled`; создан больше 24 часов назад (`now - CreatedAt > 24 ч`) → `Error.TooLate`; иначе ставит `Cancelled = true` и возвращает `null` (успех). Проверки идут в указанном порядке. `HttpMapper.ToStatus(error)`: `null` → 204, `NotFound` → 404, `AlreadyShipped` и `AlreadyCancelled` → 409, `TooLate` → 422.
starter: |
  public enum Error { NotFound, AlreadyShipped, AlreadyCancelled, TooLate }

  public class Order
  {
      public DateTime CreatedAt { get; set; }
      public bool Shipped { get; set; }
      public bool Cancelled { get; set; }
  }

  public static class OrderService
  {
      public static Error? Cancel(Order? order, DateTime now)
      {
      }
  }

  public static class HttpMapper
  {
      public static int ToStatus(Error? error)
      {
      }
  }
tests: |
  var now = new DateTime(2026, 3, 10, 12, 0, 0);

  var fresh = new Order { CreatedAt = now.AddHours(-2) };
  Assert.Null(OrderService.Cancel(fresh, now));
  Assert.True(fresh.Cancelled);
  Assert.Equal(204, HttpMapper.ToStatus(null));

  Assert.Equal(Error.AlreadyCancelled, OrderService.Cancel(fresh, now));

  Assert.Equal(Error.NotFound, OrderService.Cancel(null, now));
  Assert.Equal(404, HttpMapper.ToStatus(Error.NotFound));

  var shipped = new Order { CreatedAt = now.AddDays(-3), Shipped = true };
  Assert.Equal(Error.AlreadyShipped, OrderService.Cancel(shipped, now));
  Assert.False(shipped.Cancelled);
  Assert.Equal(409, HttpMapper.ToStatus(Error.AlreadyShipped));
  Assert.Equal(409, HttpMapper.ToStatus(Error.AlreadyCancelled));

  var old = new Order { CreatedAt = now.AddHours(-25) };
  Assert.Equal(Error.TooLate, OrderService.Cancel(old, now));
  Assert.False(old.Cancelled);
  Assert.Equal(422, HttpMapper.ToStatus(Error.TooLate));

  var edge = new Order { CreatedAt = now.AddHours(-24) };
  Assert.Null(OrderService.Cancel(edge, now));
solution: |
  public enum Error { NotFound, AlreadyShipped, AlreadyCancelled, TooLate }

  public class Order
  {
      public DateTime CreatedAt { get; set; }
      public bool Shipped { get; set; }
      public bool Cancelled { get; set; }
  }

  public static class OrderService
  {
      public static Error? Cancel(Order? order, DateTime now)
      {
          if (order is null) return Error.NotFound;
          if (order.Shipped) return Error.AlreadyShipped;
          if (order.Cancelled) return Error.AlreadyCancelled;
          if (now - order.CreatedAt > TimeSpan.FromHours(24)) return Error.TooLate;
          order.Cancelled = true;
          return null;
      }
  }

  public static class HttpMapper
  {
      public static int ToStatus(Error? error) => error switch
      {
          null => 204,
          Error.NotFound => 404,
          Error.AlreadyShipped or Error.AlreadyCancelled => 409,
          Error.TooLate => 422,
          _ => 500,
      };
  }
explain: |
  Сервис ничего не знает про HTTP: он возвращает исход операции, а перевод в коды собран в одном месте. Ожидаемые отказы не бросают исключений — их видно по сигнатуре, и тестировать их проще.
variants:
  - prompt: |
      Допишите два метода без исключений. `Bank.Transfer(from, to, amount)`: `amount <= 0` → `Error.InvalidAmount`; `from == null` или `to == null` → `Error.AccountNotFound`; `from == to` (тот же объект) → `Error.SameAccount`; заблокирован любой из счетов (`Frozen`) → `Error.Frozen`; на `from` меньше `amount` → `Error.InsufficientFunds`; иначе переводит деньги и возвращает `null`. Проверки идут в указанном порядке. `HttpMapper.ToStatus(error)`: `null` → 204, `InvalidAmount` и `SameAccount` → 400, `AccountNotFound` → 404, `Frozen` → 403, `InsufficientFunds` → 409.
    starter: |
      public enum Error { InvalidAmount, AccountNotFound, SameAccount, Frozen, InsufficientFunds }

      public class Account
      {
          public decimal Balance { get; set; }
          public bool Frozen { get; set; }
      }

      public static class Bank
      {
          public static Error? Transfer(Account? from, Account? to, decimal amount)
          {
          }
      }

      public static class HttpMapper
      {
          public static int ToStatus(Error? error)
          {
          }
      }
    tests: |
      var a = new Account { Balance = 100m };
      var b = new Account { Balance = 5m };
      Assert.Null(Bank.Transfer(a, b, 30m));
      Assert.Equal(70m, a.Balance);
      Assert.Equal(35m, b.Balance);
      Assert.Equal(204, HttpMapper.ToStatus(null));

      Assert.Equal(Error.InvalidAmount, Bank.Transfer(null, b, 0m));
      Assert.Equal(400, HttpMapper.ToStatus(Error.InvalidAmount));
      Assert.Equal(Error.AccountNotFound, Bank.Transfer(a, null, 10m));
      Assert.Equal(404, HttpMapper.ToStatus(Error.AccountNotFound));
      Assert.Equal(Error.SameAccount, Bank.Transfer(a, a, 10m));
      Assert.Equal(400, HttpMapper.ToStatus(Error.SameAccount));

      var frozen = new Account { Balance = 1000m, Frozen = true };
      Assert.Equal(Error.Frozen, Bank.Transfer(a, frozen, 10m));
      Assert.Equal(403, HttpMapper.ToStatus(Error.Frozen));

      Assert.Equal(Error.InsufficientFunds, Bank.Transfer(b, a, 36m));
      Assert.Equal(35m, b.Balance);
      Assert.Equal(70m, a.Balance);
      Assert.Equal(409, HttpMapper.ToStatus(Error.InsufficientFunds));

      Assert.Null(Bank.Transfer(b, a, 35m));
      Assert.Equal(0m, b.Balance);
    solution: |
      public enum Error { InvalidAmount, AccountNotFound, SameAccount, Frozen, InsufficientFunds }

      public class Account
      {
          public decimal Balance { get; set; }
          public bool Frozen { get; set; }
      }

      public static class Bank
      {
          public static Error? Transfer(Account? from, Account? to, decimal amount)
          {
              if (amount <= 0) return Error.InvalidAmount;
              if (from is null || to is null) return Error.AccountNotFound;
              if (ReferenceEquals(from, to)) return Error.SameAccount;
              if (from.Frozen || to.Frozen) return Error.Frozen;
              if (from.Balance < amount) return Error.InsufficientFunds;
              from.Balance -= amount;
              to.Balance += amount;
              return null;
          }
      }

      public static class HttpMapper
      {
          public static int ToStatus(Error? error) => error switch
          {
              null => 204,
              Error.InvalidAmount or Error.SameAccount => 400,
              Error.AccountNotFound => 404,
              Error.Frozen => 403,
              Error.InsufficientFunds => 409,
              _ => 500,
          };
      }
    explain: |
      Порядок проверок важен: сначала дешёвые проверки самого запроса, потом существование, потом состояние. Если перевод не прошёл, балансы не меняются.
```

::::

::::traps

- **`UseExceptionHandler` — первым звеном**: он ловит только то, что ниже.
- **Начатый ответ не заменить**: если заголовки ушли, остаётся только лог.
- **`IExceptionHandler` — в порядке регистрации**, до первого `true`; общий — последним.
- **Не отдавайте в 500 сообщение и стек исключения** — только общий `title` и `traceId`.
- **`title` — вид ошибки, `detail` — конкретный случай.**
- **409 — конфликт с состоянием**, а не «что-то пошло не так»; 500 — только ошибка сервера.
- **Отмена запроса клиентом — не ошибка сервера.**

::::

::::summary

```quiz
id: errors-recall
type: recall
prompt: Как в ASP.NET Core обрабатывают ошибки и в каком формате их отдают?
answer: |
  **Необработанное исключение:** сервер ловит его на границе запроса → лог + 500 с пустым телом, приложение живёт дальше.
  **Development:** страница исключений разработчика. **Production:** `AddProblemDetails()` + `app.UseExceptionHandler()` первым звеном (+ `UseStatusCodePages()` для пустых 4xx/5xx). Если ответ уже начат (`HasStarted`) — только лог.
  **IExceptionHandler** (.NET 8): `TryHandleAsync` → `true` (обработано) / `false` (следующий); порядок регистрации; по умолчанию 500.
  **ProblemDetails** (RFC 9457, `application/problem+json`): `type`, `title` (вид), `status`, `detail` (случай), `instance`, расширения (`traceId`, `errors`). `Results.Problem` / `ValidationProblem`; `[ApiController]` делает это сам; `CustomizeProblemDetails`.
  **Коды:** 400 валидация, 401 не аутентифицирован, 403 нет прав, 404, 409 конфликт состояния, 422 бизнес-правило, 429 лимит, 500, 503. 4xx не повторять, 5xx можно позже.
  **Ожидаемые ошибки** — результатом (Result), неожиданные — исключением; перевод в HTTP в одном месте. Подробности в 500 не отдавать.
  **Middle:** отмена клиентом (`RequestAborted`) — не ошибка, 499; `StatusCodeSelector` (.NET 9); `IExceptionFilter` ловит только MVC.
```

::::

::::test

```quiz
id: test-handler-first
type: choice
part: "Исключения в веб-приложении"
prompt: Почему app.UseExceptionHandler() ставят первым звеном конвейера?
options:
  - "Он ловит исключения только тех звеньев, которые идут после него"
  - "Иначе он не зарегистрируется в контейнере"
  - "Первым звеньям достаётся больше памяти"
  - "Порядок не важен, это просто соглашение"
answer: 0
explain: |
  Звено оборачивает в `try/catch` вызов `next` — то есть только оставшуюся часть конвейера.
variants:
  - prompt: "Конвейер: app.UseMiddleware<AuditMiddleware>(); app.UseExceptionHandler(); app.MapControllers(); AuditMiddleware бросил исключение. Что получит клиент в production?"
    options:
      - "500 с пустым телом — исключение вылетело до обработчика ошибок"
      - "500 в формате ProblemDetails"
      - "200"
      - "Сервер завершит работу"
    explain: |
      `UseExceptionHandler` ловит исключения только звеньев, идущих после него. Исключение из `AuditMiddleware` дошло до сервера, и тот ответил пустым 500.
```

```quiz
id: test-handler-false
type: choice
part: "Исключения в веб-приложении"
prompt: Что означает false, возвращённое из IExceptionHandler.TryHandleAsync?
options:
  - "Этот обработчик исключение не обработал — нужно спросить следующий"
  - "Исключение нужно проигнорировать и вернуть 200"
  - "Обработка провалилась, сервер завершится"
  - "Ответ уже отправлен клиенту"
answer: 0
explain: |
  `false` — «не моё». Если ни один обработчик не вернул `true`, срабатывает ответ по умолчанию — 500.
```

```quiz
id: test-dev-page
type: choice
part: "Исключения в веб-приложении"
prompt: Почему страницу исключений разработчика не включают в production?
options:
  - "Она показывает стек, заголовки и другие внутренние подробности — это утечка информации"
  - "Она слишком медленная"
  - "Она не работает без базы данных"
  - "Её нельзя выключить в Development"
answer: 0
explain: |
  В production клиент получает общий ответ, а подробности — в логе.
```

```quiz
id: test-expected-error
type: choice
part: "Исключения в веб-приложении"
prompt: Какую ситуацию разумнее вернуть результатом операции, а не бросать исключение?
options:
  - "Товара нет на складе при оформлении заказа"
  - "База данных недоступна"
  - "NullReferenceException из-за ошибки в коде"
  - "Закончилась память"
answer: 0
explain: |
  Нехватка товара — обычный исход, который бизнес ожидает и обрабатывает. Остальные случаи — сбои, которых в нормальной работе быть не должно.
```

```quiz
id: test-catch-order
type: find-bug
part: "Исключения в веб-приложении"
prompt: Код обработчика не компилируется. Какие строки участвуют в ошибке?
code: |
  try
  {
      await next(context);
  }
  catch (Exception)
  {
      context.Response.StatusCode = 500;
  }
  catch (KeyNotFoundException)
  {
      context.Response.StatusCode = 404;
  }
answer: [5, 9]
explain: |
  `catch (Exception)` ловит всё, и блок `catch (KeyNotFoundException)` после него недостижим — ошибка CS0160 в строке 9. Исправление — поменять блоки местами: более конкретное исключение ловится раньше общего.
```

```quiz
id: test-title-detail
type: choice
part: "ProblemDetails"
prompt: Чем в ProblemDetails title отличается от detail?
options:
  - "title — общее описание вида ошибки, detail — описание конкретного случая"
  - "title — для пользователя, detail — стек исключения"
  - "Это синонимы"
  - "title — код ошибки, detail — сообщение"
answer: 0
explain: |
  «Not Found» одинаков для всех ненайденных ресурсов, а «Order 42 was not found.» — про этот запрос.
```

```quiz
id: test-traceid
type: choice
part: "ProblemDetails"
prompt: Зачем в ответ об ошибке добавляют traceId?
options:
  - "Чтобы по нему найти в логах все записи этого запроса"
  - "Чтобы клиент мог повторить запрос"
  - "Для аутентификации"
  - "Чтобы браузер кэшировал ответ"
answer: 0
explain: |
  Пользователь присылает `traceId` в поддержку, а разработчик находит по нему полное исключение в логе.
```

```quiz
id: test-validation-problem
type: choice
part: "ProblemDetails"
prompt: Какой метод в minimal API вернёт 400 с расширением errors (поле → сообщения)?
options:
  - "Results.ValidationProblem(errors)"
  - "Results.NotFound(errors)"
  - "Results.Ok(errors)"
  - "Results.Redirect(errors)"
answer: 0
explain: |
  `ValidationProblem` формирует `ValidationProblemDetails` со статусом 400 и словарём ошибок.
```

```quiz
id: test-add-problem-details
type: choice
part: "ProblemDetails"
prompt: Что даёт вызов builder.Services.AddProblemDetails()?
options:
  - "Регистрирует службу, через которую UseExceptionHandler и UseStatusCodePages пишут ответы в формате ProblemDetails"
  - "Включает страницу разработчика в production"
  - "Отключает логирование исключений"
  - "Добавляет валидацию моделей"
answer: 0
explain: |
  После регистрации `IProblemDetailsService` пустые ответы об ошибках получают тело в стандартном формате.
```

```quiz
id: test-403-401
type: choice
part: "Коды состояния ошибок"
prompt: Пользователь вошёл в систему, но пытается удалить чужой заказ. Какой код ответа?
options:
  - "403 Forbidden"
  - "401 Unauthorized"
  - "404 Not Found"
  - "409 Conflict"
answer: 0
explain: |
  401 — «не знаю, кто ты» (нет или недействителен токен). 403 — «знаю, но нельзя».
variants:
  - prompt: Запрос пришёл без токена к конечной точке, требующей входа. Какой код ответа?
    options:
      - "401 Unauthorized"
      - "403 Forbidden"
      - "404 Not Found"
      - "409 Conflict"
    explain: |
      401 — клиент не аутентифицирован. 403 было бы, если бы пользователь был известен, но не имел прав.
```

```quiz
id: test-4xx-retry
type: choice
part: "Коды состояния ошибок"
prompt: Клиент получил 400 Bad Request. Поможет ли повторить тот же запрос через минуту?
options:
  - "Нет — ошибка в самом запросе, нужно его исправить"
  - "Да — сервер мог быть перегружен"
  - "Да, если повторить три раза"
  - "Только если сменить HTTP-метод на GET"
answer: 0
explain: |
  4xx — ошибка клиента. Повтор без изменений даст тот же ответ. Повторять имеет смысл при 5xx и 429 (после паузы).
```

```quiz
id: test-500-leak
type: choice
part: "Коды состояния ошибок"
prompt: Что должен содержать ответ 500 в production?
options:
  - "Общий title и traceId, без сообщения и стека исключения"
  - "Полный стек исключения для удобства клиента"
  - "Текст SQL-запроса, который упал"
  - "Строку подключения к базе"
answer: 0
explain: |
  Подробности остаются в логе на сервере, клиенту — только то, что поможет найти запись.
```

```quiz
id: test-service-http
type: choice
part: "Коды состояния ошибок"
prompt: Почему сервис заказов возвращает Error.NotFound, а не сразу код 404?
options:
  - "Сервис не должен зависеть от HTTP: перевод исходов в коды собран в слое API"
  - "Числа нельзя возвращать из методов"
  - "404 не существует в .NET"
  - "Так быстрее работает"
answer: 0
explain: |
  Тот же сервис может вызываться из фоновой задачи или очереди, где HTTP-кодов нет. Перевод в одном месте проще поддерживать.
```

```quiz
id: test-aborted
type: choice
part: "Коды состояния ошибок"
level: middle
prompt: "В логах сотни ошибок OperationCanceledException с HttpContext.RequestAborted. Что они означают?"
options:
  - "Клиенты закрывали соединение до ответа — это не ошибка сервера, их стоит логировать на низком уровне"
  - "Сервер падает под нагрузкой"
  - "База данных отклоняет запросы"
  - "Ошибка в маршрутизации"
answer: 0
explain: |
  `RequestAborted` отменяется, когда клиент уходит. Такие случаи отфильтровывают, чтобы они не засоряли мониторинг.
```

```quiz
id: test-exception-filter
type: choice
part: "Коды состояния ошибок"
level: middle
prompt: Чем IExceptionFilter в MVC уступает UseExceptionHandler для единой обработки ошибок?
options:
  - "Фильтр ловит исключения только из действий и фильтров MVC, а не из middleware и minimal API"
  - "Фильтр не умеет менять код ответа"
  - "Фильтр работает только в Development"
  - "Фильтр вызывается после отправки ответа"
answer: 0
explain: |
  `UseExceptionHandler` стоит в начале конвейера и ловит всё, что ниже, включая middleware и minimal API.
```

::::
