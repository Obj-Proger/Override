---
id: aspnet.basics.middleware
title: Конвейер middleware
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 3
requires: [aspnet.basics.host-di]
quickCheck: [use-vs-run, pipeline-order, auth-order, scoped-in-middleware]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-crosscut
type: choice
prompt: Каждый запрос нужно залогировать, измерить его время и проверить API-ключ. Где разумнее это сделать?
options:
  - "Один раз в общем звене, через которое проходит каждый запрос"
  - "В начале каждого обработчика"
  - "В базе данных"
  - "В браузере клиента"
answer: 0
explain: |
  Сквозные задачи выносят в звенья конвейера — middleware. Каждое из них видит все запросы и ответы.
```

::::

::::part Как устроен конвейер

### Цепочка звеньев

Запрос в ASP.NET Core проходит через **конвейер** — цепочку компонентов **middleware**. Каждый компонент получает `HttpContext` и решает:

- сделать что-то **до** следующего звена (прочитать заголовки, засечь время);
- **передать** запрос дальше — вызвать `next`;
- сделать что-то **после**, когда ответ возвращается обратно (записать в лог время, добавить заголовок);
- или **не передавать** запрос дальше и ответить самому — **короткое замыкание** (short-circuit).

Похоже на матрёшку: запрос идёт внутрь через все звенья до обработчика, ответ — наружу в обратном порядке.

```csharp
app.Use(async (context, next) =>
{
    var started = Stopwatch.GetTimestamp();
    await next(context);  // всё, что дальше по конвейеру
    var ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    logger.LogInformation("{Path} — {Ms} мс", context.Request.Path, ms);
});
```

### Use, Run и Map

- **`app.Use`** — звено, которое может вызвать следующее.
- **`app.Run`** — **конечное** звено: следующего у него нет, всё, что зарегистрировано после `Run`, никогда не выполнится.
- **`app.Map("/admin", branch => …)`** — ответвление: запросы с этим префиксом пути идут в отдельный конвейер. `MapWhen` ветвит по любому условию, `UseWhen` — ветвит, а потом возвращается в основной конвейер.

```csharp
app.Use(async (context, next) =>
{
    Console.WriteLine("1 до");
    await next(context);
    Console.WriteLine("1 после");
});
app.Run(async context =>
{
    Console.WriteLine("обработчик");
    await context.Response.WriteAsync("Привет");
});
// 1 до → обработчик → 1 после
```

### Нельзя менять начатый ответ

Как только тело ответа начало отправляться клиенту, код состояния и заголовки уже ушли по сети. Изменить их после этого нельзя — будет исключение. Проверить можно через `context.Response.HasStarted`. Поэтому заголовки добавляют **до** `await next(...)` или через `context.Response.OnStarting(...)`.

```quiz
id: use-vs-run
type: choice
prompt: Чем app.Run отличается от app.Use?
options:
  - "Run — конечное звено без следующего, Use может передать запрос дальше через next"
  - "Run запускает приложение, Use — регистрирует сервис"
  - "Run выполняется после ответа, Use — до"
  - "Ничем"
answer: 0
explain: |
  Звенья после `app.Run` никогда не получат запрос. Не путайте с `app.Run()` без аргументов — он запускает само приложение.
variants:
  - prompt: Middleware не вызвал next и сразу записал ответ 401. Что произойдёт со звеньями дальше по конвейеру?
    options:
      - "Они не выполнятся — это короткое замыкание конвейера"
      - "Они выполнятся после записи ответа"
      - "Будет исключение"
      - "Они выполнятся в обратном порядке"
    answer: 0
    explain: |
      Так работают проверки доступа, кеш ответов и отдача статических файлов: ответили сами, дальше не пустили.
```

```quiz
id: order-output
type: output
prompt: Что выведется в консоль при запросе? Введите строки через пробел.
code: |
  app.Use(async (context, next) =>
  {
      Console.Write("A ");
      await next(context);
      Console.Write("a ");
  });
  app.Use(async (context, next) =>
  {
      Console.Write("B ");
      await next(context);
      Console.Write("b ");
  });
  app.Run(async context => Console.Write("H "));
