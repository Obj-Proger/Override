---
id: arch.design.behavioral
title: Поведенческие паттерны
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 3
requires: [arch.design.structural]
quickCheck: [strategy-vs-if, observer-leak, chain-order, template-vs-strategy]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-switch
type: choice
prompt: В методе расчёта доставки switch на 8 веток по типу доставки, и каждая новая служба добавляет ветку. Что с этим не так?
options:
  - "Каждое изменение правит один и тот же метод, его трудно тестировать по частям, а ветки разрастаются"
  - "switch в C# работает медленно"
  - "Ничего, это идеальный код"
  - "switch нельзя использовать со строками"
answer: 0
explain: |
  Это нарушение открытости/закрытости: чтобы добавить поведение, приходится менять старый код. Поведенческие паттерны предлагают выносить варианты поведения в отдельные объекты.
```

::::

::::part Стратегия, шаблонный метод, состояние

### Стратегия

**Стратегия** — семейство взаимозаменяемых алгоритмов за общим интерфейсом. Код, который их использует, не знает, какой именно работает.

```csharp
public interface IShippingCost
{
    string Name { get; }
    decimal Calculate(decimal weightKg);
}

public class CourierCost : IShippingCost
{
    public string Name => "courier";
    public decimal Calculate(decimal weightKg) => 300 + 50 * weightKg;
}

public class PickupCost : IShippingCost
{
    public string Name => "pickup";
    public decimal Calculate(decimal weightKg) => 0;
}
```

В ASP.NET Core стратегии регистрируют в DI все сразу: `services.AddScoped<IShippingCost, CourierCost>()` и т. д. — и получают коллекцией `IEnumerable<IShippingCost>`. Выбор по имени — одна строка, а новая служба доставки — новый класс и одна регистрация, без правки старого кода.

Не всякий `switch` нужно превращать в стратегию. Три простых ветки, которые меняются редко, понятнее как `switch`-выражение. Стратегия окупается, когда у вариантов своя логика, свои зависимости или их часто добавляют.

### Шаблонный метод

**Шаблонный метод** — базовый класс задаёт порядок шагов, а наследники переопределяют отдельные шаги:

```csharp
public abstract class ReportExporter
{
    public string Export(IEnumerable<Order> orders)  // шаблон: порядок не меняется
    {
        var sb = new StringBuilder();
        sb.Append(Header());
        foreach (var o in orders) sb.Append(Row(o));
        sb.Append(Footer());
        return sb.ToString();
    }

    protected abstract string Header();
    protected abstract string Row(Order order);
    protected virtual string Footer() => "";  // шаг по умолчанию
}
```

Стратегия заменяет алгоритм **целиком** через композицию, шаблонный метод меняет **шаги** через наследование. Композиция гибче: стратегию можно поменять во время выполнения, наследника — нет.

### Состояние

**Состояние** — поведение объекта зависит от его состояния, и вместо `if (status == ...)` в каждом методе каждое состояние — отдельный объект. Часто достаточно упрощённой формы — **таблицы переходов**: какое событие из какого состояния куда ведёт.

```csharp
private static readonly Dictionary<(OrderStatus, string), OrderStatus> Transitions = new()
{
    [(OrderStatus.New, "pay")] = OrderStatus.Paid,
    [(OrderStatus.Paid, "ship")] = OrderStatus.Shipped,
    [(OrderStatus.New, "cancel")] = OrderStatus.Cancelled,
    [(OrderStatus.Paid, "cancel")] = OrderStatus.Cancelled,
};
```

Недопустимый переход («отправить неоплаченный») сразу виден: его нет в таблице.

```quiz
id: strategy-vs-if
type: choice
prompt: Когда стоит заменить switch на паттерн «Стратегия»?
options:
  - "Когда у вариантов своя логика и зависимости, и их часто добавляют"
  - "Всегда, switch — плохая практика"
  - "Никогда, стратегия медленнее"
  - "Только если веток ровно две"
answer: 0
explain: |
  Для пары простых редко меняющихся веток `switch`-выражение понятнее. Стратегия окупается, когда варианты растут и усложняются.
variants:
  - prompt: Как в ASP.NET Core получить все зарегистрированные реализации IShippingCost?
    options:
      - "Принять в конструктор IEnumerable<IShippingCost>"
      - "Это невозможно, DI вернёт только одну"
      - "Вызвать new для каждого класса"
      - "Через статическое поле"
    explain: |
      DI отдаёт коллекцию всех регистраций интерфейса. Если запросить один `IShippingCost`, придёт последняя зарегистрированная реализация.
