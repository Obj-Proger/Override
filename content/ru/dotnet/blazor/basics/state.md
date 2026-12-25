---
id: blazor.basics.state
title: Сервисы, состояние и JavaScript в Blazor
level: junior
tracks: [frontend, fullstack]
minutes: 50
order: 3
requires: [blazor.basics.forms, aspnet.security.authorization]
quickCheck: [scoped-server, dbcontext-factory, cascading-nearest, js-after-render]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-singleton
type: choice
prompt: "В приложении Blazor Server корзину покупателя хранят в сервисе, зарегистрированном как Singleton. Что увидят пользователи?"
options:
  - "Одну общую корзину на всех: Singleton один на весь сервер"
  - "Каждый свою корзину"
  - "Ошибку при запуске"
  - "Пустую корзину после каждого клика"
answer: 0
explain: |
  В режиме Server весь код всех пользователей выполняется в одном процессе. Данные одного пользователя в Singleton — утечка между пользователями.
```

::::

::::part Сервисы и время жизни

### DI в компонентах

Компонент получает сервисы через `@inject` в разметке или `[Inject]` в классе:

```razor
@inject IOrderService Orders
@inject NavigationManager Navigation
```

Конструктор с параметрами у компонента не используют — Blazor создаёт компоненты сам. Время жизни сервисов то же, что в ASP.NET Core: Singleton, Scoped, Transient. Но **что такое scope**, зависит от режима.

### Что значит Scoped

| Режим | Scoped живёт | Singleton живёт |
|---|---|---|
| Обычный ASP.NET Core API | один HTTP-запрос | весь процесс сервера |
| **Interactive Server** | один **circuit** — всё время подключения пользователя (минуты и часы) | весь процесс, **общий для всех пользователей** |
| **Interactive WebAssembly** | всё время работы приложения во вкладке | всё время работы приложения во вкладке |

Отсюда правила:

- В Server **данные пользователя — в Scoped**, а не в Singleton: Singleton общий для всех.
- В WebAssembly Scoped и Singleton ведут себя одинаково — один экземпляр на вкладку.
- В интерактивных компонентах нет `HttpContext`: после установки соединения HTTP-запросов больше нет. Данные о пользователе берут из `AuthenticationStateProvider`.

### DbContext в Blazor Server

`DbContext` обычно регистрируют как Scoped. В API scope — один запрос, и это удобно. В Blazor Server scope — весь circuit, и один `DbContext` живёт часами и обслуживает все действия пользователя:

- трекер изменений копит сущности и устаревшие данные;
- два обработчика подряд (пользователь быстро кликнул два раза) запускают **две операции на одном контексте** — EF Core бросает `InvalidOperationException` «A second operation was started on this context instance»;
- после ошибки сохранения контекст остаётся в «грязном» состоянии.

Решение — **`IDbContextFactory<TContext>`**: короткоживущий контекст на каждую операцию.

```csharp
builder.Services.AddDbContextFactory<ShopDb>(o => o.UseNpgsql(connectionString));
```

```razor
@inject IDbContextFactory<ShopDb> DbFactory

@code {
    private async Task SaveAsync()
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        db.Orders.Add(order);
        await db.SaveChangesAsync();
    }
}
```

```quiz
id: scoped-server
type: choice
prompt: "Сколько живёт Scoped-сервис в режиме Interactive Server?"
options:
  - "Пока живёт circuit — подключение пользователя, через которое идут все его действия"
  - "Один HTTP-запрос"
  - "Один клик"
  - "Весь процесс сервера"
answer: 0
explain: |
  Поэтому Scoped в Server — место для состояния пользователя, но не для `DbContext` на всё подключение.
variants:
  - prompt: "Чем отличаются Scoped и Singleton в Blazor WebAssembly?"
    options:
      - "Практически ничем: оба живут столько, сколько приложение во вкладке"
      - "Scoped живёт один HTTP-запрос"
      - "Singleton общий для всех пользователей сайта"
      - "Scoped создаётся на каждый компонент"
    explain: |
      В браузере нет запросов к серверу, которые задавали бы scope: приложение одно на вкладку.
```

```quiz
id: dbcontext-factory
type: choice
prompt: "В Blazor Server при быстром двойном клике по кнопке «Сохранить» EF Core бросает «A second operation was started on this context instance». Как исправить?"
options:
  - "Использовать IDbContextFactory и создавать контекст на каждую операцию через await using"
  - "Сделать DbContext Singleton"
  - "Добавить Thread.Sleep"
  - "Отключить трекинг изменений"
