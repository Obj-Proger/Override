---
id: csharp.async.async-await
title: async и await изнутри
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 3
requires: [csharp.async.tasks]
quickCheck: [sync-part, async-void, return-type, completed-await]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-async
type: output
prompt: Что выведет код?
code: |
  Console.Write("1 ");
  var task = Work();
  Console.Write("3 ");
  await task;
  Console.Write("5");

  static async Task Work()
  {
      Console.Write("2 ");
      await Task.Delay(100);
      Console.Write("4 ");
  }
answer: "1 2 3 4 5"
explain: |
  `Work` выполняется синхронно до первого `await` незавершённой задачи и печатает «2». Потом метод возвращает управление, и печатается «3». Через 100 мс `Work` продолжается с «4», и только после этого `await task` пропускает к «5».
variants:
  - code: |
      Console.Write("A ");
      var task = Work();
      Console.Write("C ");
      await task;

      static async Task Work()
      {
          await Task.Delay(100);
          Console.Write("B ");
      }
    answer: "A C B"
    explain: |
      `Work` сразу встречает `await` незавершённой задачи и возвращает управление. Печатается «C», а «B» — только через 100 мс.
```

::::

::::part Что делает await

### Ждать, не стоя на месте

Сравним два способа прочитать файл:

```csharp
string a = File.ReadAllText("big.txt");             // поток ждёт диск
string b = await File.ReadAllTextAsync("big.txt");  // поток свободен, пока диск читает
```

В первом случае поток **заблокирован**: он стоит и ничего не делает, пока диск отдаёт данные. Во втором поток **освобождается**: пока идёт чтение, он может обрабатывать другие запросы или перерисовывать окно. Когда данные готовы, метод **продолжится** — с той же строки.

Аналогия: вы заказали пиццу. Синхронный вариант — стоять у двери час. Асинхронный — заниматься своими делами, а когда курьер позвонит, открыть дверь. Пицца приедет одинаково, но во втором случае вы успели сделать много другого.

### async и await

- **`async`** перед методом разрешает использовать в нём `await`. Само по себе слово `async` **ничего не делает асинхронным** — без `await` внутри метод выполнится полностью синхронно (компилятор предупредит).
- **`await`** перед задачей означает: «если задача ещё не завершилась — выйди из метода и вернись сюда, когда завершится; если уже завершилась — просто возьми результат и иди дальше».

```csharp
async Task<int> CountLinesAsync(string path)
{
    string text = await File.ReadAllTextAsync(path);  // может выйти из метода
    return text.Split('\n').Length;                   // продолжится тут
}
```

Метод объявлен как `Task<int>`, а `return` возвращает просто `int`. Компилятор сам завернёт результат в задачу.

### До первого await метод синхронный

Это важно и часто спрашивают. Асинхронный метод выполняется **в вызывающем потоке**, как обычный, **до первого `await` незавершённой задачи**. Только там он возвращает управление вызывающему (вместе с незавершённой задачей).

```csharp
Task t = LoadAsync();  // "начало" печатается здесь, синхронно
Console.WriteLine("после вызова");
await t;

async Task LoadAsync()
{
    Console.WriteLine("начало");
    await Task.Delay(1000);  // здесь метод возвращает управление
    Console.WriteLine("конец");
}
```

Вывод: «начало», «после вызова», через секунду — «конец».

Следствие: если до первого `await` метод делает долгую синхронную работу, вызывающий поток ждёт. Слово `async` её не ускорит.

### await уже завершённой задачи

Если задача **уже** завершилась (например, результат взят из кэша через `Task.FromResult`), `await` не выходит из метода — сразу берёт результат и идёт дальше. Никакого переключения не происходит.

```quiz
id: sync-part
type: output
prompt: Что выведет код?
code: |
  Console.Write("a ");
  Task t = Run();
  Console.Write("c ");
  await t;
  Console.Write("e");

  static async Task Run()
  {
      Console.Write("b ");
      await Task.Delay(50);
      Console.Write("d ");
  }