```

```quiz
id: template-vs-strategy
type: choice
prompt: Чем шаблонный метод отличается от стратегии?
options:
  - "Шаблонный метод меняет отдельные шаги через наследование, стратегия заменяет алгоритм целиком через композицию"
  - "Это одно и то же"
  - "Стратегия требует наследования, шаблонный метод — интерфейса"
  - "Шаблонный метод работает только со строками"
answer: 0
explain: |
  Стратегию можно заменить во время выполнения, а наследник выбирается раз и навсегда при создании объекта.
variants:
  - prompt: Зачем вместо if (status == ...) в каждом методе использовать таблицу переходов или паттерн «Состояние»?
    options:
      - "Все допустимые переходы собраны в одном месте, и недопустимый переход сразу виден"
      - "Так быстрее работает база данных"
      - "if нельзя использовать с enum"
      - "Это требование EF Core"
    explain: |
      Правила разбросанные по методам легко нарушить при правке одного из них.
```

::::

::::part Наблюдатель, команда, посредник

### Наблюдатель

**Наблюдатель** — объект оповещает подписчиков о событиях, не зная, кто они. В C# паттерн встроен в язык: **события** (`event`).

```csharp
public class OrderService
{
    public event Action<int>? OrderPlaced;

    public void Place(int id)
    {
        // ... сохранить заказ
        OrderPlaced?.Invoke(id);
    }
}

service.OrderPlaced += id => Console.WriteLine($"Send email for {id}");
```

Главная опасность — **утечка памяти**: издатель держит ссылку на подписчика через делегат. Если издатель живёт долго (singleton), а подписчик — коротко, подписчик никогда не будет собран, пока не отпишется (`-=`).

### Доменные события

В приложении с чистой архитектурой наблюдателя часто делают через **доменные события**: сущность записывает «что произошло» (`OrderPaid`), а после сохранения обработчики событий отправляют письмо, начисляют баллы и т. д. Сущность не знает про почту, а каждый обработчик — отдельный маленький класс.

### Команда

**Команда** — действие, упакованное в объект: его можно сохранить, поставить в очередь, повторить, отменить.

```csharp
public interface IEditorCommand
{
    void Execute();
    void Undo();
}
```

Применения: отмена (`Undo`) в редакторах, очереди задач, журнал операций. В веб-приложениях «команда» в смысле CQRS — тот же принцип: `PlaceOrderCommand` — данные запроса на действие, обработчик выполняет его.

### Посредник

**Посредник** (mediator) — объекты общаются не напрямую, а через центральный объект. Библиотека MediatR — посредник между контроллером и обработчиками: контроллер отправляет команду, не зная, кто её обработает.

```quiz
id: observer-leak
type: choice
prompt: Короткоживущий объект подписался на событие singleton-сервиса и не отписался. Что произойдёт?
options:
  - "Объект не будет собран сборщиком мусора, пока жив singleton: тот держит ссылку на него через делегат"
  - "Сборщик мусора соберёт его как обычно"
  - "Событие перестанет работать"
  - "Возникнет исключение при подписке"
answer: 0
explain: |
  Это классическая утечка через события. Решение — отписываться (`-=`), например в `Dispose`.
variants:
  - prompt: Какой механизм C# — встроенная реализация паттерна «Наблюдатель»?
    options:
      - "События (event) и делегаты"
      - "Свойства"
      - "Атрибуты"
      - "Индексаторы"
    explain: |
      Издатель вызывает событие, подписчики добавляют обработчики через `+=` и не зависят друг от друга.
```

```quiz
id: command-why
type: choice
prompt: Что даёт упаковка действия в объект-команду?
options:
  - "Действие можно сохранить, поставить в очередь, повторить или отменить"
  - "Действие выполняется быстрее"
  - "Не нужны классы"
  - "Действие становится потокобезопасным"
answer: 0
explain: |
  Так работают отмена в редакторах, очереди задач и журналы операций.