answer: 0
explain: |
  Scoped-контекст в Server один на всё подключение, и два обработчика попадают в него одновременно. Блокировка кнопки на время сохранения — полезное дополнение, но не замена.
```

```quiz
id: httpcontext-server
type: choice
prompt: "В интерактивном компоненте Blazor Server через IHttpContextAccessor пытаются прочитать текущего пользователя. Почему это ненадёжно?"
options:
  - "После установки SignalR-соединения HTTP-запросов нет; пользователя берут из AuthenticationStateProvider"
  - "IHttpContextAccessor работает только в WebAssembly"
  - "Это надёжно"
  - "HttpContext доступен только в конструкторе"
answer: 0
explain: |
  `HttpContext` есть при начальном запросе и пререндере, но не во время работы circuit.
```

::::

::::part Общее состояние и каскадные значения

### Где хранить состояние

| Состояние | Где |
|---|---|
| Касается одного компонента (раскрыт ли блок) | поле компонента |
| Родитель и дети | поле родителя, параметры вниз, события вверх |
| Многие компоненты на странице или во всём приложении | сервис-контейнер (Scoped) с событием изменения |
| Должно пережить перезагрузку | URL (фильтры, номер страницы), `localStorage`, сервер |

Сервис-контейнер — класс с данными и событием `OnChange`. Компоненты подписываются в `OnInitialized` и отписываются в `Dispose`; в обработчике — `InvokeAsync(StateHasChanged)`.

### Перезагрузка страницы

Всё в памяти теряется: в WebAssembly — при перезагрузке вкладки, в Server — когда circuit закрывается (перезагрузка, долгий обрыв связи). Важное хранят вне памяти:

- **в URL** — фильтры, сортировка, страница: ссылкой можно поделиться, кнопка «Назад» работает. Параметр из строки запроса — `[SupplyParameterFromQuery]`.
- **в `localStorage`** через JavaScript (или `ProtectedLocalStorage` в Server — данные шифруются ключом сервера) — черновики, настройки интерфейса;
- **на сервере** — всё, что нельзя потерять.

### Каскадные значения

Передавать одно значение (тему, текущего пользователя, настройки) через параметры каждого уровня утомительно. **Каскадное значение** передаётся всем потомкам сразу:

```razor
<CascadingValue Value="theme">
    <Layout />
</CascadingValue>
```

```razor
@* где-то глубоко внутри Layout *@
@code {
    [CascadingParameter] public Theme Theme { get; set; } = default!;
}
```

Потомок получает значение по **типу** (или по имени, если у `CascadingValue` задан `Name` и у параметра — тот же `Name`). Если вверху несколько подходящих значений, побеждает **ближайшее**. Если значение не меняется, `IsFixed="true"` избавляет Blazor от отслеживания подписчиков. С .NET 8 каскадное значение можно зарегистрировать на всё приложение: `builder.Services.AddCascadingValue(...)`.

Так устроена аутентификация в интерфейсе: `CascadingAuthenticationState` передаёт вниз `Task<AuthenticationState>`.

```quiz
id: cascading-nearest
type: choice
prompt: "Компонент с [CascadingParameter] Theme лежит внутри двух вложенных <CascadingValue Value=\"...\"> с разными объектами Theme. Какой он получит?"
options:
  - "Значение ближайшего (внутреннего) CascadingValue"
  - "Значение внешнего"
  - "Ошибку из-за неоднозначности"
  - "null"
answer: 0
explain: |
  Поиск идёт вверх по дереву, и первое подходящее значение побеждает. Так можно переопределить тему для части страницы.
variants:
  - prompt: "По какому признаку [CascadingParameter] без имени находит своё значение?"
    options:
      - "По типу: ищется ближайший предок с CascadingValue подходящего типа"
      - "По имени свойства"
      - "По порядку объявления"
      - "Случайно"
    explain: |
      Если нужно два значения одного типа, их различают по `Name`.
```

```quiz
id: url-state
type: choice
prompt: "Пользователь настроил фильтры каталога и хочет отправить ссылку коллеге, чтобы тот увидел то же. Где хранить фильтры?"
options:
  - "В строке запроса URL; компонент читает их через [SupplyParameterFromQuery]"
  - "В поле компонента"
  - "В Singleton-сервисе"
  - "В localStorage"
answer: 0
explain: |
  Состояние в URL переживает перезагрузку, работает с кнопкой «Назад» и передаётся ссылкой.
