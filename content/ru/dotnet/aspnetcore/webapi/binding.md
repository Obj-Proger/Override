---
id: aspnet.webapi.binding
title: Привязка моделей и валидация
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 2
requires: [aspnet.webapi.routing]
quickCheck: [binding-sources, one-body, overposting, json-casing]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-trust
type: choice
prompt: Клиент прислал заказ с количеством -5 и пустым адресом. Где это должно быть отсечено?
options:
  - "На сервере при приёме запроса — ответом 400 с описанием ошибок"
  - "Только в браузере, сервер может доверять клиенту"
  - "В базе данных при сохранении — пусть упадёт с исключением"
  - "Нигде, клиент сам виноват"
answer: 0
explain: |
  Проверка в браузере — удобство для пользователя, а не защита: запрос можно отправить в обход интерфейса. Сервер обязан проверять всё, что приходит.
```

::::

::::part Привязка параметров

### Откуда берутся значения

**Привязка модели** (model binding) — заполнение параметров действия или обработчика данными запроса. Источники:

| Атрибут | Откуда | Пример |
|---|---|---|
| `[FromRoute]` | сегмент пути | `orders/{id}` → `int id` |
| `[FromQuery]` | query string | `?page=2` → `int page` |
| `[FromBody]` | тело (JSON) | `CreateOrder request` |
| `[FromHeader]` | заголовок | `[FromHeader(Name = "X-Request-Id")] string requestId` |
| `[FromForm]` | данные формы, файлы | `IFormFile file` |
| `[FromServices]` | контейнер зависимостей | `IOrderService orders` |

Без атрибутов действуют правила по умолчанию (в контроллерах с `[ApiController]` и в minimal API похожие): имя совпало с параметром маршрута — из маршрута; простой тип (`int`, `string`, `Guid`, `DateTime`) — из маршрута или query string; сложный тип — из тела; зарегистрированный в контейнере сервис — из контейнера.

**Тело читается один раз** — это поток. Поэтому параметр `[FromBody]` может быть **только один**: если нужны две модели, их объединяют в одну.

Для нескольких параметров query string удобно завести класс:

```csharp
public record ProductQuery(string? Category, int Page = 1, int PageSize = 20);

[HttpGet]
public IActionResult List([FromQuery] ProductQuery query) => ...;

// minimal API
app.MapGet("/products", ([AsParameters] ProductQuery query) => ...);
```

### Ошибки преобразования

Если `?page=abc` не превращается в `int`, привязка записывает ошибку в **`ModelState`**, а с `[ApiController]` клиент сразу получает `400`. В minimal API неудачная привязка простого параметра тоже даёт `400`.

### JSON

Тело читает и пишет **System.Text.Json**. Настройки веб-приложения по умолчанию:

- имена свойств в ответе — **camelCase**: `OrderId` → `"orderId"`;
- при чтении регистр имён не важен;
- перечисления — **числами**, если не подключить `JsonStringEnumConverter`;
- неизвестные поля в теле игнорируются.

```quiz
id: binding-sources
type: choice
prompt: "Действие [HttpGet(\"{id}\")] public IActionResult Get(int id, int page, IOrderService orders) в контроллере с [ApiController]. Откуда берутся параметры, если orders зарегистрирован в контейнере?"
options:
  - "id — из маршрута, page — из query string, orders — из контейнера"
  - "Все три — из тела запроса"
  - "id и page — из тела, orders — из заголовков"
  - "id — из query string, page — из маршрута"
answer: 0
explain: |
  Имя `id` совпадает с параметром маршрута, `page` — простой тип, поэтому ищется в query string, а сервисы внедряются из контейнера.
variants:
  - prompt: Как получить значение заголовка X-Request-Id параметром действия?
    options:
      - "[FromHeader(Name = \"X-Request-Id\")] string requestId"
      - "[FromQuery] string requestId"
      - "[FromBody] string requestId"
      - "Только через HttpContext.Request.Headers вручную"
    answer: 0
    explain: |
      Имя заголовка с дефисами не совпадает с именем параметра, поэтому его задают явно.
```

```quiz
id: one-body
type: choice
prompt: Почему у действия может быть только один параметр [FromBody]?
options:
  - "Тело запроса — поток, который читается один раз и целиком десериализуется в одну модель"
  - "Так решили для красоты кода"
  - "Второй параметр всегда берётся из заголовков"
  - "Ограничение только для GET"
