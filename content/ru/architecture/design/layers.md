---
id: arch.design.layers
title: Слои и чистая архитектура
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 1
requires: [testing.integration.webapp]
quickCheck: [dependency-direction, business-logic-place, repository-why, rich-model]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-fat-controller
type: choice
prompt: "Контроллер на 600 строк сам проверяет данные, считает скидки, пишет SQL через DbContext и отправляет письма. Что станет сложнее всего?"
options:
  - "Переиспользовать и тестировать логику: она привязана к HTTP и базе, а любое изменение задевает всё сразу"
  - "Ничего, так быстрее работает"
  - "Скомпилировать проект"
  - "Добавить новый эндпоинт"
answer: 0
explain: |
  Когда всё смешано в одном месте, расчёт скидки нельзя вызвать из фоновой задачи и нельзя проверить без базы и HTTP.
```

::::

::::part Слои и зависимости

### Зачем делить код на слои

В маленьком приложении всё можно держать в контроллерах. С ростом появляются вопросы: где правило «скидка 10 % от 1000», если его нужно применить и в API, и в фоновой задаче? Как проверить его без базы? Ответ — разделить код по **ответственности**.

Классическая **слоистая архитектура**:

| Слой | Что в нём | Пример |
|---|---|---|
| Представление (API) | HTTP: маршруты, привязка, коды ответов | контроллеры, minimal API, DTO запросов |
| Приложение (Application) | сценарии использования: что сделать по запросу | `PlaceOrderHandler`, транзакция, вызов почты |
| Домен (Domain) | бизнес-правила и понятия предметной области | `Order`, `Money`, правило скидки |
| Инфраструктура | доступ к внешнему миру | `DbContext`, репозитории, SMTP, HTTP-клиенты |

### Направление зависимостей

В простой слоистой схеме каждый слой зависит от следующего вниз: API → Application → Domain → Infrastructure. Минус: бизнес-логика зависит от базы данных, и поменять или подменить хранилище тяжело.

**Чистая архитектура** (а также луковая, гексагональная — по сути одно и то же) переворачивает это:

- **Домен в центре** и ни от чего не зависит: ни от EF Core, ни от ASP.NET.
- **Application** зависит только от домена. Всё внешнее он описывает **интерфейсами** («портами»): `IOrderRepository`, `IEmailSender`, `IClock`.
- **Infrastructure** реализует эти интерфейсы и зависит от Application и домена.
- **API** собирает всё вместе: регистрирует реализации в DI (это **composition root**).

Зависимости в коде направлены **внутрь**, к домену. Это и есть принцип инверсии зависимостей (DIP из SOLID): высокоуровневые правила не зависят от деталей, детали зависят от абстракций, которые объявлены рядом с правилами.

```text
Api ──► Application ──► Domain
 │           ▲
 └──► Infrastructure
```

В решении .NET это обычно отдельные проекты: `Shop.Domain`, `Shop.Application`, `Shop.Infrastructure`, `Shop.Api`. Ссылки между проектами не дают нарушить направление: из `Shop.Domain` просто нет ссылки на EF Core.

```quiz
id: dependency-direction
type: choice
prompt: В чистой архитектуре от чего зависит слой домена?
options:
  - "Ни от чего: ни от базы, ни от веб-фреймворка, ни от других слоёв"
  - "От инфраструктуры, чтобы сохранять данные"
  - "От API, чтобы знать формат запросов"
  - "От всех слоёв сразу"
answer: 0
explain: |
  Зависимости направлены внутрь. Домен — центр, детали (база, HTTP, почта) зависят от него, а не наоборот.
variants:
  - prompt: Где объявлен интерфейс IOrderRepository в чистой архитектуре, а где — его реализация на EF Core?
    options:
      - "Интерфейс — в Application (или домене), реализация — в Infrastructure"
      - "Интерфейс и реализация — в Infrastructure"
      - "Интерфейс — в Infrastructure, реализация — в домене"
      - "Оба в API"
    explain: |
      Абстракция живёт рядом с тем, кто её использует. Так Application не зависит от EF Core.
```

```quiz
id: composition-root
type: choice
prompt: Где в приложении ASP.NET Core с чистой архитектурой регистрируют реализации интерфейсов из Infrastructure?
options:
  - "В проекте API, при настройке DI — это composition root"
  - "В домене"
  - "В каждом сервисе через new"
  - "В Application"
