---
id: aspnet.security.authorization
title: Авторизация
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 2
requires: [aspnet.security.authentication]
quickCheck: [allow-anonymous, roles-or, policy-and, idor]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-idor
type: choice
prompt: Пользователь открыл свой заказ по адресу /api/orders/1041, поменял число на 1040 и увидел чужой заказ с адресом доставки. Что сделано неправильно?
options:
  - "Сервер проверил только, что пользователь вошёл, но не проверил, что заказ принадлежит ему"
  - "Номера заказов должны быть длиннее"
  - "Нужно было использовать POST вместо GET"
  - "Пользователь нарушил правила, сервер ни при чём"
answer: 0
explain: |
  Аутентификация отвечает «кто ты», но права на конкретный объект нужно проверять отдельно. Длинные или случайные номера лишь усложняют перебор, но не заменяют проверку.
```

::::

::::part [Authorize] и роли

### Закрыть конечную точку

```csharp
[ApiController]
[Route("api/orders")]
[Authorize]  // только аутентифицированные
public class OrdersController : ControllerBase
{
    [HttpGet("{id:int}")]
    public IActionResult Get(int id) => ...;

    [HttpGet("public-stats")]
    [AllowAnonymous]  // исключение: доступно всем
    public IActionResult Stats() => ...;
}
```

- `[Authorize]` на контроллере действует на все его действия.
- `[AllowAnonymous]` **отменяет** любые `[Authorize]` — и на действии, и на контроллере.

В minimal API то же самое делают методы:

```csharp
app.MapGet("/orders/{id:int}", GetOrder).RequireAuthorization();
app.MapGet("/health", () => "ok").AllowAnonymous();

var admin = app.MapGroup("/admin").RequireAuthorization("AdminOnly");
```

### Роли

Роль — это утверждение типа `ClaimTypes.Role`. Проверка по ролям:

```csharp
[Authorize(Roles = "Admin,Manager")]  // Admin ИЛИ Manager
public IActionResult Refund(int id) => ...;
```

Роли в одном атрибуте через запятую — это **«или»**. Несколько атрибутов — **«и»**: должны выполниться все.

```csharp
[Authorize(Roles = "Manager")]
[Authorize(Roles = "Finance")]  // нужны обе роли сразу
public IActionResult CloseMonth() => ...;
```

### Закрыто по умолчанию

Забыть `[Authorize]` на новом контроллере легко. Безопаснее закрыть всё по умолчанию и явно открывать нужное:

```csharp
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
```

`FallbackPolicy` применяется к конечным точкам без каких-либо атрибутов авторизации. Страница входа, проверка здоровья и прочие открытые адреса помечаются `[AllowAnonymous]`.

```quiz
id: allow-anonymous
type: choice
prompt: На контроллере стоит [Authorize(Roles = "Admin")], а на его действии — [AllowAnonymous]. Кто сможет вызвать это действие?
options:
  - "Любой, даже неаутентифицированный пользователь"
  - "Только Admin"
  - "Любой аутентифицированный пользователь"
  - "Никто: атрибуты противоречат друг другу"
answer: 0
explain: |
  `[AllowAnonymous]` отменяет все проверки авторизации для конечной точки, где бы ни стоял `[Authorize]`.
variants:
  - prompt: Задана FallbackPolicy с RequireAuthenticatedUser. На действии нет никаких атрибутов авторизации. Кто сможет его вызвать?
    options:
      - "Только аутентифицированные пользователи"
      - "Любой, раз атрибутов нет"
      - "Только администраторы"
      - "Никто"
    explain: |
      `FallbackPolicy` применяется именно к конечным точкам без атрибутов авторизации — так приложение закрыто по умолчанию.
```

```quiz
id: roles-or
type: choice
prompt: "На действии стоит [Authorize(Roles = \"Admin,Support\")]. У пользователя только роль Support. Пройдёт ли проверка?"
options:
  - "Да: роли через запятую в одном атрибуте — это «или»"
  - "Нет: нужны обе роли"
  - "Нет: Support — не роль администратора"
  - "Только для GET-запросов"
answer: 0
explain: |
  Перечисление в одном атрибуте — любая из ролей. «И» получается несколькими атрибутами.
variants:
  - prompt: "На действии два атрибута: [Authorize(Roles = \"Admin\")] и [Authorize(Roles = \"Support\")]. У пользователя только роль Support. Пройдёт ли проверка?"
    options:
      - "Нет: каждый атрибут проверяется отдельно, и нужны обе роли"
      - "Да: достаточно одной из ролей"
      - "Да: последний атрибут перекрывает первый"
      - "Будет ошибка компиляции"
    explain: |
      Несколько атрибутов `[Authorize]` должны выполниться все — это «и».