answer: 0
explain: |
  Если нужны данные двух моделей, клиент присылает один JSON-объект, а на сервере его описывают одним классом.
```

```quiz
id: json-casing
type: choice
prompt: "Модель ответа: record OrderDto(int OrderId, string Status). Какой JSON вернёт ASP.NET Core по умолчанию?"
options:
  - "{\"orderId\":1,\"status\":\"new\"}"
  - "{\"OrderId\":1,\"Status\":\"new\"}"
  - "{\"order_id\":1,\"status\":\"new\"}"
  - "<OrderDto><OrderId>1</OrderId></OrderDto>"
answer: 0
explain: |
  Веб-настройки System.Text.Json используют camelCase для имён свойств — так принято в JavaScript.
variants:
  - prompt: "Свойство public OrderStatus Status { get; set; } — перечисление со значением Paid = 2. Как оно попадёт в JSON по умолчанию?"
    options:
      - "\"status\": 2"
      - "\"status\": \"Paid\""
      - "\"status\": \"paid\""
      - "Свойство пропустится"
    answer: 0
    explain: |
      По умолчанию перечисления сериализуются числами. Для строк подключают `JsonStringEnumConverter`.
```

::::

::::part Валидация

### DataAnnotations

Правила для модели задают атрибутами из `System.ComponentModel.DataAnnotations`:

```csharp
public class CreateUser
{
    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Range(18, 120)]
    public int Age { get; set; }
}
```

Основные: `[Required]`, `[StringLength(max, MinimumLength = …)]`, `[Range]`, `[EmailAddress]`, `[Phone]`, `[RegularExpression]`, `[Compare]`. Правило на несколько полей — интерфейс `IValidatableObject` с методом `Validate`.

С `[ApiController]` невалидная модель даёт `400` с телом **ValidationProblemDetails**:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Name": ["The Name field is required."],
    "Age": ["The field Age must be between 18 and 120."]
  }
}
```

Клиент по ключам `errors` подсвечивает поля формы.

### Тонкости

- **`[Required]` и типы-значения**: `int Age` без значения в JSON станет `0` — `[Required]` это не поймает. Нужен `int?` с `[Required]` или `[Range]`.
- **Nullable reference types**: с включёнными NRT непомеченное `string Name` (не `string?`) считается обязательным.
- **FluentValidation** — популярная библиотека: правила описываются кодом в отдельном классе-валидаторе, удобно для сложной логики и тестов.
- Валидация модели проверяет **формат**. Бизнес-правила («email уже занят», «товара нет на складе») проверяет сервис, обращаясь к базе.

В minimal API атрибуты валидации долго не проверялись автоматически — использовали фильтры или FluentValidation. В .NET 10 появилась встроенная валидация: `builder.Services.AddValidation()`.

```quiz
id: required-int
type: choice
prompt: "Свойство [Required] public int Quantity { get; set; }. Клиент не передал quantity в JSON. Что произойдёт?"
options:
  - "Валидация пройдёт, Quantity будет равно 0"
  - "Вернётся 400: поле обязательное"
  - "Исключение при десериализации"
  - "Quantity будет null"
answer: 0
explain: |
  У `int` всегда есть значение, по умолчанию 0, и `[Required]` его считает заполненным. Помогут `int?` или `[Range(1, …)]`.
variants:
  - prompt: Как проверить правило «дата окончания позже даты начала» в модели с DataAnnotations?
    options:
      - "Реализовать IValidatableObject и проверить поля в методе Validate"
      - "Повесить [Range] на дату окончания"
      - "Повесить [Required] на обе даты"
      - "Средствами DataAnnotations это невозможно"
    answer: 0
    explain: |
      Атрибуты проверяют одно свойство. Правила, связывающие несколько полей, пишут в `IValidatableObject.Validate`.
```

```quiz
id: validation-response
type: choice
prompt: В каком формате контроллер с [ApiController] возвращает ошибки валидации?
options:
  - "ValidationProblemDetails: код 400 и словарь errors «поле → список сообщений»"
  - "Текст первой ошибки с кодом 500"
  - "Пустой ответ 422"
  - "HTML-страница с ошибками"
answer: 0
explain: |
  Стандартный формат позволяет клиенту разобрать ошибки по полям и подсветить их в форме.
```