answer: 0
explain: |
  Только внешний слой знает обо всех реализациях и связывает их с интерфейсами.
```

::::

::::part Где что лежит

### Бизнес-логика

Правило предметной области — «нельзя добавить строку в оплаченный заказ», «скидка 10 % от 1000» — живёт в **домене**. Если его написать в контроллере, его придётся дублировать в каждом месте, где меняется заказ.

**Анемичная модель** — сущности только с `get; set;` и сервисы, которые всё делают за них. **Богатая модель** — сущность сама охраняет свои правила:

```csharp
public class Order
{
    private readonly List<OrderLine> _lines = new();
    public IReadOnlyList<OrderLine> Lines => _lines;
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;

    public void AddLine(int productId, int quantity, decimal price)
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Order is not a draft");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        _lines.Add(new OrderLine(productId, quantity, price));
    }

    public decimal Total => _lines.Sum(l => l.Price * l.Quantity);
}
```

Список строк наружу отдаётся только для чтения, статус меняется только методами. Нарушить правило в обход метода нельзя.

### Сценарий использования

Application описывает **что сделать** по запросу, не вдаваясь в HTTP:

```csharp
public class PlaceOrderHandler(IOrderRepository orders, IUnitOfWork uow, IEmailSender email)
{
    public async Task<int> Handle(PlaceOrderCommand cmd, CancellationToken ct)
    {
        var order = new Order(cmd.CustomerId);
        foreach (var line in cmd.Lines)
            order.AddLine(line.ProductId, line.Quantity, line.Price);

        orders.Add(order);
        await uow.SaveChangesAsync(ct);
        await email.SendAsync(cmd.Email, $"Order {order.Id} placed");
        return order.Id;
    }
}
```

Контроллер становится тонким: принять запрос, вызвать обработчик, превратить результат в HTTP-ответ.

### Валидация

- **Формат входных данных** (обязательные поля, длина, email) — на границе, в API: атрибуты, FluentValidation.
- **Бизнес-правила** (заказ не пуст, товар в наличии) — в домене и Application.

### Репозиторий и единица работы

**Репозиторий** — коллекция сущностей с методами в терминах домена: `GetById`, `Add`, `FindActiveByCustomer`. Он скрывает от Application, как именно хранятся данные. **Единица работы** (Unit of Work) — фиксирует все изменения одной транзакцией.

`DbContext` уже реализует оба паттерна: `DbSet` — репозиторий, `SaveChanges` — единица работы. Поэтому споры «нужен ли репозиторий поверх EF Core» не утихают:

- **за**: Application не зависит от EF Core, запросы с именами из домена собраны в одном месте, проще подменить в юнит-тестах;
- **против**: лишний слой, обобщённый `IRepository<T>` с `GetAll()` теряет возможности `IQueryable`, а подменённый репозиторий не проверяет реальный SQL.

Частый компромисс: специализированные репозитории для агрегатов там, где важны правила, и прямые запросы через `DbContext` с проекциями для чтения.

```quiz
id: business-logic-place
type: choice
prompt: Где должно жить правило «в оплаченный заказ нельзя добавлять строки»?
options:
  - "В домене — в методе сущности Order, который меняет строки"
  - "В контроллере перед вызовом сервиса"
  - "В репозитории перед сохранением"
  - "В JavaScript на клиенте"
answer: 0
explain: |
  Тогда правило выполняется при любом способе изменить заказ — из API, фоновой задачи, теста.
variants:
  - prompt: Что делает контроллер в приложении с чистой архитектурой?
    options:
      - "Принимает HTTP-запрос, вызывает сценарий из Application и превращает результат в HTTP-ответ"
      - "Считает бизнес-правила и пишет в базу"
      - "Реализует репозитории"
      - "Хранит состояние между запросами"
    explain: |
      Тонкий контроллер — только адаптер между HTTP и приложением.
```

```quiz
id: rich-model
type: choice
prompt: Чем богатая доменная модель отличается от анемичной?
options:
  - "Сущность сама охраняет свои правила методами, а не отдаёт всё через публичные сеттеры"
  - "В богатой модели больше свойств"
  - "Богатая модель хранится в базе, анемичная — в памяти"
  - "Анемичная модель быстрее"
answer: 0
explain: |
  В анемичной модели правила разбросаны по сервисам, и состояние можно испортить, просто присвоив свойство.