```

::::

::::part Политики

### Проблема ролей

Роль — грубый инструмент: «менеджеру можно делать возвраты» зашито в коде как `Roles = "Manager"`. Появится роль «старший оператор», которой тоже можно, — придётся менять атрибуты по всему проекту. Кроме того, бывают правила не про роли: «старше 18», «оплачена подписка», «email подтверждён».

### Политика — именованное правило

```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("CanRefund", p => p.RequireClaim("permission", "refunds.create"))
    .AddPolicy("AdminOnly", p => p.RequireRole("Admin"))
    .AddPolicy("VerifiedEmail", p => p
        .RequireAuthenticatedUser()
        .RequireClaim("email_verified", "true"));

[Authorize(Policy = "CanRefund")]
public IActionResult Refund(int id) => ...;
```

Код проверяет **имя политики**, а что в неё входит, решается в одном месте. Политика выполнена, когда выполнены **все** её требования.

### Свои требования

Сложное правило оформляют как требование и обработчик:

```csharp
public sealed class MinimumAgeRequirement(int age) : IAuthorizationRequirement
{
    public int Age { get; } = age;
}

public sealed class MinimumAgeHandler : AuthorizationHandler<MinimumAgeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, MinimumAgeRequirement requirement)
    {
        var birth = context.User.FindFirstValue(ClaimTypes.DateOfBirth);
        if (birth is not null && Age(DateOnly.Parse(birth)) >= requirement.Age)
            context.Succeed(requirement);
        return Task.CompletedTask;  // не вызвали Succeed — требование не выполнено
    }
}

builder.Services.AddSingleton<IAuthorizationHandler, MinimumAgeHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Adult", p => p.AddRequirements(new MinimumAgeRequirement(18)));
```

Если у одного требования несколько обработчиков, достаточно, чтобы **один** вызвал `Succeed` (например, «возраст ≥ 18» **или** «есть разрешение опекуна»). Обработчик может и явно провалить проверку — `context.Fail()`; тогда требование не выполнено, что бы ни сказали остальные.

### 401 или 403

Если политика не выполнена, а пользователь не аутентифицирован — **Challenge** (401). Если аутентифицирован — **Forbid** (403).

```quiz
id: policy-and
type: choice
prompt: "Политика: p.RequireRole(\"Manager\").RequireClaim(\"department\", \"sales\"). У пользователя роль Manager и claim department = support. Пройдёт ли проверка?"
options:
  - "Нет: политика требует выполнения всех требований"
  - "Да: достаточно роли"
  - "Да: достаточно любого из требований"
  - "Будет ошибка конфигурации"
answer: 0
explain: |
  Требования внутри политики соединяются через «и». Роль есть, но значение claim не подходит.
variants:
  - prompt: "У требования MinimumAgeRequirement два обработчика: один проверяет возраст, другой — разрешение опекуна. Пользователю 16, но разрешение есть, и второй обработчик вызвал Succeed. Пройдёт ли требование?"
    options:
      - "Да: для требования достаточно, чтобы один обработчик вызвал Succeed (если никто не вызвал Fail)"
      - "Нет: все обработчики должны вызвать Succeed"
      - "Нет: возраст важнее"
      - "Результат зависит от порядка регистрации"
    explain: |
      Несколько обработчиков одного требования — это «или». Явный `Fail` в любом из них проваливает требование.
```

```quiz
id: why-policy
type: choice
prompt: Чем [Authorize(Policy = "CanRefund")] лучше, чем [Authorize(Roles = "Manager,SeniorOperator")] на каждом действии с возвратами?
options:
  - "Правило «кому можно делать возвраты» описано в одном месте, и его можно менять, не трогая контроллеры"
  - "Политики работают быстрее ролей"
  - "Роли устарели и удалены из .NET"
  - "Ничем"
answer: 0
explain: |
  Код спрашивает «можно ли делать возвраты», а не перечисляет роли. Новая роль или переход на разрешения меняет только регистрацию политики.
```

::::

::::part Доступ к ресурсам

### Атрибута недостаточно

`[Authorize(Policy = "CanEditOrders")]` скажет, что пользователь вообще может редактировать заказы. Но **какой** заказ — свой или чужой — атрибут не знает: заказ ещё не загружен из базы. Это проверяется в коде, когда ресурс уже в руках.

### IDOR

Если проверки владельца нет, пользователь меняет идентификатор в адресе и получает чужие данные. Это **IDOR** (insecure direct object reference) — одна из самых частых уязвимостей API. Правило: каждый запрос к объекту по идентификатору проверяет, имеет ли пользователь право на **этот** объект.

Простейший способ — фильтровать запрос к базе по владельцу:

```csharp
var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == userId);
if (order is null) return NotFound();
```

### Авторизация на основе ресурса

Когда правило сложнее («владелец или поддержка, но отменить можно только не отправленный заказ»), его выносят в обработчик с ресурсом и вызывают `IAuthorizationService`:

```csharp
public sealed class OrderCancelHandler
    : AuthorizationHandler<CancelRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, CancelRequirement req, Order order)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (context.User.IsInRole("Admin")
            || (order.CustomerId.ToString() == userId && !order.Shipped))
            context.Succeed(req);
        return Task.CompletedTask;
    }
}