```

::::

::::part Цепочка обязанностей и итератор

### Цепочка обязанностей

**Цепочка обязанностей** — запрос проходит по цепочке обработчиков. Каждый решает: обработать, передать дальше или остановить цепочку.

Вы уже знаете главный пример — **конвейер middleware** в ASP.NET Core:

```csharp
app.Use(async (context, next) =>
{
    if (!context.Request.Headers.ContainsKey("X-Api-Key"))
    {
        context.Response.StatusCode = 401;  // остановить цепочку
        return;
    }
    await next(context);                    // передать дальше
});
```

Порядок звеньев важен: аутентификация до авторизации, обработка исключений — первой, чтобы ловить ошибки всех следующих. Так же устроены `DelegatingHandler` у `HttpClient` и pipeline behaviors в MediatR.

### Итератор

**Итератор** — последовательный обход коллекции без знания её устройства. В C# — `IEnumerable<T>`/`IEnumerator<T>`, `foreach` и `yield return`. Его используют каждый день, не называя паттерном.

### Как выбирать

| Задача | Паттерн |
|---|---|
| Несколько вариантов алгоритма | Стратегия |
| Общий порядок, разные шаги | Шаблонный метод |
| Поведение зависит от статуса | Состояние / таблица переходов |
| Оповестить многих, не зная их | Наблюдатель, доменные события |
| Действие как объект: очередь, отмена | Команда |
| Последовательная обработка с возможностью остановиться | Цепочка обязанностей |

:::level middle

### Pipeline behaviors

В MediatR общие шаги для всех команд — валидация, логирование, транзакция — оформляются как `IPipelineBehavior<TRequest, TResponse>`. Каждое поведение получает запрос и делегат `next` — это та же цепочка обязанностей, что и middleware, но на уровне приложения, а не HTTP. Порядок регистрации задаёт порядок выполнения.

### Доменные события и транзакция

Если обработчик события отправляет письмо до фиксации транзакции, а транзакция откатится — письмо уйдёт о несуществующем заказе. Поэтому события, которые затрагивают внешний мир, обрабатывают **после** `SaveChanges`, а надёжную доставку во внешние системы делают через таблицу исходящих сообщений (outbox).

```quiz
id: events-after-commit
type: choice
prompt: Почему обработчик доменного события «отправить письмо» запускают после SaveChanges, а не до?
options:
  - "Если транзакция откатится, письмо о несохранённом заказе уже нельзя будет отозвать"
  - "До SaveChanges письма не отправляются технически"
  - "Так быстрее"
  - "Это требование MediatR"
answer: 0
explain: |
  Внешние действия нельзя откатить вместе с транзакцией, поэтому их делают после фиксации.
```

:::

```quiz
id: chain-order
type: choice
prompt: Почему middleware обработки исключений регистрируют первым в конвейере?
options:
  - "Цепочка выполняется по порядку, и только первое звено оборачивает все остальные и ловит их исключения"
  - "Иначе приложение не скомпилируется"
  - "Порядок middleware не важен"
  - "Чтобы оно выполнялось быстрее"
answer: 0
explain: |
  Звено видит исключения только тех звеньев, которые идут после него.
variants:
  - prompt: Что должно сделать звено цепочки обязанностей, чтобы остановить обработку запроса?
    options:
      - "Не вызывать следующее звено (next) и сформировать ответ само"
      - "Бросить исключение в любом случае"
      - "Вызвать next дважды"
      - "Удалить себя из цепочки"
    explain: |
      Например, проверка ключа API возвращает 401 и не передаёт запрос дальше.
```

```quiz
id: pick-pattern
type: choice
prompt: При оплате заказа нужно отправить письмо, начислить баллы и уведомить склад, а класс заказа не должен знать об этих системах. Какой паттерн подходит?
options:
  - "Наблюдатель — через доменное событие OrderPaid и отдельные обработчики"
  - "Синглтон"
  - "Строитель"
  - "Шаблонный метод"
answer: 0
explain: |
  Новая реакция на оплату — новый обработчик, без правки заказа.
```

::::

::::practice

```quiz
id: strategy-task
type: code
lang: csharp
prompt: |
  Допишите `ShippingCalculator`. Он получает набор стратегий `IShippingCost` (у каждой `Name` и `Calculate(weightKg)`). `Cost(name, weightKg)` выбирает стратегию по имени без учёта регистра и возвращает стоимость, округлённую до 2 знаков (`MidpointRounding.AwayFromZero`); неизвестное имя — `ArgumentException($"Unknown shipping: {name}")`; вес `<= 0` — `ArgumentOutOfRangeException`. Две стратегии с одинаковым именем — `ArgumentException` в конструкторе. `Cheapest(weightKg)` — имя самой дешёвой стратегии (при равенстве — первая по алфавиту, Ordinal).