```

```quiz
id: container-dispose
type: find-bug
prompt: "Компонент показывает число товаров в корзине. После долгой работы приложения растёт память, а обработчик вызывается для давно закрытых страниц. В какой строке причина?"
lang: razor
code: |
  @inject CartState Cart

  <span>Товаров: @Cart.Count</span>

  @code {
      protected override void OnInitialized()
      {
          Cart.OnChange += Refresh;
      }

      private void Refresh() => InvokeAsync(StateHasChanged);
  }
answer: 8
explain: |
  Подписка есть, а отписки нет: долгоживущий сервис держит ссылку на каждый созданный компонент. Нужно `@implements IDisposable` и `public void Dispose() => Cart.OnChange -= Refresh;`.
```

::::

::::part JavaScript и аутентификация

### Вызов JavaScript из C#

Blazor не заменяет весь JavaScript: фокус поля, буфер обмена, графики, `localStorage` — через **JS interop**. Сервис `IJSRuntime`:

```csharp
await JS.InvokeVoidAsync("localStorage.setItem", "draft", text);
var saved = await JS.InvokeAsync<string?>("localStorage.getItem", "draft");
```

Свой код удобно держать в JS-модуле рядом с компонентом и загружать один раз:

```csharp
private IJSObjectReference? module;

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (firstRender)
    {
        module = await JS.InvokeAsync<IJSObjectReference>("import", "./Components/Chart.razor.js");
        await module.InvokeVoidAsync("draw", canvas, points);
    }
}

public async ValueTask DisposeAsync()
{
    if (module is not null)
        await module.DisposeAsync();
}
```

Правила:

- вызывать JavaScript — в `OnAfterRenderAsync`: раньше элемента нет на странице, а при пререндере на сервере JavaScript недоступен вовсе;
- вызовы **асинхронные**: в Server каждый идёт по сети в браузер и обратно;
- ссылку на элемент получают через `@ref` (`ElementReference`) и передают в JS как аргумент;
- `IJSObjectReference` и `DotNetObjectReference` освобождают в `DisposeAsync`.

Обратно, из JavaScript в C#, — метод с `[JSInvokable]` и `DotNetObjectReference.Create(this)`, переданный в JS.

### Аутентификация в интерфейсе

- `<AuthorizeView>` показывает разметку по состоянию входа и ролям: `<Authorized>` / `<NotAuthorized>`, `Roles="Admin"`, `Policy="..."`.
- `@attribute [Authorize]` на странице закрывает её целиком (через `AuthorizeRouteView` в маршрутизаторе).
- `AuthenticationStateProvider` сообщает текущего пользователя; в WebAssembly состояние строится по токену или cookie, полученным с сервера.

Главное: **скрытая кнопка — не защита**. В WebAssembly пользователь может изменить код в браузере и вызвать API напрямую. Права проверяет API на каждый запрос, а `AuthorizeView` только убирает лишнее из интерфейса.

:::level middle

### Server под нагрузкой

Каждый circuit — память сервера (дерево компонентов, состояние, сервисы) и постоянное соединение. Масштабирование Server на несколько серверов требует **липких сессий** (клиент должен попадать на тот же сервер, где его circuit) или Azure SignalR Service. При обрыве связи Blazor пытается переподключиться к тому же circuit; если он уже удалён — состояние потеряно, страница перезагружается. Поэтому для публичных сайтов с большим числом посетителей чаще выбирают статический SSR плюс точечную интерактивность или WebAssembly.

```quiz
id: sticky-sessions
type: choice
prompt: "Blazor Server запустили на трёх серверах за балансировщиком с распределением по кругу, и пользователи жалуются на постоянные переподключения. В чём причина?"
options:
  - "Circuit живёт в памяти одного сервера; нужны липкие сессии (или Azure SignalR Service), чтобы клиент попадал на свой сервер"
  - "Трёх серверов мало"
  - "Нужно включить HTTPS"
  - "Blazor Server нельзя запускать больше чем на одном сервере"
answer: 0
explain: |
  Запросы одного соединения, попавшие на другой сервер, не находят там circuit пользователя.
```

:::

```quiz
id: js-after-render
type: choice
prompt: "В OnInitializedAsync компонента с пререндером вызывается JS.InvokeVoidAsync(\"focusInput\"). Что произойдёт при пререндере?"
options:
  - "Ошибка: при пререндере на сервере нет браузера, и JavaScript вызвать нельзя; вызов нужен в OnAfterRenderAsync"
  - "Поле получит фокус"
  - "Вызов отложится автоматически"
  - "Ничего, вызов просто пропустится без ошибки"
answer: 0
explain: |
  `OnAfterRenderAsync` не вызывается при пререндере и вызывается, когда элементы уже на странице.
