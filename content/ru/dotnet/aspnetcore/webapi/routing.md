---
id: aspnet.webapi.routing
title: Minimal API, контроллеры и маршрутизация
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 1
requires: [aspnet.basics.middleware]
quickCheck: [route-constraint, api-controller, actionresult, precedence]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-dispatch
type: choice
prompt: Приложение получило GET /api/orders/42. Как фреймворк понимает, какой код должен его обработать?
options:
  - "Сопоставляет метод и путь с шаблонами зарегистрированных маршрутов"
  - "Ищет файл orders/42 на диске"
  - "Вызывает все обработчики по очереди"
  - "Спрашивает базу данных"
answer: 0
explain: |
  Маршрутизация сравнивает запрос с шаблонами вроде `api/orders/{id}`, выбирает конечную точку и извлекает из пути значения параметров.
```

::::

::::part Маршрутизация и Minimal API

### Шаблоны маршрутов

**Маршрут** — шаблон пути и метод HTTP, связанные с обработчиком. Части шаблона:

- **литерал**: `api/orders` — должен совпасть буквально (без учёта регистра);
- **параметр**: `{id}` — любой один сегмент пути, значение попадает в параметр `id`;
- **ограничение**: `{id:int}`, `{id:guid}`, `{slug:minlength(3)}` — сегмент должен ему соответствовать, иначе маршрут **не подходит** (вернётся `404`, а не ошибка преобразования);
- **необязательный параметр**: `{page?}`, **значение по умолчанию**: `{page=1}`;
- **catch-all**: `{*path}` — остаток пути целиком, со слешами.

Ограничения нужны, чтобы различать маршруты, а не для проверки данных: `orders/{id:int}` и `orders/{slug}` могут сосуществовать.

### Minimal API

Обработчики регистрируются прямо в `Program.cs`:

```csharp
app.MapGet("/api/orders/{id:int}", async (int id, IOrderService orders) =>
{
    var order = await orders.Find(id);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

app.MapPost("/api/orders", async (CreateOrder request, IOrderService orders) =>
{
    var order = await orders.Create(request);
    return Results.Created($"/api/orders/{order.Id}", order);
});
```

Параметры обработчика заполняются автоматически: `id` — из маршрута, `CreateOrder` — из JSON-тела, `IOrderService` — из контейнера.

`Results.Ok`, `Results.NotFound`, `Results.Created`, `Results.NoContent`, `Results.BadRequest` формируют ответ с нужным кодом. `TypedResults` делают то же, но с точными типами, которые видны в OpenAPI и в тестах.

### Группы

Общий префикс и настройки выносят в группу:

```csharp
var orders = app.MapGroup("/api/orders").RequireAuthorization();
orders.MapGet("/", GetAll);
orders.MapGet("/{id:int}", GetById);
orders.MapPost("/", Create);
```

```quiz
id: route-constraint
type: choice
prompt: "Маршрут /api/orders/{id:int}. Что получит запрос GET /api/orders/abc?"
options:
  - "404 Not Found: ограничение не выполнено, маршрут не подошёл"
  - "400 Bad Request: id не число"
  - "Обработчик вызовется с id = 0"
  - "500 Internal Server Error"
answer: 0
explain: |
  Ограничения участвуют в выборе маршрута. Если сегмент не число, этот маршрут просто не рассматривается.
variants:
  - prompt: "Маршрут /files/{*path}. Что попадёт в path при запросе /files/docs/2026/report.pdf?"
    options:
      - "docs/2026/report.pdf"
      - "docs"
      - "report.pdf"
      - "Маршрут не подойдёт"
    answer: 0
    explain: |
      Catch-all-параметр забирает весь остаток пути, включая слеши.
```

```quiz
id: handler-params
type: choice
prompt: "Обработчик app.MapGet(\"/api/users/{id}\", (int id, IUserService users) => ...). Откуда берутся id и users?"
options:
  - "id — из маршрута, users — из контейнера зависимостей"
  - "Оба — из тела запроса"
  - "Оба — из query string"
  - "id — из заголовков, users — из конфигурации"
answer: 0
explain: |
  Minimal API смотрит на имя и тип параметра: совпадает с параметром маршрута — берёт из пути, зарегистрирован в контейнере — внедряет сервис.
```

```quiz
id: results-created
type: choice
prompt: Что вернуть из minimal API после успешного создания заказа?
options:
  - "Results.Created(\"/api/orders/42\", order)"
  - "Results.Ok() без тела"
  - "Results.NoContent()"
  - "Results.Redirect(\"/api/orders\")"
answer: 0
explain: |
  `Created` даёт код `201` и заголовок `Location` с адресом нового ресурса.
```

::::

::::part Контроллеры

### Контроллер API

Второй способ — классы-**контроллеры**:

```csharp
[ApiController]
[Route("api/[controller]")]  // api/orders
public class OrdersController(IOrderService orders) : ControllerBase
{
    [HttpGet("{id:int}")]    // GET api/orders/42
    public async Task<ActionResult<OrderDto>> Get(int id)
    {
        var order = await orders.Find(id);
        if (order is null)
            return NotFound();
        return order;        // неявно Ok(order)
    }

    [HttpPost]  // POST api/orders
    public async Task<ActionResult<OrderDto>> Create(CreateOrder request)
    {
        var order = await orders.Create(request);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }
}

builder.Services.AddControllers();
app.MapControllers();
```

- `ControllerBase` — база для API без представлений; методы-помощники `Ok`, `NotFound`, `BadRequest`, `NoContent`, `CreatedAtAction`.
- `[Route]` и `[HttpGet]` — **маршрутизация атрибутами**; `[controller]` заменяется именем класса без суффикса `Controller`.
- `ActionResult<T>` позволяет вернуть и данные типа `T`, и любой результат (`NotFound()`); тип `T` попадает в документацию OpenAPI. `IActionResult` — только результат, без информации о типе.
- `CreatedAtAction` строит `Location` по имени действия и параметрам маршрута.

Контроллер создаётся **на каждый запрос** (как transient), поэтому в его конструктор можно внедрять scoped-сервисы.

### Что даёт [ApiController]

- **Автоматический 400**: если модель не прошла валидацию, действие не вызывается, клиент получает `400` с описанием ошибок.
- **Источники параметров по умолчанию**: сложные типы — из тела, простые — из маршрута и query string.
- **Обязательная маршрутизация атрибутами.**
- Ошибки `4xx` возвращаются в формате **ProblemDetails**.

### Minimal API или контроллеры

**Minimal API** — меньше церемоний, чуть быстрее, хорош для небольших сервисов и микросервисов; с .NET 7–8 умеет фильтры, группы, валидацию через расширения. **Контроллеры** — привычная структура для больших API: фильтры MVC, соглашения, много готовых примеров. На собеседовании важно знать оба и уметь объяснить разницу.

```quiz
id: api-controller
type: choice
prompt: Что делает атрибут [ApiController] при невалидной модели в запросе?
options:
  - "Не вызывает действие и сразу возвращает 400 с описанием ошибок валидации"
  - "Вызывает действие, а ошибки кладёт в лог"
  - "Возвращает 500"
  - "Ничего, проверять нужно вручную"
answer: 0
explain: |
  Без `[ApiController]` пришлось бы в каждом действии проверять `ModelState.IsValid` вручную.
variants:
  - prompt: "Контроллер OrdersController помечен [Route(\"api/[controller]\")]. Какой у него базовый путь?"
    options:
      - "api/orders"
      - "api/orderscontroller"
      - "api/[controller]"
      - "orders/api"
    answer: 0
    explain: |
      `[controller]` заменяется именем класса без суффикса `Controller`.
```

```quiz
id: actionresult
type: choice
prompt: Зачем действию тип возврата ActionResult<OrderDto>, а не просто OrderDto?
options:
  - "Чтобы возвращать и данные, и результаты вроде NotFound() или BadRequest()"
  - "Чтобы действие работало быстрее"
  - "Без него контроллер не скомпилируется"
  - "Чтобы ответ был в XML"
answer: 0
explain: |
  `OrderDto` можно вернуть только с кодом `200`. `ActionResult<T>` разрешает оба варианта и сохраняет тип для документации.
```

```quiz
id: controller-lifetime
type: choice
prompt: Сколько живёт экземпляр контроллера?
options:
  - "Один запрос: контроллер создаётся заново для каждого запроса"
  - "Всё время работы приложения"
  - "Пока жива сессия пользователя"
  - "Один вызов конструктора на всех пользователей"
answer: 0
explain: |
  Поэтому поля контроллера не подходят для хранения общего состояния между запросами, а scoped-сервисы в конструкторе безопасны.
```

::::

::::part Выбор маршрута

### Приоритет

Если запросу подходят несколько маршрутов, побеждает **более конкретный**. Сегменты сравниваются слева направо:

1. литерал (`orders/new`) важнее параметра;
2. параметр с ограничением (`{id:int}`) важнее параметра без ограничения;
3. обычный параметр важнее catch-all (`{*path}`).

```csharp
app.MapGet("/orders/new", ...);       // GET /orders/new сюда
app.MapGet("/orders/{id:int}", ...);  // GET /orders/42 сюда
app.MapGet("/orders/{slug}", ...);    // GET /orders/summer-sale сюда
app.MapGet("/{*path}", ...);          // всё остальное
```

Порядок регистрации на выбор не влияет. Если два маршрута одинаково конкретны и оба подходят (например, `orders/{id}` и `orders/{code}` для одного метода), запрос завершится исключением `AmbiguousMatchException` — это ошибка проектирования API.

### Маршрутизация и конвейер

Маршрутизация — тоже middleware: `UseRouting` выбирает конечную точку и сохраняет её в `HttpContext`, а в конце конвейера она выполняется. Между ними звенья (авторизация, CORS) могут прочитать метаданные выбранной конечной точки — например, атрибут `[Authorize]` или `RequireAuthorization()`.

```quiz
id: precedence
type: choice
prompt: "Зарегистрированы маршруты /products/{id:int}, /products/{slug} и /products/top. Какой обработает GET /products/top?"
options:
  - "/products/top — литерал конкретнее параметра"
  - "/products/{slug}"
  - "/products/{id:int}"
  - "Будет AmbiguousMatchException"
answer: 0
explain: |
  Литеральный сегмент имеет наивысший приоритет. `{id:int}` не подходит вовсе, `{slug}` подходит, но он менее конкретен.
variants:
  - prompt: "Зарегистрированы маршруты /products/{id:int}, /products/{slug} и /products/top. Какой обработает GET /products/15?"
    options:
      - "/products/{id:int} — параметр с ограничением конкретнее обычного"
      - "/products/{slug}"
      - "/products/top"
      - "Будет AmbiguousMatchException"
    answer: 0
    explain: |
      Подходят оба параметрических маршрута, но ограничение делает `{id:int}` конкретнее.
```

```quiz
id: ambiguous
type: choice
prompt: "Зарегистрированы GET /users/{id} и GET /users/{name}. Что произойдёт при запросе GET /users/anna?"
options:
  - "Исключение AmbiguousMatchException: маршруты одинаково конкретны"
  - "Сработает первый зарегистрированный"
  - "Сработает последний зарегистрированный"
  - "404 Not Found"
answer: 0
explain: |
  Имена параметров не различают маршруты. Нужно ограничение (`{id:int}`) или разные литералы в пути.
```

:::level middle

### Генерация ссылок

Маршруты работают в обе стороны: по имени действия или маршрута и значениям параметров можно построить адрес — `CreatedAtAction`, `LinkGenerator.GetPathByName`. Так адреса в ответах не расходятся с реальными маршрутами при переименованиях.

### Фильтры конечных точек

В minimal API есть фильтры `AddEndpointFilter`: код до и после обработчика, с доступом к его аргументам — аналог фильтров действий MVC.

```quiz
id: endpoint-filter
type: choice
level: middle
prompt: Как в minimal API выполнить проверку с доступом к аргументам обработчика до его вызова?
options:
  - "Добавить фильтр конечной точки через AddEndpointFilter"
  - "Только через middleware до UseRouting"
  - "Это возможно только в контроллерах"
  - "Через атрибут [ApiController]"
answer: 0
explain: |
  Фильтр получает контекст вызова с аргументами и может вернуть результат, не вызывая обработчик.
```

:::

::::

::::practice

```quiz
id: match-task
type: code
lang: csharp
prompt: |
  Допишите метод `Match`: он сопоставляет путь запроса с шаблоном маршрута и возвращает словарь значений параметров или `null`, если путь не подходит. Сегменты разделены `/`, пустые (по краям) пропускаются. Шаблон состоит из литералов (сравнение без учёта регистра), параметров `{name}` и параметров с ограничением `{name:int}` (сегмент — целое число, `int.TryParse`). Число сегментов должно совпадать.
starter: |
  public static class RouteMatcher
  {
      public static Dictionary<string, string>? Match(string template, string path)
      {
      }
  }
tests: |
  var m = RouteMatcher.Match("/api/orders/{id:int}", "/API/Orders/42");
  Assert.NotNull(m);
  Assert.Equal("42", m!["id"]);
  Assert.Null(RouteMatcher.Match("/api/orders/{id:int}", "/api/orders/abc"));
  Assert.Null(RouteMatcher.Match("/api/orders/{id:int}", "/api/orders"));
  Assert.Null(RouteMatcher.Match("/api/orders/{id:int}", "/api/orders/42/items"));
  var u = RouteMatcher.Match("/users/{userId}/posts/{slug}", "/users/anna/posts/hello-world/");
  Assert.Equal("anna", u!["userId"]);
  Assert.Equal("hello-world", u["slug"]);
  Assert.Null(RouteMatcher.Match("/users/{userId}/posts", "/users/anna/comments"));
  Assert.Equal(0, RouteMatcher.Match("/health", "/health")!.Count);
solution: |
  public static class RouteMatcher
  {
      public static Dictionary<string, string>? Match(string template, string path)
      {
          var parts = template.Split('/', StringSplitOptions.RemoveEmptyEntries);
          var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
          if (parts.Length != segments.Length)
              return null;

          var values = new Dictionary<string, string>();
          for (int i = 0; i < parts.Length; i++)
          {
              var part = parts[i];
              var segment = segments[i];
              if (part.StartsWith('{') && part.EndsWith('}'))
              {
                  var inner = part[1..^1];
                  var colon = inner.IndexOf(':');
                  var name = colon < 0 ? inner : inner[..colon];
                  if (colon >= 0 && inner[(colon + 1)..] == "int" && !int.TryParse(segment, out _))
                      return null;
                  values[name] = segment;
              }
              else if (!string.Equals(part, segment, StringComparison.OrdinalIgnoreCase))
                  return null;
          }
          return values;
      }
  }
explain: |
  Литералы сравниваются без учёта регистра, параметры забирают сегмент целиком, а ограничение `int` отбрасывает маршрут, если сегмент не число. Поэтому `/api/orders/abc` даёт `null` — во фреймворке это означает «маршрут не подошёл», а не ошибку преобразования.
variants:
  - prompt: |
      Допишите метод `Match`: он сопоставляет путь с шаблоном и возвращает словарь параметров или `null`. Сегменты разделены `/`, пустые пропускаются. Шаблон: литералы (без учёта регистра), параметры `{name}`, необязательный параметр `{name?}` — только последним (если сегмента нет, параметр в словарь не попадает) и catch-all `{*name}` — только последним, забирает остаток пути через `/` (может быть пустым — тогда значение `""`).
    starter: |
      public static class RouteMatcher
      {
          public static Dictionary<string, string>? Match(string template, string path)
          {
          }
      }
    tests: |
      var f = RouteMatcher.Match("/files/{*path}", "/files/docs/2026/report.pdf");
      Assert.Equal("docs/2026/report.pdf", f!["path"]);
      Assert.Equal("", RouteMatcher.Match("/files/{*path}", "/files")!["path"]);
      var p1 = RouteMatcher.Match("/blog/{page?}", "/Blog/3");
      Assert.Equal("3", p1!["page"]);
      var p0 = RouteMatcher.Match("/blog/{page?}", "/blog");
      Assert.False(p0!.ContainsKey("page"));
      Assert.Null(RouteMatcher.Match("/blog/{page?}", "/blog/3/4"));
      Assert.Null(RouteMatcher.Match("/blog/{page?}", "/news"));
      var u = RouteMatcher.Match("/users/{id}/{*rest}", "/users/7/a/b");
      Assert.Equal("7", u!["id"]);
      Assert.Equal("a/b", u["rest"]);
      Assert.Null(RouteMatcher.Match("/users/{id}", "/users"));
    solution: |
      public static class RouteMatcher
      {
          public static Dictionary<string, string>? Match(string template, string path)
          {
              var parts = template.Split('/', StringSplitOptions.RemoveEmptyEntries);
              var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
              var values = new Dictionary<string, string>();

              for (int i = 0; i < parts.Length; i++)
              {
                  var part = parts[i];
                  if (part.StartsWith("{*"))
                  {
                      values[part[2..^1]] = string.Join('/', segments.Skip(i));
                      return values;
                  }
                  if (part.StartsWith('{') && part.EndsWith("?}"))
                  {
                      if (i < segments.Length)
                          values[part[1..^2]] = segments[i];
                      return segments.Length <= i + 1 ? values : null;
                  }
                  if (i >= segments.Length)
                      return null;
                  if (part.StartsWith('{'))
                      values[part[1..^1]] = segments[i];
                  else if (!string.Equals(part, segments[i], StringComparison.OrdinalIgnoreCase))
                      return null;
              }
              return parts.Length == segments.Length ? values : null;
          }
      }
    explain: |
      Catch-all завершает сопоставление: всё, что осталось, склеивается обратно через `/`. Необязательный параметр тоже стоит последним: сегмента может не быть, но лишних сегментов после него быть не должно. Остальные части требуют ровно одного сегмента.
```

```quiz
id: precedence-task
type: code
lang: csharp
prompt: |
  Допишите метод `Pick`: из шаблонов маршрутов выберите самый конкретный, который подходит к пути, или `null`. Все шаблоны и пути без catch-all, сегменты через `/`, пустые пропускаются, число сегментов должно совпадать. Части: литерал (без учёта регистра), `{name:int}` (сегмент — целое число), `{name}`. Конкретность сравнивается по сегментам **слева направо**: литерал лучше `{x:int}`, а тот лучше `{x}`; первый различающийся сегмент решает. Если два подходящих шаблона одинаково конкретны — бросьте `InvalidOperationException` (неоднозначность).
starter: |
  public static class RouteSelector
  {
      public static string? Pick(List<string> templates, string path)
      {
      }
  }
tests: |
  var routes = new List<string> { "/products/{slug}", "/products/{id:int}", "/products/top", "/products/{id:int}/reviews" };
  Assert.Equal("/products/top", RouteSelector.Pick(routes, "/products/TOP"));
  Assert.Equal("/products/{id:int}", RouteSelector.Pick(routes, "/products/15"));
  Assert.Equal("/products/{slug}", RouteSelector.Pick(routes, "/products/summer-sale"));
  Assert.Equal("/products/{id:int}/reviews", RouteSelector.Pick(routes, "/products/15/reviews"));
  Assert.Null(RouteSelector.Pick(routes, "/orders/15"));
  Assert.Equal("/a/b/{x}", RouteSelector.Pick(new List<string> { "/a/{x}/c", "/a/b/{x}" }, "/a/b/c"));
  Assert.Throws<InvalidOperationException>(() => RouteSelector.Pick(new List<string> { "/users/{id}", "/users/{name}" }, "/users/anna"));
solution: |
  public static class RouteSelector
  {
      public static string? Pick(List<string> templates, string path)
      {
          var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
          string? best = null;
          int[]? bestRank = null;
          bool tie = false;

          foreach (var template in templates)
          {
              var rank = Rank(template, segments);
              if (rank is null)
                  continue;
              int cmp = bestRank is null ? -1 : Compare(rank, bestRank);
              if (cmp < 0)
              {
                  best = template;
                  bestRank = rank;
                  tie = false;
              }
              else if (cmp == 0)
                  tie = true;
          }

          if (tie)
              throw new InvalidOperationException("Ambiguous routes.");
          return best;
      }

      // 0 — литерал, 1 — параметр с int, 2 — параметр; null — не подходит.
      private static int[]? Rank(string template, string[] segments)
      {
          var parts = template.Split('/', StringSplitOptions.RemoveEmptyEntries);
          if (parts.Length != segments.Length)
              return null;
          var rank = new int[parts.Length];
          for (int i = 0; i < parts.Length; i++)
          {
              var part = parts[i];
              if (part.EndsWith(":int}"))
              {
                  if (!int.TryParse(segments[i], out _))
                      return null;
                  rank[i] = 1;
              }
              else if (part.StartsWith('{'))
                  rank[i] = 2;
              else if (string.Equals(part, segments[i], StringComparison.OrdinalIgnoreCase))
                  rank[i] = 0;
              else
                  return null;
          }
          return rank;
      }

      private static int Compare(int[] a, int[] b)
      {
          for (int i = 0; i < a.Length; i++)
              if (a[i] != b[i])
                  return a[i].CompareTo(b[i]);
          return 0;
      }
  }
explain: |
  Каждому подходящему шаблону сопоставляется «оценка» по сегментам, и оценки сравниваются лексикографически: первый различающийся сегмент решает. Поэтому `/a/b/{x}` побеждает `/a/{x}/c` — литерал на второй позиции. Равные оценки у двух подходящих маршрутов — та самая неоднозначность, на которой ASP.NET Core бросает `AmbiguousMatchException`.
variants:
  - prompt: |
      Допишите метод `FindConflicts`: найдите пары маршрутов, которые всегда будут неоднозначными, — у них одинаковый метод HTTP и одинаковая «форма» шаблона: то же число сегментов, литералы на тех же местах совпадают без учёта регистра, а параметры стоят на тех же местах (имена и ограничения не важны). Маршрут задан строкой `"GET /users/{id}"`. Верните пары в виде `"GET /users/{id} | GET /users/{name}"` в порядке списка (сначала более ранний маршрут, пары упорядочены по первому, затем по второму).
    starter: |
      public static class RouteLinter
      {
          public static List<string> FindConflicts(List<string> routes)
          {
          }
      }
    tests: |
      var routes = new List<string>
      {
          "GET /users/{id}",
          "GET /users/{name}",
          "POST /users/{id}",
          "GET /Users/{key}",
          "GET /users/me",
          "GET /users/{id}/posts",
          "DELETE /users/{id}",
      };
      Assert.Equal(new List<string>
      {
          "GET /users/{id} | GET /users/{name}",
          "GET /users/{id} | GET /Users/{key}",
          "GET /users/{name} | GET /Users/{key}",
      }, RouteLinter.FindConflicts(routes));
      Assert.Equal(0, RouteLinter.FindConflicts(new List<string> { "GET /a/{x}", "GET /a/b", "PUT /a/{y}" }).Count);
    solution: |
      public static class RouteLinter
      {
          public static List<string> FindConflicts(List<string> routes)
          {
              var shapes = routes.Select(Shape).ToList();
              var result = new List<string>();
              for (int i = 0; i < routes.Count; i++)
                  for (int j = i + 1; j < routes.Count; j++)
                      if (shapes[i] == shapes[j])
                          result.Add($"{routes[i]} | {routes[j]}");
              return result;
          }

          private static string Shape(string route)
          {
              var space = route.IndexOf(' ');
              var method = route[..space];
              var parts = route[(space + 1)..]
                  .Split('/', StringSplitOptions.RemoveEmptyEntries)
                  .Select(p => p.StartsWith('{') ? "{}" : p.ToLowerInvariant());
              return method + " " + string.Join('/', parts);
          }
      }
    explain: |
      Достаточно привести каждый маршрут к «форме»: метод плюс сегменты, где параметры заменены на одну метку, а литералы — в нижнем регистре. Совпадение форм означает, что любой подходящий запрос подойдёт обоим маршрутам одинаково. Такую проверку можно запускать в тестах приложения, а не ловить исключение в продакшене.
```

::::

::::traps

- **Ограничение не прошло — маршрут не подошёл (404)**, а не ошибка 400.
- **Литерал конкретнее параметра**, параметр с ограничением — конкретнее обычного; порядок регистрации не важен.
- **`orders/{id}` и `orders/{code}`** для одного метода — неоднозначность.
- **`[ApiController]`** сам возвращает 400 при невалидной модели.
- **`ActionResult<T>`** — и данные, и `NotFound()`; тип виден в OpenAPI.
- **Контроллер создаётся на каждый запрос** — не храните состояние в его полях.
- **`Results.Created` / `CreatedAtAction`** — 201 с `Location`.

::::

::::summary

```quiz
id: routing-recall
type: recall
prompt: Как устроены маршрутизация, Minimal API и контроллеры в ASP.NET Core?
answer: |
  **Шаблоны:** литералы (без регистра), `{id}`, ограничения `{id:int}` (не подошло → маршрут не выбран, 404), `{page?}`, `{page=1}`, catch-all `{*path}`.
  **Minimal API:** `app.MapGet/MapPost(...)` в Program.cs; параметры из маршрута, query, тела и контейнера; `Results`/`TypedResults` (Ok, NotFound, Created, NoContent); `MapGroup` для префикса и общих настроек; фильтры `AddEndpointFilter`.
  **Контроллеры:** `[ApiController]`, `ControllerBase`, `[Route("api/[controller]")]`, `[HttpGet("{id:int}")]`, `ActionResult<T>`, `CreatedAtAction`; создаются на каждый запрос. `[ApiController]`: автоматический 400, источники параметров по умолчанию, ProblemDetails.
  **Выбор:** литерал > параметр с ограничением > параметр > catch-all, слева направо; равные — AmbiguousMatchException. UseRouting выбирает конечную точку, авторизация читает её метаданные.
  **Middle:** генерация ссылок (CreatedAtAction, LinkGenerator).
```

::::

::::test

```quiz
id: test-template-parts
type: choice
part: "Маршрутизация и Minimal API"
prompt: Какой шаблон подходит к путям /blog и /blog/5?
options:
  - "/blog/{page?}"
  - "/blog/{page}"
  - "/blog/{page:int}"
  - "/blog"
answer: 0
explain: |
  Знак `?` делает параметр необязательным. `{page=1}` тоже подошёл бы и подставлял 1 по умолчанию.
```

```quiz
id: test-mapgroup
type: choice
part: "Маршрутизация и Minimal API"
prompt: Зачем в minimal API нужен MapGroup?
options:
  - "Задать общий префикс пути и общие настройки (например, авторизацию) для набора конечных точек"
  - "Объединить несколько приложений в одно"
  - "Сгруппировать запросы одного пользователя"
  - "Включить контроллеры"
answer: 0
explain: |
  `app.MapGroup("/api/orders").RequireAuthorization()` избавляет от повторения префикса и настроек в каждой конечной точке.
```

```quiz
id: test-typedresults
type: choice
part: "Маршрутизация и Minimal API"
prompt: Чем TypedResults отличаются от Results?
options:
  - "Возвращают конкретные типы результатов, которые видны в OpenAPI и удобны для проверки в тестах"
  - "Работают только с контроллерами"
  - "Возвращают XML вместо JSON"
  - "Ничем"
answer: 0
explain: |
  `Results.Ok(x)` возвращает интерфейс `IResult`, а `TypedResults.Ok(x)` — тип `Ok<T>`.
```

```quiz
id: test-body-binding
type: choice
part: "Маршрутизация и Minimal API"
prompt: "Обработчик app.MapPost(\"/api/orders\", (CreateOrder request) => ...). Откуда берётся request?"
options:
  - "Из JSON-тела запроса"
  - "Из query string"
  - "Из заголовков"
  - "Из контейнера зависимостей"
answer: 0
explain: |
  Сложный тип, не зарегистрированный в контейнере, по умолчанию читается из тела запроса.
```

```quiz
id: test-controllerbase
type: choice
part: "Контроллеры"
prompt: От какого класса наследуют контроллеры Web API без представлений?
options:
  - "ControllerBase"
  - "Controller"
  - "ApiBase"
  - "HttpHandler"
answer: 0
explain: |
  `Controller` добавляет поддержку представлений (View) — для API она не нужна.
```

```quiz
id: test-createdataction
type: choice
part: "Контроллеры"
prompt: Что делает CreatedAtAction(nameof(Get), new { id = order.Id }, order)?
options:
  - "Возвращает 201 с телом order и заголовком Location, построенным по маршруту действия Get"
  - "Вызывает метод Get и возвращает его результат"
  - "Перенаправляет клиента на Get"
  - "Сохраняет заказ в базу"
answer: 0
explain: |
  Адрес в `Location` генерируется из маршрута действия, поэтому не расходится с реальным путём.
```

```quiz
id: test-iactionresult
type: choice
part: "Контроллеры"
prompt: Чем ActionResult<OrderDto> лучше IActionResult в качестве типа возврата?
options:
  - "Тип данных OrderDto известен — его видят OpenAPI и компилятор, а return order работает без Ok()"
  - "IActionResult не умеет возвращать NotFound"
  - "ActionResult<T> быстрее"
  - "IActionResult устарел и не компилируется"
answer: 0
explain: |
  Оба позволяют вернуть любой результат. `ActionResult<T>` ещё и сохраняет информацию о типе ответа.
```

```quiz
id: test-model-400
type: choice
part: "Контроллеры"
prompt: Почему в контроллерах с [ApiController] обычно не пишут if (!ModelState.IsValid) return BadRequest(ModelState)?
options:
  - "Фреймворк сам проверяет модель и возвращает 400 до вызова действия"
  - "ModelState больше не существует"
  - "Валидация в API не нужна"
  - "Проверка выполняется в базе данных"
answer: 0
explain: |
  Это поведение можно отключить в настройках, но по умолчанию ответ с ошибками формируется автоматически.
```

```quiz
id: test-precedence-catchall
type: choice
part: "Выбор маршрута"
prompt: "Зарегистрированы /docs/{*path} и /docs/{page}. Какой маршрут обработает /docs/intro?"
options:
  - "/docs/{page} — обычный параметр конкретнее catch-all"
  - "/docs/{*path}"
  - "Будет неоднозначность"
  - "Никакой"
answer: 0
explain: |
  Catch-all имеет самый низкий приоритет. Он сработает для `/docs/a/b`, куда `{page}` не подходит.
```

```quiz
id: test-registration-order
type: choice
part: "Выбор маршрута"
prompt: Влияет ли порядок вызовов MapGet на то, какой маршрут выберется?
options:
  - "Нет: выбор определяется конкретностью шаблонов"
  - "Да, всегда выбирается первый зарегистрированный"
  - "Да, всегда выбирается последний"
  - "Только для контроллеров"
answer: 0
explain: |
  Маршрутизация строит дерево из всех шаблонов и выбирает самый конкретный подходящий.
```

```quiz
id: test-routing-middleware
type: choice
part: "Выбор маршрута"
prompt: Что делает UseRouting в конвейере?
options:
  - "Выбирает конечную точку для запроса и сохраняет её в HttpContext, чтобы следующие звенья видели её метаданные"
  - "Выполняет обработчик конечной точки"
  - "Перенаправляет HTTP на HTTPS"
  - "Регистрирует контроллеры в контейнере"
answer: 0
explain: |
  Выполнение конечной точки происходит в конце конвейера. Между выбором и выполнением работают авторизация и CORS.
```

```quiz
id: test-link-gen
type: choice
part: "Выбор маршрута"
level: middle
prompt: Зачем генерировать адреса через LinkGenerator или CreatedAtAction, а не собирать строку вручную?
options:
  - "Адрес строится из настоящего маршрута и не сломается при его изменении"
  - "Так быстрее"
  - "Ручные строки запрещены"
  - "Только так работает HTTPS"
answer: 0
explain: |
  Маршрутизация умеет и разбирать, и строить адреса по одним и тем же шаблонам.
```

```quiz
id: test-endpoint-filter
type: choice
part: "Выбор маршрута"
level: middle
prompt: Чем фильтр конечной точки (AddEndpointFilter) отличается от middleware?
options:
  - "Работает только для своей конечной точки и видит аргументы обработчика"
  - "Выполняется для всех запросов приложения"
  - "Выполняется до маршрутизации"
  - "Ничем"
answer: 0
explain: |
  Middleware не знает про аргументы конкретного обработчика. Фильтр вызывается уже после привязки параметров.
```

::::