starter: |
  public interface IShippingCost
  {
      string Name { get; }
      decimal Calculate(decimal weightKg);
  }

  public class FixedCost(string name, decimal baseCost, decimal perKg) : IShippingCost
  {
      public string Name => name;
      public decimal Calculate(decimal weightKg) => baseCost + perKg * weightKg;
  }

  public class ShippingCalculator
  {
      public ShippingCalculator(IEnumerable<IShippingCost> strategies)
      {
      }

      public decimal Cost(string name, decimal weightKg)
      {
      }

      public string Cheapest(decimal weightKg)
      {
      }
  }
tests: |
  var calc = new ShippingCalculator(new IShippingCost[]
  {
      new FixedCost("courier", 300m, 50m),
      new FixedCost("post", 150m, 80.555m),
      new FixedCost("pickup", 100m, 0m),
  });

  Assert.Equal(400m, calc.Cost("Courier", 2m));
  Assert.Equal(230.56m, calc.Cost("post", 1m));
  Assert.Equal("pickup", calc.Cheapest(1m));

  var e = Assert.Throws<ArgumentException>(() => calc.Cost("drone", 1m));
  Assert.Equal("Unknown shipping: drone", e.Message);
  Assert.Throws<ArgumentOutOfRangeException>(() => calc.Cost("post", 0m));

  var tie = new ShippingCalculator(new IShippingCost[] { new FixedCost("b", 100m, 0m), new FixedCost("a", 100m, 0m) });
  Assert.Equal("a", tie.Cheapest(1m));

  Assert.Throws<ArgumentException>(() => new ShippingCalculator(new IShippingCost[] { new FixedCost("x", 1m, 0m), new FixedCost("X", 2m, 0m) }));
solution: |
  public interface IShippingCost
  {
      string Name { get; }
      decimal Calculate(decimal weightKg);
  }

  public class FixedCost(string name, decimal baseCost, decimal perKg) : IShippingCost
  {
      public string Name => name;
      public decimal Calculate(decimal weightKg) => baseCost + perKg * weightKg;
  }

  public class ShippingCalculator
  {
      private readonly Dictionary<string, IShippingCost> _strategies = new(StringComparer.OrdinalIgnoreCase);

      public ShippingCalculator(IEnumerable<IShippingCost> strategies)
      {
          foreach (var s in strategies)
          {
              if (!_strategies.TryAdd(s.Name, s))
                  throw new ArgumentException($"Duplicate shipping: {s.Name}");
          }
      }

      public decimal Cost(string name, decimal weightKg)
      {
          if (weightKg <= 0) throw new ArgumentOutOfRangeException(nameof(weightKg));
          if (!_strategies.TryGetValue(name, out var strategy))
              throw new ArgumentException($"Unknown shipping: {name}");
          return Math.Round(strategy.Calculate(weightKg), 2, MidpointRounding.AwayFromZero);
      }

      public string Cheapest(decimal weightKg) =>
          _strategies.Values
              .OrderBy(s => s.Calculate(weightKg))
              .ThenBy(s => s.Name, StringComparer.Ordinal)
              .First().Name;
  }
explain: |
  Калькулятор не знает конкретных служб доставки: новая служба — новый класс и регистрация в DI, а `ShippingCalculator` не меняется. В ASP.NET Core набор стратегий пришёл бы как `IEnumerable<IShippingCost>` из контейнера.
