---
id: csharp.async.tasks
title: Task и Task<T>
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 2
requires: [csharp.async.threads]
quickCheck: [whenall-order, task-run-value, whenall-exception, fromresult]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-task
type: output
prompt: Что выведет код?
code: |
  Task<int> task = Task.Run(() => 6 * 7);
  int result = await task;
  Console.WriteLine(result);
answer: "42"
explain: |
  `Task.Run` запускает лямбду в потоке пула и сразу возвращает задачу. `await` дожидается её и достаёт результат.
variants:
  - code: |
      Task<string> task = Task.Run(() => "при" + "вет");
      Console.WriteLine(await task);
    answer: "привет"
    explain: |
      Задача возвращает строку, `await` достаёт её, когда задача завершится.
```

::::

::::part Задача — обещание результата

### Проблема с потоками

С потоком `Thread` неудобно работать:

- он не умеет **вернуть результат** — приходится писать в общую переменную;
- исключение внутри потока **роняет процесс**, его не передать тому, кто запускал;
- нельзя сказать «когда закончишь, сделай вот это».

Для этого в .NET есть **задачи** — класс `Task` из `System.Threading.Tasks`.

### Что такое Task

**`Task`** — это объект, который описывает **операцию, которая когда-нибудь завершится**. Аналогия: квитанция из химчистки. Вы сдали вещь и получили квитанцию. Вещь ещё не готова, но квитанция у вас уже есть. По ней можно узнать, готово ли, и забрать результат.

- `Task` — операция без результата (как метод `void`);
- `Task<T>` — операция, которая вернёт значение типа `T`.

Важно: **задача — это не поток**. Задача описывает работу и её результат. Где эта работа выполняется — в потоке пула, в сетевой карте, в таймере — задача не говорит. Запрос к базе данных можно ждать как задачу, а потока под него не будет вовсе.

### Task.Run — работа в пуле

`Task.Run` берёт делегат, ставит его в очередь пула потоков и **сразу** возвращает задачу:

```csharp
Task<int> task = Task.Run(() =>
{
    int sum = 0;
    for (int i = 1; i <= 1000; i++)
        sum += i;
    return sum;
});

// здесь можно делать что-то ещё, пока задача считает

int result = await task;  // 500500
```

`Task.Run` нужен для **работы процессора**, которую хочется увести из текущего потока. Для ввода-вывода (база данных, HTTP) у библиотек есть готовые асинхронные методы, которые сами возвращают задачи: `File.ReadAllTextAsync`, `httpClient.GetStringAsync`. Оборачивать их в `Task.Run` не нужно.

### Ожидание: await

Чтобы получить результат задачи, перед ней пишут **`await`**:

```csharp
string text = await File.ReadAllTextAsync("data.txt");
```

`await` означает: «если задача ещё не готова, отпусти текущий поток и вернись сюда, когда она завершится». Поток при этом **не блокируется** — он может заниматься другим. Метод, где есть `await`, помечается словом `async`. Как это устроено, разберём в следующей теме; пока достаточно: `await задача` даёт результат задачи.

### Состояние задачи

У задачи есть свойства:

- `IsCompleted` — завершилась ли (любым способом);
- `IsCompletedSuccessfully` — завершилась успешно;
- `IsFaulted` — завершилась с исключением;
- `IsCanceled` — отменена.

```quiz
id: task-run-value
type: output
prompt: Что выведет код?
code: |
  var task = Task.Run(() =>
  {
      var list = new List<int>();
      for (int i = 1; i <= 4; i++)
          list.Add(i * i);
      return list;
  });
  var squares = await task;
  Console.WriteLine(string.Join(" ", squares));
answer: "1 4 9 16"
explain: |
  Лямбда возвращает список, поэтому `Task.Run` даёт `Task<List<int>>`. `await` возвращает сам список.