answer: "A B H b a"
explain: |
  Запрос проходит звенья по порядку регистрации, а код после `await next` выполняется на обратном пути — в обратном порядке.
```

```quiz
id: has-started
type: choice
prompt: Middleware после await next(context) пытается установить заголовок ответа, но падает с исключением. Почему?
options:
  - "Ответ уже начал отправляться: заголовки ушли клиенту, менять их поздно"
  - "Заголовки можно ставить только в контроллере"
  - "После next контекст уничтожается"
  - "У middleware нет доступа к ответу"
answer: 0
explain: |
  Проверка — `context.Response.HasStarted`. Заголовки ставят до вызова `next` или через `Response.OnStarting`.
```

::::

::::part Порядок middleware

### Порядок важен

Звенья выполняются в порядке регистрации, поэтому порядок в `Program.cs` — часть логики. Типичный конвейер:

```csharp
app.UseExceptionHandler("/error");  // 1. ловит исключения всех следующих звеньев
app.UseHsts();
app.UseHttpsRedirection();          // 2. http → https
app.UseStaticFiles();               // 3. отдаёт файлы и замыкает конвейер
app.UseRouting();                   // 4. выбирает конечную точку
app.UseCors();                      // 5. CORS — после маршрутизации, до авторизации
app.UseAuthentication();            // 6. кто пользователь
app.UseAuthorization();             // 7. можно ли ему
app.MapControllers();               // 8. конечные точки
```

Почему именно так:

- **Обработчик исключений первым** — он оборачивает всё, что после него, и видит любые их исключения. Поставленный в конце, он ничего не поймает.
- **Статические файлы до аутентификации** — картинки и стили не тратят время на проверку токена (если они публичные).
- **Аутентификация до авторизации** — чтобы решить, можно ли, надо сначала узнать, кто это. Наоборот — у авторизации всегда «анонимный» пользователь.
- **`UseRouting` до авторизации** — авторизации нужно знать, какая конечная точка выбрана и какие у неё атрибуты `[Authorize]`.

В minimal hosting (`WebApplication`) `UseRouting` и подключение конечных точек добавляются автоматически, если их не указать, — но порядок остальных звеньев остаётся на вас.

```quiz
id: pipeline-order
type: choice
prompt: Почему UseExceptionHandler ставят первым в конвейере?
options:
  - "Он может поймать исключения только тех звеньев, которые выполняются после него"
  - "Так он работает быстрее"
  - "Иначе не запустится Kestrel"
  - "Порядок не важен"
answer: 0
explain: |
  Обработчик оборачивает вызов `next` в `try/catch`. Звенья перед ним в этот `try` не попадают.
variants:
  - prompt: Почему UseStaticFiles обычно стоит до UseAuthentication?
    options:
      - "Публичные файлы отдаются сразу, без лишней проверки пользователя"
      - "Аутентификация ломает отдачу файлов"
      - "Иначе файлы не найдутся"
      - "Это обязательное требование фреймворка"
    answer: 0
    explain: |
      `UseStaticFiles` замыкает конвейер, если нашёл файл, — дальше запрос не идёт.
```

```quiz
id: auth-order
type: choice
prompt: "Конвейер: app.UseAuthorization(); app.UseAuthentication(); — в таком порядке. Что произойдёт с запросом с правильным токеном к [Authorize]-методу?"
options:
  - "Ответ 401: в момент авторизации пользователь ещё не определён"
  - "Всё сработает, порядок не важен"
  - "Ответ 200, но без данных пользователя"
  - "Исключение при запуске"
answer: 0
explain: |
  Аутентификация заполняет `HttpContext.User`. Авторизация, выполненная раньше, видит анонимного пользователя и отказывает.