// в действии
var order = await db.Orders.FindAsync(id);
if (order is null) return NotFound();
var result = await authorization.AuthorizeAsync(User, order, "CanCancel");
if (!result.Succeeded) return Forbid();
```

### 403 или 404

На чужой объект можно ответить 403 — но так пользователь узнает, что объект **существует**. Если сам факт существования — информация (чужие заказы, документы), отвечают **404**, как будто объекта нет.

:::level middle

### Разрешения вместо ролей

В больших системах роли раскладывают на **разрешения** (permissions): `orders.read`, `orders.refund`. Роль — набор разрешений, хранится в базе и настраивается без деплоя. Политики проверяют разрешения, а не роли.

### Преобразование claims

`IClaimsTransformation` вызывается после аутентификации и может добавить в `User` утверждения из базы — например, разрешения по ролям. Он вызывается на **каждый** запрос, поэтому результат кэшируют.

### CORS — не авторизация

CORS говорит **браузеру**, страницам с каких сайтов можно читать ответы API. Он не мешает curl, Postman или другому серверу вызвать API напрямую. Защита данных — только аутентификация и авторизация на сервере.

```quiz
id: cors-not-auth
type: choice
prompt: API разрешает CORS только для https://shop.example. Защищает ли это API от вызовов злоумышленника через curl?
options:
  - "Нет: CORS проверяет браузер, а curl и серверы его не соблюдают"
  - "Да, сервер отклонит запрос с другого адреса"
  - "Да, если включить HTTPS"
  - "Только для POST-запросов"
answer: 0
explain: |
  CORS — правило для браузера о чтении ответов чужими страницами. Защита данных — аутентификация и авторизация.
```

:::

```quiz
id: idor
type: choice
prompt: Как обработчик GET /api/orders/{id} должен защитить заказы пользователей друг от друга?
options:
  - "Загружать заказ с условием «id и владелец — текущий пользователь» и отвечать 404, если не найден"
  - "Достаточно [Authorize] на контроллере"
  - "Скрыть идентификаторы заказов в интерфейсе"
  - "Проверять Referer запроса"
answer: 0
explain: |
  `[Authorize]` проверяет, что пользователь вошёл, но не связь пользователя с конкретным заказом. Проверка владельца — на каждом запросе к объекту.
variants:
  - prompt: Почему на запрос чужого заказа часто отвечают 404, а не 403?
    options:
      - "403 подтверждает, что заказ с таким номером существует; 404 не раскрывает даже этого"
      - "404 быстрее обрабатывается"
      - "403 нельзя вернуть из контроллера"
      - "Браузер не показывает 403"
    explain: |
      Факт существования объекта тоже может быть информацией. 404 ведёт себя так же, как для несуществующего номера.
```

```quiz
id: resource-handler
type: choice
prompt: Почему правило «отменить заказ может владелец, если заказ не отправлен» не выразить одним атрибутом [Authorize]?
options:
  - "Атрибут проверяется до выполнения действия, когда заказ ещё не загружен — правило зависит от данных ресурса"
  - "Атрибуты не поддерживают политики"
  - "Атрибуты работают только с ролями"
  - "Можно, это обычная политика без ресурса"
answer: 0
explain: |
  Такие правила проверяют в коде через `IAuthorizationService.AuthorizeAsync(User, order, "Policy")` после загрузки ресурса.
```

::::

::::practice

```quiz
id: policy-task
type: code
lang: csharp
prompt: |
  Допишите `PolicyEvaluator.Evaluate` — проверку политики. Политика может требовать аутентификацию (`RequireAuthenticated`), одну из ролей (`AnyRoles`, пустой список — без требования) и claims (`Claims`: тип и допустимые значения; пустой массив значений — подходит любое значение этого типа). Если у политики есть хоть одно требование, а пользователь не аутентифицирован — `Challenge`. Иначе должны выполниться все требования: есть хотя бы одна роль из `AnyRoles`; для каждого требования к claim — есть claim этого типа с допустимым значением. Всё выполнено — `Success`, нет — `Forbid`. Политика без требований — `Success` для всех.