```

```quiz
id: task-not-thread
type: choice
prompt: Какое утверждение о Task верно?
options:
  - "Task описывает операцию и её будущий результат; отдельного потока под неё может не быть"
  - "Каждый Task — это новый поток операционной системы"
  - "Task всегда выполняется в главном потоке"
  - "Task нельзя вернуть из метода"
answer: 0
explain: |
  Задача — это «обещание результата». `Task.Run` выполняет работу в пуле, а задача асинхронного чтения файла или запроса в сеть вообще не занимает поток, пока ждёт.
variants:
  - prompt: Зачем нужен Task.Run?
    options:
      - "Чтобы выполнить работу процессора в потоке пула и получить задачу с её результатом"
      - "Чтобы сделать запрос к базе данных асинхронным"
      - "Чтобы создать новый поток операционной системы"
      - "Чтобы выполнить код синхронно в текущем потоке"
    answer: 0
    explain: |
      `Task.Run` ставит делегат в очередь пула. Для ввода-вывода есть готовые `...Async`-методы, их не нужно оборачивать в `Task.Run`.
```

::::

::::part Несколько задач сразу

### Последовательно или вместе

Допустим, нужно получить данные из трёх сервисов, и каждый отвечает за секунду.

```csharp
var user = await GetUserAsync(id);      // 1 секунда
var orders = await GetOrdersAsync(id);  // ещё 1 секунда
var bonus = await GetBonusAsync(id);    // ещё 1 секунда — итого 3
```

Здесь каждый запрос начинается только после окончания предыдущего. Но запросы друг от друга не зависят! Их можно **начать все сразу**, а потом подождать все вместе:

```csharp
Task<User> userTask = GetUserAsync(id);             // запрос ушёл
Task<List<Order>> ordersTask = GetOrdersAsync(id);  // и этот ушёл
Task<int> bonusTask = GetBonusAsync(id);            // и этот

await Task.WhenAll(userTask, ordersTask, bonusTask);  // ждём все: около 1 секунды

var user = userTask.Result;  // задача уже завершена, Result не блокирует
```

Ключевая мысль: **вызов асинхронного метода запускает операцию**. `await` — только ожидание её конца. Если вызвать три метода подряд без `await`, все три операции идут одновременно.

### Task.WhenAll

`Task.WhenAll` возвращает задачу, которая завершится, когда завершатся **все** переданные задачи. Если у задач есть результат, `WhenAll` вернёт массив результатов **в том же порядке, в каком переданы задачи**, — неважно, какая закончила первой.

```csharp
int[] sizes = await Task.WhenAll(
    GetSizeAsync("a.txt"),
    GetSizeAsync("b.txt"),
    GetSizeAsync("c.txt"));
// sizes[0] — размер a.txt, даже если он посчитался последним
```

### Task.WhenAny

`Task.WhenAny` завершается, когда завершится **первая** из задач, и возвращает **эту задачу**. Так делают таймаут «вручную» или берут ответ от самого быстрого источника:

```csharp
Task<string> fast = GetFromMirror1Async();
Task<string> slow = GetFromMirror2Async();

Task<string> first = await Task.WhenAny(fast, slow);
string data = await first;  // результат первой завершившейся
```

Остальные задачи при этом **не отменяются** — они продолжают работать. Для отмены нужен `CancellationToken` (отдельная тема).

### Готовые задачи

Иногда метод должен вернуть задачу, а результат уже известен — например, взят из кэша. Создавать работу ради этого не нужно:

- `Task.CompletedTask` — уже завершённая задача без результата;
- `Task.FromResult(значение)` — уже завершённая задача с результатом.

```csharp
public Task<int> GetCountAsync()
{
    if (_cached is int count)
        return Task.FromResult(count);  // без лишней работы
    return LoadCountAsync();
}
```

```quiz
id: whenall-order
type: output
prompt: Что выведет код?
code: |
  var results = await Task.WhenAll(
      Work("A", 300),
      Work("B", 10),
      Work("C", 100));
  Console.WriteLine(string.Join(" ", results));

  static async Task<string> Work(string name, int ms)
  {
      await Task.Delay(ms);
      return name;
  }