```

```quiz
id: repository-why
type: choice
prompt: Какой аргумент против обобщённого IRepository<T> с методом GetAll() поверх EF Core самый весомый?
options:
  - "Он прячет IQueryable: фильтры и проекции приходится делать в памяти или плодить методы"
  - "EF Core запрещает такие интерфейсы"
  - "Он замедляет компиляцию"
  - "Репозитории не работают с PostgreSQL"
answer: 0
explain: |
  `GetAll().Where(...)` загрузит всю таблицу. Специализированные методы или запросы через `DbContext` с проекциями этого не допускают.
variants:
  - prompt: Какие паттерны уже реализует DbContext в EF Core?
    options:
      - "Репозиторий (DbSet) и единицу работы (SaveChanges)"
      - "Синглтон и фабрику"
      - "Наблюдатель и стратегию"
      - "Никакие"
    explain: |
      Поэтому свой репозиторий поверх EF Core — осознанный выбор, а не обязательный слой.
```

::::

::::part Другие подходы

### Вертикальные срезы

Вместо деления по техническим слоям код делят **по функциям**: папка `Features/PlaceOrder` содержит эндпоинт, команду, обработчик, валидатор и запрос к базе. Изменение одной функции затрагивает одну папку. Общие вещи (домен, инфраструктура) остаются общими. Хорошо подходит, когда функции мало связаны друг с другом.

### Модульный монолит

Одно приложение и одна развёртка, но внутри — **модули** с чёткими границами: «Заказы», «Каталог», «Оплата». Модули общаются через публичные интерфейсы или события, не лезут в таблицы друг друга. Это позволяет разделить систему на сервисы позже, если понадобится, без переписывания.

### Не усложняйте

Четыре проекта и интерфейс на каждый класс для CRUD на пять таблиц — лишняя церемония. Архитектура должна отвечать сложности задачи: простые части можно писать проще, а строгие слои — там, где много бизнес-правил.

:::level middle

### Агрегаты (DDD)

**Агрегат** — группа объектов, которая меняется как единое целое и охраняет общие правила: заказ со строками. Правила:

- снаружи ссылаются только на **корень** агрегата (`Order`), не на `OrderLine` напрямую;
- одна транзакция меняет один агрегат; другие — по идентификатору и через события;
- репозиторий — на агрегат, а не на каждую таблицу.

**Объект-значение** (value object) — понятие без идентичности, сравниваемое по значению: `Money`, `Address`. Неизменяемый, удобно делать `record`.

### CQRS

**Command Query Responsibility Segregation** — разделить изменения и чтение. Команды идут через доменную модель с её правилами. Запросы читают напрямую — проекции через `DbContext`, Dapper или отдельная модель чтения. В простом виде это просто два набора обработчиков в одном приложении; в сложном — отдельная база для чтения, обновляемая событиями.

### MediatR

Библиотека MediatR отправляет команду или запрос нужному обработчику (`mediator.Send(new PlaceOrderCommand(...))`) и позволяет добавить общие шаги — валидацию, логирование, транзакцию — как *pipeline behaviors*. Удобно, но добавляет косвенность: из контроллера не видно, какой код выполнится.

```quiz
id: aggregate-rule
type: choice
prompt: Почему извне агрегата ссылаются только на его корень?
options:
  - "Только корень проверяет общие правила агрегата; прямое изменение вложенного объекта их обойдёт"
  - "Так быстрее работают запросы"
  - "EF Core не умеет загружать вложенные объекты"
  - "Это требование C#"
answer: 0
explain: |
  Например, сумма строк не должна превышать лимит заказа: если менять `OrderLine` напрямую, `Order` об этом не узнает.
```

:::

```quiz
id: vertical-slices
type: choice
prompt: Что такое вертикальный срез (vertical slice)?
options:
  - "Организация кода по функциям: всё для одной функции — эндпоинт, обработчик, запрос — в одном месте"
  - "Разделение базы данных на шарды"
  - "Отдельный микросервис на каждую таблицу"
  - "Слой между доменом и инфраструктурой"
answer: 0
explain: |
  Изменение одной функции затрагивает одну папку, а не четыре слоя.
```

```quiz
id: modular-monolith
type: choice
prompt: Чем модульный монолит отличается от обычного монолита?
options:
  - "Внутри одного приложения — модули с явными границами, которые не лезут в данные и классы друг друга"
  - "Он развёртывается как несколько сервисов"
  - "Он не использует базу данных"
  - "Ничем"