variants:
  - prompt: "Почему в Blazor Server вызов JS.InvokeAsync всегда асинхронный?"
    options:
      - "Код компонента на сервере, а JavaScript в браузере: каждый вызов идёт по сети и обратно"
      - "Так быстрее"
      - "JavaScript однопоточный"
      - "Это ограничение C#"
    explain: |
      Частые мелкие вызовы JS в Server заметно тормозят: каждый — сетевой круг.
```

```quiz
id: authorize-view-security
type: choice
prompt: "В Blazor WebAssembly кнопка «Удалить пользователя» скрыта через <AuthorizeView Roles=\"Admin\">. Достаточно ли этого?"
options:
  - "Нет: API удаления должен сам проверять роль, потому что запрос можно отправить в обход интерфейса"
  - "Да, кнопку не видно"
  - "Да, если сайт по HTTPS"
  - "Нет, нужно ещё скрыть кнопку через CSS"
answer: 0
explain: |
  Интерфейс в браузере полностью под контролем пользователя.
```

```quiz
id: js-module-dispose
type: choice
prompt: "Компонент загружает JS-модуль через JS.InvokeAsync<IJSObjectReference>(\"import\", ...). Что сделать при удалении компонента?"
options:
  - "Освободить ссылку на модуль в DisposeAsync (await module.DisposeAsync())"
  - "Ничего"
  - "Перезагрузить страницу"
  - "Вызвать GC.Collect()"
answer: 0
explain: |
  Ссылка держит объект на стороне JavaScript; без освобождения он остаётся в памяти.
```

::::

::::practice

```quiz
id: factory-task
type: code
lang: csharp
prompt: |
  Компонент панели в Blazor Server загружает два числа сразу. `FakeDb` (уже написан) имитирует `DbContext`: две одновременные операции на одном экземпляре бросают исключение. Допишите `Dashboard.LoadAsync`: он загружает `CountAsync("orders")` и `CountAsync("users")` **параллельно**, на отдельном контексте для каждой операции из фабрики, и освобождает оба контекста.
starter: |
  public class FakeDb : IDisposable
  {
      public static int Active;
      public static int MaxActive;
      private bool _busy;

      public bool Disposed { get; private set; }

      public async Task<int> CountAsync(string table)
      {
          if (_busy)
              throw new InvalidOperationException("A second operation was started on this context instance");
          _busy = true;
          Active++;
          MaxActive = Math.Max(MaxActive, Active);
          try
          {
              await Task.Delay(30);
              return table.Length;
          }
          finally
          {
              Active--;
              _busy = false;
          }
      }

      public void Dispose() => Disposed = true;
  }

  public class Dashboard
  {
      private readonly Func<FakeDb> _factory;

      public Dashboard(Func<FakeDb> factory) => _factory = factory;

      public async Task<(int Orders, int Users)> LoadAsync()
      {
      }
  }
tests: |
  var made = new List<FakeDb>();
  var dashboard = new Dashboard(() =>
  {
      var db = new FakeDb();
      made.Add(db);
      return db;
  });
  var result = await dashboard.LoadAsync();
  Assert.Equal((6, 5), result);
  Assert.Equal(2, made.Count);
  Assert.True(made.All(db => db.Disposed));
  Assert.Equal(2, FakeDb.MaxActive);
  var shared = new FakeDb();
  await Assert.ThrowsAsync<InvalidOperationException>(() => Task.WhenAll(shared.CountAsync("a"), shared.CountAsync("b")));
solution: |
  public class FakeDb : IDisposable
  {
      public static int Active;
      public static int MaxActive;
      private bool _busy;

      public bool Disposed { get; private set; }

      public async Task<int> CountAsync(string table)
      {
          if (_busy)
              throw new InvalidOperationException("A second operation was started on this context instance");
          _busy = true;
          Active++;
          MaxActive = Math.Max(MaxActive, Active);
          try
          {
              await Task.Delay(30);
              return table.Length;
          }
          finally
          {
              Active--;
              _busy = false;
          }
      }

      public void Dispose() => Disposed = true;
  }

  public class Dashboard
  {
      private readonly Func<FakeDb> _factory;

      public Dashboard(Func<FakeDb> factory) => _factory = factory;

      public async Task<(int Orders, int Users)> LoadAsync()
      {
          var orders = CountAsync("orders");
          var users = CountAsync("users");
          await Task.WhenAll(orders, users);
          return (orders.Result, users.Result);
      }

      private async Task<int> CountAsync(string table)
      {
          using var db = _factory();
          return await db.CountAsync(table);
      }
  }