answer: "A B C"
explain: |
  `WhenAll` возвращает результаты в том порядке, в каком переданы задачи, а не в порядке завершения. Первой закончит B, но в массиве она будет второй.
variants:
  - code: |
      var lengths = await Task.WhenAll(
          Len("длинное слово", 200),
          Len("да", 5));
      Console.WriteLine(lengths[0] + lengths[1]);

      static async Task<int> Len(string s, int ms)
      {
          await Task.Delay(ms);
          return s.Length;
      }
    answer: "15"
    explain: |
      `WhenAll` ждёт обе задачи и возвращает массив их результатов: 13 и 2. Сумма — 15.
```

```quiz
id: sequential-vs-whenall
type: choice
prompt: "Три независимых метода `...Async` выполняются по 1 секунде. Код `var a = await A(); var b = await B(); var c = await C();`. Сколько он займёт и как ускорить?"
options:
  - "Около 3 секунд; запустить все три задачи и дождаться через Task.WhenAll — около 1 секунды"
  - "Около 1 секунды: await сам выполняет вызовы параллельно"
  - "Около 3 секунд, и ускорить нельзя"
  - "Около 1 секунды; через WhenAll будет 3"
answer: 0
explain: |
  Каждый `await` ждёт конца операции, и только потом начинается следующая. Если сначала вызвать все три метода, операции пойдут одновременно, а `WhenAll` дождётся их вместе.
```

```quiz
id: fromresult
type: choice
prompt: Метод должен вернуть Task<int>, а значение уже лежит в кэше. Как вернуть его правильно?
options:
  - "`return Task.FromResult(value);`"
  - "`return Task.Run(() => value);`"
  - "`return new Task<int>(() => value);`"
  - "`return value;` в методе без async — так тоже можно"
answer: 0
explain: |
  `Task.FromResult` создаёт уже завершённую задачу без лишней работы. `Task.Run` зря займёт поток пула, `new Task` создаёт незапущенную задачу, которая никогда не завершится, а `int` без `async` нельзя вернуть как `Task<int>`.
```

::::

::::part Ошибки и задачи, которые никто не ждёт

### Исключение живёт в задаче

Если код задачи бросает исключение, оно **не роняет процесс**. Задача переходит в состояние `Faulted` и хранит исключение внутри. Оно «вылетит», когда кто-то задачу **дождётся**:

```csharp
Task task = Task.Run(() => throw new InvalidOperationException("сломалось"));

try
{
    await task;                    // исключение вылетает здесь
}
catch (InvalidOperationException e)
{
    Console.WriteLine(e.Message);  // сломалось
}
```

Это главное отличие от `Thread`: ошибку можно поймать там, где ждут результат.

### await, Wait и Result

Дождаться задачи можно по-разному:

- `await task` — без блокировки потока. Бросает **само исключение** (`InvalidOperationException`).
- `task.Wait()` и `task.Result` — **блокируют** текущий поток до конца задачи. Бросают **обёртку** `AggregateException`, внутри которой — настоящее исключение (`InnerException`).

```csharp
try
{
    int x = Task.Run(() => int.Parse("abc")).Result;      // Parse бросит FormatException
}
catch (AggregateException e)
{
    Console.WriteLine(e.InnerException!.GetType().Name);  // FormatException
}
```

`Wait` и `Result` на незавершённой задаче — источник проблем: блокировка потока пула и даже взаимные блокировки (отдельная тема). В асинхронном коде используют `await`. `Result` безопасен только у задачи, которая **уже** завершилась — например, после `await Task.WhenAll(...)`.

### Исключения в WhenAll

Если несколько задач в `WhenAll` упали, `await` бросит **первое** исключение. Остальные не потеряны: они лежат в `whenAllTask.Exception.InnerExceptions`.

```csharp
var all = Task.WhenAll(task1, task2);
try
{
    await all;
}
catch
{
    foreach (var e in all.Exception!.InnerExceptions)
        Console.WriteLine(e.Message);  // все ошибки
}
```

### Задача, которую никто не ждёт

Частая ошибка — запустить задачу и забыть о ней («fire and forget»):

```csharp
SendEmailAsync(user);  // без await
return Ok();
```

Проблемы:

1. Если отправка упадёт, исключение **никто не увидит**: оно останется в задаче, которую никто не ждёт.
2. Вызывающий код думает, что письмо отправлено, а оно ещё в процессе.
3. В веб-приложении объекты запроса (например, подключение к базе) могут быть уже уничтожены, пока задача работает.

Если задачу действительно нужно выполнить в фоне, её передают специальному фоновому сервису с обработкой ошибок, а не бросают.

```quiz
id: whenall-exception
type: output
prompt: Что выведет код?
code: |
  try
  {
      await Task.WhenAll(Ok(), Fail("первая"));
      Console.WriteLine("всё хорошо");
  }
  catch (InvalidOperationException e)
  {
      Console.WriteLine("ошибка: " + e.Message);
  }

  static async Task Ok() => await Task.Delay(10);

  static async Task Fail(string text)
  {
      await Task.Delay(10);
      throw new InvalidOperationException(text);
  }