answer: 0
explain: |
  Развёртка одна, но связность контролируется. Это упрощает выделение сервиса позже.
```

::::

::::practice

```quiz
id: arch-test-task
type: code
lang: csharp
prompt: |
  Допишите `ArchRules.Violations` — проверку направления зависимостей, как делают архитектурные тесты (NetArchTest, ArchUnitNET). Типы проекта записаны полным именем в формате `Shop.<Слой>.<Тип>`: слой — второй сегмент (`Shop.Domain.Order` → `Domain`). Уровни слоёв: `Domain` = 0, `Application` = 1, `Infrastructure` = 2, `Api` = 3. Зависимость допустима, если уровень цели **меньше** уровня источника или это тот же слой. Зависимости на типы вне `Shop.` (например `Microsoft.EntityFrameworkCore.DbContext`) допустимы для всех, кроме `Domain` и `Application`. Верните нарушения в виде `"<тип> -> <зависимость>"`, отсортированные по Ordinal.
starter: |
  public static class ArchRules
  {
      public static List<string> Violations(Dictionary<string, List<string>> dependencies)
      {
      }
  }
tests: |
  var deps = new Dictionary<string, List<string>>
  {
      ["Shop.Domain.Order"] = new() { "Shop.Domain.OrderLine", "System.Collections.Generic.List" },
      ["Shop.Application.PlaceOrderHandler"] = new() { "Shop.Domain.Order", "Shop.Infrastructure.AppDbContext" },
      ["Shop.Infrastructure.OrderRepository"] = new() { "Shop.Application.IOrderRepository", "Microsoft.EntityFrameworkCore.DbContext" },
      ["Shop.Api.OrdersController"] = new() { "Shop.Application.PlaceOrderHandler", "Shop.Infrastructure.OrderRepository" },
      ["Shop.Domain.Money"] = new() { "Shop.Api.OrdersController" },
  };
  Assert.Equal(new List<string>
  {
      "Shop.Application.PlaceOrderHandler -> Shop.Infrastructure.AppDbContext",
      "Shop.Domain.Money -> Shop.Api.OrdersController",
      "Shop.Domain.Order -> System.Collections.Generic.List",
  }, ArchRules.Violations(deps));

  Assert.Equal(new List<string>(), ArchRules.Violations(new Dictionary<string, List<string>>
  {
      ["Shop.Infrastructure.EmailSender"] = new() { "MailKit.SmtpClient", "Shop.Application.IEmailSender" },
  }));
solution: |
  public static class ArchRules
  {
      private static readonly Dictionary<string, int> Levels = new()
      {
          ["Domain"] = 0,
          ["Application"] = 1,
          ["Infrastructure"] = 2,
          ["Api"] = 3,
      };

      private static string? Layer(string type)
      {
          var parts = type.Split('.');
          return parts.Length >= 3 && parts[0] == "Shop" ? parts[1] : null;
      }

      public static List<string> Violations(Dictionary<string, List<string>> dependencies)
      {
          var result = new List<string>();
          foreach (var (type, deps) in dependencies)
          {
              var level = Levels[Layer(type)!];
              foreach (var dep in deps)
              {
                  var depLayer = Layer(dep);
                  bool ok = depLayer is null
                      ? level >= Levels["Infrastructure"]
                      : Levels[depLayer] <= level;
                  if (!ok) result.Add($"{type} -> {dep}");
              }
          }
          result.Sort(StringComparer.Ordinal);
          return result;
      }
  }
explain: |
  Домен по условию не может зависеть даже от `System.Collections.Generic` — в реальных правилах для BCL делают исключение, а запрещают конкретные пакеты (EF Core, ASP.NET). Главное нарушение здесь — обработчик из Application, который знает про `AppDbContext`: он должен работать через интерфейс репозитория.