```

::::

::::part Свой middleware

### Класс middleware

Звено можно оформить классом — с конструктором, принимающим `RequestDelegate next`, и методом `InvokeAsync`:

```csharp
public class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var started = Stopwatch.GetTimestamp();
        await next(context);
        logger.LogInformation("{Method} {Path} → {Status} за {Ms} мс",
            context.Request.Method, context.Request.Path, context.Response.StatusCode,
            Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }
}

app.UseMiddleware<RequestTimingMiddleware>();
```

### Зависимости в middleware

Экземпляр такого класса создаётся **один раз** при сборке конвейера и обслуживает все запросы — фактически это singleton. Поэтому:

- в **конструктор** — только singleton-зависимости (логгер, настройки);
- **scoped**-сервисы (например, `DbContext`) — **параметрами `InvokeAsync`**: фреймворк передаёт их из области текущего запроса.

```csharp
public async Task InvokeAsync(HttpContext context, AppDbContext db) { ... }
```

### Middleware или фильтр

Middleware видит **все** запросы, но ничего не знает о контроллерах и моделях. **Фильтры** MVC (`IActionFilter`, `IExceptionFilter`) работают только для контроллеров и видят аргументы метода и результат действия. Логирование, CORS, сжатие — middleware; проверка модели или аудит конкретных действий — фильтры.

```quiz
id: scoped-in-middleware
type: choice
prompt: Middleware-класс должен писать в базу через AppDbContext (Scoped). Как его получить?
options:
  - "Параметром метода InvokeAsync"
  - "Параметром конструктора middleware"
  - "Создать через new в конструкторе"
  - "Зарегистрировать AppDbContext как Singleton"
answer: 0
explain: |
  Конструктор вызывается один раз на всё приложение — scoped-сервис в нём превратился бы в захваченную зависимость. Параметры `InvokeAsync` разрешаются для каждого запроса.
variants:
  - prompt: Сколько раз создаётся экземпляр middleware-класса, подключённого через app.UseMiddleware<T>()?
    options:
      - "Один раз при сборке конвейера"
      - "На каждый запрос"
      - "На каждый вызов next"
      - "Никогда, методы статические"
    answer: 0
    explain: |
      Поэтому состояние в полях такого класса общее для всех запросов, а scoped-зависимости передают через `InvokeAsync`.
```

```quiz
id: filter-vs-middleware
type: choice
prompt: Где удобнее реализовать проверку, которой нужны аргументы конкретного метода контроллера?
options:
  - "В фильтре действия (action filter)"
  - "В middleware перед UseRouting"
  - "В Program.cs до Build()"
  - "В конструкторе контроллера"
answer: 0
explain: |
  Фильтры MVC видят аргументы и результат действия. Middleware работает на уровне HTTP и про контроллеры не знает.
```

:::level middle

### IMiddleware

Если middleware реализует интерфейс `IMiddleware` и зарегистрирован в контейнере (`AddScoped<MyMiddleware>()`), фабрика создаёт его **из контейнера на каждый запрос** с учётом времени жизни — тогда scoped-зависимости можно брать в конструкторе.

### Как строится конвейер

`app.Use` регистрирует функцию `Func<RequestDelegate, RequestDelegate>`: получает следующее звено и возвращает новое, которое его оборачивает. При сборке функции применяются **с конца**: последнее звено оборачивает конечный обработчик, предпоследнее — результат, и так до первого. Получается один `RequestDelegate`, вызывающий всю цепочку.

```quiz
id: imiddleware
type: choice
level: middle
prompt: Чем middleware, реализующий IMiddleware и зарегистрированный как Scoped, отличается от обычного middleware-класса?
options:
  - "Он создаётся из контейнера на каждый запрос, поэтому scoped-зависимости можно принимать в конструкторе"
  - "Он выполняется после ответа"
  - "Он не может вызвать next"
  - "Ничем"
answer: 0
explain: |
  Обычный класс создаётся один раз. `IMiddleware` получается через фабрику с учётом времени жизни регистрации.
```

:::

::::

::::practice

```quiz
id: pipeline-task
type: code
lang: csharp
prompt: |
  Соберите конвейер так же, как это делает ASP.NET Core. Каждый компонент — функция `Func<Handler, Handler>`: получает следующее звено и возвращает новое. Метод `Build` должен вернуть один `Handler`, который вызывает компоненты **в порядке списка**, а последний передаёт управление в `terminal`.