answer: "ошибка: первая"
explain: |
  Одна из задач упала, поэтому `WhenAll` тоже завершилась с ошибкой. `await` бросает само исключение, а не обёртку, и его ловит `catch`.
variants:
  - code: |
      var all = Task.WhenAll(Fail("A"), Fail("B"));
      try
      {
          await all;
      }
      catch
      {
          Console.WriteLine(all.Exception!.InnerExceptions.Count);
      }

      static async Task Fail(string text)
      {
          await Task.Delay(10);
          throw new InvalidOperationException(text);
      }
    answer: "2"
    explain: |
      `await` бросает только первое исключение, но задача `WhenAll` хранит все. В `InnerExceptions` их два.
```

```quiz
id: result-aggregate
type: output
prompt: Что выведет код?
code: |
  var task = Task.Run(() => Fail());
  try
  {
      Console.WriteLine(task.Result);
  }
  catch (ArgumentException)
  {
      Console.WriteLine("ArgumentException");
  }
  catch (AggregateException e)
  {
      Console.WriteLine("Aggregate: " + e.InnerException!.Message);
  }

  static int Fail() => throw new ArgumentException("плохо");
answer: "Aggregate: плохо"
explain: |
  `Result` бросает не само исключение, а обёртку `AggregateException`. Настоящая ошибка лежит в `InnerException`. С `await` поймался бы `ArgumentException`.
```

```quiz
id: fire-forget
type: multi
prompt: Чем опасен вызов асинхронного метода без await и без сохранения задачи?
options:
  - "Ошибку внутри никто не увидит"
  - "Вызывающий код продолжит работу, не дождавшись завершения"
  - "Объекты, нужные задаче, могут быть уничтожены раньше, чем она закончит"
  - "Код не скомпилируется"
answer: [0, 1, 2]
explain: |
  Задача работает сама по себе: исключение остаётся в ней, вызывающий код уже идёт дальше, а ресурсы запроса могут быть закрыты. Компилятор лишь предупредит (CS4014), сборка пройдёт.
```

:::level middle

### Продолжения и TaskCompletionSource

До `async/await` задачи соединяли методом `ContinueWith`: «когда задача завершится, выполни это». Сейчас его почти не пишут: `await` делает то же проще и правильно обрабатывает исключения и контекст.

**`TaskCompletionSource<T>`** создаёт задачу, которую **вы сами** завершаете: `SetResult`, `SetException`, `SetCanceled`. Так превращают в задачи старые API на событиях и колбэках:

```csharp
Task<string> WaitForMessage(Connection c)
{
    var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    c.MessageReceived += m => tcs.TrySetResult(m);
    return tcs.Task;
}
```

Флаг `RunContinuationsAsynchronously` не даёт коду после `await` выполниться прямо внутри `SetResult` — иначе тот, кто вызвал `SetResult`, мог бы неожиданно надолго застрять.

```quiz
id: tcs-what
type: choice
level: middle
prompt: Для чего нужен TaskCompletionSource?
options:
  - "Создать задачу, которую код завершает сам — например, по событию"
  - "Запустить код в потоке пула"
  - "Отменить уже запущенную задачу"
  - "Дождаться нескольких задач сразу"