starter: |
  public enum AuthResult { Success, Challenge, Forbid }

  public class AppUser
  {
      public bool IsAuthenticated { get; set; }
      public List<string> Roles { get; set; } = new();
      public List<KeyValuePair<string, string>> Claims { get; set; } = new();
  }

  public class ClaimRequirement
  {
      public string Type { get; set; } = "";
      public string[] AllowedValues { get; set; } = Array.Empty<string>();
  }

  public class Policy
  {
      public bool RequireAuthenticated { get; set; }
      public List<string> AnyRoles { get; set; } = new();
      public List<ClaimRequirement> Claims { get; set; } = new();
  }

  public static class PolicyEvaluator
  {
      public static AuthResult Evaluate(AppUser user, Policy policy)
      {
      }
  }
tests: |
  var anna = new AppUser
  {
      IsAuthenticated = true,
      Roles = new List<string> { "Manager" },
      Claims = new List<KeyValuePair<string, string>> { new("department", "sales"), new("permission", "refunds.create") },
  };
  var guest = new AppUser();

  var refunds = new Policy { Claims = new List<ClaimRequirement> { new() { Type = "permission", AllowedValues = new[] { "refunds.create" } } } };
  Assert.Equal(AuthResult.Success, PolicyEvaluator.Evaluate(anna, refunds));
  Assert.Equal(AuthResult.Challenge, PolicyEvaluator.Evaluate(guest, refunds));

  var salesManager = new Policy
  {
      AnyRoles = new List<string> { "Admin", "Manager" },
      Claims = new List<ClaimRequirement> { new() { Type = "department", AllowedValues = new[] { "sales", "marketing" } } },
  };
  Assert.Equal(AuthResult.Success, PolicyEvaluator.Evaluate(anna, salesManager));

  var supportOnly = new Policy { Claims = new List<ClaimRequirement> { new() { Type = "department", AllowedValues = new[] { "support" } } } };
  Assert.Equal(AuthResult.Forbid, PolicyEvaluator.Evaluate(anna, supportOnly));

  var adminOnly = new Policy { AnyRoles = new List<string> { "Admin" } };
  Assert.Equal(AuthResult.Forbid, PolicyEvaluator.Evaluate(anna, adminOnly));

  var anyEmail = new Policy { Claims = new List<ClaimRequirement> { new() { Type = "email" } } };
  Assert.Equal(AuthResult.Forbid, PolicyEvaluator.Evaluate(anna, anyEmail));
  var bob = new AppUser { IsAuthenticated = true, Claims = new List<KeyValuePair<string, string>> { new("email", "bob@mail.ru") } };
  Assert.Equal(AuthResult.Success, PolicyEvaluator.Evaluate(bob, anyEmail));

  var authenticated = new Policy { RequireAuthenticated = true };
  Assert.Equal(AuthResult.Success, PolicyEvaluator.Evaluate(bob, authenticated));
  Assert.Equal(AuthResult.Challenge, PolicyEvaluator.Evaluate(guest, authenticated));

  Assert.Equal(AuthResult.Success, PolicyEvaluator.Evaluate(guest, new Policy()));
solution: |
  public enum AuthResult { Success, Challenge, Forbid }

  public class AppUser
  {
      public bool IsAuthenticated { get; set; }
      public List<string> Roles { get; set; } = new();
      public List<KeyValuePair<string, string>> Claims { get; set; } = new();
  }

  public class ClaimRequirement
  {
      public string Type { get; set; } = "";
      public string[] AllowedValues { get; set; } = Array.Empty<string>();
  }

  public class Policy
  {
      public bool RequireAuthenticated { get; set; }
      public List<string> AnyRoles { get; set; } = new();
      public List<ClaimRequirement> Claims { get; set; } = new();
  }

  public static class PolicyEvaluator
  {
      public static AuthResult Evaluate(AppUser user, Policy policy)
      {
          bool hasRequirements = policy.RequireAuthenticated || policy.AnyRoles.Count > 0 || policy.Claims.Count > 0;
          if (!hasRequirements)
              return AuthResult.Success;
          if (!user.IsAuthenticated)
              return AuthResult.Challenge;

          if (policy.AnyRoles.Count > 0 && !policy.AnyRoles.Any(user.Roles.Contains))
              return AuthResult.Forbid;

          foreach (var req in policy.Claims)
          {
              bool ok = user.Claims.Any(c => c.Key == req.Type
                  && (req.AllowedValues.Length == 0 || req.AllowedValues.Contains(c.Value)));
              if (!ok)
                  return AuthResult.Forbid;
          }
          return AuthResult.Success;
      }
  }
explain: |
  Внутри списка ролей — «или», между требованиями политики — «и». Различие 401 и 403 зависит только от того, установлена ли личность: неизвестного просят войти, а известному без прав отказывают.