variants:
  - prompt: |
      Допишите `OrderWorkflow` — таблицу переходов статусов заказа. Статусы: `New`, `Paid`, `Shipped`, `Delivered`, `Cancelled`. События: `pay` (New → Paid), `ship` (Paid → Shipped), `deliver` (Shipped → Delivered), `cancel` (New или Paid → Cancelled). `Apply(evt)` меняет статус; недопустимое событие — `InvalidOperationException($"Cannot {evt} when {Status}")`, статус не меняется. `History` — список статусов, начиная с `New`. `Allowed()` — допустимые сейчас события, по алфавиту (Ordinal).
    starter: |
      public enum OrderStatus { New, Paid, Shipped, Delivered, Cancelled }

      public class OrderWorkflow
      {
          public OrderStatus Status { get; private set; } = OrderStatus.New;
          public List<OrderStatus> History { get; } = new();

          public OrderWorkflow()
          {
          }

          public void Apply(string evt)
          {
          }

          public List<string> Allowed()
          {
          }
      }
    tests: |
      var w = new OrderWorkflow();
      Assert.Equal(new List<string> { "cancel", "pay" }, w.Allowed());
      w.Apply("pay");
      Assert.Equal(new List<string> { "cancel", "ship" }, w.Allowed());
      var e = Assert.Throws<InvalidOperationException>(() => w.Apply("deliver"));
      Assert.Equal("Cannot deliver when Paid", e.Message);
      Assert.Equal(OrderStatus.Paid, w.Status);
      w.Apply("ship");
      Assert.Throws<InvalidOperationException>(() => w.Apply("cancel"));
      w.Apply("deliver");
      Assert.Equal(new List<string>(), w.Allowed());
      Assert.Equal(new List<OrderStatus> { OrderStatus.New, OrderStatus.Paid, OrderStatus.Shipped, OrderStatus.Delivered }, w.History);

      var c = new OrderWorkflow();
      c.Apply("cancel");
      Assert.Equal(OrderStatus.Cancelled, c.Status);
      Assert.Throws<InvalidOperationException>(() => c.Apply("pay"));
      Assert.Throws<InvalidOperationException>(() => c.Apply("refund"));
    solution: |
      public enum OrderStatus { New, Paid, Shipped, Delivered, Cancelled }

      public class OrderWorkflow
      {
          private static readonly Dictionary<(OrderStatus, string), OrderStatus> Transitions = new()
          {
              [(OrderStatus.New, "pay")] = OrderStatus.Paid,
              [(OrderStatus.Paid, "ship")] = OrderStatus.Shipped,
              [(OrderStatus.Shipped, "deliver")] = OrderStatus.Delivered,
              [(OrderStatus.New, "cancel")] = OrderStatus.Cancelled,
              [(OrderStatus.Paid, "cancel")] = OrderStatus.Cancelled,
          };

          public OrderStatus Status { get; private set; } = OrderStatus.New;
          public List<OrderStatus> History { get; } = new();

          public OrderWorkflow()
          {
              History.Add(Status);
          }

          public void Apply(string evt)
          {
              if (!Transitions.TryGetValue((Status, evt), out var next))
                  throw new InvalidOperationException($"Cannot {evt} when {Status}");
              Status = next;
              History.Add(next);
          }

          public List<string> Allowed() =>
              Transitions.Keys
                  .Where(k => k.Item1 == Status)
                  .Select(k => k.Item2)
                  .OrderBy(e => e, StringComparer.Ordinal)
                  .ToList();
      }
    explain: |
      Все правила переходов — в одной таблице. Новый статус или событие — новая строка в словаре, а не правка нескольких `if` по разным методам. Такую таблицу легко показать аналитику и проверить тестами.
```

```quiz
id: chain-task
type: code
lang: csharp
prompt: |
  Допишите `Pipeline` — цепочку обработчиков в стиле middleware. `Use(handler)` добавляет звено: `Func<Request, Func<Request, string>, string>` — оно получает запрос и следующее звено (`next`) и возвращает ответ. `Run(endpoint)` задаёт конечный обработчик. `Handle(request)` пропускает запрос по звеньям в порядке добавления; без `Run` конечный обработчик возвращает `"404"`. В тестах звенья пишут в `request.Log`, чтобы проверить порядок.
starter: |
  public class Request
  {
      public string Path { get; set; } = "";
      public string? ApiKey { get; set; }
      public List<string> Log { get; } = new();
  }

  public class Pipeline
  {
      public Pipeline Use(Func<Request, Func<Request, string>, string> handler)
      {
      }

      public Pipeline Run(Func<Request, string> endpoint)
      {
      }

      public string Handle(Request request)
      {
      }
  }