answer: 0
explain: |
  `TaskCompletionSource` даёт задачу без работы внутри. Она завершается, когда вызовут `SetResult` или `SetException`. Это мост между событиями и `await`.
```

:::

::::

::::practice

```quiz
id: total-task
type: code
lang: csharp
prompt: |
  Допишите метод `TotalAsync`: он получает список адресов и функцию `load`, которая асинхронно возвращает размер страницы по адресу. Запустите все загрузки **одновременно** и верните сумму размеров. Тест проверяет, что все загрузки начались до того, как закончилась первая.
starter: |
  public static class Pages
  {
      public static async Task<int> TotalAsync(List<string> urls, Func<string, Task<int>> load)
      {
      }
  }
tests: |
  int running = 0, maxRunning = 0;
  async Task<int> Fake(string url)
  {
      running++;
      maxRunning = Math.Max(maxRunning, running);
      await Task.Delay(20);
      running--;
      return url.Length;
  }
  Assert.Equal(9, await Pages.TotalAsync(new List<string> { "a", "bb", "cccccc" }, Fake));
  Assert.Equal(3, maxRunning);
  Assert.Equal(0, await Pages.TotalAsync(new List<string>(), Fake));
solution: |
  public static class Pages
  {
      public static async Task<int> TotalAsync(List<string> urls, Func<string, Task<int>> load)
      {
          var tasks = urls.Select(load).ToList();
          int[] sizes = await Task.WhenAll(tasks);
          return sizes.Sum();
      }
  }
explain: |
  `Select(load)` вызывает `load` для каждого адреса — каждая загрузка начинается сразу. `ToList()` заставляет это случиться немедленно. `WhenAll` ждёт все и возвращает массив размеров. Если писать `await load(url)` в цикле, загрузки пойдут по одной, и `maxRunning` будет 1.
variants:
  - prompt: |
      Допишите метод `FirstAsync`: он получает список зеркал и функцию `fetch`, которая асинхронно скачивает данные с зеркала. Запустите все скачивания одновременно и верните результат того, которое завершится **первым**.
    starter: |
      public static class Mirrors
      {
          public static async Task<string> FirstAsync(List<string> mirrors, Func<string, Task<string>> fetch)
          {
          }
      }
    tests: |
      async Task<string> Fake(string m)
      {
          await Task.Delay(m == "fast" ? 10 : 200);
          return "данные с " + m;
      }
      Assert.Equal("данные с fast", await Mirrors.FirstAsync(new List<string> { "slow", "fast", "slow2" }, Fake));
      Assert.Equal("данные с slow", await Mirrors.FirstAsync(new List<string> { "slow" }, Fake));
    solution: |
      public static class Mirrors
      {
          public static async Task<string> FirstAsync(List<string> mirrors, Func<string, Task<string>> fetch)
          {
              var tasks = mirrors.Select(fetch).ToList();
              Task<string> first = await Task.WhenAny(tasks);
              return await first;
          }
      }
    explain: |
      `WhenAny` возвращает саму задачу, которая завершилась первой, а не её результат. Второй `await` достаёт результат (или бросает исключение, если эта задача упала). Остальные скачивания продолжают работать — для их остановки нужна отмена.
```

```quiz
id: safe-all-task
type: code
lang: csharp
prompt: |
  Допишите метод `TryAllAsync`: он запускает все задачи из списка функций одновременно и ждёт их. Верните список результатов в исходном порядке, где для упавших задач вместо результата стоит `-1`. Сам метод исключений не бросает.