starter: |
  public class Ctx
  {
      public string Path { get; set; } = "/";
      public int StatusCode { get; set; } = 200;
      public List<string> Log { get; } = new();
  }

  public delegate Task Handler(Ctx ctx);

  public static class Pipeline
  {
      public static Handler Build(List<Func<Handler, Handler>> components, Handler terminal)
      {
      }
  }
tests: |
  Func<Handler, Handler> Wrap(string name) => next => async ctx =>
  {
      ctx.Log.Add(name + ">");
      await next(ctx);
      ctx.Log.Add("<" + name);
  };
  Handler end = ctx => { ctx.Log.Add("end"); return Task.CompletedTask; };

  var ctx1 = new Ctx();
  await Pipeline.Build(new List<Func<Handler, Handler>> { Wrap("A"), Wrap("B") }, end)(ctx1);
  Assert.Equal(new List<string> { "A>", "B>", "end", "<B", "<A" }, ctx1.Log);

  Func<Handler, Handler> guard = next => ctx =>
  {
      if (ctx.Path.StartsWith("/admin")) { ctx.StatusCode = 403; return Task.CompletedTask; }
      return next(ctx);
  };
  var ctx2 = new Ctx { Path = "/admin/users" };
  await Pipeline.Build(new List<Func<Handler, Handler>> { Wrap("A"), guard, Wrap("B") }, end)(ctx2);
  Assert.Equal(403, ctx2.StatusCode);
  Assert.Equal(new List<string> { "A>", "<A" }, ctx2.Log);

  var ctx3 = new Ctx();
  await Pipeline.Build(new List<Func<Handler, Handler>>(), end)(ctx3);
  Assert.Equal(new List<string> { "end" }, ctx3.Log);
solution: |
  public class Ctx
  {
      public string Path { get; set; } = "/";
      public int StatusCode { get; set; } = 200;
      public List<string> Log { get; } = new();
  }

  public delegate Task Handler(Ctx ctx);

  public static class Pipeline
  {
      public static Handler Build(List<Func<Handler, Handler>> components, Handler terminal)
      {
          var app = terminal;
          for (int i = components.Count - 1; i >= 0; i--)
              app = components[i](app);
          return app;
      }
  }
explain: |
  Собирать нужно с конца: последний компонент оборачивает `terminal`, предыдущий — то, что получилось, и так до первого. Тогда при вызове первым сработает первый компонент. Именно так `ApplicationBuilder.Build()` превращает список `app.Use(...)` в один `RequestDelegate`. Короткое замыкание — это просто компонент, который не вызвал `next`.