answer: "a b c d e"
explain: |
  До первого `await` незавершённой задачи метод работает синхронно: печатает «b» ещё до возврата. Затем управление возвращается, печатается «c», а «d» — через 50 мс, перед «e».
variants:
  - code: |
      Console.Write("a ");
      Task t = Run();
      Console.Write("c ");
      await t;

      static async Task Run()
      {
          Console.Write("b ");
          for (int i = 0; i < 3; i++)
              Console.Write(i + " ");
          await Task.Delay(50);
      }
    answer: "a b 0 1 2 c"
    explain: |
      Весь код до `await Task.Delay` выполняется синхронно в вызывающем потоке, включая цикл. Только потом управление возвращается, и печатается «c».
```

```quiz
id: completed-await
type: output
prompt: Что выведет код?
code: |
  Console.Write("1 ");
  Task t = Run();
  Console.Write("3 ");
  await t;

  static async Task Run()
  {
      await Task.CompletedTask;
      Console.Write("2 ");
  }
answer: "1 2 3"
explain: |
  `Task.CompletedTask` уже завершена, поэтому `await` не выходит из метода: «2» печатается сразу, синхронно. Только потом метод возвращает управление.
```

```quiz
id: async-no-await
type: choice
prompt: "Что будет с методом `async Task<int> Sum(int[] a) { return a.Sum(); }` без единого await?"
options:
  - "Он выполнится синхронно, компилятор выдаст предупреждение"
  - "Он выполнится в отдельном потоке"
  - "Он не скомпилируется"
  - "Он будет выполняться параллельно на всех ядрах"
answer: 0
explain: |
  `async` только разрешает `await` и заворачивает результат в задачу. Без `await` весь код выполняется в вызывающем потоке, а компилятор предупреждает (CS1998).
```

::::

::::part Машина состояний

### Как метод «выходит и возвращается»

Обычный метод не умеет остановиться посередине и продолжить позже: когда он возвращает управление, его локальные переменные исчезают вместе со стеком. Как же `await` возвращается на ту же строку?

Компилятор **переписывает** асинхронный метод. Он превращает его в класс-**машину состояний** (state machine):

1. Локальные переменные метода становятся **полями** этого объекта — так они переживают выход из метода.
2. Код метода режется на куски по каждому `await`.
3. Поле `state` помнит, какой кусок выполнять следующим.
4. Метод `MoveNext()` выполняет текущий кусок.

Упрощённо метод

```csharp
async Task<int> GetAsync()
{
    int a = await LoadAAsync();
    int b = await LoadBAsync();
    return a + b;
}
```

превращается во что-то такое:

```text
state 0: начать LoadAAsync; если не готово — state = 1, подписаться «по готовности вызови MoveNext», выйти
state 1: a = результат; начать LoadBAsync; если не готово — state = 2, подписаться, выйти
state 2: b = результат; завершить задачу значением a + b
```

Когда ожидаемая задача завершается, она вызывает `MoveNext()`, и машина продолжает с нужного состояния. Аналогия: закладка в книге. Вы закрыли книгу (вышли из метода), но закладка (`state`) и записи на полях (поля-переменные) помогают продолжить с того же места.

### Где продолжается метод

После `await` код продолжается **не обязательно в том же потоке**.

- В консольном приложении и в ASP.NET Core продолжение обычно выполняется в **любом свободном потоке пула**.
- В приложениях с окном (WPF, WinForms) продолжение возвращается в **поток интерфейса**: там есть **контекст синхронизации** (`SynchronizationContext`), и `await` его запоминает. Иначе нельзя было бы менять кнопки после `await`.

Отсюда вывод: в бэкенде нельзя рассчитывать, что код до и после `await` идёт в одном потоке. Например, `[ThreadStatic]`-поля и блокировки `lock` через `await` не работают.

### Нельзя lock с await

```csharp
lock (_sync)
{
    await SaveAsync();  // ошибка компиляции
}
```

`lock` привязан к потоку, а после `await` метод может оказаться в другом. Компилятор это запрещает. Для асинхронного кода есть `SemaphoreSlim.WaitAsync` (отдельная тема).

```quiz
id: state-machine
type: choice
prompt: Зачем компилятор превращает async-метод в машину состояний?
options:
  - "Чтобы метод мог выйти на await и потом продолжить с того же места с теми же переменными"
  - "Чтобы метод выполнялся в отдельном потоке"
  - "Чтобы метод работал быстрее синхронного"
  - "Чтобы метод нельзя было вызвать дважды"