starter: |
  public static class Safe
  {
      public static async Task<List<int>> TryAllAsync(List<Func<Task<int>>> jobs)
      {
      }
  }
tests: |
  async Task<int> Ok(int v) { await Task.Delay(10); return v; }
  async Task<int> Bad() { await Task.Delay(5); throw new InvalidOperationException(); }
  var r = await Safe.TryAllAsync(new List<Func<Task<int>>> { () => Ok(1), Bad, () => Ok(3) });
  Assert.Equal(new List<int> { 1, -1, 3 }, r);
  Assert.Equal(new List<int>(), await Safe.TryAllAsync(new List<Func<Task<int>>>()));
solution: |
  public static class Safe
  {
      public static async Task<List<int>> TryAllAsync(List<Func<Task<int>>> jobs)
      {
          var tasks = jobs.Select(job => job()).ToList();
          try
          {
              await Task.WhenAll(tasks);
          }
          catch
          {
              // ошибки разберём по каждой задаче ниже
          }
          return tasks.Select(t => t.IsCompletedSuccessfully ? t.Result : -1).ToList();
      }
  }
explain: |
  После `await Task.WhenAll` все задачи завершены — успешно или с ошибкой. Поэтому `Result` у успешных уже не блокирует. `IsCompletedSuccessfully` отличает удачные задачи от упавших.
```

::::

::::traps

- **Задача — не поток.** Асинхронное ожидание сети или диска не занимает поток.
- **Последовательные `await` выполняют операции по очереди.** Независимые — запускайте сразу и ждите через `WhenAll`.
- **`WhenAll` возвращает результаты в порядке задач**, а не завершения.
- **`WhenAny` не отменяет остальные задачи** и возвращает задачу, а не результат.
- **`Result` и `Wait()` блокируют поток** и бросают `AggregateException`. В асинхронном коде — `await`.
- **Не бросайте задачи без `await`:** ошибка пропадёт незамеченной.
- **Не оборачивайте ввод-вывод в `Task.Run`** — есть готовые `...Async`-методы.

::::

::::summary

```quiz
id: tasks-recall
type: recall
prompt: Что такое Task, как ждать несколько задач и как в задачах обрабатываются исключения?
answer: |
  **Task / Task<T>** — объект «операция, которая завершится» (с результатом или без). Это не поток: ожидание ввода-вывода поток не занимает. Состояния: `IsCompleted`, `IsCompletedSuccessfully`, `IsFaulted`, `IsCanceled`.
  **Task.Run** — работа процессора в потоке пула. Для ввода-вывода — готовые `...Async`-методы. `Task.FromResult`, `Task.CompletedTask` — готовые задачи без работы.
  **Несколько задач:** вызов метода запускает операцию, `await` только ждёт. Независимые запускать сразу и ждать `Task.WhenAll` (результаты в порядке задач). `Task.WhenAny` — первая завершившаяся задача; остальные продолжают работать.
  **Исключения:** хранятся в задаче и вылетают при ожидании. `await` бросает само исключение, `Wait()`/`Result` — `AggregateException` и блокируют поток. При нескольких ошибках в `WhenAll` `await` бросает первую, все — в `Exception.InnerExceptions`. Задачи без `await` теряют ошибки.
  **Middle:** `ContinueWith` устарел в пользу `await`; `TaskCompletionSource` — задача, которую завершают вручную, с `RunContinuationsAsynchronously`.
```

::::

::::test

```quiz
id: test-task-vs-thread
type: choice
part: "Задача — обещание результата"
prompt: Что даёт Task по сравнению с Thread?
options:
  - "Результат, передачу исключения ожидающему коду и удобное ожидание через await"
  - "Task всегда работает быстрее Thread"
  - "Task выполняется сразу на всех ядрах"
  - "Task не использует пул потоков"
answer: 0
explain: |
  Задача хранит результат и исключение и позволяет дождаться завершения без блокировки. С потоком всё это приходится делать вручную.
