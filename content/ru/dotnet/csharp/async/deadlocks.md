---
id: csharp.async.deadlocks
title: Блокировка на .Result и ConfigureAwait
level: junior
tracks: [backend, fullstack]
minutes: 25
order: 5
requires: [csharp.async.cancellation]
quickCheck: [deadlock-why, aspnet-no-context, configure-library, sync-over-async]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-deadlock
type: choice
prompt: "В обработчике кнопки WPF написано `var text = LoadAsync().Result;`, а внутри `LoadAsync` есть обычный `await`. Окно навсегда зависает. Что это?"
options:
  - "Взаимная блокировка: поток окна ждёт задачу, а задача ждёт поток окна"
  - "Бесконечный цикл внутри LoadAsync"
  - "Сборщик мусора остановил программу"
  - "Слишком много потоков в пуле"
answer: 0
explain: |
  `.Result` блокирует поток окна. Продолжение после `await` в `LoadAsync` хочет выполниться в этом же потоке — и ждёт, пока он освободится. Оба ждут друг друга вечно.
```

::::

::::part Как возникает взаимная блокировка

### Двое у узкой двери

**Взаимная блокировка** (deadlock) — это когда два участника ждут друг друга, и никто не может продолжить. Два человека у узкой двери: каждый вежливо ждёт, пока пройдёт другой. Стоять так можно вечно.

В асинхронном коде классическая взаимная блокировка возникает от смешивания `await` и блокирующего `.Result` (или `.Wait()`, или `.GetAwaiter().GetResult()`).

### Контекст синхронизации

Вспомним: в приложениях с окном (WPF, WinForms, старый ASP.NET на .NET Framework) есть **контекст синхронизации** — `SynchronizationContext`. В WPF он означает «выполнить в потоке интерфейса». Поток интерфейса **один**, и он выполняет задачи по очереди.

`await` по умолчанию запоминает текущий контекст и **возвращает продолжение в него**. Поэтому после `await` в обработчике кнопки можно менять текст на экране.

### Шаг за шагом

```csharp
// обработчик кнопки, поток интерфейса
void Button_Click(object sender, EventArgs e)
{
    string text = LoadAsync().Result;  // (1) блокируем поток интерфейса
    label.Text = text;
}

async Task<string> LoadAsync()
{
    await Task.Delay(1000);  // (2) запомнили контекст «поток интерфейса» и вышли
    return "готово";         // (3) это продолжение хочет выполниться в потоке интерфейса
}
```

1. `Button_Click` вызывает `LoadAsync`. Тот доходит до `await Task.Delay` и возвращает незавершённую задачу.
2. `.Result` **блокирует** поток интерфейса до конца задачи.
3. Через секунду задержка заканчивается. Продолжение (`return "готово"`) нужно выполнить **в потоке интерфейса** — так запомнил `await`. Оно ставится в очередь этого потока.
4. Но поток интерфейса занят: он стоит в `.Result` и ждёт задачу. А задача не завершится, пока не выполнится продолжение.

Каждый ждёт другого. Программа висит навсегда, без ошибок и без нагрузки на процессор.

```quiz
id: deadlock-why
type: choice
prompt: Почему .Result в обработчике кнопки WPF может повесить программу навсегда?
options:
  - "Поток интерфейса заблокирован в .Result, а продолжение после await ждёт именно этот поток"
  - ".Result запускает задачу повторно"
  - "В WPF нельзя использовать задачи"
  - ".Result работает только в консольных приложениях"
answer: 0
explain: |
  Продолжение после `await` возвращается в контекст потока интерфейса. Этот поток не освободится, пока задача не завершится, а задача не завершится без продолжения.
variants:
  - prompt: Какие два условия вместе приводят к классической взаимной блокировке с async?
    options:
      - "Блокирующее ожидание задачи в потоке с однопоточным контекстом и await внутри задачи, который возвращается в этот контекст"
      - "Два await подряд в одном методе"
      - "Использование Task.Run внутри async-метода"
      - "Вызов async-метода без await"
    answer: 0
    explain: |
      Нужны оба: поток контекста заблокирован в `.Result`/`.Wait()`, а продолжение задачи должно выполниться именно в этом контексте.
```

```quiz
id: blocking-ways
type: multi
prompt: Какие вызовы блокируют поток до завершения задачи?
options:
  - "`task.Result`"
  - "`task.Wait()`"
  - "`task.GetAwaiter().GetResult()`"
  - "`await task`"