answer: 0
explain: |
  Локальные переменные становятся полями объекта, а поле состояния помнит, какой кусок кода выполнять при следующем `MoveNext`. Так метод «возвращается» на строку после `await`.
```

```quiz
id: thread-after-await
type: choice
prompt: В ASP.NET Core код до await выполнялся в потоке пула №5. В каком потоке выполнится код после await?
options:
  - "В любом свободном потоке пула, не обязательно в №5"
  - "Всегда в потоке №5"
  - "В главном потоке приложения"
  - "В новом потоке, созданном специально для этого"
answer: 0
explain: |
  В ASP.NET Core нет контекста синхронизации, поэтому продолжение берёт любой свободный поток пула. Код не должен зависеть от того, в каком потоке он работает.
```

::::

::::part Правила хорошего асинхронного кода

### Что возвращать

Асинхронный метод может возвращать:

- `Task` — если результата нет;
- `Task<T>` — если есть результат;
- `ValueTask` / `ValueTask<T>` — облегчённый вариант для горячего кода (тема middle);
- `void` — **только** для обработчиков событий.

### Почему async void опасен

```csharp
async void SaveAndForget()  // плохо
{
    await SaveAsync();
    throw new Exception("ой");
}
```

У метода `async void` **нет задачи**, поэтому:

1. Его **нельзя дождаться** — вызывающий не знает, когда он закончился.
2. Исключение из него **некому передать**. Оно выбрасывается напрямую в контекст или в пул и обычно **роняет процесс**.
3. Его трудно тестировать.

`async void` оставляют только для обработчиков событий интерфейса (`button.Click += async (s, e) => ...`), потому что их сигнатура задана событием. Внутри такой обработчик оборачивают в `try/catch`.

### Асинхронно до самого верха

Если метод внизу стал асинхронным, всё, что его вызывает, тоже становится асинхронным — до самой точки входа (контроллера, `Main`). Это называют **«async all the way»**. Попытка «остановить» асинхронность через `.Result` или `.Wait()` блокирует поток и может привести к взаимной блокировке (отдельная тема).

```csharp
// плохо
public User GetUser(int id) => _repo.GetUserAsync(id).Result;

// хорошо
public Task<User> GetUserAsync(int id) => _repo.GetUserAsync(id);
```

### Соглашения

- Асинхронный метод называется с суффиксом **`Async`**: `SaveAsync`, `GetUserAsync`.
- Если метод просто передаёт задачу дальше без обработки, можно вернуть её без `async/await` (как `GetUserAsync` выше). Но если есть `try/catch` или `using` — нужен `await`, иначе исключение пролетит мимо `catch`, а `using` закроет ресурс раньше, чем задача закончит.

```quiz
id: async-void
type: choice
prompt: Почему метод async void опасен в обычном коде?
options:
  - "Его нельзя дождаться, а исключение из него обычно роняет процесс"
  - "Он выполняется синхронно"
  - "Он не может содержать await"
  - "Он всегда выполняется в главном потоке"
answer: 0
explain: |
  У `async void` нет задачи: ни ожидания, ни передачи ошибки вызывающему. Исключение выбрасывается в контекст или пул и завершает приложение. Такой метод допустим только как обработчик события.