variants:
  - prompt: |
      Допишите `ProjectRefs.Check` — проверку ссылок между проектами решения. `references` — пары «проект → проект, на который он ссылается». Разрешённые ссылки: `Api` → `Application`, `Api` → `Infrastructure`, `Infrastructure` → `Application`, `Infrastructure` → `Domain`, `Application` → `Domain`; `Tests` может ссылаться на любой проект. Верните список проблем: для запрещённой ссылки — `"forbidden: A -> B"`; если ссылки образуют цикл (A ссылается на B и B на A, напрямую), дополнительно `"cycle: A <-> B"` с именами в порядке Ordinal, один раз на пару. Итоговый список отсортируйте по Ordinal.
    starter: |
      public static class ProjectRefs
      {
          public static List<string> Check(List<(string From, string To)> references)
          {
          }
      }
    tests: |
      var refs = new List<(string, string)>
      {
          ("Api", "Application"),
          ("Api", "Infrastructure"),
          ("Application", "Domain"),
          ("Application", "Infrastructure"),
          ("Infrastructure", "Application"),
          ("Domain", "Application"),
          ("Tests", "Api"),
          ("Tests", "Domain"),
      };
      Assert.Equal(new List<string>
      {
          "cycle: Application <-> Domain",
          "cycle: Application <-> Infrastructure",
          "forbidden: Application -> Infrastructure",
          "forbidden: Domain -> Application",
      }, ProjectRefs.Check(refs));

      Assert.Equal(new List<string>(), ProjectRefs.Check(new List<(string, string)> { ("Api", "Application"), ("Application", "Domain") }));
    solution: |
      public static class ProjectRefs
      {
          private static readonly HashSet<(string, string)> Allowed = new()
          {
              ("Api", "Application"),
              ("Api", "Infrastructure"),
              ("Infrastructure", "Application"),
              ("Infrastructure", "Domain"),
              ("Application", "Domain"),
          };

          public static List<string> Check(List<(string From, string To)> references)
          {
              var problems = new SortedSet<string>(StringComparer.Ordinal);
              var set = references.ToHashSet();
              foreach (var (from, to) in references)
              {
                  if (from != "Tests" && !Allowed.Contains((from, to)))
                      problems.Add($"forbidden: {from} -> {to}");
                  if (set.Contains((to, from)))
                  {
                      var pair = new[] { from, to }.OrderBy(x => x, StringComparer.Ordinal).ToArray();
                      problems.Add($"cycle: {pair[0]} <-> {pair[1]}");
                  }
              }
              return problems.ToList();
          }
      }
    explain: |
      В .NET компилятор сам не даст создать прямой цикл ссылок между проектами, но правила направления он не знает. Их проверяют архитектурными тестами в CI, чтобы слои не «протекали» со временем.
```

```quiz
id: aggregate-task
type: code
lang: csharp
prompt: |
  Допишите агрегат `Order`. `AddLine(productId, quantity, price)`: только в статусе `Draft`, иначе `InvalidOperationException("Order is not a draft")`; `quantity <= 0` или `price < 0` — `ArgumentOutOfRangeException`; строка с тем же товаром не добавляется второй раз, а увеличивает количество существующей (цена остаётся прежней). `RemoveLine(productId)` — только в `Draft`; нет такой строки — ничего не делать. `Submit()`: только из `Draft`; без строк — `InvalidOperationException("Order is empty")`; переводит в `Submitted`. `Total` — сумма `price * quantity`. Строки наружу — только для чтения.
starter: |
  public enum OrderStatus { Draft, Submitted }

  public record OrderLine(int ProductId, int Quantity, decimal Price);

  public class Order
  {
      public OrderStatus Status { get; private set; } = OrderStatus.Draft;
      public IReadOnlyList<OrderLine> Lines => throw new NotImplementedException();
      public decimal Total => throw new NotImplementedException();

      public void AddLine(int productId, int quantity, decimal price)
      {
      }

      public void RemoveLine(int productId)
      {
      }

      public void Submit()
      {
      }
  }
tests: |
  var order = new Order();
  Assert.Throws<InvalidOperationException>(() => order.Submit());

  order.AddLine(1, 2, 100m);
  order.AddLine(2, 1, 50m);
  order.AddLine(1, 3, 999m);
  Assert.Equal(2, order.Lines.Count);
  Assert.Equal(new OrderLine(1, 5, 100m), order.Lines[0]);
  Assert.Equal(550m, order.Total);

  Assert.Throws<ArgumentOutOfRangeException>(() => order.AddLine(3, 0, 10m));
  Assert.Throws<ArgumentOutOfRangeException>(() => order.AddLine(3, 1, -1m));

  order.RemoveLine(2);
  order.RemoveLine(42);
  Assert.Equal(500m, order.Total);

  order.Submit();
  Assert.Equal(OrderStatus.Submitted, order.Status);
  var e = Assert.Throws<InvalidOperationException>(() => order.AddLine(4, 1, 10m));
  Assert.Equal("Order is not a draft", e.Message);
  Assert.Throws<InvalidOperationException>(() => order.RemoveLine(1));
  Assert.Throws<InvalidOperationException>(() => order.Submit());
  Assert.False(order.Lines is List<OrderLine>);