answer: [0, 1, 2]
explain: |
  `Result`, `Wait()` и `GetAwaiter().GetResult()` ждут синхронно, занимая поток. `GetResult()` отличается только тем, что бросает само исключение, а не `AggregateException`. `await` поток не блокирует.
```

::::

::::part Где это случается, а где нет

### Где есть контекст

Однопоточный контекст синхронизации есть:

- в **WPF**, **WinForms**, **MAUI** — поток интерфейса;
- в **старом ASP.NET** на .NET Framework — контекст запроса;
- в **Blazor** — контекст рендеринга компонентов.

Там `.Result` на задаче с обычным `await` внутри — почти гарантированная взаимная блокировка.

### Где контекста нет

В **ASP.NET Core** и **консольных приложениях** контекста синхронизации нет. Продолжение после `await` выполняется в любом свободном потоке пула. Поэтому классической взаимной блокировки там **не будет**: поток, ждущий в `.Result`, заблокирован, но продолжение выполнит другой поток.

### Значит, в ASP.NET Core .Result можно?

**Нет.** Блокировки «навсегда» не будет, но будет другая проблема — **голодание пула**:

- поток пула стоит в `.Result` и ничего не делает;
- продолжению задачи нужен **ещё один** поток пула;
- под нагрузкой сотни запросов держат сотни потоков, пул растёт медленно, запросы копятся в очереди.

Это называют **«sync over async»** — синхронное ожидание асинхронного кода. Оно тратит потоки и под нагрузкой выглядит как медленный сервер при свободном процессоре.

Правило одно для всех приложений: **асинхронный код ждут через `await`, до самого верха**.

### А если нельзя сделать async?

Бывает, что сигнатуру метода изменить нельзя: конструктор, старый интерфейс, `Dispose`, свойство. Варианты:

- **конструктор** — вынести асинхронную загрузку в фабричный метод `static async Task<Service> CreateAsync()`;
- **`Dispose`** — реализовать `IAsyncDisposable` и `await using`;
- **синхронная версия API** — если у библиотеки есть и синхронный метод (`File.ReadAllText`), честнее вызвать его;
- **крайний случай** — `Task.Run(() => DoAsync()).GetAwaiter().GetResult()`: в `Task.Run` нет контекста, поэтому взаимной блокировки не будет. Но поток всё равно заблокирован, это костыль.

```quiz
id: aspnet-no-context
type: choice
prompt: "В ASP.NET Core контроллер вызывает `_service.GetAsync().Result`. Что произойдёт?"
options:
  - "Вечной блокировки не будет, но поток пула заблокирован; под нагрузкой возможно голодание пула"
  - "Гарантированная вечная взаимная блокировка"
  - "Ошибка компиляции"
  - "Всё хорошо: в ASP.NET Core .Result так же эффективен, как await"
answer: 0
explain: |
  В ASP.NET Core нет контекста синхронизации, продолжение выполнит другой поток. Но ожидающий поток простаивает, и при множестве запросов пулу не хватает потоков.
variants:
  - prompt: В каком из приложений .Result на задаче с обычным await внутри скорее всего приведёт к вечной взаимной блокировке?
    options:
      - "WinForms, в обработчике кнопки"
      - "Консольное приложение, в Main"
      - "ASP.NET Core, в контроллере"
      - "Фоновая служба Worker Service"
    answer: 0
    explain: |
      В WinForms есть однопоточный контекст потока интерфейса. В консоли, ASP.NET Core и Worker Service его нет, продолжение выполнит любой поток пула.
```

```quiz
id: sync-over-async
type: choice
prompt: Сигнатуру конструктора нельзя сделать async, а сервису при создании нужно загрузить настройки асинхронно. Что лучше?
options:
  - "Закрытый конструктор и статический метод static async Task<Service> CreateAsync()"
  - "Вызвать LoadAsync().Result в конструкторе"
  - "Вызвать LoadAsync() в конструкторе без ожидания"
  - "Объявить конструктор как async void"
answer: 0
explain: |
  Фабричный метод может быть асинхронным и вернуть готовый объект. `.Result` блокирует поток, вызов без ожидания оставит объект недозагруженным, а асинхронных конструкторов не бывает.