variants:
  - prompt: Где допустимо писать async void?
    options:
      - "В обработчике события, сигнатуру которого задаёт событие"
      - "В любом методе, который ничего не возвращает"
      - "В методах репозитория"
      - "В юнит-тестах"
    answer: 0
    explain: |
      Только обработчики событий обязаны возвращать `void`. Во всех остальных случаях вместо `async void` пишут `async Task`.
```

```quiz
id: return-type
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  static async int LengthAsync(string path)
  {
      string text = await File.ReadAllTextAsync(path);
      return text.Length;
  }
answer: 1
explain: |
  Асинхронный метод с результатом должен возвращать `Task<int>` (или `ValueTask<int>`), а не `int`. `return text.Length` при этом остаётся как есть: компилятор сам завернёт значение в задачу.
```

```quiz
id: using-without-await
type: output
prompt: Что выведет код?
code: |
  try
  {
      await Wrapper();
  }
  catch (Exception e)
  {
      Console.WriteLine("поймано: " + e.Message);
  }

  static Task Wrapper()
  {
      try
      {
          return Fail();
      }
      catch
      {
          Console.WriteLine("catch в Wrapper");
          return Task.CompletedTask;
      }
  }

  static async Task Fail()
  {
      await Task.Delay(10);
      throw new Exception("ошибка");
  }
answer: "поймано: ошибка"
explain: |
  `Wrapper` возвращает задачу без `await`, поэтому его `try/catch` охватывает только вызов `Fail()`. Ошибка случается позже, внутри задачи, и вылетает уже при `await Wrapper()` снаружи.
```

:::level middle

### Контекст синхронизации и ConfigureAwait

`await` по умолчанию запоминает текущий `SynchronizationContext` и возвращает продолжение в него. В приложениях с окном это нужно, в библиотеке — нет: возврат в чужой контекст лишний и может привести к взаимной блокировке, если кто-то сверху вызвал `.Result`. Поэтому в коде **библиотек** пишут `await task.ConfigureAwait(false)` — «продолжай в любом потоке». В ASP.NET Core контекста нет, и `ConfigureAwait(false)` ничего не меняет.

### ExecutionContext

Помимо контекста синхронизации, `await` переносит **ExecutionContext**: культуру, данные `AsyncLocal<T>`, контекст безопасности. Благодаря этому `AsyncLocal` «видит» одно значение во всём асинхронном потоке вызовов (так работают области логирования и трейсинг).

```quiz
id: configure-await
type: choice
level: middle
prompt: Что означает await task.ConfigureAwait(false)?
options:
  - "Продолжение после await не обязано возвращаться в исходный контекст синхронизации"
  - "Задача выполнится синхронно"
  - "Исключения из задачи будут проигнорированы"
  - "Задача не будет ожидаться"
answer: 0
explain: |
  По умолчанию `await` возвращается в запомненный контекст (например, поток окна). `ConfigureAwait(false)` разрешает продолжить в любом потоке пула — это принято в коде библиотек.
```

:::

::::

::::practice

```quiz
id: retry-task
type: code
lang: csharp
prompt: |
  Допишите метод `RetryAsync`: он вызывает асинхронную операцию `action` и, если она бросила исключение, пробует снова — всего не больше `attempts` попыток. Между попытками ждёт `delay` через `Task.Delay`. Если все попытки неудачны — пробрасывает исключение последней попытки. Возвращает результат первой удачной.
starter: |
  public static class Retry
  {
      public static async Task<T> RetryAsync<T>(Func<Task<T>> action, int attempts, TimeSpan delay)
      {
      }
  }
tests: |
  int calls = 0;
  async Task<string> FailsTwice()
  {
      await Task.Delay(1);
      calls++;
      if (calls < 3) throw new InvalidOperationException("попытка " + calls);
      return "ок";
  }
  Assert.Equal("ок", await Retry.RetryAsync(FailsTwice, 5, TimeSpan.FromMilliseconds(5)));
  Assert.Equal(3, calls);
  calls = 0;
  var e = await Assert.ThrowsAsync<InvalidOperationException>(() => Retry.RetryAsync(FailsTwice, 2, TimeSpan.FromMilliseconds(5)));
  Assert.Equal("попытка 2", e.Message);
  Assert.Equal(2, calls);