variants:
  - prompt: |
      Соберите конвейер с ответвлениями по пути. Каждый элемент списка — компонент `Func<Handler, Handler>` и необязательный префикс пути. Компонент с префиксом работает только для запросов, чей `Path` начинается с префикса; для остальных запрос идёт сразу к следующему звену, минуя компонент. Компонент без префикса (`null`) работает всегда. Звенья вызываются в порядке списка, последнее передаёт управление в `terminal`.
    starter: |
      public class Ctx
      {
          public string Path { get; set; } = "/";
          public int StatusCode { get; set; } = 200;
          public List<string> Log { get; } = new();
      }

      public delegate Task Handler(Ctx ctx);

      public static class Pipeline
      {
          public static Handler Build(List<(string? Prefix, Func<Handler, Handler> Component)> components, Handler terminal)
          {
          }
      }
    tests: |
      Func<Handler, Handler> Wrap(string name) => next => async ctx =>
      {
          ctx.Log.Add(name + ">");
          await next(ctx);
          ctx.Log.Add("<" + name);
      };
      Handler end = ctx => { ctx.Log.Add("end"); return Task.CompletedTask; };
      var list = new List<(string? Prefix, Func<Handler, Handler> Component)>
      {
          (null, Wrap("log")),
          ("/api", Wrap("auth")),
          ("/api/admin", Wrap("admin")),
      };
      var app = Pipeline.Build(list, end);

      var page = new Ctx { Path = "/about" };
      await app(page);
      Assert.Equal(new List<string> { "log>", "end", "<log" }, page.Log);

      var api = new Ctx { Path = "/api/orders" };
      await app(api);
      Assert.Equal(new List<string> { "log>", "auth>", "end", "<auth", "<log" }, api.Log);

      var admin = new Ctx { Path = "/api/admin/users" };
      await app(admin);
      Assert.Equal(new List<string> { "log>", "auth>", "admin>", "end", "<admin", "<auth", "<log" }, admin.Log);
    solution: |
      public class Ctx
      {
          public string Path { get; set; } = "/";
          public int StatusCode { get; set; } = 200;
          public List<string> Log { get; } = new();
      }

      public delegate Task Handler(Ctx ctx);

      public static class Pipeline
      {
          public static Handler Build(List<(string? Prefix, Func<Handler, Handler> Component)> components, Handler terminal)
          {
              var app = terminal;
              for (int i = components.Count - 1; i >= 0; i--)
              {
                  var (prefix, component) = components[i];
                  var next = app;
                  var wrapped = component(next);
                  app = prefix is null
                      ? wrapped
                      : ctx => ctx.Path.StartsWith(prefix) ? wrapped(ctx) : next(ctx);
              }
              return app;
          }
      }
    explain: |
      Компонент с префиксом оборачивается ещё одной проверкой: подходит путь — вызываем компонент, нет — сразу следующее звено. Это похоже на `UseWhen`: ответвление выполняется по условию и возвращается в основной конвейер. Важно сохранить `next` в локальную переменную до перезаписи `app`, иначе лямбда захватит уже новое значение.
```

```quiz
id: middleware-task
type: code
lang: csharp
prompt: |
  Напишите компонент обработки ошибок `ErrorHandler`: он вызывает следующее звено, а если оно бросило исключение — ставит `StatusCode = 500`, добавляет в `Log` строку `"error: <сообщение исключения>"` и не пробрасывает исключение. Но если ответ уже начал отправляться (`HasStarted == true`), изменить код нельзя — тогда исключение нужно пробросить дальше, сохранив стек.
starter: |
  public class Ctx
  {
      public int StatusCode { get; set; } = 200;
      public bool HasStarted { get; set; }
      public List<string> Log { get; } = new();
  }

  public delegate Task Handler(Ctx ctx);

  public static class Middlewares
  {
      public static Handler ErrorHandler(Handler next)
      {
      }
  }
tests: |
  Handler ok = ctx => { ctx.Log.Add("ok"); return Task.CompletedTask; };
  Handler fails = async ctx => { await Task.Yield(); throw new InvalidOperationException("нет заказа"); };
  Handler failsLate = ctx => { ctx.HasStarted = true; throw new TimeoutException("обрыв"); };

  var c1 = new Ctx();
  await Middlewares.ErrorHandler(ok)(c1);
  Assert.Equal(200, c1.StatusCode);
  Assert.Equal(new List<string> { "ok" }, c1.Log);

  var c2 = new Ctx();
  await Middlewares.ErrorHandler(fails)(c2);
  Assert.Equal(500, c2.StatusCode);
  Assert.Equal(new List<string> { "error: нет заказа" }, c2.Log);

  var c3 = new Ctx();
  await Assert.ThrowsAsync<TimeoutException>(() => Middlewares.ErrorHandler(failsLate)(c3));
  Assert.Equal(200, c3.StatusCode);
solution: |
  public class Ctx
  {
      public int StatusCode { get; set; } = 200;
      public bool HasStarted { get; set; }
      public List<string> Log { get; } = new();
  }

  public delegate Task Handler(Ctx ctx);

  public static class Middlewares
  {
      public static Handler ErrorHandler(Handler next) => async ctx =>
      {
          try
          {
              await next(ctx);
          }
          catch (Exception e) when (!ctx.HasStarted)
          {
              ctx.StatusCode = 500;
              ctx.Log.Add("error: " + e.Message);
          }
      };
  }