```

::::

::::part ConfigureAwait(false)

### Что делает ConfigureAwait(false)

```csharp
var data = await _http.GetStringAsync(url).ConfigureAwait(false);
```

`ConfigureAwait(false)` говорит: «продолжение после этого `await` **не нужно** возвращать в запомненный контекст — можно выполнить в любом потоке пула».

Это даёт две вещи:

1. **Защита от взаимной блокировки.** Если кто-то сверху вызовет `.Result` в потоке интерфейса, продолжение не будет ждать этот поток.
2. **Немного скорости.** Не нужно ставить продолжение в очередь контекста.

### Где писать

- **В коде библиотек** (NuGet-пакеты, общие сборки), которые могут вызвать из любого приложения, — на **каждом** `await`. Библиотеке не нужен поток интерфейса, и она не знает, вызовет ли её кто-то через `.Result`.
- **В коде приложения с окном** после `await`, за которым идёт работа с элементами интерфейса, — **нельзя**: продолжение окажется не в потоке интерфейса, и изменение элемента бросит исключение.
- **В ASP.NET Core приложении** контекста нет, `ConfigureAwait(false)` ничего не меняет. Многие команды его там не пишут.

### Действует только на свой await

`ConfigureAwait(false)` влияет только на **тот `await`**, где написан. Если в цепочке методов хотя бы один `await` без него, он вернётся в контекст. Поэтому в библиотеке его ставят везде. И он **не лечит** блокировку, если код сверху сам блокирует поток контекста, а в цепочке есть хоть один «обычный» `await`.

### Если задача уже завершилась

Если задача к моменту `await` уже завершена, переключения нет вовсе: код продолжается в текущем потоке, с контекстом или без. `ConfigureAwait(false)` в этом случае ничего не меняет.

```quiz
id: configure-library
type: choice
prompt: Где ConfigureAwait(false) полезнее всего?
options:
  - "В библиотеке, которую подключают к разным приложениям"
  - "В обработчике кнопки перед изменением текста на экране"
  - "В top-level statements консольного приложения"
  - "Его нужно писать только перед Task.Delay"
answer: 0
explain: |
  Библиотеке не нужен контекст вызывающего, а `ConfigureAwait(false)` защищает от взаимной блокировки, если её вызовут через `.Result`. В обработчике кнопки продолжение должно вернуться в поток интерфейса.
variants:
  - prompt: "В обработчике кнопки WPF написано `var text = await LoadAsync().ConfigureAwait(false); label.Text = text;`. Что произойдёт?"
    options:
      - "Изменение label.Text может выполниться не в потоке интерфейса и бросить исключение"
      - "Всё сработает, ConfigureAwait(false) ни на что не влияет"
      - "Программа зависнет навсегда"
      - "Текст изменится дважды"
    answer: 0
    explain: |
      `ConfigureAwait(false)` разрешает продолжить в потоке пула. Элементы WPF можно менять только из потока интерфейса.
```

```quiz
id: configure-scope
type: choice
prompt: "Метод библиотеки A делает `await B().ConfigureAwait(false)`, а внутри B есть обычный `await Task.Delay(100)`. Приложение вызывает `A().Result` в потоке интерфейса. Будет ли взаимная блокировка?"
options:
  - "Да: await внутри B без ConfigureAwait(false) захочет вернуться в поток интерфейса"
  - "Нет: ConfigureAwait(false) в A защищает всю цепочку"
  - "Нет: Task.Delay не использует контекст"
  - "Будет ошибка компиляции"
answer: 0
explain: |
  `ConfigureAwait(false)` действует только на свой `await`. Внутри B контекст ещё запомнен, и продолжение B ждёт заблокированный поток интерфейса. Поэтому в библиотеке его ставят на каждом `await`.
```

:::level middle

### Поиск блокировок

Признаки sync over async в продакшене: растёт задержка ответов при низкой загрузке процессора, `dotnet-counters` показывает растущую очередь пула (`ThreadPool Queue Length`) и число потоков. Дамп процесса (`dotnet-dump`, команда `clrstack -all`) покажет много потоков, стоящих в `Task.Wait` или `GetResult`.

Анализаторы помогают поймать это при сборке: `VSTHRD002` (из пакета Microsoft.VisualStudio.Threading.Analyzers) и `CA2007` (требует `ConfigureAwait` в библиотеках).

```quiz
id: diagnose
type: choice
level: middle
prompt: Как подтвердить, что сервис тормозит из-за синхронного ожидания задач?
options:
  - "Посмотреть длину очереди пула в dotnet-counters и стеки потоков в дампе: много потоков в Wait/GetResult"
  - "Увеличить память сервера"
  - "Посмотреть загрузку диска"
  - "Перезапустить сервис и подождать"