tests: |
  var pipeline = new Pipeline()
      .Use((req, next) =>
      {
          req.Log.Add("errors in");
          try { return next(req); }
          catch (InvalidOperationException) { return "500"; }
          finally { req.Log.Add("errors out"); }
      })
      .Use((req, next) =>
      {
          req.Log.Add("auth");
          return req.ApiKey == "secret" ? next(req) : "401";
      })
      .Run(req => req.Path == "/boom" ? throw new InvalidOperationException() : "200 " + req.Path);

  var ok = new Request { Path = "/orders", ApiKey = "secret" };
  Assert.Equal("200 /orders", pipeline.Handle(ok));
  Assert.Equal(new List<string> { "errors in", "auth", "errors out" }, ok.Log);

  var anon = new Request { Path = "/orders" };
  Assert.Equal("401", pipeline.Handle(anon));

  Assert.Equal("500", pipeline.Handle(new Request { Path = "/boom", ApiKey = "secret" }));
  Assert.Equal("404", new Pipeline().Use((r, next) => next(r)).Handle(new Request()));
  Assert.Equal("200 /x", pipeline.Handle(new Request { Path = "/x", ApiKey = "secret" }));
solution: |
  public class Request
  {
      public string Path { get; set; } = "";
      public string? ApiKey { get; set; }
      public List<string> Log { get; } = new();
  }

  public class Pipeline
  {
      private readonly List<Func<Request, Func<Request, string>, string>> _handlers = new();
      private Func<Request, string> _endpoint = _ => "404";

      public Pipeline Use(Func<Request, Func<Request, string>, string> handler)
      {
          _handlers.Add(handler);
          return this;
      }

      public Pipeline Run(Func<Request, string> endpoint)
      {
          _endpoint = endpoint;
          return this;
      }

      public string Handle(Request request)
      {
          Func<Request, string> next = _endpoint;
          for (int i = _handlers.Count - 1; i >= 0; i--)
          {
              var handler = _handlers[i];
              var following = next;
              next = req => handler(req, following);
          }
          return next(request);
      }
  }
explain: |
  Цепочку собирают с конца: последнее звено оборачивает конечный обработчик, предпоследнее — последнее и так далее. Копия `following` нужна, чтобы лямбда захватила текущее звено, а не переменную `next`, которая меняется в цикле. Так же ASP.NET Core строит конвейер middleware.
variants:
  - prompt: |
      Допишите `EventBus` — простой наблюдатель. `Subscribe(handler)` добавляет обработчик `Action<string>` и возвращает `IDisposable`; его `Dispose()` отписывает обработчик (повторный `Dispose` ничего не делает). `Publish(message)` вызывает обработчики в порядке подписки. Если обработчик бросил исключение, остальные всё равно вызываются, а `Publish` возвращает число упавших обработчиков. Подписка или отписка внутри обработчика не должна ломать текущую рассылку: она вступает в силу со следующей. `Count` — число подписчиков.
    starter: |
      public class EventBus
      {
          public int Count => throw new NotImplementedException();

          public IDisposable Subscribe(Action<string> handler)
          {
          }

          public int Publish(string message)
          {
          }
      }
    tests: |
      var bus = new EventBus();
      var log = new List<string>();
      var a = bus.Subscribe(m => log.Add("a:" + m));
      bus.Subscribe(m => throw new InvalidOperationException());
      IDisposable? late = null;
      bus.Subscribe(m =>
      {
          log.Add("c:" + m);
          late ??= bus.Subscribe(x => log.Add("late:" + x));
      });

      Assert.Equal(1, bus.Publish("1"));
      Assert.Equal(new List<string> { "a:1", "c:1" }, log);
      Assert.Equal(4, bus.Count);

      a.Dispose();
      a.Dispose();
      log.Clear();
      bus.Publish("2");
      Assert.Equal(new List<string> { "c:2", "late:2" }, log);
      Assert.Equal(3, bus.Count);
    solution: |
      public class EventBus
      {
          private readonly List<Action<string>> _handlers = new();

          public int Count => _handlers.Count;

          public IDisposable Subscribe(Action<string> handler)
          {
              _handlers.Add(handler);
              return new Subscription(() => _handlers.Remove(handler));
          }

          public int Publish(string message)
          {
              int failed = 0;
              foreach (var handler in _handlers.ToArray())
              {
                  try { handler(message); }
                  catch (Exception) { failed++; }
              }
              return failed;
          }

          private sealed class Subscription(Action unsubscribe) : IDisposable
          {
              private Action? _unsubscribe = unsubscribe;

              public void Dispose()
              {
                  _unsubscribe?.Invoke();
                  _unsubscribe = null;
              }
          }
      }
    explain: |
      Рассылка идёт по копии списка (`ToArray()`), поэтому подписка внутри обработчика не ломает `foreach`. Возврат `IDisposable` из `Subscribe` — частый в .NET способ отписки (так устроены `IObservable<T>` и `IChangeToken`): её легко поставить в `using` или в `Dispose` подписчика и не забыть, избежав утечки.