```quiz
id: business-rule
type: choice
prompt: Где проверять правило «пользователь с таким email уже существует»?
options:
  - "В сервисе (бизнес-логике) с запросом к базе; ответ — 409 или 400 с описанием"
  - "Атрибутом [EmailAddress]"
  - "Атрибутом [Required]"
  - "В JSON-сериализаторе"
answer: 0
explain: |
  Атрибуты проверяют форму данных и не ходят в базу. Уникальность к тому же гарантирует только ограничение `UNIQUE` в самой базе.
```

::::

::::part Модели запросов и ответов

### DTO вместо сущностей

Принимать и отдавать сущности базы данных напрямую — плохая идея:

```csharp
[HttpPut("{id}")]
public async Task<IActionResult> Update(int id, User user)  // User — сущность EF Core
```

- **Overposting** (mass assignment): клиент добавит в JSON `"isAdmin": true` или `"balance": 1000000`, и привязка честно заполнит эти поля.
- **Утечка данных**: в ответ уйдут хеш пароля, служебные поля.
- **Связанность**: переименовали столбец — сломали API.
- **Циклы**: навигационные свойства (`Order.Customer.Orders`) зацикливают сериализацию.

Поэтому заводят **DTO** (Data Transfer Object) — отдельные классы под запрос и ответ:

```csharp
public record UpdateUserRequest(string Name, string City);
public record UserResponse(int Id, string Name, string City);
```

и явно переносят разрешённые поля в сущность — вручную или маппером. Для разных операций — разные DTO: в `CreateUserRequest` есть пароль, в `UpdateUserRequest` — нет.

### record для DTO

`record` удобен для DTO: короткая запись, неизменяемость, равенство по значению. Позиционный `record UpdateUserRequest(string Name, string City)` System.Text.Json умеет создавать через конструктор.

```quiz
id: overposting
type: choice
prompt: "Действие PUT /users/{id} принимает сущность User со свойством IsAdmin и сохраняет её. Что может сделать злоумышленник?"
options:
  - "Добавить в JSON \"isAdmin\": true и выдать себе права администратора"
  - "Ничего: привязка игнорирует поля, которых нет в форме"
  - "Только изменить своё имя"
  - "Получить 400 при любом лишнем поле"
answer: 0
explain: |
  Привязка заполняет все совпавшие по имени свойства. DTO с одними разрешёнными полями закрывает эту дыру.
variants:
  - prompt: Почему не стоит возвращать из API сущности EF Core напрямую?
    options:
      - "В ответ попадут служебные и секретные поля, а навигационные свойства могут зациклить сериализацию"
      - "Сущности нельзя сериализовать в JSON"
      - "Это медленнее DTO в десятки раз"
      - "Так запрещает ASP.NET Core"
    answer: 0
    explain: |
      DTO ответа содержит ровно то, что должен видеть клиент, и не меняется при каждом изменении схемы базы.
```

```quiz
id: dto-per-operation
type: choice
prompt: Почему для создания и изменения пользователя часто делают разные DTO?
options:
  - "Набор допустимых полей разный: при создании нужен пароль, при изменении профиля — нет"
  - "Один DTO нельзя использовать дважды"
  - "Так требует System.Text.Json"
  - "Разные DTO быстрее сериализуются"
answer: 0
explain: |
  Каждый DTO описывает ровно то, что разрешено передавать в этой операции.
```

:::level middle

### Свой источник привязки

Для нестандартных типов в minimal API достаточно статического метода `TryParse(string, out T)` (для параметров из маршрута и query) или `BindAsync(HttpContext)` — фреймворк найдёт их по соглашению. В контроллерах — `IModelBinder`.

### Ограничения размера

Огромное тело может положить сервер. Kestrel ограничивает размер тела (по умолчанию около 30 МБ), для загрузки файлов лимит настраивают точечно атрибутом `[RequestSizeLimit]`. Файлы большого размера читают потоком, а не целиком в память.

```quiz
id: tryparse-binding
type: choice
level: middle
prompt: Как в minimal API разрешить параметр своего типа Money из query string (?price=10.50RUB)?
options:
  - "Объявить в типе статический метод TryParse(string, out Money)"
  - "Это невозможно, только встроенные типы"
  - "Добавить атрибут [FromBody]"
  - "Зарегистрировать Money в контейнере как singleton"
answer: 0
explain: |
  Minimal API ищет `TryParse` по соглашению и использует его для параметров из маршрута, query string и заголовков.
```

:::

::::

::::practice