solution: |
  public static class Retry
  {
      public static async Task<T> RetryAsync<T>(Func<Task<T>> action, int attempts, TimeSpan delay)
      {
          for (int i = 1; ; i++)
          {
              try
              {
                  return await action();
              }
              catch when (i < attempts)
              {
                  await Task.Delay(delay);
              }
          }
      }
  }
explain: |
  `return await` нужен, чтобы исключение задачи поймалось в этом `try`. Фильтр `when (i < attempts)` ловит ошибку только пока остались попытки — на последней исключение просто летит дальше с исходным стеком. Так в миниатюре работает политика повторов из библиотеки Polly.
variants:
  - prompt: |
      Допишите метод `TimeoutAsync`: он запускает асинхронную операцию `action` и ждёт её не дольше `limit`. Если операция успела — верните её результат. Если нет — бросьте `TimeoutException`. Используйте `Task.WhenAny` и `Task.Delay`.
    starter: |
      public static class Limits
      {
          public static async Task<T> TimeoutAsync<T>(Func<Task<T>> action, TimeSpan limit)
          {
          }
      }
    tests: |
      async Task<int> Fast() { await Task.Delay(5); return 1; }
      async Task<int> Slow() { await Task.Delay(500); return 2; }
      Assert.Equal(1, await Limits.TimeoutAsync(Fast, TimeSpan.FromMilliseconds(200)));
      await Assert.ThrowsAsync<TimeoutException>(() => Limits.TimeoutAsync(Slow, TimeSpan.FromMilliseconds(20)));
    solution: |
      public static class Limits
      {
          public static async Task<T> TimeoutAsync<T>(Func<Task<T>> action, TimeSpan limit)
          {
              Task<T> work = action();
              Task winner = await Task.WhenAny(work, Task.Delay(limit));
              if (winner != work)
                  throw new TimeoutException();
              return await work;
          }
      }
    explain: |
      `WhenAny` возвращает задачу, которая завершилась первой. Если это не работа, значит, первой закончилась задержка. Медленная операция при этом продолжит выполняться — по-настоящему её останавливают через `CancellationToken`. В .NET 6+ есть и готовый `task.WaitAsync(limit)`.
```

::::

::::traps

- **`async` сам ничего не делает асинхронным.** Без `await` метод синхронный.
- **До первого `await` незавершённой задачи метод работает в вызывающем потоке.**
- **После `await` поток может быть другим** (в бэкенде — любой из пула).
- **`async void` — только для обработчиков событий.** Иначе исключение роняет процесс.
- **Не смешивайте `async` и `.Result`/`.Wait()`** — асинхронность до самого верха.
- **Возврат задачи без `await` внутри `try` или `using`** выводит её из-под `catch` и закрывает ресурс раньше времени.
- **`lock` с `await` внутри не компилируется.**

::::

::::summary

```quiz
id: async-await-recall
type: recall
prompt: Как работают async и await, во что их превращает компилятор и какие есть правила?
answer: |
  **await:** если задача не завершена — метод возвращает управление (с незавершённой задачей), поток свободен; когда задача завершится, метод продолжится со следующей строки. Если уже завершена — идёт дальше без переключения. `async` только разрешает `await` и заворачивает `return` в задачу.
  **Синхронная часть:** до первого `await` незавершённой задачи метод выполняется в вызывающем потоке.
  **Машина состояний:** компилятор превращает метод в объект: локальные переменные — поля, поле `state` — где продолжить, `MoveNext()` выполняет следующий кусок; завершение задачи вызывает `MoveNext`.
  **Поток продолжения:** в ASP.NET Core и консоли — любой поток пула; в UI — поток интерфейса через `SynchronizationContext`. `lock` с `await` запрещён.
  **Правила:** возвращать `Task`/`Task<T>`; `async void` только для событий; async до самого верха, без `.Result`; суффикс `Async`; внутри `try`/`using` — `return await`.
  **Middle:** `ConfigureAwait(false)` в библиотеках; `ExecutionContext` и `AsyncLocal<T>` переносятся через `await`.