```

::::

::::traps

- **Не каждый `switch` — повод для стратегии**: для простых редких веток он понятнее.
- **Шаблонный метод — наследование, стратегия — композиция.**
- **Подписка на событие долгоживущего объекта без отписки — утечка памяти.**
- **Порядок звеньев цепочки важен**: обработка ошибок — первой.
- **Внешние действия по событиям — после фиксации транзакции.**
- **Цепочку собирают с конца**, а замыкание в цикле требует локальной копии.

::::

::::summary

```quiz
id: behavioral-recall
type: recall
prompt: Какие поведенческие паттерны нужно знать и где они встречаются в .NET?
answer: |
  **Стратегия:** взаимозаменяемые алгоритмы за интерфейсом; в DI — `IEnumerable<IStrategy>` и выбор по имени; не для пары простых веток.
  **Шаблонный метод:** базовый класс задаёт порядок, наследники — шаги (наследование vs композиция у стратегии).
  **Состояние:** поведение по статусу; часто — таблица переходов `(статус, событие) → статус`.
  **Наблюдатель:** `event`/делегаты, доменные события; опасность — утечка без отписки; внешние действия — после коммита.
  **Команда:** действие как объект (очередь, отмена, журнал); команды CQRS.
  **Посредник:** общение через центр (MediatR).
  **Цепочка обязанностей:** middleware, `DelegatingHandler`, pipeline behaviors; звено может остановить цепочку; порядок важен; собирается с конца.
  **Итератор:** `IEnumerable<T>`, `foreach`, `yield return`.
```

::::

::::test

```quiz
id: test-strategy-def
type: choice
part: "Стратегия, шаблонный метод, состояние"
prompt: Что описывает паттерн «Стратегия»?
options:
  - "Семейство взаимозаменяемых алгоритмов за общим интерфейсом"
  - "Единственный экземпляр класса"
  - "Пошаговое создание объекта"
  - "Последовательную обработку запроса"
answer: 0
explain: |
  Код, использующий стратегию, не знает, какая реализация работает.
```

```quiz
id: test-strategy-ocp
type: choice
part: "Стратегия, шаблонный метод, состояние"
prompt: Какой принцип SOLID лучше всего поддерживает стратегия?
options:
  - "Открытости/закрытости: новый вариант поведения — новый класс, без правки старого кода"
  - "Подстановки Лисков"
  - "Разделения интерфейсов"
  - "Никакой"
answer: 0
explain: |
  Существующий код не меняется при добавлении новой стратегии.
```

```quiz
id: test-template-hook
type: choice
part: "Стратегия, шаблонный метод, состояние"
prompt: В шаблонном методе шаг Footer() объявлен как virtual с пустой реализацией. Зачем?
options:
  - "Это необязательный шаг: наследник может его переопределить, а может оставить пустым"
  - "Чтобы его нельзя было переопределить"
  - "virtual делает метод абстрактным"
  - "Это ошибка, все шаги должны быть abstract"
answer: 0
explain: |
  Абстрактные шаги обязательны, виртуальные со значением по умолчанию — нет.
```

```quiz
id: test-state-table
type: choice
part: "Стратегия, шаблонный метод, состояние"
prompt: Как в таблице переходов обнаружить попытку отправить неоплаченный заказ?
options:
  - "Пары (New, ship) нет в таблице, значит переход недопустим"
  - "Нужно проверить все if в коде"
  - "Это определит база данных"
  - "Никак"
answer: 0
explain: |
  Таблица явно перечисляет все разрешённые переходы.
```

```quiz
id: test-observer-unsub
type: choice
part: "Наблюдатель, команда, посредник"
prompt: Как избежать утечки памяти, когда объект подписан на событие долгоживущего сервиса?
options:
  - "Отписаться через -= , например в Dispose подписчика"
  - "Вызвать GC.Collect()"
  - "Сделать событие static"
  - "Никак"
answer: 0
explain: |
  После отписки издатель больше не держит ссылку на подписчика.