variants:
  - prompt: |
      Допишите `EndpointAuth.Evaluate` — как ASP.NET Core объединяет атрибуты конечной точки. `attributes` — атрибуты `[Authorize]` с контроллера и действия; у каждого `Roles` — `null` (только аутентификация) или строка ролей через запятую (возможны пробелы вокруг имён). Правила: есть `[AllowAnonymous]` (`allowAnonymous`) — `Success`; атрибутов нет — `Success`; пользователь не аутентифицирован — `Challenge`; каждый атрибут должен выполниться (для атрибута с ролями — у пользователя есть хоть одна из перечисленных), иначе `Forbid`.
    starter: |
      public enum AuthResult { Success, Challenge, Forbid }

      public class AppUser
      {
          public bool IsAuthenticated { get; set; }
          public List<string> Roles { get; set; } = new();
      }

      public class AuthorizeData
      {
          public string? Roles { get; set; }
      }

      public static class EndpointAuth
      {
          public static AuthResult Evaluate(AppUser user, List<AuthorizeData> attributes, bool allowAnonymous)
          {
          }
      }
    tests: |
      var support = new AppUser { IsAuthenticated = true, Roles = new List<string> { "Support" } };
      var both = new AppUser { IsAuthenticated = true, Roles = new List<string> { "Manager", "Finance" } };
      var guest = new AppUser();

      var oneAttr = new List<AuthorizeData> { new() { Roles = "Admin, Support" } };
      Assert.Equal(AuthResult.Success, EndpointAuth.Evaluate(support, oneAttr, false));
      Assert.Equal(AuthResult.Challenge, EndpointAuth.Evaluate(guest, oneAttr, false));

      var twoAttrs = new List<AuthorizeData> { new() { Roles = "Manager" }, new() { Roles = "Finance" } };
      Assert.Equal(AuthResult.Success, EndpointAuth.Evaluate(both, twoAttrs, false));
      Assert.Equal(AuthResult.Forbid, EndpointAuth.Evaluate(support, twoAttrs, false));

      var plain = new List<AuthorizeData> { new() };
      Assert.Equal(AuthResult.Success, EndpointAuth.Evaluate(support, plain, false));
      Assert.Equal(AuthResult.Challenge, EndpointAuth.Evaluate(guest, plain, false));

      Assert.Equal(AuthResult.Success, EndpointAuth.Evaluate(guest, twoAttrs, true));
      Assert.Equal(AuthResult.Success, EndpointAuth.Evaluate(guest, new List<AuthorizeData>(), false));
    solution: |
      public enum AuthResult { Success, Challenge, Forbid }

      public class AppUser
      {
          public bool IsAuthenticated { get; set; }
          public List<string> Roles { get; set; } = new();
      }

      public class AuthorizeData
      {
          public string? Roles { get; set; }
      }

      public static class EndpointAuth
      {
          public static AuthResult Evaluate(AppUser user, List<AuthorizeData> attributes, bool allowAnonymous)
          {
              if (allowAnonymous || attributes.Count == 0)
                  return AuthResult.Success;
              if (!user.IsAuthenticated)
                  return AuthResult.Challenge;

              foreach (var attr in attributes)
              {
                  if (attr.Roles is null)
                      continue;
                  var roles = attr.Roles.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                  if (!roles.Any(user.Roles.Contains))
                      return AuthResult.Forbid;
              }
              return AuthResult.Success;
          }
      }
    explain: |
      `[AllowAnonymous]` побеждает всё, роли в одном атрибуте — «или», атрибуты между собой — «и». Отсюда и приём «закрыто по умолчанию»: `FallbackPolicy` работает как атрибут, который неявно стоит на конечных точках без атрибутов.
```

```quiz
id: resource-task
type: code
lang: csharp
prompt: |
  Допишите `OrderAccess.Decide` — авторизацию на основе ресурса. Вернуть HTTP-код: 200 — можно, 403 — нельзя, 404 — заказа нет или пользователь не должен знать о нём. Правила: `order == null` → 404. Пользователь не владелец (`order.CustomerId != user.Id`) и не имеет роли `Admin` или `Support` → 404. `Read`: владельцу, Admin и Support — 200. `Cancel`: Admin — всегда 200; владельцу — 200, если заказ не отправлен (`Shipped`), иначе 403; Support (не владелец) — 403. `Delete`: только Admin — 200, остальным с доступом к заказу — 403.
starter: |
  public enum Operation { Read, Cancel, Delete }

  public class AppUser
  {
      public int Id { get; set; }
      public List<string> Roles { get; set; } = new();
  }

  public class Order
  {
      public int CustomerId { get; set; }
      public bool Shipped { get; set; }
  }

  public static class OrderAccess
  {
      public static int Decide(AppUser user, Order? order, Operation op)
      {
      }
  }