```

::::

::::test

```quiz
id: test-await-meaning
type: choice
part: "Что делает await"
prompt: Что делает await, если задача ещё не завершена?
options:
  - "Возвращает управление вызывающему, не блокируя поток, и продолжит метод после завершения задачи"
  - "Блокирует поток, пока задача не завершится"
  - "Запускает задачу в новом потоке"
  - "Бросает исключение"
answer: 0
explain: |
  В этом суть `await`: поток не простаивает. Метод продолжится позже, когда задача завершится.
```

```quiz
id: test-sync-start
type: output
part: "Что делает await"
prompt: Что выведет код?
code: |
  var t = Go();
  Console.Write("после ");
  await t;

  static async Task Go()
  {
      Console.Write("до ");
      await Task.Yield();
      Console.Write("потом ");
  }
answer: "до после потом"
explain: |
  «до» печатается синхронно при вызове `Go()`. `Task.Yield()` заставляет метод вернуть управление, поэтому дальше идёт «после», а «потом» — в продолжении.
```

```quiz
id: test-async-keyword
type: choice
part: "Что делает await"
prompt: Что делает само по себе слово async у метода?
options:
  - "Разрешает использовать await и заворачивает результат в задачу"
  - "Запускает метод в отдельном потоке"
  - "Делает метод параллельным"
  - "Отменяет метод через таймаут"
answer: 0
explain: |
  Асинхронность появляется только при `await` незавершённой задачи. `async` — указание компилятору переписать метод.
```

```quiz
id: test-completed
type: output
part: "Что делает await"
prompt: Что выведет код?
code: |
  Console.Write("x ");
  var t = Get();
  Console.Write("z ");
  Console.Write(await t);

  static async Task<string> Get()
  {
      var v = await Task.FromResult("y ");
      Console.Write(v);
      return "w";
  }
answer: "x y z w"
explain: |
  `Task.FromResult` уже завершена: `await` не выходит из метода, и «y» печатается синхронно, до «z». Результат «w» выводится после `await t`.
```

```quiz
id: test-state-machine
type: multi
part: "Машина состояний"
prompt: Что делает компилятор с async-методом?
options:
  - "Превращает локальные переменные в поля объекта"
  - "Добавляет поле состояния, где продолжить"
  - "Создаёт метод MoveNext, выполняющий следующий кусок кода"
  - "Создаёт для метода отдельный поток"
answer: [0, 1, 2]
explain: |
  Асинхронный метод становится машиной состояний: поля вместо локальных переменных, `state` и `MoveNext`. Отдельный поток при этом не создаётся.
```

```quiz
id: test-lock-await
type: find-bug
part: "Машина состояний"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  private readonly object _sync = new();

  public async Task SaveAsync(string data)
  {
      lock (_sync)
      {
          await File.AppendAllTextAsync("log.txt", data);
      }
  }
answer: [5, 7]
explain: |
  `await` внутри `lock` запрещён: блокировка принадлежит потоку, а продолжение после `await` может оказаться в другом потоке. Для асинхронного кода используют `SemaphoreSlim.WaitAsync`.
```

```quiz
id: test-ui-context
type: choice
part: "Машина состояний"
prompt: Почему в приложении с окном после await можно менять элементы интерфейса?
options:
  - "await запоминает контекст синхронизации и возвращает продолжение в поток интерфейса"
  - "Элементы интерфейса можно менять из любого потока"
  - "await всегда продолжает в главном потоке во всех приложениях"
  - "Интерфейс сам ждёт завершения задачи"