```

```quiz
id: test-domain-event
type: choice
part: "Наблюдатель, команда, посредник"
prompt: Что даёт доменное событие OrderPaid по сравнению с вызовом почты прямо из метода Pay()?
options:
  - "Заказ не зависит от почты, а новые реакции добавляются отдельными обработчиками"
  - "Письмо отправляется быстрее"
  - "Не нужна база данных"
  - "Ничего"
answer: 0
explain: |
  Это наблюдатель на уровне домена.
```

```quiz
id: test-command-undo
type: choice
part: "Наблюдатель, команда, посредник"
prompt: Какой паттерн позволяет сделать отмену действий (Undo) в редакторе?
options:
  - "Команда: каждое действие — объект с Execute и Undo, их складывают в стек"
  - "Синглтон"
  - "Фасад"
  - "Итератор"
answer: 0
explain: |
  Для отмены берут последнюю команду из стека и вызывают `Undo`.
```

```quiz
id: test-mediator
type: choice
part: "Наблюдатель, команда, посредник"
prompt: Какую роль играет MediatR?
options:
  - "Посредника: контроллер отправляет запрос, не зная, какой обработчик его выполнит"
  - "ORM для базы данных"
  - "Логгера"
  - "Брокера сообщений между сервисами"
answer: 0
explain: |
  Это внутрипроцессный посредник, а не брокер сообщений.
```

```quiz
id: test-chain-example
type: choice
part: "Цепочка обязанностей и итератор"
prompt: Какой механизм ASP.NET Core — пример цепочки обязанностей?
options:
  - "Конвейер middleware"
  - "Конфигурация appsettings.json"
  - "Razor-разметка"
  - "Привязка моделей"
answer: 0
explain: |
  Каждое звено решает, обработать запрос самому или передать дальше через `next`.
```

```quiz
id: test-iterator
type: choice
part: "Цепочка обязанностей и итератор"
prompt: Где в C# встроен паттерн «Итератор»?
options:
  - "IEnumerable<T>, foreach и yield return"
  - "event и delegate"
  - "using и IDisposable"
  - "lock и Monitor"
answer: 0
explain: |
  Обход коллекции не требует знать, как она устроена внутри.
```

```quiz
id: test-chain-closure
type: output
part: "Цепочка обязанностей и итератор"
prompt: Что выведет код?
lang: csharp
code: |
  var actions = new List<Func<int>>();
  for (int i = 0; i < 3; i++)
      actions.Add(() => i);
  Console.WriteLine(string.Join(",", actions.Select(a => a())));
answer: "3,3,3"
explain: |
  Лямбды захватили одну переменную `i`, а не её значения. К моменту вызова цикл закончился и `i == 3`. Поэтому при сборке цепочки в цикле текущее звено копируют в локальную переменную внутри тела цикла.
```

```quiz
id: test-pick-template
type: choice
part: "Цепочка обязанностей и итератор"
prompt: Экспорт отчёта всегда идёт как «заголовок, строки, итог», а форматы CSV и HTML отличаются только этими шагами. Какой паттерн подходит?
options:
  - "Шаблонный метод"
  - "Наблюдатель"
  - "Цепочка обязанностей"
  - "Синглтон"
answer: 0
explain: |
  Порядок фиксирован в базовом классе, шаги переопределяются.
```

```quiz
id: test-pipeline-behavior
type: choice
part: "Цепочка обязанностей и итератор"
level: middle
prompt: Что такое IPipelineBehavior в MediatR?
options:
  - "Звено цепочки вокруг обработчиков: общая логика (валидация, логирование, транзакция) для всех запросов"
  - "Обработчик HTTP-запросов"
  - "Способ регистрации контроллеров"
  - "Брокер сообщений"
answer: 0
explain: |
  Это цепочка обязанностей уровня приложения, как middleware — уровня HTTP.
```

```quiz
id: test-event-tx
type: choice
part: "Цепочка обязанностей и итератор"
level: middle
prompt: Обработчик доменного события отправляет письмо до SaveChanges, и транзакция откатывается. Что получится?
options:
  - "Клиент получит письмо о заказе, которого нет в базе"
  - "Письмо тоже откатится"
  - "Транзакция не может откатиться"
  - "Ничего плохого"
answer: 0
explain: |
  Внешние действия выполняют после фиксации, а надёжную доставку делают через outbox.
```

::::