solution: |
  public enum OrderStatus { Draft, Submitted }

  public record OrderLine(int ProductId, int Quantity, decimal Price);

  public class Order
  {
      private readonly List<OrderLine> _lines = new();

      public OrderStatus Status { get; private set; } = OrderStatus.Draft;
      public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
      public decimal Total => _lines.Sum(l => l.Price * l.Quantity);

      private void EnsureDraft()
      {
          if (Status != OrderStatus.Draft) throw new InvalidOperationException("Order is not a draft");
      }

      public void AddLine(int productId, int quantity, decimal price)
      {
          EnsureDraft();
          if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
          if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));

          var index = _lines.FindIndex(l => l.ProductId == productId);
          if (index >= 0)
              _lines[index] = _lines[index] with { Quantity = _lines[index].Quantity + quantity };
          else
              _lines.Add(new OrderLine(productId, quantity, price));
      }

      public void RemoveLine(int productId)
      {
          EnsureDraft();
          _lines.RemoveAll(l => l.ProductId == productId);
      }

      public void Submit()
      {
          EnsureDraft();
          if (_lines.Count == 0) throw new InvalidOperationException("Order is empty");
          Status = OrderStatus.Submitted;
      }
  }
explain: |
  `AsReadOnly()` отдаёт обёртку: снаружи нельзя привести её к `List<T>` и добавить строку в обход правил. Все изменения идут через методы корня, поэтому правило «только черновик» проверяется в одном месте.
variants:
  - prompt: |
      Допишите объект-значение `Money`. Создаётся через конструктор `(decimal amount, string currency)`: отрицательная сумма — `ArgumentOutOfRangeException`; валюта — ровно 3 латинские буквы, иначе `ArgumentException`; валюта хранится в верхнем регистре, сумма округляется до 2 знаков (`MidpointRounding.AwayFromZero`). Сравнение — по значению (`record` подходит). `Add(other)` и `Subtract(other)` возвращают новый объект; разные валюты — `InvalidOperationException("Currency mismatch")`; результат вычитания меньше нуля — `InvalidOperationException("Negative money")`. `ToString()` — `"12.50 USD"` (всегда два знака, точка).
    starter: |
      public record Money
      {
          public Money(decimal amount, string currency)
          {
          }

          public decimal Amount { get; }
          public string Currency { get; } = "";

          public Money Add(Money other)
          {
          }

          public Money Subtract(Money other)
          {
          }

          public override string ToString()
          {
          }
      }
    tests: |
      var a = new Money(10.005m, "usd");
      Assert.Equal(10.01m, a.Amount);
      Assert.Equal("USD", a.Currency);
      Assert.Equal(new Money(10.01m, "USD"), a);
      Assert.Equal("10.01 USD", a.ToString());
      Assert.Equal("12.50 USD", a.Add(new Money(2.49m, "USD")).ToString());
      Assert.Equal("0.00 USD", a.Subtract(a).ToString());

      Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-1m, "USD"));
      Assert.Throws<ArgumentException>(() => new Money(1m, "US"));
      Assert.Throws<ArgumentException>(() => new Money(1m, "U5D"));
      var e = Assert.Throws<InvalidOperationException>(() => a.Add(new Money(1m, "EUR")));
      Assert.Equal("Currency mismatch", e.Message);
      var n = Assert.Throws<InvalidOperationException>(() => new Money(1m, "EUR").Subtract(new Money(2m, "EUR")));
      Assert.Equal("Negative money", n.Message);
    solution: |
      public record Money
      {
          public Money(decimal amount, string currency)
          {
              if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
              if (currency is null || currency.Length != 3 || !currency.All(char.IsAsciiLetter))
                  throw new ArgumentException("Currency must be three letters", nameof(currency));
              Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
              Currency = currency.ToUpperInvariant();
          }

          public decimal Amount { get; }
          public string Currency { get; } = "";

          public Money Add(Money other)
          {
              EnsureSameCurrency(other);
              return new Money(Amount + other.Amount, Currency);
          }

          public Money Subtract(Money other)
          {
              EnsureSameCurrency(other);
              var result = Amount - other.Amount;
              if (result < 0) throw new InvalidOperationException("Negative money");
              return new Money(result, Currency);
          }

          private void EnsureSameCurrency(Money other)
          {
              if (other.Currency != Currency) throw new InvalidOperationException("Currency mismatch");
          }

          public override string ToString() =>
              Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + Currency;
      }
    explain: |
      Объект-значение не может оказаться в неверном состоянии: все проверки — в конструкторе, а изменение даёт новый объект. Рядом с `decimal` и `string` по всему коду такие правила пришлось бы повторять в каждом месте.