explain: |
  Каждая операция берёт свой контекст из фабрики и освобождает его через `using`, когда операция завершится. Обе задачи запускаются до `await`, поэтому идут одновременно, а `Task.WhenAll` ждёт обе. `.Result` после `WhenAll` не блокирует — задачи уже завершены. Последняя проверка теста показывает, что будет с общим контекстом. Так работает `IDbContextFactory<T>` в Blazor Server.
variants:
  - prompt: |
      JS-модуль в Blazor загружают один раз, даже если его одновременно запросили несколько вызовов. Допишите класс `ModuleCache`: `GetAsync()` при первом вызове вызывает `importer` и возвращает модуль; все последующие и **одновременные** вызовы получают тот же модуль без повторного импорта. `DisposeAsync()` освобождает модуль, если он был загружен (вызывает его `DisposeAsync`), и ничего не делает, если нет; повторный вызов ничего не делает.
    starter: |
      public class FakeModule : IAsyncDisposable
      {
          public bool Disposed { get; private set; }

          public ValueTask DisposeAsync()
          {
              Disposed = true;
              return ValueTask.CompletedTask;
          }
      }

      public class ModuleCache : IAsyncDisposable
      {
          public ModuleCache(Func<Task<FakeModule>> importer)
          {
          }

          public Task<FakeModule> GetAsync()
          {
          }

          public async ValueTask DisposeAsync()
          {
          }
      }
    tests: |
      int imports = 0;
      var cache = new ModuleCache(async () =>
      {
          imports++;
          await Task.Delay(20);
          return new FakeModule();
      });
      var a = cache.GetAsync();
      var b = cache.GetAsync();
      var modules = await Task.WhenAll(a, b);
      var c = await cache.GetAsync();
      Assert.Equal(1, imports);
      Assert.True(ReferenceEquals(modules[0], modules[1]) && ReferenceEquals(modules[0], c));
      await cache.DisposeAsync();
      Assert.True(c.Disposed);
      await cache.DisposeAsync();
      var unused = new ModuleCache(() => throw new InvalidOperationException("не должен вызываться"));
      await unused.DisposeAsync();
    solution: |
      public class FakeModule : IAsyncDisposable
      {
          public bool Disposed { get; private set; }

          public ValueTask DisposeAsync()
          {
              Disposed = true;
              return ValueTask.CompletedTask;
          }
      }

      public class ModuleCache : IAsyncDisposable
      {
          private readonly Func<Task<FakeModule>> _importer;
          private Task<FakeModule>? _module;
          private bool _disposed;

          public ModuleCache(Func<Task<FakeModule>> importer) => _importer = importer;

          public Task<FakeModule> GetAsync() => _module ??= _importer();

          public async ValueTask DisposeAsync()
          {
              if (_disposed)
                  return;
              _disposed = true;
              if (_module is not null)
                  await (await _module).DisposeAsync();
          }
      }
    explain: |
      Кэшируется не модуль, а **задача** его загрузки: второй вызов, пришедший во время импорта, получает ту же незавершённую задачу и ждёт её, а не запускает импорт снова. В однопоточном Blazor `??=` достаточно; в многопоточном коде нужен `Lazy<Task<T>>`. Освобождается только то, что было загружено.
```

```quiz
id: cascade-task
type: code
lang: csharp
prompt: |
  Смоделируйте поиск каскадного значения. У каждого узла дерева компонентов (`Node`) есть родитель и список значений, которые он передаёт потомкам (`Provided`: тип значения задаётся самим значением, имя может быть `null`). Допишите `Cascade.Resolve<T>(node, name)`: идёт от **родителя** узла вверх и возвращает первое значение, которое подходит: при `name == null` — значение без имени, которое является `T`; при заданном `name` — значение с тем же именем (без учёта регистра), которое является `T`. Не нашли — `default`.
starter: |
  public class Node
  {
      public Node? Parent { get; init; }
      public List<(string? Name, object Value)> Provided { get; } = new();
  }

  public static class Cascade
  {
      public static T? Resolve<T>(Node node, string? name = null)
      {
      }
  }