answer: 0
explain: |
  Голодание пула видно по растущей очереди и числу потоков при низкой загрузке процессора. Дамп показывает, где именно потоки ждут.
```

:::

::::

::::practice

```quiz
id: factory-task
type: code
lang: csharp
prompt: |
  Класс `Settings` загружает значения асинхронной функцией `load`. Конструктор не может быть асинхронным, а вызывать `.Result` нельзя. Сделайте конструктор закрытым и допишите статический метод `CreateAsync`, который загружает словарь через `load` и возвращает готовый объект. Метод `Get` возвращает значение по ключу или `null`.
starter: |
  public sealed class Settings
  {
      private readonly Dictionary<string, string> _values;

      private Settings(Dictionary<string, string> values) => _values = values;

      public static async Task<Settings> CreateAsync(Func<Task<Dictionary<string, string>>> load)
      {
      }

      public string? Get(string key)
      {
      }
  }
tests: |
  int calls = 0;
  async Task<Dictionary<string, string>> Load()
  {
      await Task.Delay(5);
      calls++;
      return new Dictionary<string, string> { ["db"] = "localhost", ["port"] = "5432" };
  }
  var s = await Settings.CreateAsync(Load);
  Assert.Equal("localhost", s.Get("db"));
  Assert.Equal("5432", s.Get("port"));
  Assert.Null(s.Get("user"));
  Assert.Equal(1, calls);
solution: |
  public sealed class Settings
  {
      private readonly Dictionary<string, string> _values;

      private Settings(Dictionary<string, string> values) => _values = values;

      public static async Task<Settings> CreateAsync(Func<Task<Dictionary<string, string>>> load)
      {
          var values = await load();
          return new Settings(values);
      }

      public string? Get(string key) =>
          _values.TryGetValue(key, out var value) ? value : null;
  }
explain: |
  Асинхронная фабрика сначала дожидается данных, потом вызывает закрытый конструктор с уже готовым словарём. Объект нельзя получить недозагруженным, и никто не блокирует поток.
variants:
  - prompt: |
      Класс `Catalog` при создании асинхронно загружает список товаров функцией `load`. Сделайте асинхронную фабрику `CreateAsync`, которая дожидается списка и возвращает готовый объект. `Count` возвращает число товаров, `Has(name)` — есть ли товар с таким названием (без учёта регистра).
    starter: |
      public sealed class Catalog
      {
          private readonly List<string> _items;

          private Catalog(List<string> items) => _items = items;

          public static async Task<Catalog> CreateAsync(Func<Task<List<string>>> load)
          {
          }

          public int Count => _items.Count;

          public bool Has(string name)
          {
          }
      }
    tests: |
      async Task<List<string>> Load() { await Task.Delay(5); return new List<string> { "Чай", "Кофе" }; }
      var c = await Catalog.CreateAsync(Load);
      Assert.Equal(2, c.Count);
      Assert.True(c.Has("чай"));
      Assert.False(c.Has("сок"));
    solution: |
      public sealed class Catalog
      {
          private readonly List<string> _items;

          private Catalog(List<string> items) => _items = items;

          public static async Task<Catalog> CreateAsync(Func<Task<List<string>>> load) =>
              new Catalog(await load());

          public int Count => _items.Count;

          public bool Has(string name) =>
              _items.Any(i => string.Equals(i, name, StringComparison.OrdinalIgnoreCase));
      }
    explain: |
      `await` можно писать прямо в аргументе конструктора: сначала дожидаемся списка, потом создаём объект.