```quiz
id: validate-task
type: code
lang: csharp
prompt: |
  Допишите метод `Validate`: он проверяет модель регистрации и возвращает словарь ошибок «имя свойства → список сообщений», как в ValidationProblemDetails. Правила: `Name` — не пустое и не из одних пробелов (`"Name is required."`), не длиннее 50 символов (`"Name is too long."`); `Email` — ровно один `@`, перед ним хотя бы один символ, а после него есть точка, и она не последний символ (`"Email is invalid."`); `Age` — от 18 до 120 включительно (`"Age must be between 18 and 120."`). Для валидной модели — пустой словарь. Свойства без ошибок в словарь не попадают.
starter: |
  public record CreateUser(string Name, string Email, int Age);

  public static class UserValidator
  {
      public static Dictionary<string, List<string>> Validate(CreateUser user)
      {
      }
  }
tests: |
  Assert.Equal(0, UserValidator.Validate(new CreateUser("Анна", "anna@mail.ru", 30)).Count);
  var e1 = UserValidator.Validate(new CreateUser("   ", "anna@mail.ru", 17));
  Assert.Equal(new List<string> { "Name is required." }, e1["Name"]);
  Assert.Equal(new List<string> { "Age must be between 18 and 120." }, e1["Age"]);
  Assert.False(e1.ContainsKey("Email"));
  var e2 = UserValidator.Validate(new CreateUser(new string('a', 51), "anna@mail", 121));
  Assert.Equal(new List<string> { "Name is too long." }, e2["Name"]);
  Assert.Equal(new List<string> { "Email is invalid." }, e2["Email"]);
  Assert.True(UserValidator.Validate(new CreateUser("A", "@mail.ru", 18)).ContainsKey("Email"));
  Assert.True(UserValidator.Validate(new CreateUser("A", "a@b@mail.ru", 18)).ContainsKey("Email"));
  Assert.True(UserValidator.Validate(new CreateUser("A", "a@mail.", 18)).ContainsKey("Email"));
  Assert.Equal(0, UserValidator.Validate(new CreateUser(new string('a', 50), "a@b.c", 120)).Count);
solution: |
  public record CreateUser(string Name, string Email, int Age);

  public static class UserValidator
  {
      public static Dictionary<string, List<string>> Validate(CreateUser user)
      {
          var errors = new Dictionary<string, List<string>>();
          void Add(string field, string message)
          {
              if (!errors.TryGetValue(field, out var list))
                  errors[field] = list = new List<string>();
              list.Add(message);
          }

          if (string.IsNullOrWhiteSpace(user.Name))
              Add("Name", "Name is required.");
          else if (user.Name.Length > 50)
              Add("Name", "Name is too long.");

          var at = user.Email.IndexOf('@');
          var dot = at < 0 ? -1 : user.Email.IndexOf('.', at);
          if (at <= 0 || user.Email.IndexOf('@', at + 1) >= 0 || dot < 0 || dot == user.Email.Length - 1)
              Add("Email", "Email is invalid.");

          if (user.Age is < 18 or > 120)
              Add("Age", "Age must be between 18 and 120.");

          return errors;
      }
  }
explain: |
  Словарь «поле → сообщения» — та же структура, что `errors` в ValidationProblemDetails, и `ModelState` внутри. Значения на границах (50 символов, 18 и 120 лет) должны проходить — именно на них чаще всего ошибаются.
variants:
  - prompt: |
      Допишите метод `Validate` для модели заказа. Возвращайте словарь ошибок «путь → список сообщений». Правила: список `Items` не пустой (`"Items": "At least one item is required."`); у каждой позиции `ProductId > 0` (`"Items[i].ProductId": "ProductId must be positive."`) и `Qty` от 1 до 100 (`"Items[i].Qty": "Qty must be between 1 and 100."`), где `i` — индекс позиции; `DeliveryDate` не раньше `today` (`"DeliveryDate": "DeliveryDate cannot be in the past."`). Для валидной модели — пустой словарь.
    starter: |
      public record OrderItem(int ProductId, int Qty);

      public record CreateOrder(List<OrderItem> Items, DateOnly DeliveryDate);

      public static class OrderValidator
      {
          public static Dictionary<string, List<string>> Validate(CreateOrder order, DateOnly today)
          {
          }
      }
    tests: |
      var today = new DateOnly(2026, 3, 10);
      Assert.Equal(0, OrderValidator.Validate(new CreateOrder(new List<OrderItem> { new(1, 2) }, today), today).Count);
      var e = OrderValidator.Validate(new CreateOrder(new List<OrderItem> { new(1, 1), new(0, 101), new(5, 0) }, new DateOnly(2026, 3, 9)), today);
      Assert.Equal(new List<string> { "ProductId must be positive." }, e["Items[1].ProductId"]);
      Assert.Equal(new List<string> { "Qty must be between 1 and 100." }, e["Items[1].Qty"]);
      Assert.Equal(new List<string> { "Qty must be between 1 and 100." }, e["Items[2].Qty"]);
      Assert.Equal(new List<string> { "DeliveryDate cannot be in the past." }, e["DeliveryDate"]);
      Assert.Equal(4, e.Count);
      var empty = OrderValidator.Validate(new CreateOrder(new List<OrderItem>(), new DateOnly(2026, 4, 1)), today);
      Assert.Equal(new List<string> { "At least one item is required." }, empty["Items"]);
      Assert.Equal(1, empty.Count);
    solution: |
      public record OrderItem(int ProductId, int Qty);

      public record CreateOrder(List<OrderItem> Items, DateOnly DeliveryDate);

      public static class OrderValidator
      {
          public static Dictionary<string, List<string>> Validate(CreateOrder order, DateOnly today)
          {
              var errors = new Dictionary<string, List<string>>();
              void Add(string field, string message)
              {
                  if (!errors.TryGetValue(field, out var list))
                      errors[field] = list = new List<string>();
                  list.Add(message);
              }

              if (order.Items.Count == 0)
                  Add("Items", "At least one item is required.");
              for (int i = 0; i < order.Items.Count; i++)
              {
                  if (order.Items[i].ProductId <= 0)
                      Add($"Items[{i}].ProductId", "ProductId must be positive.");
                  if (order.Items[i].Qty is < 1 or > 100)
                      Add($"Items[{i}].Qty", "Qty must be between 1 and 100.");
              }
              if (order.DeliveryDate < today)
                  Add("DeliveryDate", "DeliveryDate cannot be in the past.");
              return errors;
          }
      }
    explain: |
      Для вложенных коллекций ключ ошибки — путь с индексом, `Items[1].Qty`: так ASP.NET Core называет поля в `ModelState`, и клиент может подсветить конкретную строку формы. Дату «сегодня» передают параметром, а не берут `DateTime.Now` внутри — иначе метод не протестировать.
```