tests: |
  var owner = new AppUser { Id = 7 };
  var stranger = new AppUser { Id = 8 };
  var support = new AppUser { Id = 9, Roles = new List<string> { "Support" } };
  var admin = new AppUser { Id = 1, Roles = new List<string> { "Admin" } };
  var fresh = new Order { CustomerId = 7 };
  var shipped = new Order { CustomerId = 7, Shipped = true };

  Assert.Equal(404, OrderAccess.Decide(owner, null, Operation.Read));
  Assert.Equal(200, OrderAccess.Decide(owner, fresh, Operation.Read));
  Assert.Equal(404, OrderAccess.Decide(stranger, fresh, Operation.Read));
  Assert.Equal(404, OrderAccess.Decide(stranger, fresh, Operation.Delete));
  Assert.Equal(200, OrderAccess.Decide(support, fresh, Operation.Read));
  Assert.Equal(200, OrderAccess.Decide(admin, shipped, Operation.Read));

  Assert.Equal(200, OrderAccess.Decide(owner, fresh, Operation.Cancel));
  Assert.Equal(403, OrderAccess.Decide(owner, shipped, Operation.Cancel));
  Assert.Equal(403, OrderAccess.Decide(support, fresh, Operation.Cancel));
  Assert.Equal(200, OrderAccess.Decide(admin, shipped, Operation.Cancel));

  Assert.Equal(403, OrderAccess.Decide(owner, fresh, Operation.Delete));
  Assert.Equal(403, OrderAccess.Decide(support, fresh, Operation.Delete));
  Assert.Equal(200, OrderAccess.Decide(admin, fresh, Operation.Delete));
solution: |
  public enum Operation { Read, Cancel, Delete }

  public class AppUser
  {
      public int Id { get; set; }
      public List<string> Roles { get; set; } = new();
  }

  public class Order
  {
      public int CustomerId { get; set; }
      public bool Shipped { get; set; }
  }

  public static class OrderAccess
  {
      public static int Decide(AppUser user, Order? order, Operation op)
      {
          if (order is null)
              return 404;

          bool isOwner = order.CustomerId == user.Id;
          bool isAdmin = user.Roles.Contains("Admin");
          bool isSupport = user.Roles.Contains("Support");
          if (!isOwner && !isAdmin && !isSupport)
              return 404;

          bool allowed = op switch
          {
              Operation.Read => true,
              Operation.Cancel => isAdmin || (isOwner && !order.Shipped),
              Operation.Delete => isAdmin,
              _ => false,
          };
          return allowed ? 200 : 403;
      }
  }
explain: |
  Сначала решается, может ли пользователь вообще знать об объекте: если нет — 404, как для несуществующего номера, и перебор идентификаторов ничего не даёт. Затем проверяется конкретная операция с учётом состояния объекта — и это уже 403.
variants:
  - prompt: |
      Допишите `DocumentAccess.Decide` для общих документов. У документа есть `OwnerId` и словарь `Shares`: id пользователя → уровень (`Viewer` или `Editor`). Вернуть 200, 403 или 404. `document == null` → 404. Определите уровень пользователя: владелец — `Owner`; есть в `Shares` — его уровень; иначе — нет доступа → 404. Разрешения: `Read` — всем уровням; `Edit` — `Editor` и `Owner`; `Share` и `Delete` — только `Owner`. Не разрешено — 403.
    starter: |
      public enum Level { Viewer, Editor, Owner }
      public enum DocOperation { Read, Edit, Share, Delete }

      public class Document
      {
          public int OwnerId { get; set; }
          public Dictionary<int, Level> Shares { get; set; } = new();
      }

      public static class DocumentAccess
      {
          public static int Decide(int userId, Document? document, DocOperation op)
          {
          }
      }
    tests: |
      var doc = new Document { OwnerId = 1, Shares = new Dictionary<int, Level> { [2] = Level.Editor, [3] = Level.Viewer } };

      Assert.Equal(404, DocumentAccess.Decide(1, null, DocOperation.Read));
      Assert.Equal(404, DocumentAccess.Decide(4, doc, DocOperation.Read));

      Assert.Equal(200, DocumentAccess.Decide(3, doc, DocOperation.Read));
      Assert.Equal(403, DocumentAccess.Decide(3, doc, DocOperation.Edit));

      Assert.Equal(200, DocumentAccess.Decide(2, doc, DocOperation.Edit));
      Assert.Equal(403, DocumentAccess.Decide(2, doc, DocOperation.Share));
      Assert.Equal(403, DocumentAccess.Decide(2, doc, DocOperation.Delete));

      Assert.Equal(200, DocumentAccess.Decide(1, doc, DocOperation.Share));
      Assert.Equal(200, DocumentAccess.Decide(1, doc, DocOperation.Delete));
      Assert.Equal(200, DocumentAccess.Decide(1, doc, DocOperation.Edit));
    solution: |
      public enum Level { Viewer, Editor, Owner }
      public enum DocOperation { Read, Edit, Share, Delete }

      public class Document
      {
          public int OwnerId { get; set; }
          public Dictionary<int, Level> Shares { get; set; } = new();
      }

      public static class DocumentAccess
      {
          public static int Decide(int userId, Document? document, DocOperation op)
          {
              if (document is null)
                  return 404;

              Level level;
              if (document.OwnerId == userId) level = Level.Owner;
              else if (!document.Shares.TryGetValue(userId, out level)) return 404;

              var required = op switch
              {
                  DocOperation.Read => Level.Viewer,
                  DocOperation.Edit => Level.Editor,
                  _ => Level.Owner,
              };
              return level >= required ? 200 : 403;
          }
      }
    explain: |
      Уровни упорядочены, поэтому проверка сводится к сравнению «уровень пользователя ≥ требуемого». Посторонний получает 404: даже факт существования документа не раскрывается.