```

::::

::::traps

- **`.Result`, `.Wait()`, `GetAwaiter().GetResult()` блокируют поток.** В приложениях с контекстом — взаимная блокировка, в ASP.NET Core — голодание пула.
- **В ASP.NET Core нет вечной блокировки, но sync over async всё равно вреден.**
- **`ConfigureAwait(false)` действует только на свой `await`.** В библиотеке — на каждом.
- **В обработчиках интерфейса `ConfigureAwait(false)` ломает доступ к элементам.**
- **Асинхронный конструктор невозможен** — используйте фабрику `CreateAsync`.
- **`Task.Run(...).GetAwaiter().GetResult()` — костыль**: блокировки контекста нет, но поток занят.

::::

::::summary

```quiz
id: deadlocks-recall
type: recall
prompt: Почему .Result на асинхронном коде приводит к взаимной блокировке, где это случается и что делает ConfigureAwait(false)?
answer: |
  **Механизм:** `await` запоминает `SynchronizationContext` и возвращает продолжение в него. В однопоточном контексте (WPF, WinForms, MAUI, Blazor, старый ASP.NET) поток контекста заблокирован в `.Result`/`.Wait()`/`GetResult()`, а продолжение ждёт этот поток — оба ждут вечно.
  **ASP.NET Core и консоль:** контекста нет, вечной блокировки нет, но блокирующее ожидание занимает поток пула → голодание пула под нагрузкой (sync over async).
  **Правило:** async до самого верха. Когда нельзя: фабрика `CreateAsync` вместо конструктора, `IAsyncDisposable`, синхронная версия API; крайний случай — `Task.Run(...).GetAwaiter().GetResult()`.
  **ConfigureAwait(false):** продолжение не возвращается в контекст. Писать на каждом `await` в библиотеках; не писать перед работой с интерфейсом; в ASP.NET Core ничего не меняет. Действует только на свой `await`.
  **Диагностика:** очередь пула в `dotnet-counters`, стеки в дампе, анализаторы VSTHRD002, CA2007.
```

::::

::::test

```quiz
id: test-deadlock-def
type: choice
part: "Как возникает взаимная блокировка"
prompt: Что такое взаимная блокировка?
options:
  - "Ситуация, когда участники ждут друг друга, и никто не может продолжить"
  - "Исключение, которое бросает задача"
  - "Слишком долгое выполнение запроса к базе"
  - "Запуск двух задач одновременно"
answer: 0
explain: |
  При взаимной блокировке нет ни ошибки, ни нагрузки: программа просто стоит, потому что каждый ждёт другого.
```

```quiz
id: test-steps
type: parsons
part: "Как возникает взаимная блокировка"
prompt: Расположите шаги взаимной блокировки в WPF в правильном порядке.
lines:
  - "Обработчик кнопки вызывает LoadAsync()"
  - "LoadAsync доходит до await, запоминает контекст и возвращает незавершённую задачу"
  - ".Result блокирует поток интерфейса"
  - "Ожидаемая операция завершается, продолжение ставится в очередь потока интерфейса"
  - "Поток интерфейса занят в .Result, продолжение никогда не выполнится"
explain: |
  Сначала вызов и выход на `await`, затем блокировка потока в `.Result`. Продолжение встаёт в очередь занятого потока — и всё замирает.
```

```quiz
id: test-getresult
type: choice
part: "Как возникает взаимная блокировка"
prompt: Защищает ли замена .Result на .GetAwaiter().GetResult() от взаимной блокировки?
options:
  - "Нет: это то же синхронное ожидание, отличается только тип исключения"
  - "Да, GetResult никогда не блокирует поток"
  - "Да, но только в WPF"
  - "GetResult запускает задачу в пуле"
answer: 0
explain: |
  `GetResult()` бросает само исключение вместо `AggregateException`, но поток так же ждёт. Взаимная блокировка сохраняется.
```

```quiz
id: test-where-context
type: multi
part: "Где это случается, а где нет"
prompt: В каких приложениях есть однопоточный контекст синхронизации?
options:
  - "WPF"
  - "WinForms"
  - "ASP.NET Core"
  - "Консольное приложение"
answer: [0, 1]
explain: |
  В WPF и WinForms продолжение возвращается в поток интерфейса. В ASP.NET Core и консоли контекста нет.
```

```quiz
id: test-aspnet-result
type: choice
part: "Где это случается, а где нет"
prompt: Почему .Result в ASP.NET Core плох, если вечной блокировки там нет?
options:
  - "Поток пула простаивает в ожидании, и под нагрузкой пулу не хватает потоков"
  - "Он бросает исключение при каждом вызове"
  - "Он отключает логирование"
  - "Он делает запросы последовательными для всех пользователей"
answer: 0
explain: |
  Заблокированный поток не обслуживает другие запросы. Сотни таких запросов вызывают голодание пула и рост задержек.
```

```quiz
id: test-ctor
type: find-bug
part: "Где это случается, а где нет"
prompt: Этот класс используют в WPF, и окно иногда зависает при создании. В какой строке проблема?
code: |
  public class Profile
  {
      public Profile(IApi api)
      {
          Name = api.GetNameAsync().Result;
      }

      public string Name { get; }
  }