explain: |
  `await next(ctx)` внутри `try` ловит исключения всех следующих звеньев, в том числе асинхронные. Фильтр `when` не перехватывает исключение, если ответ уже пошёл, — оно летит дальше с исходным стеком. Так устроен `UseExceptionHandler`, и поэтому его ставят первым.
variants:
  - prompt: |
      Напишите компонент `ApiKey(next, key)`: он проверяет заголовок `X-Api-Key`. Запросы, чей `Path` начинается с `/health`, пропускаются без проверки. Если заголовка нет — `StatusCode = 401`, если значение не совпадает с `key` — `403`; в обоих случаях следующее звено не вызывается. Иначе запрос передаётся дальше.
    starter: |
      public class Ctx
      {
          public string Path { get; set; } = "/";
          public int StatusCode { get; set; } = 200;
          public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);
          public List<string> Log { get; } = new();
      }

      public delegate Task Handler(Ctx ctx);

      public static class Middlewares
      {
          public static Handler ApiKey(Handler next, string key)
          {
          }
      }
    tests: |
      Handler end = ctx => { ctx.Log.Add("end"); return Task.CompletedTask; };
      var app = Middlewares.ApiKey(end, "s3cret");

      var health = new Ctx { Path = "/health/ready" };
      await app(health);
      Assert.Equal(new List<string> { "end" }, health.Log);

      var none = new Ctx { Path = "/api/orders" };
      await app(none);
      Assert.Equal(401, none.StatusCode);
      Assert.Equal(0, none.Log.Count);

      var wrong = new Ctx { Path = "/api/orders" };
      wrong.Headers["X-Api-Key"] = "guess";
      await app(wrong);
      Assert.Equal(403, wrong.StatusCode);
      Assert.Equal(0, wrong.Log.Count);

      var good = new Ctx { Path = "/api/orders" };
      good.Headers["x-api-key"] = "s3cret";
      await app(good);
      Assert.Equal(200, good.StatusCode);
      Assert.Equal(new List<string> { "end" }, good.Log);
    solution: |
      public class Ctx
      {
          public string Path { get; set; } = "/";
          public int StatusCode { get; set; } = 200;
          public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);
          public List<string> Log { get; } = new();
      }

      public delegate Task Handler(Ctx ctx);

      public static class Middlewares
      {
          public static Handler ApiKey(Handler next, string key) => ctx =>
          {
              if (ctx.Path.StartsWith("/health"))
                  return next(ctx);
              if (!ctx.Headers.TryGetValue("X-Api-Key", out var value))
              {
                  ctx.StatusCode = 401;
                  return Task.CompletedTask;
              }
              if (value != key)
              {
                  ctx.StatusCode = 403;
                  return Task.CompletedTask;
              }
              return next(ctx);
          };
      }
    explain: |
      Нет ключа — клиент не представился (401), неверный ключ — представился, но доступа нет (403). Не вызывая `next`, компонент замыкает конвейер. Проверки здоровья оставляют открытыми: их дёргает балансировщик без ключа.