```

::::

::::traps

- **`[AllowAnonymous]` отменяет любые `[Authorize]`.**
- **Роли через запятую — «или», несколько атрибутов — «и»**; требования политики — «и», обработчики одного требования — «или».
- **Закрывайте по умолчанию**: `FallbackPolicy` с `RequireAuthenticatedUser`.
- **`[Authorize]` не проверяет права на конкретный объект** — IDOR. Проверяйте владельца при каждом запросе.
- **Чужой объект — часто 404, а не 403**, чтобы не раскрывать его существование.
- **CORS — не защита API.**

::::

::::summary

```quiz
id: authorization-recall
type: recall
prompt: Как устроена авторизация в ASP.NET Core?
answer: |
  **Атрибуты:** `[Authorize]` (контроллер/действие), `[AllowAnonymous]` отменяет любые проверки; minimal API — `RequireAuthorization()`, `AllowAnonymous()`, группы. `FallbackPolicy` — закрыто по умолчанию.
  **Роли:** claim типа Role; `Roles = "A,B"` — «или», несколько атрибутов — «и».
  **Политики:** `AddPolicy(name, p => p.RequireRole/RequireClaim/RequireAuthenticatedUser/AddRequirements)`; все требования — «и». Своё требование: `IAuthorizationRequirement` + `AuthorizationHandler<T>` с `Succeed`; несколько обработчиков требования — «или», `Fail` проваливает.
  **Отказ:** не аутентифицирован → Challenge (401), аутентифицирован → Forbid (403).
  **Ресурсы:** правила, зависящие от объекта, — `IAuthorizationService.AuthorizeAsync(User, resource, policy)` и `AuthorizationHandler<TReq, TResource>`; IDOR — проверять владельца на каждом запросе; чужое — 404.
  **Middle:** разрешения вместо ролей, `IClaimsTransformation` (на каждый запрос, кэшировать), CORS — не авторизация.
```

::::

::::test

```quiz
id: test-controller-authorize
type: choice
part: "[Authorize] и роли"
prompt: "[Authorize] стоит на контроллере. Распространяется ли он на действия этого контроллера без своих атрибутов?"
options:
  - "Да, на все действия контроллера"
  - "Нет, только на конструктор"
  - "Только на действия с [HttpPost]"
  - "Только если повторить атрибут на каждом действии"
answer: 0
explain: |
  Атрибут на контроллере действует на все его действия. Исключения помечают `[AllowAnonymous]`.
```

```quiz
id: test-require-authorization
type: choice
part: "[Authorize] и роли"
prompt: Как в minimal API закрыть сразу все конечные точки с префиксом /admin политикой AdminOnly?
options:
  - "app.MapGroup(\"/admin\").RequireAuthorization(\"AdminOnly\") и регистрировать точки в этой группе"
  - "Поставить [Authorize] над Program.cs"
  - "app.UseAuthorization(\"/admin\")"
  - "Никак, только по одной точке"
answer: 0
explain: |
  Группа передаёт метаданные авторизации всем своим конечным точкам.
```

```quiz
id: test-role-claim
type: choice
part: "[Authorize] и роли"
prompt: Откуда ASP.NET Core берёт роли пользователя для проверки [Authorize(Roles = "Admin")]?
options:
  - "Из claims типа Role в ClaimsPrincipal (из cookie или токена)"
  - "Из базы данных при каждом запросе автоматически"
  - "Из appsettings.json"
  - "Из заголовка X-Role"
answer: 0
explain: |
  Роли — обычные утверждения, которые попали в cookie или токен при входе.
```

```quiz
id: test-fallback
type: choice
part: "[Authorize] и роли"
prompt: Зачем задают FallbackPolicy с RequireAuthenticatedUser?
options:
  - "Чтобы конечные точки без атрибутов авторизации были закрыты по умолчанию"
  - "Чтобы разрешить анонимный доступ ко всему"
  - "Чтобы ускорить проверку токенов"
  - "Чтобы заменить аутентификацию"
answer: 0
explain: |
  Забытый `[Authorize]` на новом контроллере больше не открывает его всем. Открытые адреса помечаются `[AllowAnonymous]` явно.