```

::::

::::traps

- **Зависимости направлены внутрь**: домен ни от чего не зависит.
- **Интерфейс — рядом с тем, кто его использует** (Application), реализация — в Infrastructure.
- **Composition root — API**: только он знает все реализации.
- **Бизнес-правила — в домене**, не в контроллере и не в репозитории.
- **Публичные сеттеры и изменяемые списки ломают инварианты.**
- **`IRepository<T>.GetAll()` поверх EF Core прячет `IQueryable`.**
- **Архитектура должна соответствовать сложности задачи.**

::::

::::summary

```quiz
id: layers-recall
type: recall
prompt: Как устроена чистая архитектура и где в ней что лежит?
answer: |
  **Слои:** API (HTTP), Application (сценарии), Domain (правила и понятия), Infrastructure (база, почта, внешние API).
  **Направление:** зависимости внутрь, домен ни от чего не зависит; Application описывает внешнее интерфейсами-портами, Infrastructure их реализует; API — composition root (регистрация в DI). Это DIP. В решении — отдельные проекты, ссылки не дают нарушить направление.
  **Где что:** бизнес-правила — в домене (богатая модель: методы, приватные сеттеры, read-only коллекции); сценарий — обработчик в Application; контроллер тонкий; формат ввода — на границе, бизнес-правила — внутри.
  **Репозиторий/UoW:** `DbContext` уже реализует оба; свой репозиторий — для агрегатов и независимости, но обобщённый `GetAll` теряет `IQueryable`; чтение — проекциями.
  **Альтернативы:** вертикальные срезы (по функциям), модульный монолит (модули с границами). Сложность архитектуры — по задаче.
  **Middle:** агрегаты (ссылки на корень, одна транзакция — один агрегат), объекты-значения, CQRS, MediatR и pipeline behaviors.
```

::::

::::test

```quiz
id: test-layer-sql
type: choice
part: "Слои и зависимости"
prompt: В каком слое чистой архитектуры находится класс AppDbContext на EF Core?
options:
  - "Infrastructure"
  - "Domain"
  - "Application"
  - "Api"
answer: 0
explain: |
  База — внешняя деталь. Application работает с ней через интерфейсы.
```

```quiz
id: test-dip
type: choice
part: "Слои и зависимости"
prompt: Какой принцип SOLID лежит в основе направления зависимостей в чистой архитектуре?
options:
  - "Принцип инверсии зависимостей (DIP)"
  - "Принцип единственной ответственности (SRP)"
  - "Принцип подстановки Лисков (LSP)"
  - "Принцип открытости/закрытости (OCP)"
answer: 0
explain: |
  Высокоуровневые правила зависят от абстракций, а детали реализуют эти абстракции.
```

```quiz
id: test-onion
type: choice
part: "Слои и зависимости"
prompt: Что общего у чистой, луковой и гексагональной архитектур?
options:
  - "Бизнес-логика в центре и не зависит от инфраструктуры; внешнее подключается через интерфейсы"
  - "Все требуют микросервисов"
  - "Все запрещают базы данных"
  - "Все используют только контроллеры"
answer: 0
explain: |
  Названия и картинки разные, идея одна: зависимости направлены к домену.
```

```quiz
id: test-project-refs
type: choice
part: "Слои и зависимости"
prompt: Как в решении .NET технически не дать домену зависеть от EF Core?
options:
  - "Держать домен в отдельном проекте без ссылки на пакет EF Core"
  - "Договориться в команде"
  - "Сделать классы домена internal"
  - "Это невозможно"
answer: 0
explain: |
  Без ссылки код просто не скомпилируется. Дополнительно направление проверяют архитектурными тестами.