answer: 0
explain: |
  В WPF и WinForms есть `SynchronizationContext` потока интерфейса. `await` возвращает продолжение в него. В ASP.NET Core такого контекста нет.
```

```quiz
id: test-async-void
type: choice
part: "Правила хорошего асинхронного кода"
prompt: "Метод `async void Process()` бросает исключение после await. Вызывающий код обернул вызов в try/catch. Что произойдёт?"
options:
  - "catch не поймает исключение: у метода нет задачи, ошибка уйдёт в контекст и обычно уронит процесс"
  - "catch поймает исключение как обычно"
  - "Исключение тихо пропадёт"
  - "Ошибка компиляции"
answer: 0
explain: |
  К моменту исключения вызов уже вернул управление, `try/catch` позади. Без задачи ошибке некуда деться. Поэтому вместо `async void` пишут `async Task`.
```

```quiz
id: test-all-the-way
type: choice
part: "Правила хорошего асинхронного кода"
prompt: Репозиторий стал асинхронным. Сервис, который его вызывает, синхронный. Как правильно?
options:
  - "Сделать сервис и всех, кто его вызывает, асинхронными до точки входа"
  - "Вызывать репозиторий через .Result"
  - "Обернуть вызов в Task.Run(...).Wait()"
  - "Оставить как есть и не ждать задачу"
answer: 0
explain: |
  Асинхронность распространяется вверх по цепочке вызовов. Блокировка через `.Result` или `.Wait()` занимает поток и может вызвать взаимную блокировку.
```

```quiz
id: test-naming
type: choice
part: "Правила хорошего асинхронного кода"
prompt: Как по соглашению назвать асинхронный метод, сохраняющий заказ?
options:
  - "SaveOrderAsync"
  - "AsyncSaveOrder"
  - "SaveOrderTask"
  - "SaveOrder"
answer: 0
explain: |
  Асинхронные методы, возвращающие задачу, называют с суффиксом `Async`, чтобы при вызове не забыть `await`.
```

```quiz
id: test-return-task-using
type: choice
part: "Правила хорошего асинхронного кода"
prompt: "Чем плох метод `Task<string> ReadAsync() { using var r = new StreamReader(path); return r.ReadToEndAsync(); }`?"
options:
  - "using закроет поток при выходе из метода, пока задача чтения ещё не закончилась"
  - "Он не скомпилируется"
  - "Он прочитает файл дважды"
  - "Ничем, это правильный код"
answer: 0
explain: |
  Без `await` метод возвращает задачу сразу, и `using` вызывает `Dispose` до окончания чтения. Нужно `async Task<string>` и `return await r.ReadToEndAsync();`.
```

```quiz
id: test-configureawait
type: choice
part: "Правила хорошего асинхронного кода"
level: middle
prompt: Где принято писать ConfigureAwait(false)?
options:
  - "В коде библиотек, которые не работают с интерфейсом"
  - "В обработчиках кнопок в WPF"
  - "Перед каждым await в коде с интерфейсом"
  - "Нигде, это устаревший метод"
answer: 0
explain: |
  Библиотеке не нужно возвращаться в чужой контекст. В обработчике кнопки после `await` нужен поток интерфейса, там `ConfigureAwait(false)` сломает обновление элементов.
```

```quiz
id: test-asynclocal
type: choice
part: "Правила хорошего асинхронного кода"
level: middle
prompt: Почему значение AsyncLocal<T> видно после await, хотя поток может смениться?
options:
  - "await переносит ExecutionContext, в котором хранятся значения AsyncLocal"
  - "AsyncLocal хранит значение в статическом поле потока"
  - "Поток после await всегда тот же"
  - "AsyncLocal копирует значение во все потоки пула"
answer: 0
explain: |
  `ExecutionContext` путешествует вместе с асинхронным потоком вызовов. Поэтому области логирования и трейсинга работают через `await`.
```

::::