answer: 5
explain: |
  Синхронное ожидание в потоке интерфейса блокирует его, а продолжение внутри `GetNameAsync` хочет вернуться в этот поток. Нужна асинхронная фабрика `static async Task<Profile> CreateAsync(IApi api)`.
```

```quiz
id: test-task-run-workaround
type: choice
part: "Где это случается, а где нет"
prompt: "Почему `Task.Run(() => LoadAsync()).GetAwaiter().GetResult()` не вызывает взаимной блокировки в WPF?"
options:
  - "Внутри Task.Run нет контекста синхронизации, и продолжения выполняются в пуле"
  - "Task.Run делает метод синхронным"
  - "GetResult не блокирует поток"
  - "Он вызывает взаимную блокировку так же, как .Result"
answer: 0
explain: |
  `LoadAsync` запускается в потоке пула без контекста, поэтому его продолжения не ждут поток интерфейса. Но поток интерфейса всё равно заблокирован на время работы — окно не отвечает.
```

```quiz
id: test-configure-meaning
type: choice
part: "ConfigureAwait(false)"
prompt: Что означает ConfigureAwait(false)?
options:
  - "Продолжение после этого await можно выполнить в любом потоке, без возврата в контекст"
  - "Задачу не нужно ждать"
  - "Задача будет выполнена синхронно"
  - "Исключения задачи будут проглочены"
answer: 0
explain: |
  По умолчанию `await` возвращается в запомненный контекст. `false` снимает это требование.
```

```quiz
id: test-configure-aspnet
type: choice
part: "ConfigureAwait(false)"
prompt: Что изменит ConfigureAwait(false) в коде контроллера ASP.NET Core?
options:
  - "Практически ничего: контекста синхронизации там нет"
  - "Защитит от вечной взаимной блокировки, которая без него неизбежна"
  - "Сделает запрос в два раза быстрее"
  - "Сломает доступ к HttpContext"
answer: 0
explain: |
  В ASP.NET Core продолжения и так выполняются в пуле. `ConfigureAwait(false)` важен для библиотек, которые могут работать в приложениях с контекстом.
```

```quiz
id: test-configure-every
type: choice
part: "ConfigureAwait(false)"
prompt: Почему в библиотеке ConfigureAwait(false) ставят на каждом await, а не только на первом?
options:
  - "Он действует только на свой await; любой await без него вернётся в контекст"
  - "Так требует компилятор"
  - "Первый await без него игнорируется"
  - "Без этого библиотека не скомпилируется"
answer: 0
explain: |
  Каждый `await` решает сам, куда вернуться. Достаточно одного «обычного» `await` в цепочке, чтобы продолжение захотело в поток интерфейса.
```

```quiz
id: test-completed-configure
type: choice
part: "ConfigureAwait(false)"
prompt: "Задача к моменту `await task.ConfigureAwait(false)` уже завершена. В каком потоке продолжится код?"
options:
  - "В текущем: переключения нет, ConfigureAwait ни на что не влияет"
  - "Обязательно в потоке пула"
  - "Обязательно в потоке интерфейса"
  - "В новом созданном потоке"
answer: 0
explain: |
  Для завершённой задачи `await` просто берёт результат и идёт дальше синхронно. Выбирать поток для продолжения не нужно.
```

```quiz
id: test-diagnose
type: choice
part: "ConfigureAwait(false)"
level: middle
prompt: Какой признак в метриках указывает на голодание пула из-за синхронного ожидания?
options:
  - "Растёт очередь пула и число потоков при низкой загрузке процессора"
  - "Процессор загружен на 100 %"
  - "Растёт число открытых файлов"
  - "Уменьшается размер кучи"
answer: 0
explain: |
  Потоки стоят в ожидании и не берут новую работу, поэтому очередь растёт, а процессор свободен.
```

```quiz
id: test-analyzer
type: choice
part: "ConfigureAwait(false)"
level: middle
prompt: Какой анализатор требует ConfigureAwait на каждом await в библиотеке?
options:
  - "CA2007"
  - "CA1305"
  - "CS8618"
  - "CA1822"
answer: 0
explain: |
  CA2007 подсвечивает `await` без `ConfigureAwait`. CA1305 — про культуру, CS8618 — про неинициализированные свойства, CA1822 — про методы, которые можно сделать статическими.
```

::::