tests: |
  var root = new Node();
  root.Provided.Add((null, "light"));
  root.Provided.Add(("Accent", "blue"));
  var layout = new Node { Parent = root };
  layout.Provided.Add((null, "dark"));
  var page = new Node { Parent = layout };
  page.Provided.Add((null, "ignored for itself"));
  var button = new Node { Parent = page };

  Assert.Equal("dark", Cascade.Resolve<string>(page));
  Assert.Equal("ignored for itself", Cascade.Resolve<string>(button));
  Assert.Equal("light", Cascade.Resolve<string>(layout));
  Assert.Equal("blue", Cascade.Resolve<string>(button, "accent"));
  Assert.Null(Cascade.Resolve<string>(button, "Missing"));
  Assert.Equal(0, Cascade.Resolve<int>(button));
  Assert.Null(Cascade.Resolve<string>(root));
  root.Provided.Add((null, 42));
  Assert.Equal(42, Cascade.Resolve<int>(button));
solution: |
  public class Node
  {
      public Node? Parent { get; init; }
      public List<(string? Name, object Value)> Provided { get; } = new();
  }

  public static class Cascade
  {
      public static T? Resolve<T>(Node node, string? name = null)
      {
          for (var current = node.Parent; current is not null; current = current.Parent)
          {
              foreach (var (providedName, value) in current.Provided)
              {
                  bool nameMatches = name is null
                      ? providedName is null
                      : string.Equals(providedName, name, StringComparison.OrdinalIgnoreCase);
                  if (nameMatches && value is T typed)
                      return typed;
              }
          }
          return default;
      }
  }
explain: |
  Поиск начинается с родителя: компонент не получает каскадное значение, которое передаёт сам. Первое подходящее по дороге вверх побеждает — так внутренний `CascadingValue` перекрывает внешний. `value is T typed` проверяет тип и приводит за один шаг. Без имени подходят только безымянные значения, с именем — только именованные.
variants:
  - prompt: |
      Фильтры каталога хранят в URL, чтобы они переживали перезагрузку. Допишите `QueryState.Build`: из словаря фильтров строит строку запроса вида `?category=books&q=c%23%20basics` — ключи по алфавиту (ordinal), значения кодируются `Uri.EscapeDataString`, пустые и `null` значения пропускаются; если параметров нет — пустая строка. И `QueryState.Parse`: обратное преобразование (ведущий `?` необязателен, значения декодируются `Uri.UnescapeDataString`, пары без `=` пропускаются).
    starter: |
      public static class QueryState
      {
          public static string Build(IReadOnlyDictionary<string, string?> filters)
          {
          }

          public static Dictionary<string, string> Parse(string query)
          {
          }
      }
    tests: |
      var filters = new Dictionary<string, string?> { ["q"] = "c# basics", ["category"] = "books", ["page"] = "", ["sort"] = null };
      var query = QueryState.Build(filters);
      Assert.Equal("?category=books&q=c%23%20basics", query);
      var back = QueryState.Parse(query);
      Assert.Equal(2, back.Count);
      Assert.Equal("c# basics", back["q"]);
      Assert.Equal("books", back["category"]);
      Assert.Equal("", QueryState.Build(new Dictionary<string, string?>()));
      Assert.Equal(0, QueryState.Parse("").Count);
      var loose = QueryState.Parse("a=1&broken&b=%D0%BA%D0%BE%D1%82");
      Assert.Equal("1", loose["a"]);
      Assert.Equal("кот", loose["b"]);
      Assert.Equal(2, loose.Count);
    solution: |
      public static class QueryState
      {
          public static string Build(IReadOnlyDictionary<string, string?> filters)
          {
              var parts = filters
                  .Where(p => !string.IsNullOrEmpty(p.Value))
                  .OrderBy(p => p.Key, StringComparer.Ordinal)
                  .Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value!)}")
                  .ToList();
              return parts.Count == 0 ? "" : "?" + string.Join("&", parts);
          }

          public static Dictionary<string, string> Parse(string query)
          {
              var result = new Dictionary<string, string>();
              foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
              {
                  int eq = pair.IndexOf('=');
                  if (eq < 0)
                      continue;
                  result[Uri.UnescapeDataString(pair[..eq])] = Uri.UnescapeDataString(pair[(eq + 1)..]);
              }
              return result;
          }
      }
    explain: |
      `EscapeDataString` кодирует `#`, пробел и кириллицу, иначе `#` обрезал бы адрес. Сортировка ключей даёт один адрес для одинаковых фильтров. В Blazor `NavigationManager.GetUriWithQueryParameters` делает это за вас, а читают значения через `[SupplyParameterFromQuery]`.