```quiz
id: bind-query-task
type: code
lang: csharp
prompt: |
  Допишите метод `Bind`: он заполняет `ProductQuery` из словаря query string (ключи без учёта регистра) так, как это делает привязка модели. `page` — целое ≥ 1, по умолчанию 1; `pageSize` — целое от 1 до 100, по умолчанию 20; `category` — строка или `null`; `minPrice` — `decimal?`, разбирается с `NumberStyles.AllowDecimalPoint` и `CultureInfo.InvariantCulture` (`10.5`; запятая и знак минус — ошибка). Если значение не преобразуется или вне диапазона, свойство остаётся по умолчанию, а в `errors` добавляется сообщение `"The value '<значение>' is not valid for <Имя>."`, где имя — `Page`, `PageSize` или `MinPrice`.
starter: |
  using System.Globalization;

  public class ProductQuery
  {
      public int Page { get; set; } = 1;
      public int PageSize { get; set; } = 20;
      public string? Category { get; set; }
      public decimal? MinPrice { get; set; }
  }

  public static class QueryBinder
  {
      public static ProductQuery Bind(Dictionary<string, string> query, List<string> errors)
      {
      }
  }
tests: |
  var errors = new List<string>();
  var q = QueryBinder.Bind(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Page"] = "3", ["category"] = "books", ["minprice"] = "10.5" }, errors);
  Assert.Equal(3, q.Page);
  Assert.Equal(20, q.PageSize);
  Assert.Equal("books", q.Category);
  Assert.Equal(10.5m, q.MinPrice);
  Assert.Equal(0, errors.Count);

  var bad = new List<string>();
  var b = QueryBinder.Bind(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["page"] = "abc", ["pageSize"] = "500", ["minPrice"] = "10,5" }, bad);
  Assert.Equal(1, b.Page);
  Assert.Equal(20, b.PageSize);
  Assert.Null(b.MinPrice);
  Assert.Null(b.Category);
  Assert.Equal(new List<string>
  {
      "The value 'abc' is not valid for Page.",
      "The value '500' is not valid for PageSize.",
      "The value '10,5' is not valid for MinPrice.",
  }, bad);

  var zero = new List<string>();
  QueryBinder.Bind(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["page"] = "0" }, zero);
  Assert.Equal(new List<string> { "The value '0' is not valid for Page." }, zero);
solution: |
  using System.Globalization;

  public class ProductQuery
  {
      public int Page { get; set; } = 1;
      public int PageSize { get; set; } = 20;
      public string? Category { get; set; }
      public decimal? MinPrice { get; set; }
  }

  public static class QueryBinder
  {
      public static ProductQuery Bind(Dictionary<string, string> query, List<string> errors)
      {
          var result = new ProductQuery();

          if (query.TryGetValue("page", out var page))
          {
              if (int.TryParse(page, out var value) && value >= 1)
                  result.Page = value;
              else
                  errors.Add($"The value '{page}' is not valid for Page.");
          }

          if (query.TryGetValue("pageSize", out var size))
          {
              if (int.TryParse(size, out var value) && value is >= 1 and <= 100)
                  result.PageSize = value;
              else
                  errors.Add($"The value '{size}' is not valid for PageSize.");
          }

          if (query.TryGetValue("category", out var category))
              result.Category = category;

          if (query.TryGetValue("minPrice", out var price))
          {
              if (decimal.TryParse(price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
                  result.MinPrice = value;
              else
                  errors.Add($"The value '{price}' is not valid for MinPrice.");
          }

          return result;
      }
  }
explain: |
  Привязка не бросает исключение на плохом значении: она оставляет значение по умолчанию и копит ошибки в `ModelState`, а `[ApiController]` превращает их в 400. Числа в адресе разбираются в инвариантной культуре, чтобы результат не зависел от настроек сервера. Стиль числа тоже важен: со стилем по умолчанию запятая считается разделителем тысяч, и `10,5` молча превратилось бы в `105`.
variants:
  - prompt: |
      Допишите метод `Bind`: он заполняет диапазон дат отчёта из словаря query string (ключи без учёта регистра). `from` и `to` — даты в формате `yyyy-MM-dd` (`DateOnly.TryParseExact` с `CultureInfo.InvariantCulture`). Если `to` нет — подставьте `today`; если нет `from` — `to` минус 30 дней. Неверный формат — сообщение `"The value '<значение>' is not valid for <From|To>."`, значение берётся по умолчанию. Если обе даты разобрались, но `from` позже `to` — сообщение `"From must not be later than To."`.
    starter: |
      using System.Globalization;

      public record ReportRange(DateOnly From, DateOnly To);

      public static class RangeBinder
      {
          public static ReportRange Bind(Dictionary<string, string> query, DateOnly today, List<string> errors)
          {
          }
      }
    tests: |
      var today = new DateOnly(2026, 3, 31);
      var e1 = new List<string>();
      Assert.Equal(new ReportRange(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31)), RangeBinder.Bind(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), today, e1));
      Assert.Equal(0, e1.Count);
      var e2 = new List<string>();
      Assert.Equal(new ReportRange(new DateOnly(2026, 1, 10), new DateOnly(2026, 2, 9)), RangeBinder.Bind(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["TO"] = "2026-02-09", ["from"] = "2026-01-10" }, today, e2));
      Assert.Equal(0, e2.Count);
      var e3 = new List<string>();
      var r3 = RangeBinder.Bind(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["from"] = "10.01.2026" }, today, e3);
      Assert.Equal(new ReportRange(new DateOnly(2026, 3, 1), today), r3);
      Assert.Equal(new List<string> { "The value '10.01.2026' is not valid for From." }, e3);
      var e4 = new List<string>();
      RangeBinder.Bind(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["from"] = "2026-03-20", ["to"] = "2026-03-01" }, today, e4);
      Assert.Equal(new List<string> { "From must not be later than To." }, e4);
    solution: |
      using System.Globalization;

      public record ReportRange(DateOnly From, DateOnly To);

      public static class RangeBinder
      {
          public static ReportRange Bind(Dictionary<string, string> query, DateOnly today, List<string> errors)
          {
              bool fromOk = Parse(query, "from", "From", errors, out var from, out var hasFrom);
              bool toOk = Parse(query, "to", "To", errors, out var to, out var hasTo);
              if (!hasTo)
                  to = today;
              if (!hasFrom)
                  from = to.AddDays(-30);
              if (fromOk && toOk && from > to)
                  errors.Add("From must not be later than To.");
              return new ReportRange(from, to);
          }

          private static bool Parse(Dictionary<string, string> query, string key, string name, List<string> errors, out DateOnly value, out bool has)
          {
              value = default;
              has = false;
              if (!query.TryGetValue(key, out var text))
                  return true;
              if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
              {
                  has = true;
                  return true;
              }
              errors.Add($"The value '{text}' is not valid for {name}.");
              return false;
          }
      }
    explain: |
      Значения по умолчанию зависят друг от друга: сначала определяется `to`, потом от него `from`. Проверка порядка дат — правило уровня модели (как `IValidatableObject`), её делают только когда обе даты разобрались, иначе сообщение было бы о подставленных значениях.
```