```

::::

::::traps

- **Порядок регистрации — порядок выполнения**; на обратном пути — наоборот.
- **`app.Run(handler)` — конечное звено**, после него ничего не выполнится.
- **Обработчик исключений — первым**, иначе не поймает ошибки звеньев перед ним.
- **Аутентификация до авторизации**, маршрутизация — до авторизации.
- **После начала ответа заголовки и код не изменить** — `HasStarted`.
- **Middleware-класс создаётся один раз** — scoped-сервисы через параметры `InvokeAsync`.
- **Не вызвал `next`** — запрос дальше не пойдёт (короткое замыкание).

::::

::::summary

```quiz
id: middleware-recall
type: recall
prompt: Как работает конвейер middleware в ASP.NET Core?
answer: |
  **Конвейер:** цепочка звеньев; каждое получает HttpContext, может работать до и после `await next(context)` или замкнуть конвейер. Запрос — по порядку регистрации, ответ — в обратном.
  **Регистрация:** `Use` (может вызвать next), `Run` (конечное), `Map`/`MapWhen` (ветви), `UseWhen` (ветвь с возвратом).
  **Ответ:** после начала отправки (`Response.HasStarted`) заголовки и код не изменить; ставить до next или через `OnStarting`.
  **Порядок:** ExceptionHandler → HSTS/HttpsRedirection → StaticFiles → Routing → CORS → Authentication → Authorization → конечные точки.
  **Свой класс:** конструктор с `RequestDelegate next`, `InvokeAsync(HttpContext)`, `UseMiddleware<T>()`; создаётся один раз — scoped через параметры InvokeAsync.
  **Фильтры MVC** — для контроллеров (видят аргументы и результат), middleware — для всех запросов.
  **Middle:** `IMiddleware` — создаётся из контейнера на запрос; `Use` = `Func<RequestDelegate, RequestDelegate>`, сборка с конца в один делегат.
```

::::

::::test

```quiz
id: test-next
type: choice
part: "Как устроен конвейер"
prompt: Что делает вызов await next(context) внутри middleware?
options:
  - "Передаёт запрос следующему звену и ждёт, пока вся оставшаяся часть конвейера обработает его"
  - "Завершает обработку запроса"
  - "Повторяет текущий middleware"
  - "Отправляет ответ клиенту немедленно"
answer: 0
explain: |
  Код после `await next` выполняется, когда ответ возвращается по конвейеру обратно.
```

```quiz
id: test-short-circuit
type: choice
part: "Как устроен конвейер"
prompt: Что такое короткое замыкание конвейера?
options:
  - "Звено формирует ответ само и не вызывает следующее"
  - "Ошибка из-за бесконечного цикла в middleware"
  - "Вызов next дважды"
  - "Перезапуск приложения"
answer: 0
explain: |
  Так поступают отдача статических файлов, кеш ответов и проверки доступа.
```

```quiz
id: test-after-run
type: choice
part: "Как устроен конвейер"
prompt: "Код: app.Run(async c => await c.Response.WriteAsync(\"Hi\")); app.UseHttpsRedirection(); — что будет с перенаправлением на HTTPS?"
options:
  - "Оно никогда не выполнится: после конечного звена Run ничего не вызывается"
  - "Выполнится после записи ответа"
  - "Выполнится первым, порядок не важен"
  - "Приложение не соберётся"
answer: 0
explain: |
  `Run` не имеет следующего звена. Всё, что зарегистрировано после, недостижимо.
```

```quiz
id: test-map
type: choice
part: "Как устроен конвейер"
prompt: Что делает app.Map("/admin", branch => ...)?
options:
  - "Направляет запросы с путём, начинающимся на /admin, в отдельную ветку конвейера"
  - "Регистрирует контроллер Admin"
  - "Запрещает доступ к /admin"
  - "Перенаправляет на /admin все запросы"
answer: 0
explain: |
  Ветка — свой конвейер. В основной запрос из неё не возвращается (в отличие от `UseWhen`).
```

```quiz
id: test-onstarting
type: choice
part: "Как устроен конвейер"
prompt: Как надёжно добавить заголовок к ответу из middleware, если неизвестно, когда начнётся запись тела?
options:
  - "Через context.Response.OnStarting(...) — колбэк выполнится прямо перед отправкой заголовков"
  - "После await next(context)"
  - "В методе Dispose middleware"
  - "Никак"
answer: 0
explain: |
  После начала отправки менять заголовки поздно. `OnStarting` срабатывает ровно в последний подходящий момент.
```

```quiz
id: test-exception-first
type: choice
part: "Порядок middleware"
prompt: Обработчик исключений зарегистрирован последним, после MapControllers. Что будет при исключении в контроллере?
options:
  - "Обработчик его не поймает: контроллер выполняется раньше и не находится внутри обработчика"
  - "Поймает, порядок не важен"
  - "Контроллер не запустится"
  - "Исключение будет поймано дважды"