```

```quiz
id: test-task-run-io
type: choice
part: "Задача — обещание результата"
prompt: "Нужно ли писать `await Task.Run(() => httpClient.GetStringAsync(url))`?"
options:
  - "Нет: GetStringAsync уже возвращает задачу, Task.Run только зря займёт поток пула"
  - "Да, иначе запрос будет синхронным"
  - "Да, иначе исключение уронит процесс"
  - "Нет, потому что HTTP нельзя использовать с Task"
answer: 0
explain: |
  Асинхронный метод ввода-вывода сам возвращает задачу и не держит поток во время ожидания. `Task.Run` нужен для работы процессора.
```

```quiz
id: test-states
type: output
part: "Задача — обещание результата"
prompt: Что выведет код?
code: |
  var ok = Task.FromResult(1);
  var bad = Task.FromException(new Exception());
  Console.WriteLine($"{ok.IsCompletedSuccessfully} {bad.IsFaulted} {bad.IsCompleted}");
answer: "True True True"
explain: |
  Обе задачи уже завершены. Первая — успешно, вторая — с ошибкой. `IsCompleted` верно для любого завершения, в том числе неудачного.
```

```quiz
id: test-await-value
type: output
part: "Задача — обещание результата"
prompt: Что выведет код?
code: |
  Task<int> a = Task.Run(() => 10);
  Task<int> b = Task.Run(() => 20);
  Console.WriteLine(await a + await b);
answer: "30"
explain: |
  Обе задачи запущены сразу. `await` достаёт из них результаты 10 и 20.
```

```quiz
id: test-sequential
type: choice
part: "Несколько задач сразу"
prompt: "Чем отличаются `await A(); await B();` и `var a = A(); var b = B(); await Task.WhenAll(a, b);`?"
options:
  - "В первом случае B начинается после завершения A, во втором обе операции идут одновременно"
  - "Ничем, await всегда выполняет вызовы одновременно"
  - "Второй вариант выполнит A и B в одном потоке по очереди"
  - "Первый вариант быстрее"
answer: 0
explain: |
  Вызов асинхронного метода запускает операцию. В первом варианте `B()` вызывается только после того, как дождались `A()`.
```

```quiz
id: test-whenall-order
type: output
part: "Несколько задач сразу"
prompt: Что выведет код?
code: |
  var r = await Task.WhenAll(After(50, 1), After(1, 2), After(20, 3));
  Console.WriteLine(r[0] * 100 + r[1] * 10 + r[2]);

  static async Task<int> After(int ms, int value)
  {
      await Task.Delay(ms);
      return value;
  }
answer: "123"
explain: |
  Порядок результатов совпадает с порядком задач: 1, 2, 3. Время завершения не важно.
```

```quiz
id: test-whenany
type: choice
part: "Несколько задач сразу"
prompt: "Что возвращает `await Task.WhenAny(t1, t2)`?"
options:
  - "Задачу, которая завершилась первой"
  - "Результат первой завершившейся задачи"
  - "Массив результатов обеих задач"
  - "Ничего, это просто ожидание"
answer: 0
explain: |
  `WhenAny` возвращает `Task<Task<T>>`: после `await` получается сама первая задача. Её результат достают вторым `await`.
```

```quiz
id: test-whenany-rest
type: choice
part: "Несколько задач сразу"
prompt: Что происходит с остальными задачами после того, как Task.WhenAny вернула первую?
options:
  - "Они продолжают работать"
  - "Они автоматически отменяются"
  - "Они бросают исключение"
  - "Они приостанавливаются"
answer: 0
explain: |
  `WhenAny` только ждёт, она не управляет задачами. Чтобы остановить лишние, им заранее передают токен отмены.
```

```quiz
id: test-completed
type: find-bug
part: "Несколько задач сразу"
prompt: Метод возвращает задачу, которая никогда не завершается. В какой строке ошибка?
code: |
  public Task<int> GetLimitAsync()
  {
      if (_limit > 0)
          return new Task<int>(() => _limit);
      return LoadLimitAsync();
  }