```

::::

::::traps

- **Данные пользователя в Singleton** в Server — общие для всех.
- **Scoped в Server живёт весь circuit**, а не запрос.
- **Scoped `DbContext` в Server** — устаревшие данные и «second operation»; нужен `IDbContextFactory`.
- **`HttpContext` в интерактивном компоненте** недоступен.
- **Подписка на событие сервиса без отписки** — утечка.
- **JavaScript в `OnInitialized`** при пререндере — ошибка.
- **`IJSObjectReference` без `DisposeAsync`**.
- **Скрытая кнопка — не защита**: API проверяет права.
- **Server за балансировщиком без липких сессий**.

::::

::::summary

```quiz
id: state-recall
type: recall
prompt: Что нужно знать о сервисах, состоянии и JavaScript в Blazor?
answer: |
  **DI:** `@inject`/`[Inject]`; Scoped в Server = circuit (всё подключение), Singleton — общий для всех пользователей; в WebAssembly оба — на вкладку; `HttpContext` в интерактивных компонентах нет; `DbContext` в Server — через `IDbContextFactory` и `await using` на операцию.
  **Состояние:** поле компонента → родитель с параметрами и событиями → Scoped-контейнер с `OnChange` (подписка в `OnInitialized`, отписка в `Dispose`, `InvokeAsync(StateHasChanged)`); переживает перезагрузку — URL (`[SupplyParameterFromQuery]`), `localStorage`/`ProtectedLocalStorage`, сервер. Каскадные значения: по типу или имени, ближайшее побеждает, `IsFixed`, `CascadingAuthenticationState`.
  **JS:** `IJSRuntime.InvokeAsync`/`InvokeVoidAsync`, модули через `import` и `IJSObjectReference` (освобождать), только в `OnAfterRenderAsync`, вызовы асинхронные; из JS в C# — `[JSInvokable]` и `DotNetObjectReference`.
  **Авторизация:** `AuthorizeView`, `[Authorize]` на странице, `AuthenticationStateProvider`; интерфейс — не защита, API проверяет права.
  **Middle:** circuit в памяти сервера, липкие сессии или Azure SignalR при масштабировании, переподключение.
```

::::

::::test

```quiz
id: test-inject
type: choice
part: "Сервисы и время жизни"
prompt: "Как компонент получает сервис из DI?"
options:
  - "@inject IService Name в разметке или свойство с [Inject]"
  - "Через конструктор с параметрами"
  - "new IService()"
  - "Через [Parameter]"
answer: 0
explain: |
  Компоненты создаёт Blazor, и внедрение идёт через свойства.
```

```quiz
id: test-singleton-server
type: choice
part: "Сервисы и время жизни"
prompt: "Что можно безопасно хранить в Singleton в Blazor Server?"
options:
  - "Общие для всех данные, например кэш справочника валют, с потокобезопасным доступом"
  - "Корзину текущего пользователя"
  - "Имя вошедшего пользователя"
  - "Черновик формы пользователя"
answer: 0
explain: |
  Singleton один на весь процесс, и к нему обращаются все пользователи одновременно.
```

```quiz
id: test-factory-register
type: choice
part: "Сервисы и время жизни"
prompt: "Как зарегистрировать фабрику контекстов EF Core для Blazor Server?"
options:
  - "builder.Services.AddDbContextFactory<ShopDb>(o => o.UseNpgsql(cs))"
  - "builder.Services.AddSingleton<ShopDb>()"
  - "builder.Services.AddTransient<IDbContextFactory>()"
  - "Фабрику не регистрируют"
answer: 0
explain: |
  Компонент получает `IDbContextFactory<ShopDb>` и создаёт контекст на операцию.
```

```quiz
id: test-dirty-context
type: choice
part: "Сервисы и время жизни"
prompt: "Почему долгоживущий DbContext в circuit может показывать устаревшие данные?"
options:
  - "Трекер изменений держит загруженные сущности, и повторный запрос может вернуть уже отслеживаемые экземпляры без новых значений"
  - "PostgreSQL кэширует ответы"
  - "Blazor кэширует компоненты"
  - "Не может"
answer: 0
explain: |
  Короткоживущий контекст из фабрики начинает каждую операцию с чистого трекера.
```

```quiz
id: test-cascading-name
type: choice
part: "Общее состояние и каскадные значения"
prompt: "Как передать вниз два каскадных значения одного типа string (тема и язык)?"
options:
  - "Задать Name у CascadingValue и тот же Name у [CascadingParameter]"
  - "Это невозможно"
  - "Передать их в одном CascadingValue через запятую"
  - "Использовать два разных порядка объявления"
answer: 0
explain: |
  Без имени оба нашлись бы по типу, и ближайшее перекрыло бы второе.