```

```quiz
id: test-policy-name
type: choice
part: "Политики"
prompt: Как применить к действию политику "CanRefund"?
options:
  - "[Authorize(Policy = \"CanRefund\")]"
  - "[Authorize(Roles = \"CanRefund\")]"
  - "[CanRefund]"
  - "[Policy(\"CanRefund\")] без регистрации"
answer: 0
explain: |
  Политика регистрируется по имени, а атрибут ссылается на это имя через свойство `Policy`.
```

```quiz
id: test-succeed
type: choice
part: "Политики"
prompt: Обработчик требования завершился, не вызвав ни context.Succeed, ни context.Fail. Других обработчиков у требования нет. Выполнено ли требование?
options:
  - "Нет: требование выполнено, только если кто-то вызвал Succeed"
  - "Да: не провалено — значит выполнено"
  - "Будет исключение"
  - "Зависит от роли пользователя"
answer: 0
explain: |
  По умолчанию требование не выполнено. Обработчик подтверждает его явным `Succeed`.
```

```quiz
id: test-403-policy
type: choice
part: "Политики"
prompt: Аутентифицированный пользователь не прошёл политику. Что ответит API с JWT-схемой?
options:
  - "403 Forbidden"
  - "401 Unauthorized"
  - "404 Not Found"
  - "400 Bad Request"
answer: 0
explain: |
  Личность установлена, прав нет — Forbid. 401 был бы для неаутентифицированного пользователя.
```

```quiz
id: test-handler-registration
type: choice
part: "Политики"
prompt: |
  Написан MinimumAgeHandler : AuthorizationHandler<MinimumAgeRequirement>, но политика Adult всегда отказывает. Что, скорее всего, забыли?
options:
  - "Зарегистрировать обработчик в контейнере как IAuthorizationHandler"
  - "Поставить [Authorize] на сам обработчик"
  - "Вызвать UseRouting второй раз"
  - "Сделать обработчик static"
answer: 0
explain: |
  Сервис авторизации находит обработчики через контейнер. Без регистрации никто не вызывает `Succeed`, и требование не выполнено.
```

```quiz
id: test-idor-name
type: choice
part: "Доступ к ресурсам"
prompt: Как называется уязвимость, когда пользователь меняет идентификатор в адресе и получает чужой объект?
options:
  - "IDOR (insecure direct object reference)"
  - "CSRF"
  - "XSS"
  - "SQL-инъекция"
answer: 0
explain: |
  Причина — отсутствие проверки прав на конкретный объект при запросе по идентификатору.
```

```quiz
id: test-authorize-service
type: choice
part: "Доступ к ресурсам"
prompt: Как проверить политику CanEdit для конкретного документа после его загрузки из базы?
options:
  - "await authorizationService.AuthorizeAsync(User, document, \"CanEdit\")"
  - "[Authorize(Policy = \"CanEdit\")] над переменной document"
  - "User.IsInRole(\"CanEdit\")"
  - "document.Authorize(User)"
answer: 0
explain: |
  `IAuthorizationService` передаёт ресурс в обработчики `AuthorizationHandler<TRequirement, TResource>`.
```

```quiz
id: test-filter-owner
type: choice
part: "Доступ к ресурсам"
prompt: Обработчик списка GET /api/orders возвращает db.Orders.ToList() для любого вошедшего пользователя. Что не так?
options:
  - "Каждый пользователь видит все заказы — нужно фильтровать по владельцу (для обычных пользователей)"
  - "Нужно вернуть массив, а не список"
  - "Нужен POST вместо GET"
  - "Ничего, [Authorize] достаточно"
answer: 0
explain: |
  Проверка прав на объекты касается и списков: запрос к базе должен включать условие на владельца.
```

```quiz
id: test-permissions
type: choice
part: "Доступ к ресурсам"
level: middle
prompt: Почему в больших системах проверяют разрешения (orders.refund), а не роли?
options:
  - "Набор разрешений роли настраивается в базе без изменения кода и деплоя"
  - "Роли нельзя хранить в токене"
  - "Разрешения проверяются быстрее"
  - "ASP.NET Core не поддерживает роли"
answer: 0
explain: |
  Код проверяет конкретное действие, а какие роли его дают — это данные, которые меняет администратор.
```

```quiz
id: test-claims-transformation
type: choice
part: "Доступ к ресурсам"
level: middle
prompt: Почему результат IClaimsTransformation, загружающего разрешения из базы, кэшируют?
options:
  - "Он вызывается на каждый запрос — без кэша каждый запрос будет ходить в базу"
  - "Иначе разрешения не попадут в токен"
  - "Он вызывается только один раз при входе"
  - "Кэш требуется для HTTPS"
answer: 0
explain: |
  Преобразование выполняется после аутентификации каждого запроса.
```

::::