```

```quiz
id: test-thin-controller
type: choice
part: "Где что лежит"
prompt: Какая обязанность НЕ должна быть в контроллере?
options:
  - "Расчёт скидки по правилам магазина"
  - "Привязка тела запроса к DTO"
  - "Вызов обработчика сценария"
  - "Выбор HTTP-кода ответа"
answer: 0
explain: |
  Бизнес-правило должно быть доступно и без HTTP — в домене или Application.
```

```quiz
id: test-validation-place
type: choice
part: "Где что лежит"
prompt: Где проверять, что в запросе поле email заполнено и похоже на адрес?
options:
  - "На границе, в API: атрибуты валидации или FluentValidation"
  - "В репозитории"
  - "В базе через триггер"
  - "Нигде, это лишнее"
answer: 0
explain: |
  Формат входных данных проверяют на входе. Бизнес-правила — внутри приложения.
```

```quiz
id: test-private-setter
type: choice
part: "Где что лежит"
prompt: Зачем у Order.Status приватный сеттер и метод Submit()?
options:
  - "Чтобы статус менялся только через метод, который проверяет правила перехода"
  - "Чтобы EF Core не мог прочитать статус"
  - "Чтобы ускорить сериализацию"
  - "Это требование C#"
answer: 0
explain: |
  Публичный сеттер позволил бы перевести заказ в любой статус в обход правил.
```

```quiz
id: test-uow
type: choice
part: "Где что лежит"
prompt: Что делает единица работы (Unit of Work)?
options:
  - "Собирает изменения нескольких объектов и фиксирует их одной транзакцией"
  - "Выполняет каждый запрос в отдельной транзакции"
  - "Кэширует запросы"
  - "Создаёт объекты"
answer: 0
explain: |
  В EF Core эту роль играет `SaveChanges`.
```

```quiz
id: test-slices
type: choice
part: "Другие подходы"
prompt: В чём главное преимущество вертикальных срезов перед техническими слоями?
options:
  - "Изменение одной функции затрагивает одно место, а не все слои"
  - "Не нужна база данных"
  - "Код быстрее выполняется"
  - "Нельзя написать неправильно"
answer: 0
explain: |
  Связанный код лежит рядом, а несвязанные функции не мешают друг другу.
```

```quiz
id: test-overengineering
type: choice
part: "Другие подходы"
prompt: Внутренний сервис — CRUD на четыре таблицы почти без правил. Что разумно?
options:
  - "Простая структура без лишних слоёв и интерфейсов на каждый класс"
  - "Обязательно четыре проекта, CQRS и MediatR"
  - "Сразу микросервисы"
  - "Отказаться от тестов"
answer: 0
explain: |
  Сложность архитектуры должна соответствовать сложности предметной области.
```

```quiz
id: test-modular-data
type: choice
part: "Другие подходы"
prompt: Модуль «Оплата» в модульном монолите напрямую читает таблицы модуля «Заказы». Что не так?
options:
  - "Нарушена граница модуля: он должен получать данные через публичный интерфейс или события"
  - "Ничего, база общая"
  - "Нужно скопировать таблицы"
  - "Модули не могут общаться"
answer: 0
explain: |
  Иначе любое изменение схемы заказов ломает оплату, и выделить модуль в сервис не получится.
```

```quiz
id: test-value-object
type: choice
part: "Другие подходы"
level: middle
prompt: Чем объект-значение отличается от сущности?
options:
  - "У него нет идентичности: два объекта с одинаковыми значениями равны, и он неизменяем"
  - "Он хранится только в памяти"
  - "У него всегда есть Id"
  - "Он не может содержать методы"
answer: 0
explain: |
  `Money(10, "USD")` равен любому другому `Money(10, "USD")`. Заказ с тем же содержимым — другой заказ.
```

```quiz
id: test-cqrs
type: choice
part: "Другие подходы"
level: middle
prompt: Что означает CQRS в простом виде?
options:
  - "Изменения идут через доменную модель, а чтение — отдельными запросами с проекциями"
  - "Каждый запрос выполняется дважды"
  - "Обязательно две базы данных"
  - "Запросы кэшируются"
answer: 0
explain: |
  Модель для записи охраняет правила, модель для чтения оптимизирована под показ данных. Отдельная база — уже следующий шаг.
```

::::