::::

::::traps

- **`[FromBody]` — только один**: тело читается один раз.
- **Ошибка преобразования — не исключение**, а запись в `ModelState` и 400.
- **JSON по умолчанию — camelCase**, перечисления — числами.
- **`[Required]` не ловит `int` без значения** — он равен 0.
- **Валидация модели — про формат**, бизнес-правила проверяет сервис и база.
- **Не принимайте сущности в API** — overposting; не отдавайте их — утечка полей и циклы.
- **Проверка в браузере — не защита.**

::::

::::summary

```quiz
id: binding-recall
type: recall
prompt: Как работают привязка моделей и валидация в ASP.NET Core?
answer: |
  **Источники:** `[FromRoute]`, `[FromQuery]`, `[FromBody]` (один — тело читается один раз), `[FromHeader]`, `[FromForm]`, `[FromServices]`. По умолчанию: имя из маршрута → маршрут; простой тип → маршрут/query; сложный → тело; сервис → контейнер. Объект из query — `[FromQuery]` / `[AsParameters]`.
  **Ошибки привязки** → ModelState → 400 (с `[ApiController]` автоматически).
  **JSON:** System.Text.Json, camelCase, чтение без учёта регистра, enum — числа (`JsonStringEnumConverter`).
  **Валидация:** DataAnnotations (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[RegularExpression]`), `IValidatableObject` для правил на несколько полей; ответ — ValidationProblemDetails (`errors`: поле → сообщения). `[Required]` не ловит `int` = 0. FluentValidation. Бизнес-правила — в сервисе.
  **DTO:** не принимать сущности (overposting), не отдавать (утечки, циклы); разные DTO на операции; record удобен.
  **Middle:** свои типы через `TryParse`/`BindAsync` (minimal API) или `IModelBinder`; лимиты размера тела, `[RequestSizeLimit]`.