answer: 0
explain: |
  Обработчик может поймать только исключения звеньев, которые он вызывает через `next`, то есть зарегистрированных после него.
```

```quiz
id: test-routing-auth
type: choice
part: "Порядок middleware"
prompt: Почему UseRouting должен стоять до UseAuthorization?
options:
  - "Авторизации нужно знать выбранную конечную точку и её атрибуты [Authorize]"
  - "Маршрутизация шифрует запрос"
  - "Иначе не работает HTTPS"
  - "Это не важно"
answer: 0
explain: |
  Маршрутизация выбирает конечную точку и сохраняет её в контексте. Авторизация читает её метаданные.
```

```quiz
id: test-typical-order
type: parsons
part: "Порядок middleware"
prompt: Расставьте звенья конвейера в правильном порядке.
lines:
  - "app.UseExceptionHandler(\"/error\");"
  - "app.UseHttpsRedirection();"
  - "app.UseStaticFiles();"
  - "app.UseRouting();"
  - "app.UseAuthentication();"
  - "app.UseAuthorization();"
  - "app.MapControllers();"
explain: |
  Исключения ловятся первым звеном, статика отдаётся до проверки пользователя, «кто» определяется до «можно ли», а конечные точки — в самом конце.
```

```quiz
id: test-ctor-scoped
type: choice
part: "Свой middleware"
prompt: Что случится, если middleware-класс примет Scoped-сервис в конструкторе?
options:
  - "Сервис будет захвачен на всё время работы приложения — в Development это ошибка проверки областей"
  - "Сервис будет пересоздаваться на каждый запрос"
  - "Middleware будет создаваться на каждый запрос"
  - "Ничего плохого"
answer: 0
explain: |
  Экземпляр middleware-класса живёт всё время работы приложения. Scoped-сервисы принимают параметрами `InvokeAsync`.
```

```quiz
id: test-invoke
type: choice
part: "Свой middleware"
prompt: Какой метод вызывает фреймворк у middleware-класса для каждого запроса?
options:
  - "InvokeAsync(HttpContext context) (или Invoke)"
  - "HandleAsync(HttpRequest request)"
  - "Execute()"
  - "Run(HttpContext context)"
answer: 0
explain: |
  Это соглашение по имени: класс не обязан реализовывать интерфейс. Конструктор принимает `RequestDelegate next`.
```

```quiz
id: test-filter
type: choice
part: "Свой middleware"
prompt: Что из этого лучше сделать middleware, а не фильтром MVC?
options:
  - "Сжатие ответов для всех запросов, включая статические файлы"
  - "Проверку аргументов конкретного метода контроллера"
  - "Изменение результата конкретного действия"
  - "Аудит вызова метода с его параметрами"
answer: 0
explain: |
  Фильтры работают только для контроллеров и видят модели. Сквозная HTTP-логика — в middleware.
```

```quiz
id: test-imiddleware
type: choice
part: "Свой middleware"
level: middle
prompt: Как устроен app.Use на уровне типов?
options:
  - "Регистрирует функцию Func<RequestDelegate, RequestDelegate>, которая оборачивает следующее звено"
  - "Добавляет HttpContext в список"
  - "Создаёт новый поток на каждый запрос"
  - "Регистрирует сервис в контейнере"
answer: 0
explain: |
  При сборке функции применяются с конца, и получается один делегат, вызывающий всю цепочку.
```

```quiz
id: test-imiddleware-life
type: choice
part: "Свой middleware"
level: middle
prompt: Когда создаётся экземпляр middleware, реализующего IMiddleware и зарегистрированного как Transient?
options:
  - "На каждый запрос — фабрика берёт его из контейнера"
  - "Один раз при сборке конвейера"
  - "Один раз на пользователя"
  - "При первом исключении"
answer: 0
explain: |
  В отличие от обычных middleware-классов, `IMiddleware` получает экземпляр через `IMiddlewareFactory` с учётом времени жизни.
```

::::