```

```quiz
id: test-isfixed
type: choice
part: "Общее состояние и каскадные значения"
prompt: "Что даёт IsFixed=\"true\" у CascadingValue?"
options:
  - "Blazor не отслеживает подписчиков, потому что значение не будет меняться — меньше накладных расходов"
  - "Значение нельзя прочитать"
  - "Значение сохраняется в localStorage"
  - "Значение передаётся только детям первого уровня"
answer: 0
explain: |
  Если значение потом всё-таки поменяется, потомки об этом не узнают.
```

```quiz
id: test-reload
type: choice
part: "Общее состояние и каскадные значения"
prompt: "Что произойдёт с данными в Scoped-сервисе Blazor WebAssembly после перезагрузки вкладки?"
options:
  - "Пропадут: приложение запускается заново"
  - "Сохранятся автоматически"
  - "Перенесутся на сервер"
  - "Сохранятся до закрытия браузера"
answer: 0
explain: |
  То, что должно пережить перезагрузку, хранят в URL, `localStorage` или на сервере.
```

```quiz
id: test-container-event
type: choice
part: "Общее состояние и каскадные значения"
prompt: "Компонент подписался на CartState.OnChange. Что вызвать в обработчике, чтобы экран обновился?"
options:
  - "InvokeAsync(StateHasChanged)"
  - "OnInitialized()"
  - "Navigation.Refresh()"
  - "Ничего"
answer: 0
explain: |
  Событие сервиса — внешнее для компонента, Blazor не перерисует его сам.
```

```quiz
id: test-elementref
type: choice
part: "JavaScript и аутентификация"
prompt: "Как передать в JavaScript конкретный элемент разметки компонента?"
options:
  - "Пометить его @ref=\"field\" (ElementReference) и передать поле аргументом InvokeVoidAsync"
  - "Передать id и искать document.getElementById всегда"
  - "Передать строку с HTML"
  - "Это невозможно"
answer: 0
explain: |
  `ElementReference` заполняется после рендера, поэтому использовать его можно в `OnAfterRenderAsync`.
```

```quiz
id: test-jsinvokable
type: choice
part: "JavaScript и аутентификация"
prompt: "Как из JavaScript вызвать метод экземпляра компонента?"
options:
  - "Пометить метод [JSInvokable] и передать в JS DotNetObjectReference.Create(this)"
  - "window.blazor.call(\"Method\")"
  - "Сделать метод public static"
  - "Это невозможно"
answer: 0
explain: |
  `DotNetObjectReference` нужно освободить в `Dispose`, иначе компонент останется в памяти.
```

```quiz
id: test-authorize-page
type: choice
part: "JavaScript и аутентификация"
prompt: "Как закрыть страницу Blazor для невошедших пользователей?"
options:
  - "@attribute [Authorize] на странице (маршрутизатор с AuthorizeRouteView)"
  - "Скрыть ссылку на неё в меню"
  - "Проверить пароль в OnAfterRender"
  - "Положить её в папку Admin"
answer: 0
explain: |
  И всё равно API, которым пользуется страница, проверяет права сам.
```

```quiz
id: test-localstorage
type: choice
part: "JavaScript и аутентификация"
prompt: "Как из Blazor записать значение в localStorage без своего JS-файла?"
options:
  - "await JS.InvokeVoidAsync(\"localStorage.setItem\", key, value)"
  - "localStorage.setItem(key, value) прямо в C#"
  - "File.WriteAllText(\"localStorage\", value)"
  - "Это невозможно"
answer: 0
explain: |
  `InvokeVoidAsync` вызывает функцию по пути от `window`.
```

```quiz
id: test-reconnect
type: choice
part: "JavaScript и аутентификация"
level: middle
prompt: "Пользователь Blazor Server закрыл ноутбук на час и открыл снова. Что, скорее всего, случится?"
options:
  - "Circuit уже удалён сервером, переподключиться не получится, страница перезагрузится и несохранённое состояние пропадёт"
  - "Всё продолжит работать с того же места"
  - "Сервер упадёт"
  - "Приложение переключится на WebAssembly"
answer: 0
explain: |
  Сервер держит отключённые circuit ограниченное время, потом освобождает память.
```

```quiz
id: test-server-memory
type: choice
part: "JavaScript и аутентификация"
level: middle
prompt: "Почему Blazor Server плохо подходит для публичного сайта с сотнями тысяч одновременных посетителей?"
options:
  - "Каждый посетитель — circuit в памяти сервера и постоянное соединение, ресурсов нужно много"
  - "Server не поддерживает HTTPS"
  - "Server медленнее рендерит HTML"
  - "Подходит идеально"
answer: 0
explain: |
  Для таких сайтов берут статический SSR с точечной интерактивностью или WebAssembly.
```

::::