```

::::

::::test

```quiz
id: test-default-complex
type: choice
part: "Привязка параметров"
prompt: "Действие [HttpPost] public IActionResult Create(CreateOrder order) в контроллере с [ApiController]. Откуда возьмётся order?"
options:
  - "Из JSON-тела запроса"
  - "Из query string"
  - "Из маршрута"
  - "Из заголовков"
answer: 0
explain: |
  Сложные типы по умолчанию привязываются из тела.
```

```quiz
id: test-asparameters
type: choice
part: "Привязка параметров"
prompt: Зачем в minimal API атрибут [AsParameters] на параметре-записи ProductQuery?
options:
  - "Чтобы свойства записи заполнялись как отдельные параметры — из query string и маршрута"
  - "Чтобы читать запись из тела запроса"
  - "Чтобы зарегистрировать запись в контейнере"
  - "Чтобы сделать параметры необязательными"
answer: 0
explain: |
  Без атрибута сложный тип считался бы телом запроса.
```

```quiz
id: test-bad-int
type: choice
part: "Привязка параметров"
prompt: "Контроллер с [ApiController], действие Get(int page). Запрос ?page=abc. Что получит клиент?"
options:
  - "400 с ошибкой привязки для page"
  - "200, page = 0"
  - "500 из-за FormatException"
  - "404"
answer: 0
explain: |
  Ошибка преобразования попадает в ModelState, и `[ApiController]` отвечает 400 до вызова действия.
```

```quiz
id: test-json-read-case
type: choice
part: "Привязка параметров"
prompt: "Клиент прислал {\"PRODUCTID\": 5}, а свойство модели — ProductId. Что будет с настройками веб-приложения по умолчанию?"
options:
  - "Значение привяжется: при чтении регистр имён не важен"
  - "Значение не привяжется, будет 0"
  - "Ошибка 400"
  - "Исключение"
answer: 0
explain: |
  Веб-настройки System.Text.Json включают сравнение имён без учёта регистра при чтении.
