---
id: blazor.basics.components
title: Компоненты Blazor и режимы рендеринга
level: junior
tracks: [frontend, fullstack]
minutes: 50
order: 1
requires: [aspnet.webapi.routing]
quickCheck: [render-modes, parameter-flow, lifecycle-order, async-render]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-csharp-ui
type: choice
prompt: "Чем Blazor отличается от React или Angular с точки зрения разработчика на .NET?"
options:
  - "Интерфейс пишется на C# и Razor, и одни и те же модели и проверки можно использовать на сервере и в браузере"
  - "Blazor работает только на Windows"
  - "В Blazor нельзя писать HTML"
  - "Blazor — это библиотека для мобильных приложений"
answer: 0
explain: |
  Blazor — фреймворк интерфейсов на компонентах, как React, только компоненты пишутся на Razor (HTML + C#). Код выполняется либо на сервере, либо в браузере через WebAssembly.
```

::::

::::part Модели хостинга и режимы рендеринга

### Что такое Blazor

**Blazor** — фреймворк веб-интерфейсов на C#. Интерфейс собирается из **компонентов** — файлов `.razor`, где разметка HTML смешана с C#. Компонент знает своё состояние, и когда оно меняется, Blazor перерисовывает только изменившиеся части страницы.

Главный вопрос на собеседовании — **где выполняется код компонента**. От этого зависят скорость первой загрузки, нагрузка на сервер и безопасность.

### Где выполняется код

| Режим | Где код | Как обновляется страница |
|---|---|---|
| **Статический SSR** | на сервере, один раз на запрос | сервер отдаёт готовый HTML; интерактивности нет |
| **Interactive Server** | на сервере | события из браузера идут по SignalR (WebSocket), сервер присылает изменения DOM |
| **Interactive WebAssembly** | в браузере, .NET в WebAssembly | всё локально; к серверу — обычные HTTP-запросы к API |
| **Interactive Auto** | сначала сервер, потом браузер | пока WebAssembly скачивается, работает Server; при следующих визитах — WebAssembly |

С .NET 8 эти режимы смешиваются в одном приложении: шаблон «Blazor Web App» рендерит страницы на сервере статически, а отдельным компонентам или страницам включают интерактивность директивой:

```razor
@page "/counter"
@rendermode InteractiveServer

<button @onclick="Increment">Нажато: @count</button>

@code {
    private int count;
    private void Increment() => count++;
}
```

### Плюсы и минусы

- **Server**: быстрая первая загрузка, код и секреты остаются на сервере, есть прямой доступ к базе. Но каждое действие — сетевой круг до сервера (задержка), сервер держит состояние каждого подключения (**circuit**) в памяти, при обрыве связи интерфейс перестаёт работать.
- **WebAssembly**: после загрузки работает без сервера, нагрузка на сервер минимальна. Но первая загрузка тяжелее (рантайм и сборки), весь код скачивается в браузер — **его можно прочитать**, поэтому секретов и проверок прав там быть не должно; данные — только через API.
- **Статический SSR** — для страниц, которым интерактивность не нужна: быстро, индексируется поисковиками, ничего не держит в памяти.

### Предварительный рендеринг

По умолчанию интерактивные компоненты сначала **пререндерятся**: сервер отдаёт готовый HTML, а потом компонент «оживает» (подключается circuit или стартует WebAssembly). Пользователь сразу видит содержимое, но у этого есть следствие: код инициализации выполнится **дважды** — при пререндере и при запуске интерактивного режима.

```quiz
id: render-modes
type: choice
prompt: "Приложение должно работать с базой напрямую, не раскрывать код и быстро открываться на слабых телефонах. Какой режим интерактивности подходит лучше?"
options:
  - "Interactive Server: код на сервере, в браузер уходит только HTML и изменения"
  - "Interactive WebAssembly"
  - "Никакой, Blazor так не умеет"
  - "WebAssembly с подключением к базе из браузера"
answer: 0
explain: |
  Цена Server — задержка на каждое действие и память сервера на каждое подключение.
variants:
  - prompt: "Нужно приложение, которое после загрузки работает при плохой связи и почти не нагружает сервер. Какой режим подходит лучше?"
    options:
      - "Interactive WebAssembly: после загрузки код выполняется в браузере"
      - "Interactive Server"
      - "Статический SSR"
      - "Ни один"
    explain: |
      Server без связи перестаёт реагировать: каждое событие идёт на сервер. WebAssembly работает локально и ходит к API только за данными.
```

```quiz
id: wasm-secrets
type: choice
prompt: "В компоненте WebAssembly лежит строка подключения к базе и проверка «пользователь — администратор». Что не так?"
options:
  - "Сборки скачиваются в браузер и читаются; секреты и проверки прав должны быть на сервере, за API"
  - "Ничего, код скомпилирован"
  - "Строку подключения нужно зашифровать base64"
  - "Проверку нужно перенести в CSS"
answer: 0
explain: |
  Всё, что выполняется в браузере, пользователь может прочитать и изменить. Проверка в интерфейсе — для удобства, настоящая — на сервере.
```

```quiz
id: prerender-twice
type: choice
prompt: "В интерактивном компоненте с пререндерингом OnInitializedAsync грузит данные. Почему запрос к API в логах виден дважды?"
options:
  - "Метод выполняется при пререндере на сервере и ещё раз, когда компонент становится интерактивным"
  - "Blazor всегда повторяет запросы"
  - "Из-за ошибки в HttpClient"
  - "Потому что метод асинхронный"
answer: 0
explain: |
  Решения: отключить пререндер для компонента или сохранить данные пререндера (`PersistentComponentState`) и прочитать их при втором запуске.
```

::::

::::part Компоненты, параметры и события

### Компонент

Компонент — это класс, сгенерированный из файла `.razor`. Имя файла — имя класса, поэтому начинается с заглавной: `ProductCard.razor` → `<ProductCard />`. В блоке `@code` — поля, свойства и методы; в разметке — `@выражение` выводит значение, `@if` и `@foreach` управляют разметкой.

```razor
<div class="card">
    <h3>@Product.Title</h3>
    <p>@Product.Price.ToString("0.00") ₽</p>
    @if (Product.InStock)
    {
        <button @onclick="Buy">В корзину</button>
    }
</div>

@code {
    [Parameter] public Product Product { get; set; } = default!;
    [Parameter] public EventCallback<Product> OnBuy { get; set; }

    private Task Buy() => OnBuy.InvokeAsync(Product);
}
```

### Параметры — сверху вниз

**Параметр** — публичное свойство с атрибутом `[Parameter]`. Родитель передаёт значение атрибутом: `<ProductCard Product="item" OnBuy="AddToCart" />`. Данные идут **сверху вниз**: родитель владеет состоянием, ребёнок получает его через параметры.

Ребёнок **не должен менять** свои параметры: при следующей перерисовке родитель снова передаст своё значение и затрёт изменение. Если ребёнку нужно изменить данные — он сообщает родителю событием.

### События — снизу вверх

`EventCallback<T>` — параметр-событие: ребёнок вызывает `OnBuy.InvokeAsync(product)`, родитель обрабатывает. Почему не обычный `Action<T>`: после обработчика `EventCallback` Blazor **сам перерисовывает родителя** — того, чей метод был вызван. С `Action` родитель изменил бы состояние, а экран остался бы прежним.

### Обработчики в разметке

```razor
<button @onclick="Save">Сохранить</button>
<button @onclick="() => Remove(item.Id)">Удалить</button>
<input @onkeydown="OnKey" />
```

Лямбда нужна, чтобы передать аргумент. В цикле `@for` лямбда захватывает **переменную цикла**, и все кнопки получат её последнее значение — нужно скопировать индекс в локальную переменную или использовать `@foreach`.

### Дочерний контент

Параметр `RenderFragment ChildContent` принимает разметку между тегами компонента: `<Panel>Текст внутри</Panel>`. Так делают обёртки — карточки, модальные окна, макеты.

```quiz
id: parameter-flow
type: choice
prompt: "Дочерний компонент меняет свой [Parameter] public int Count в обработчике клика. Что произойдёт при следующей перерисовке родителя?"
options:
  - "Родитель снова передаст своё значение, и изменение ребёнка пропадёт"
  - "Значение родителя изменится тоже"
  - "Ошибка компиляции"
  - "Ребёнок перестанет получать параметры"
answer: 0
explain: |
  Параметры принадлежат родителю. Ребёнок сообщает об изменении через `EventCallback`, а родитель меняет своё состояние.
variants:
  - prompt: "Как дочерний компонент должен сообщить родителю, что пользователь выбрал товар?"
    options:
      - "Вызвать параметр EventCallback<Product> OnSelect.InvokeAsync(product)"
      - "Изменить свой [Parameter] Product"
      - "Записать товар в статическое поле"
      - "Вызвать StateHasChanged у родителя напрямую"
    explain: |
      `EventCallback` вызывает обработчик родителя и затем перерисовывает родителя.
```

```quiz
id: loop-capture
type: find-bug
prompt: "Кнопки должны удалять свою строку, но любая кнопка пытается удалить элемент с индексом items.Count. В какой строке ошибка?"
lang: razor
code: |
  @for (int i = 0; i < items.Count; i++)
  {
      <li>
          @items[i]
          <button @onclick="() => Remove(i)">×</button>
      </li>
  }
answer: 5
explain: |
  Лямбда захватывает переменную `i`, а не её значение. Обработчик вызывается после цикла, когда `i == items.Count`. Нужно `var index = i;` внутри цикла и `Remove(index)`, или `@foreach`.
```

```quiz
id: eventcallback-why
type: choice
prompt: "Почему для событий дочерних компонентов используют EventCallback, а не Action?"
options:
  - "После обработчика EventCallback Blazor автоматически перерисовывает компонент, которому принадлежит обработчик"
  - "Action не поддерживает аргументы"
  - "EventCallback быстрее"
  - "Action нельзя объявить параметром"
answer: 0
explain: |
  С `Action` пришлось бы вручную вызывать `StateHasChanged` у родителя. `EventCallback` ещё и поддерживает асинхронные обработчики.
```

::::

::::part Жизненный цикл и перерисовка

### Порядок методов

У компонента есть методы, которые Blazor вызывает в определённые моменты:

1. **`SetParametersAsync`** — пришли параметры (обычно не переопределяют).
2. **`OnInitialized` / `OnInitializedAsync`** — один раз, при первом появлении компонента. Здесь грузят начальные данные.
3. **`OnParametersSet` / `OnParametersSetAsync`** — после инициализации и при каждом новом наборе параметров от родителя.
4. **Рендеринг** — строится дерево разметки.
5. **`OnAfterRender(bool firstRender)` / `OnAfterRenderAsync`** — после того как изменения применены к странице. Здесь работают с JavaScript и элементами DOM; `firstRender` — первый ли это рендер.

Если компонент реализует `IDisposable`, при удалении со страницы вызывается `Dispose` — здесь отписываются от событий и останавливают таймеры.

### Асинхронная инициализация

Если `OnInitializedAsync` ждёт данные, Blazor **не ждёт** молча: на первом `await` компонент рендерится с текущим состоянием (данных ещё нет), а после завершения метода — ещё раз. Поэтому разметка должна уметь показать «загрузку»:

```razor
@if (products is null)
{
    <p>Загрузка…</p>
}
else
{
    @foreach (var p in products) { <ProductCard Product="p" @key="p.Id" /> }
}

@code {
    private List<Product>? products;

    protected override async Task OnInitializedAsync() =>
        products = await Http.GetFromJsonAsync<List<Product>>("api/products");
}
```

Без проверки на `null` первый рендер упадёт с `NullReferenceException`.

### Когда компонент перерисовывается

Автоматически — после обработчика события из разметки, после `EventCallback`, после асинхронных методов жизненного цикла и когда родитель передал параметры, которые **могли измениться**. Если состояние изменилось «снаружи» (таймер, событие сервиса, сообщение по сети), Blazor об этом не знает — нужно вызвать `StateHasChanged()`. Если это происходит не в потоке рендеринга (таймер в Blazor Server), — через `InvokeAsync(StateHasChanged)`.

### Ключи в списках

`@key` говорит Blazor, какой элемент списка какой: при вставке в начало, удалении и сортировке компоненты сохраняются за своими данными, а не за позицией. Без ключа Blazor сопоставляет элементы по порядку, и состояние (введённый текст, раскрытая карточка) может «переехать» к соседу. Ключ — стабильный уникальный `Id`, не индекс.

:::level middle

### Как Blazor решает, перерисовывать ли ребёнка

Когда родитель перерисовывается, он заново передаёт параметры детям. Ребёнок перерисовывается, если параметры **могли измениться**. Значения простых неизменяемых типов (`int`, `string`, `bool`, `DateTime`, `Guid`, `decimal`, перечисления) Blazor сравнивает: не изменились — ребёнок не трогается. Для объектов сложных типов Blazor не знает, менялось ли содержимое, и считает, что параметр **изменился всегда**. Поэтому список из сотни карточек с параметром-объектом перерисовывается целиком при любом изменении родителя.

Оптимизации: передавать простые значения, переопределить `ShouldRender()` (вернуть `false`, если перерисовка не нужна), разбивать большие компоненты, для длинных списков — `<Virtualize>`, который рендерит только видимые строки.

```quiz
id: complex-param-render
type: choice
prompt: "Родитель перерисовался из-за изменения счётчика. Дочерний компонент получает параметр Product (класс), который не менялся. Перерисуется ли ребёнок?"
options:
  - "Да: для параметров сложных типов Blazor считает, что они могли измениться"
  - "Нет: Blazor сравнивает объекты по Equals"
  - "Нет: дети перерисовываются только по своим событиям"
  - "Зависит от размера объекта"
answer: 0
explain: |
  Значения простых неизменяемых типов сравниваются, объекты — нет. Отсечь лишнюю работу можно `ShouldRender`.
```

:::

```quiz
id: lifecycle-order
type: parsons
prompt: Расставьте методы жизненного цикла в порядке первого появления компонента.
lines:
  - "SetParametersAsync"
  - "OnInitializedAsync"
  - "OnParametersSetAsync"
  - "рендеринг разметки"
  - "OnAfterRenderAsync(firstRender: true)"
explain: |
  `OnInitialized` — один раз, `OnParametersSet` — при каждом новом наборе параметров, `OnAfterRender` — когда изменения уже на странице.
```

```quiz
id: async-render
type: choice
prompt: "OnInitializedAsync ждёт ответ API, а разметка сразу перебирает products в @foreach. Что случится?"
options:
  - "Первый рендер произойдёт на await, когда products ещё null, — NullReferenceException; нужна ветка «Загрузка…»"
  - "Blazor дождётся данных перед первым рендером"
  - "Список будет пустым и без ошибок"
  - "Ошибка компиляции"
answer: 0
explain: |
  Компонент рендерится до завершения асинхронной инициализации и ещё раз после неё.
```

```quiz
id: external-change
type: choice
prompt: "Компонент подписан на событие сервиса уведомлений и меняет список, но экран не обновляется. Что добавить?"
options:
  - "Вызвать InvokeAsync(StateHasChanged) в обработчике события"
  - "Перезагрузить страницу"
  - "Сделать список static"
  - "Переименовать метод"
answer: 0
explain: |
  Blazor сам перерисовывает только после своих событий и методов жизненного цикла. `InvokeAsync` переводит вызов в контекст рендеринга, что важно, если событие пришло из другого потока. И не забыть отписаться в `Dispose`.
```

```quiz
id: key-why
type: choice
prompt: "В списке строк с полями ввода новый элемент вставляется в начало, и введённый текст «переезжает» к соседней строке. Что поможет?"
options:
  - "@key=\"item.Id\" на элементе цикла: Blazor сопоставит строки по ключу, а не по позиции"
  - "@key=\"index\""
  - "StateHasChanged после вставки"
  - "Сортировать список в обратном порядке"
answer: 0
explain: |
  Индекс меняется при вставке, поэтому как ключ он бесполезен. Нужен стабильный идентификатор данных.
```

::::

::::practice

```quiz
id: state-task
type: code
lang: csharp
prompt: |
  В Blazor общее состояние часто держат в сервисе-«контейнере»: компоненты читают его и подписываются на событие изменения, чтобы вызвать `StateHasChanged`. Допишите класс `CartState`: `Add(sku, qty)` добавляет товар (количество суммируется), `Remove(sku)` удаляет; `Count` — суммарное количество, `Items` — только для чтения. После **каждого реального изменения** вызывается событие `OnChange`; удаление отсутствующего товара событие не вызывает. `qty < 1` — `ArgumentOutOfRangeException`.
starter: |
  public class CartState
  {
      private readonly Dictionary<string, int> _items = new();

      public event Action? OnChange;

      public IReadOnlyDictionary<string, int> Items => _items;

      public int Count => 0;

      public void Add(string sku, int qty)
      {
      }

      public void Remove(string sku)
      {
      }
  }
tests: |
  var cart = new CartState();
  int changes = 0;
  Action handler = () => changes++;
  cart.OnChange += handler;
  cart.Add("pen", 2);
  cart.Add("pen", 1);
  cart.Add("cup", 1);
  Assert.Equal(4, cart.Count);
  Assert.Equal(3, cart.Items["pen"]);
  Assert.Equal(3, changes);
  cart.Remove("nothing");
  Assert.Equal(3, changes);
  cart.Remove("pen");
  Assert.Equal(1, cart.Count);
  Assert.Equal(4, changes);
  Assert.Throws<ArgumentOutOfRangeException>(() => cart.Add("x", 0));
  Assert.Equal(4, changes);
  cart.OnChange -= handler;
  cart.Add("cup", 5);
  Assert.Equal(4, changes);
  Assert.Equal(6, cart.Count);
  Assert.Equal(0, new CartState().Count);
solution: |
  public class CartState
  {
      private readonly Dictionary<string, int> _items = new();

      public event Action? OnChange;

      public IReadOnlyDictionary<string, int> Items => _items;

      public int Count => _items.Values.Sum();

      public void Add(string sku, int qty)
      {
          ArgumentOutOfRangeException.ThrowIfLessThan(qty, 1);
          _items[sku] = _items.GetValueOrDefault(sku) + qty;
          OnChange?.Invoke();
      }

      public void Remove(string sku)
      {
          if (_items.Remove(sku))
              OnChange?.Invoke();
      }
  }
explain: |
  Проверка аргумента идёт до изменения, поэтому неверный вызов не меняет состояние и не шлёт событие. `Remove` возвращает `bool` — по нему видно, было ли изменение. `?.Invoke()` безопасен, когда подписчиков нет. В компоненте подписка выглядит как `Cart.OnChange += Refresh` в `OnInitialized`, где `Refresh` вызывает `InvokeAsync(StateHasChanged)`, а отписка — в `Dispose`, иначе сервис будет держать удалённый компонент в памяти.
variants:
  - prompt: |
      Упрощённое правило Blazor: дочерний компонент перерисовывается, если хотя бы один параметр **мог измениться**. Параметр считается неизменным, только если и старое, и новое значение — одного «известного неизменяемого» типа (`int`, `long`, `bool`, `double`, `decimal`, `string`, `DateTime`, `Guid` или перечисление) и они равны. Значения сложных типов считаются изменившимися всегда. Появление или пропажа параметра — изменение; оба `null` — без изменений. Допишите метод `MayHaveChanged`.
    starter: |
      public static class ChangeDetection
      {
          public static bool MayHaveChanged(IReadOnlyDictionary<string, object?> before, IReadOnlyDictionary<string, object?> after)
          {
          }
      }
    tests: |
      var product = new List<int> { 1 };
      Assert.False(ChangeDetection.MayHaveChanged(
          new Dictionary<string, object?> { ["Title"] = "A", ["Count"] = 2 },
          new Dictionary<string, object?> { ["Title"] = "A", ["Count"] = 2 }));
      Assert.True(ChangeDetection.MayHaveChanged(
          new Dictionary<string, object?> { ["Count"] = 2 },
          new Dictionary<string, object?> { ["Count"] = 3 }));
      Assert.True(ChangeDetection.MayHaveChanged(
          new Dictionary<string, object?> { ["Item"] = product },
          new Dictionary<string, object?> { ["Item"] = product }));
      Assert.True(ChangeDetection.MayHaveChanged(
          new Dictionary<string, object?> { ["Count"] = 2 },
          new Dictionary<string, object?> { ["Count"] = 2, ["Title"] = "B" }));
      Assert.False(ChangeDetection.MayHaveChanged(
          new Dictionary<string, object?> { ["Kind"] = DayOfWeek.Monday, ["Note"] = null },
          new Dictionary<string, object?> { ["Kind"] = DayOfWeek.Monday, ["Note"] = null }));
      Assert.True(ChangeDetection.MayHaveChanged(
          new Dictionary<string, object?> { ["Note"] = null },
          new Dictionary<string, object?> { ["Note"] = "x" }));
      Assert.True(ChangeDetection.MayHaveChanged(
          new Dictionary<string, object?> { ["Count"] = 2 },
          new Dictionary<string, object?> { ["Count"] = 2L }));
    solution: |
      public static class ChangeDetection
      {
          private static bool IsKnownImmutable(Type type) =>
              type.IsEnum
              || type == typeof(int) || type == typeof(long) || type == typeof(bool) || type == typeof(double)
              || type == typeof(decimal) || type == typeof(string) || type == typeof(DateTime) || type == typeof(Guid);

          public static bool MayHaveChanged(IReadOnlyDictionary<string, object?> before, IReadOnlyDictionary<string, object?> after)
          {
              if (before.Count != after.Count)
                  return true;

              foreach (var (name, newValue) in after)
              {
                  if (!before.TryGetValue(name, out var oldValue))
                      return true;
                  if (oldValue is null && newValue is null)
                      continue;
                  if (oldValue is null || newValue is null)
                      return true;
                  if (oldValue.GetType() != newValue.GetType() || !IsKnownImmutable(newValue.GetType()))
                      return true;
                  if (!oldValue.Equals(newValue))
                      return true;
              }
              return false;
          }
      }
    explain: |
      Разное число параметров или новое имя — изменение. Для сложного типа содержимое могло измениться без смены ссылки, поэтому без сравнения ответ «да». Простые значения сравниваются через `Equals`, но только при одинаковом типе: `2` и `2L` — разные значения параметра. Поэтому список карточек с параметром-объектом перерисовывается при каждой перерисовке родителя.
```

```quiz
id: lifecycle-task
type: code
lang: csharp
prompt: |
  Смоделируйте порядок жизненного цикла компонента. Допишите класс `ComponentModel`: `SetParameters(value)` вызывается родителем при каждой передаче параметра. При первом вызове в журнал `Log` пишутся `"init"`, `"params:<value>"`, `"render"`; при следующих — `"params:<value>"` и `"render"`, но если значение не изменилось, рендер пропускается (как при простом неизменяемом параметре). `AfterRender()` вызывается после каждого рендера и пишет `"after:first"` после первого рендера и `"after"` — после остальных. `Dispose()` пишет `"dispose"`, повторный вызов ничего не делает; после `Dispose` вызов `SetParameters` — `ObjectDisposedException`.
starter: |
  public class ComponentModel : IDisposable
  {
      public List<string> Log { get; } = new();

      public void SetParameters(int value)
      {
      }

      public void AfterRender()
      {
      }

      public void Dispose()
      {
      }
  }
tests: |
  var c = new ComponentModel();
  c.SetParameters(1);
  c.AfterRender();
  c.SetParameters(1);
  c.SetParameters(2);
  c.AfterRender();
  Assert.Equal(new List<string> { "init", "params:1", "render", "after:first", "params:1", "params:2", "render", "after" }, c.Log);
  c.Dispose();
  c.Dispose();
  Assert.Equal("dispose", c.Log[^1]);
  Assert.Equal(1, c.Log.Count(x => x == "dispose"));
  Assert.Throws<ObjectDisposedException>(() => c.SetParameters(3));
solution: |
  public class ComponentModel : IDisposable
  {
      private bool _initialized;
      private bool _rendered;
      private bool _disposed;
      private int _value;

      public List<string> Log { get; } = new();

      public void SetParameters(int value)
      {
          ObjectDisposedException.ThrowIf(_disposed, this);

          bool first = !_initialized;
          if (first)
          {
              _initialized = true;
              Log.Add("init");
          }
          Log.Add($"params:{value}");

          if (first || value != _value)
          {
              _value = value;
              Log.Add("render");
          }
      }

      public void AfterRender()
      {
          Log.Add(_rendered ? "after" : "after:first");
          _rendered = true;
      }

      public void Dispose()
      {
          if (_disposed)
              return;
          _disposed = true;
          Log.Add("dispose");
      }
  }
explain: |
  `init` — один раз, как `OnInitialized`; `params` — на каждую передачу, как `OnParametersSet`; рендер — только при первом показе или изменении значения. Флаг `_rendered` отличает первый `OnAfterRender(firstRender: true)` от остальных — именно там в Blazor вызывают JavaScript. `Dispose` идемпотентен, как и положено.
variants:
  - prompt: |
      Обработчики событий в цикле должны получать «свой» индекс. Допишите метод `MakeHandlers`: он возвращает `count` обработчиков `Func<int>`, где обработчик с номером `i` возвращает `i`. Подвох тот же, что в `@for` в Razor: лямбда, захватившая переменную цикла `for`, увидит её последнее значение.
    starter: |
      public static class Handlers
      {
          public static List<Func<int>> MakeHandlers(int count)
          {
          }
      }
    tests: |
      var handlers = Handlers.MakeHandlers(4);
      Assert.Equal(4, handlers.Count);
      Assert.Equal(new List<int> { 0, 1, 2, 3 }, handlers.Select(h => h()).ToList());
      Assert.Equal(0, Handlers.MakeHandlers(0).Count);
    solution: |
      public static class Handlers
      {
          public static List<Func<int>> MakeHandlers(int count)
          {
              var handlers = new List<Func<int>>();
              for (int i = 0; i < count; i++)
              {
                  int index = i;
                  handlers.Add(() => index);
              }
              return handlers;
          }
      }
    explain: |
      Переменная `i` в `for` одна на весь цикл, и все лямбды захватывают её. Локальная `index` создаётся заново на каждой итерации, поэтому у каждой лямбды своя копия. В Razor то же самое: `var index = i;` внутри `@for` перед `@onclick="() => Remove(index)"`.
```

::::

::::traps

- **Где выполняется код**: Server — на сервере через SignalR, WebAssembly — в браузере, код читаем.
- **Секреты и проверки прав в WebAssembly** — их видит пользователь.
- **Пререндер** выполняет инициализацию дважды.
- **Ребёнок меняет свой `[Parameter]`** — изменение затрётся родителем.
- **`Action` вместо `EventCallback`** — родитель не перерисуется.
- **Лямбда в `@for`** захватывает переменную цикла.
- **`null` в первом рендере** при асинхронной инициализации.
- **Внешнее изменение без `InvokeAsync(StateHasChanged)`**, подписка без отписки в `Dispose`.
- **`@key` по индексу** бесполезен.

::::

::::summary

```quiz
id: components-recall
type: recall
prompt: Что нужно знать о компонентах и режимах Blazor?
answer: |
  **Режимы:** статический SSR (HTML без интерактивности), Interactive Server (код на сервере, события по SignalR, circuit в памяти, задержка, зависимость от связи), Interactive WebAssembly (.NET в браузере, тяжёлая первая загрузка, код читаем — секреты и проверки прав только на сервере), Auto. С .NET 8 — `@rendermode` на компонент или страницу. Пререндер: сначала HTML с сервера, инициализация выполняется дважды.
  **Компоненты:** `.razor` = класс; `[Parameter]` — данные сверху вниз, ребёнок их не меняет; `EventCallback<T>` — события снизу вверх с автоматической перерисовкой владельца; `RenderFragment ChildContent`; лямбда в `@for` захватывает переменную.
  **Жизненный цикл:** `SetParametersAsync` → `OnInitialized{Async}` (раз) → `OnParametersSet{Async}` (каждый раз) → рендер → `OnAfterRender{Async}(firstRender)` (JS и DOM) → `Dispose`. Асинхронная инициализация рендерит до и после `await`. Внешние изменения — `InvokeAsync(StateHasChanged)`. `@key` — стабильный `Id`.
  **Middle:** параметры сложных типов всегда «изменились»; `ShouldRender`, простые параметры, `Virtualize`.
```

::::

::::test

```quiz
id: test-server-transport
type: choice
part: "Модели хостинга и режимы рендеринга"
prompt: "Как в режиме Interactive Server клик по кнопке доходит до кода обработчика?"
options:
  - "По постоянному соединению SignalR (обычно WebSocket): событие идёт на сервер, обратно приходят изменения DOM"
  - "Браузер выполняет C# сам"
  - "Каждый клик перезагружает страницу"
  - "Через localStorage"
answer: 0
explain: |
  Поэтому у Server каждое действие стоит сетевого круга.
```

```quiz
id: test-circuit
type: choice
part: "Модели хостинга и режимы рендеринга"
prompt: "Что такое circuit в Blazor Server?"
options:
  - "Состояние подключения пользователя на сервере: компоненты, их поля и scoped-сервисы"
  - "Электрическая схема сервера"
  - "Файл настроек"
  - "Кэш браузера"
answer: 0
explain: |
  Тысяча пользователей — тысяча circuit в памяти сервера.
```

```quiz
id: test-wasm-first-load
type: choice
part: "Модели хостинга и режимы рендеринга"
prompt: "Главный недостаток Interactive WebAssembly для первого визита?"
options:
  - "Нужно скачать рантайм .NET и сборки приложения, поэтому первая загрузка дольше"
  - "Сервер держит состояние каждого пользователя"
  - "Нельзя делать HTTP-запросы"
  - "Нельзя использовать C#"
answer: 0
explain: |
  Режим Auto сглаживает это: первый визит работает через Server, пока WebAssembly скачивается.
```

```quiz
id: test-static-ssr
type: choice
part: "Модели хостинга и режимы рендеринга"
prompt: "Какой режим подходит для страницы «О компании» без интерактивных элементов?"
options:
  - "Статический SSR: сервер отдаёт готовый HTML, ничего не держит в памяти"
  - "Interactive Server"
  - "Interactive WebAssembly"
  - "Interactive Auto"
answer: 0
explain: |
  Интерактивность стоит ресурсов; там, где она не нужна, её не включают.
```

```quiz
id: test-parameter-attr
type: choice
part: "Компоненты, параметры и события"
prompt: "Что делает свойство компонента параметром?"
options:
  - "Публичное свойство с атрибутом [Parameter]"
  - "Любое публичное поле"
  - "Приватное свойство с [Inject]"
  - "Конструктор с аргументами"
answer: 0
explain: |
  Конструктор с аргументами у компонента не используют: зависимости приходят через `[Inject]` или `@inject`.
```

```quiz
id: test-child-content
type: choice
part: "Компоненты, параметры и события"
prompt: "Как компоненту Panel принять разметку, написанную между <Panel> и </Panel>?"
options:
  - "Параметр RenderFragment ChildContent"
  - "Параметр string Html"
  - "Метод OnAfterRender"
  - "Это невозможно"
answer: 0
explain: |
  Имя `ChildContent` — соглашение: разметка между тегами попадает именно в него.
```

```quiz
id: test-lambda-arg
type: choice
part: "Компоненты, параметры и события"
prompt: "Как передать в обработчик клика id элемента?"
options:
  - "@onclick=\"() => Remove(item.Id)\""
  - "@onclick=\"Remove(item.Id)\""
  - "onclick=\"Remove(item.Id)\""
  - "@onclick:Remove=\"item.Id\""
answer: 0
explain: |
  Без лямбды выражение `Remove(item.Id)` вычисляется при рендере, а не по клику: для метода `void` это ошибка компиляции, а иначе обработчиком стал бы его результат.
```

```quiz
id: test-callback-render
type: choice
part: "Компоненты, параметры и события"
prompt: "Ребёнок вызвал OnSave.InvokeAsync(), родитель в обработчике изменил поле. Нужно ли родителю вызывать StateHasChanged?"
options:
  - "Нет: после EventCallback Blazor перерисовывает владельца обработчика сам"
  - "Да, всегда"
  - "Да, но только в WebAssembly"
  - "Нужно перезагрузить страницу"
answer: 0
explain: |
  Это главное отличие `EventCallback` от обычного делегата.
```

```quiz
id: test-oninitialized-once
type: choice
part: "Жизненный цикл и перерисовка"
prompt: "Родитель передал компоненту новый параметр ProductId. Какой метод вызовется, а какой — нет?"
options:
  - "OnParametersSet вызовется, OnInitialized — нет (он вызывается один раз)"
  - "Оба вызовутся снова"
  - "Ни один"
  - "Только OnAfterRender"
answer: 0
explain: |
  Частая ошибка — грузить данные по параметру в `OnInitializedAsync`: при смене `ProductId` они не обновятся. Загрузку по параметру делают в `OnParametersSetAsync`.
```

```quiz
id: test-js-where
type: choice
part: "Жизненный цикл и перерисовка"
prompt: "Где безопасно вызвать JavaScript, который фокусирует поле ввода компонента?"
options:
  - "В OnAfterRenderAsync при firstRender == true"
  - "В конструкторе"
  - "В OnInitialized"
  - "В SetParametersAsync"
answer: 0
explain: |
  До рендера элемента ещё нет на странице, а при пререндере на сервере JavaScript вообще недоступен.
```

```quiz
id: test-timer
type: choice
part: "Жизненный цикл и перерисовка"
prompt: "Компонент с System.Timers.Timer обновляет время каждую секунду. Что нужно сделать в обработчике таймера и при удалении компонента?"
options:
  - "В обработчике — InvokeAsync(StateHasChanged); в Dispose — остановить и освободить таймер"
  - "Ничего, Blazor всё сделает сам"
  - "Вызвать StateHasChanged в конструкторе"
  - "Перезагружать страницу каждую секунду"
answer: 0
explain: |
  Без `Dispose` таймер продолжит работать и держать компонент в памяти после ухода со страницы.
```

```quiz
id: test-key-index
type: choice
part: "Жизненный цикл и перерисовка"
prompt: "Почему @key=\"index\" не помогает при вставке элемента в начало списка?"
options:
  - "Индексы всех элементов сдвигаются, и ключи снова соответствуют позициям, а не данным"
  - "@key не принимает числа"
  - "Индекс слишком короткий"
  - "Помогает, это правильный ключ"
answer: 0
explain: |
  Ключ должен принадлежать данным: `Id` из базы или другой стабильный идентификатор.
```

```quiz
id: test-should-render
type: choice
part: "Жизненный цикл и перерисовка"
level: middle
prompt: "Что делает переопределённый ShouldRender, который возвращает false?"
options:
  - "Пропускает перерисовку компонента (кроме самого первого рендера)"
  - "Удаляет компонент со страницы"
  - "Отключает события"
  - "Запрещает пререндер"
answer: 0
explain: |
  Это ручная оптимизация для тяжёлых компонентов, которые меняются редко.
```

```quiz
id: test-virtualize
type: choice
part: "Жизненный цикл и перерисовка"
level: middle
prompt: "Таблица из 10 000 строк рендерится медленно. Что предлагает Blazor из коробки?"
options:
  - "<Virtualize>: рендерит только строки в видимой области и подгружает остальные при прокрутке"
  - "<Lazy>"
  - "ShouldRender в каждой строке"
  - "Ничего"
answer: 0
explain: |
  `Virtualize` умеет и брать данные частями через `ItemsProvider` — например, страницами с сервера.
```

::::