answer: 4
explain: |
  `new Task<int>(...)` создаёт незапущенную задачу: её никто не запустит, и `await` будет ждать вечно. Для готового значения нужен `Task.FromResult(_limit)`.
```

```quiz
id: test-await-exception
type: output
part: "Ошибки и задачи, которые никто не ждёт"
prompt: Что выведет код?
code: |
  try
  {
      await Task.Run(() => throw new TimeoutException("долго"));
  }
  catch (AggregateException)
  {
      Console.WriteLine("Aggregate");
  }
  catch (TimeoutException e)
  {
      Console.WriteLine(e.Message);
  }
answer: "долго"
explain: |
  `await` бросает само исключение из задачи, а не обёртку. Поэтому срабатывает второй `catch`.
variants:
  - code: |
      try
      {
          Task.Run(() => throw new TimeoutException("долго")).Wait();
      }
      catch (AggregateException e)
      {
          Console.WriteLine("Aggregate " + e.InnerException!.Message);
      }
      catch (TimeoutException e)
      {
          Console.WriteLine(e.Message);
      }
    answer: "Aggregate долго"
    explain: |
      `Wait()` оборачивает исключение задачи в `AggregateException`. Настоящая ошибка — в `InnerException`.
```

```quiz
id: test-faulted-silent
type: output
part: "Ошибки и задачи, которые никто не ждёт"
prompt: Что выведет код?
code: |
  var t = Task.Run(() => throw new Exception("ой"));
  await Task.Delay(100);
  Console.WriteLine(t.IsFaulted ? "задача упала тихо" : "задача работает");
answer: "задача упала тихо"
explain: |
  Исключение в задаче не роняет процесс: задача переходит в состояние `Faulted`. Если её не ждать, об ошибке никто не узнает.
```

```quiz
id: test-forget
type: choice
part: "Ошибки и задачи, которые никто не ждёт"
prompt: "Обработчик запроса вызывает `SaveLogAsync()` без await и сразу возвращает ответ. Иногда логи пропадают без ошибок. Почему?"
options:
  - "Задача работает после ответа; её исключения никто не видит, а ресурсы запроса уже могут быть закрыты"
  - "Без await метод вообще не вызывается"
  - "Асинхронные методы нельзя вызывать из обработчика"
  - "Логи пропадают из-за сборщика мусора, к задачам это не относится"
answer: 0
explain: |
  Вызов без `await` запускает операцию, но никто не ждёт её конца и не смотрит на ошибки. Нужен `await` или надёжная фоновая очередь.
```

```quiz
id: test-tcs
type: choice
part: "Ошибки и задачи, которые никто не ждёт"
level: middle
prompt: Как сделать задачу, которая завершится, когда сработает событие объекта?
options:
  - "Создать TaskCompletionSource и вызвать SetResult в обработчике события"
  - "Вызвать Task.Run и ждать событие в цикле"
  - "Вызвать Task.FromResult в обработчике"
  - "Использовать Task.WhenAny с событием"
answer: 0
explain: |
  `TaskCompletionSource` даёт задачу, завершение которой вы контролируете. Обработчик события вызывает `SetResult`, и ожидающий `await` продолжается.
```

```quiz
id: test-continuewith
type: choice
part: "Ошибки и задачи, которые никто не ждёт"
level: middle
prompt: Почему в современном коде вместо ContinueWith пишут await?
options:
  - "await проще читается и правильно передаёт исключения и контекст"
  - "ContinueWith удалён из .NET"
  - "ContinueWith работает только с Thread"
  - "await выполняется синхронно, а ContinueWith — нет"
answer: 0
explain: |
  С `ContinueWith` нужно вручную проверять состояние задачи, разворачивать `AggregateException` и выбирать планировщик. `await` делает это сам, а код выглядит как обычный последовательный.
```

::::