```

```quiz
id: test-annotations
type: multi
part: "Валидация"
prompt: Какие атрибуты относятся к валидации DataAnnotations?
options:
  - "[Required]"
  - "[Range(1, 100)]"
  - "[StringLength(50)]"
  - "[HttpGet]"
answer: [0, 1, 2]
explain: |
  `[HttpGet]` — атрибут маршрутизации.
```

```quiz
id: test-errors-shape
type: choice
part: "Валидация"
prompt: Что содержит поле errors в ValidationProblemDetails?
options:
  - "Словарь: имя поля → список сообщений об ошибках"
  - "Стек вызовов исключения"
  - "Список всех полей модели"
  - "Код ошибки базы данных"
answer: 0
explain: |
  По ключам клиент понимает, какие поля формы подсветить.
```

```quiz
id: test-required-nullable
type: choice
part: "Валидация"
prompt: Как сделать так, чтобы отсутствие числа quantity в JSON давало ошибку валидации?
options:
  - "Объявить свойство как int? и пометить [Required]"
  - "Оставить int и пометить [Required]"
  - "Пометить int атрибутом [EmailAddress]"
  - "Никак"
answer: 0
explain: |
  Для `int?` отсутствие значения — `null`, и `[Required]` его ловит. Для `int` значение будет 0.
```

```quiz
id: test-fluent
type: choice
part: "Валидация"
prompt: Чем часто объясняют выбор FluentValidation вместо атрибутов DataAnnotations?
options:
  - "Правила описываются кодом в отдельном классе: проще сложная логика и тестирование"
  - "Атрибуты DataAnnotations не работают в .NET 10"
  - "FluentValidation проверяет данные в базе автоматически"
  - "Он встроен в C#"
answer: 0
explain: |
  Модель остаётся чистой, а валидатор можно протестировать отдельно и внедрить в него зависимости.
```

```quiz
id: test-overposting
type: choice
part: "Модели запросов и ответов"
prompt: Как защититься от overposting?
options:
  - "Принимать DTO только с разрешёнными для операции полями и переносить их в сущность явно"
  - "Включить HTTPS"
  - "Пометить сущность [ApiController]"
  - "Проверять Content-Type"
answer: 0
explain: |
  Поля, которых нет в DTO, клиент изменить не может, сколько бы лишнего ни прислал.
```

```quiz
id: test-cycle
type: choice
part: "Модели запросов и ответов"
prompt: При возврате сущности Order с навигационным свойством Customer, у которого есть список Orders, сериализация падает. Почему?
options:
  - "Ссылки зацикливаются: заказ → клиент → его заказы → тот же заказ…"
  - "System.Text.Json не умеет сериализовать списки"
  - "Нельзя возвращать объекты из контроллера"
  - "Не хватает атрибута [FromBody]"
answer: 0
explain: |
  DTO ответа без обратных ссылок решает проблему и заодно скрывает лишние поля.
```

```quiz
id: test-record-dto
type: choice
part: "Модели запросов и ответов"
prompt: Чем record удобен для DTO?
options:
  - "Короткая запись, неизменяемость и равенство по значению; System.Text.Json создаёт его через конструктор"
  - "Только record можно сериализовать в JSON"
  - "record хранится в базе данных автоматически"
  - "record быстрее передаётся по сети"
answer: 0
explain: |
  Для обычного класса DTO тоже работает — record просто убирает лишний код.
```

```quiz
id: test-size-limit
type: choice
part: "Модели запросов и ответов"
level: middle
prompt: Как разрешить загрузку файла 200 МБ только для одного действия?
options:
  - "Атрибутом [RequestSizeLimit] на этом действии и чтением файла потоком"
  - "Отключить все ограничения Kestrel"
  - "Принять файл как [FromBody] string"
  - "Никак, лимит жёсткий"
answer: 0
explain: |
  Глобальный лимит защищает остальные конечные точки, а точечное исключение — только там, где оно нужно.
```

```quiz
id: test-bindasync
type: choice
part: "Модели запросов и ответов"
level: middle
prompt: Как в minimal API привязать параметр своего типа, которому нужен весь HttpContext (например, заголовки и маршрут)?
options:
  - "Объявить в типе статический метод BindAsync(HttpContext)"
  - "Объявить метод ToString"
  - "Пометить тип [FromBody]"
  - "Это возможно только в контроллерах"
answer: 0
explain: |
  `TryParse` получает одну строку, `BindAsync` — весь контекст запроса.
```

::::
