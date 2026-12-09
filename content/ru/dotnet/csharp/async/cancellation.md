---
id: csharp.async.cancellation
title: Отмена и таймауты
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 4
requires: [csharp.async.async-await, csharp.exceptions.disposable]
quickCheck: [cooperative, cancel-after, pass-token, oce-catch]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-cancel
type: output
prompt: Что выведет код?
code: |
  using var cts = new CancellationTokenSource();
  cts.Cancel();
  try
  {
      await Task.Delay(1000, cts.Token);
      Console.WriteLine("дождались");
  }
  catch (OperationCanceledException)
  {
      Console.WriteLine("отменено");
  }
answer: "отменено"
explain: |
  Токен уже отменён, поэтому `Task.Delay` сразу завершается отменой и бросает `OperationCanceledException` (точнее, его наследника `TaskCanceledException`).
variants:
  - code: |
      using var cts = new CancellationTokenSource();
      try
      {
          await Task.Delay(10, cts.Token);
          Console.WriteLine("дождались");
      }
      catch (OperationCanceledException)
      {
          Console.WriteLine("отменено");
      }
    answer: "дождались"
    explain: |
      Токен никто не отменял, поэтому задержка проходит до конца.
```

::::

::::part Токен отмены

### Зачем отменять

Пользователь открыл страницу с отчётом, который строится 30 секунд, и через 2 секунды закрыл вкладку. Если сервер продолжит строить отчёт, он потратит процессор, память и соединение с базой впустую. Тысяча таких пользователей — и сервер занят работой, результат которой никто не увидит.

Ещё пример: внешний сервис «завис» и не отвечает. Без ограничения по времени запрос к нему может висеть минутами, держа ресурсы.

Поэтому долгие операции в .NET умеют **отменяться**.

### Два объекта: источник и токен

Отмена устроена на двух объектах:

- **`CancellationTokenSource`** (источник) — у того, кто **решает** отменить. У него есть метод `Cancel()`.
- **`CancellationToken`** (токен) — у того, кто **выполняет** работу. Токен умеет только сообщать, отменили ли операцию.

```csharp
using var cts = new CancellationTokenSource();  // источник
CancellationToken token = cts.Token;            // токен — отдаём работе

Task work = BuildReportAsync(token);
// ... пользователь нажал «Отмена»
cts.Cancel();
```

Аналогия: пульт и лампочка. Пульт (источник) у вас в руках. Лампочка (токен) висит на рабочем месте и загорается, когда нажали кнопку. Работник видит лампочку, но выключить её сам не может.

Зачем разделять? Чтобы код, получивший токен, **не мог отменить** операцию за других. Отменять — право только того, кто создал источник.

`CancellationTokenSource` реализует `IDisposable`, поэтому его создают с `using`.

### Отмена — это просьба

Главное: отмена **кооперативная**. `Cancel()` никого насильно не останавливает. Он только «зажигает лампочку». Работа должна сама проверять токен и сама завершаться.

Принудительно остановить чужой код посередине нельзя: он мог держать блокировку, недописать файл, оставить данные в странном состоянии. Поэтому .NET даёт работе возможность завершиться в удобной точке.

```quiz
id: cooperative
type: choice
prompt: Что происходит при вызове cts.Cancel(), если работа никогда не проверяет токен?
options:
  - "Ничего: работа продолжается до конца, отмена — только просьба"
  - "Поток, выполняющий работу, принудительно останавливается"
  - "Работа мгновенно бросает исключение в любом месте"
  - "Процесс завершается"
answer: 0
explain: |
  Отмена в .NET кооперативная: `Cancel` только помечает токен. Код должен сам проверять его или передавать методам, которые умеют отменяться.
variants:
  - prompt: Зачем отмену разделили на CancellationTokenSource и CancellationToken?
    options:
      - "Чтобы работа могла узнать об отмене, но не могла сама отменить операцию за других"
      - "Чтобы токен можно было передать только в один метод"
      - "Потому что токен хранится в стеке, а источник — в куче"
      - "Чтобы отмена работала быстрее"
    answer: 0
    explain: |
      Источник — право отменять, токен — право узнать об отмене. Код, которому передали токен, не может отменить операцию сам.
```

```quiz
id: source-dispose
type: find-bug
prompt: В коде утечка ресурса. В какой строке нужно исправить?
code: |
  static async Task<string> LoadAsync(HttpClient client, string url)
  {
      var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
      return await client.GetStringAsync(url, cts.Token);
  }
answer: 3
explain: |
  `CancellationTokenSource` с таймаутом держит таймер и реализует `IDisposable`. Нужно `using var cts = ...`, чтобы таймер освободился после запроса.
```

::::

::::part Как работа узнаёт об отмене

### Передавайте токен дальше

Самый простой и самый частый способ: **передать токен** в асинхронные методы, которые его принимают. Почти все методы ввода-вывода в .NET имеют параметр `CancellationToken`:

```csharp
async Task<Report> BuildReportAsync(CancellationToken token)
{
    var orders = await _db.Orders.ToListAsync(token);         // запрос к базе отменится
    var rates = await _http.GetStringAsync(ratesUrl, token);  // HTTP-запрос отменится
    await Task.Delay(100, token);                             // задержка тоже
    return Combine(orders, rates);
}
```

По соглашению токен — **последний параметр** метода, а в публичных методах ему дают значение по умолчанию: `CancellationToken cancellationToken = default`. `default` — токен, который никогда не отменяется.

Если метод принимает токен, но не передаёт его дальше, отмена «застрянет» на нём. Это частая ошибка на код-ревью.

### Проверка в своём цикле

Если работа — свой долгий цикл без вызовов асинхронных методов, проверяйте токен сами:

```csharp
long CountPrimes(int max, CancellationToken token)
{
    long count = 0;
    for (int i = 2; i < max; i++)
    {
        token.ThrowIfCancellationRequested();  // бросит OperationCanceledException
        if (IsPrime(i))
            count++;
    }
    return count;
}
```

- `token.IsCancellationRequested` — просто `bool`, «отменили ли».
- `token.ThrowIfCancellationRequested()` — бросает `OperationCanceledException`, если отменили.

Обычно используют `ThrowIfCancellationRequested`: так вызывающий код точно узнает, что операция **не завершилась**, а была отменена. Если просто выйти из цикла через `IsCancellationRequested`, вызывающий получит неполный результат и может принять его за настоящий.

### OperationCanceledException

Отменённая операция сообщает об этом исключением **`OperationCanceledException`**. У него есть наследник `TaskCanceledException` — его бросают некоторые методы, например `Task.Delay`. Ловите базовый `OperationCanceledException`, тогда поймаете оба.

Отмена — не ошибка. Её не логируют как сбой и не показывают пользователю как «что-то сломалось». Обычно её ловят на самом верху (или фреймворк делает это сам) и просто прекращают работу.

```csharp
try
{
    await BuildReportAsync(token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Отчёт отменён");  // не ошибка
}
```

Задача, завершённая отменой, имеет состояние `IsCanceled`, а не `IsFaulted`.

```quiz
id: pass-token
type: find-bug
prompt: Метод принимает токен, но отмена не прерывает запрос к сервису. В какой строке ошибка?
code: |
  public async Task<int> CountAsync(string url, CancellationToken token)
  {
      token.ThrowIfCancellationRequested();
      string json = await _http.GetStringAsync(url);
      return json.Length;
  }
answer: 4
explain: |
  Токен проверяется один раз в начале, но в сам запрос не передаётся. Если отмена придёт во время запроса, он продолжится. Нужно `GetStringAsync(url, token)`.
```

```quiz
id: oce-catch
type: output
prompt: Что выведет код?
code: |
  using var cts = new CancellationTokenSource();
  var task = Count(cts.Token);
  cts.Cancel();
  try
  {
      await task;
  }
  catch (OperationCanceledException)
  {
      Console.WriteLine($"отменено, задача: {task.Status}");
  }

  static async Task Count(CancellationToken token)
  {
      for (int i = 0; i < 100; i++)
      {
          await Task.Delay(10);
          token.ThrowIfCancellationRequested();
      }
  }
answer: "отменено, задача: Canceled"
explain: |
  Работа проверяет токен после каждой задержки и бросает `OperationCanceledException`. Задача, завершённая таким исключением, получает состояние `Canceled`, а не `Faulted`.
variants:
  - code: |
      using var cts = new CancellationTokenSource();
      var task = Count(cts.Token);
      cts.Cancel();
      int done = await task;
      Console.WriteLine(done < 100 ? "вышли раньше" : "досчитали");

      static async Task<int> Count(CancellationToken token)
      {
          int i = 0;
          for (; i < 100; i++)
          {
              if (token.IsCancellationRequested)
                  break;
              await Task.Delay(10);
          }
          return i;
      }
    answer: "вышли раньше"
    explain: |
      Здесь работа проверяет `IsCancellationRequested` и просто выходит из цикла. Исключения нет, задача завершается успешно, но с неполным результатом — вызывающему нужно это учитывать.
```

```quiz
id: tce-base
type: choice
prompt: "Какой catch поймает и OperationCanceledException, и TaskCanceledException?"
options:
  - "`catch (OperationCanceledException)`"
  - "`catch (TaskCanceledException)`"
  - "`catch (AggregateException)`"
  - "Нужно два отдельных catch"
answer: 0
explain: |
  `TaskCanceledException` — наследник `OperationCanceledException`, поэтому `catch` базового типа ловит оба.
```

::::

::::part Таймауты и связанные токены

### Отмена по времени

Таймаут — это отмена, которую «нажимает» таймер. Источник умеет это сам:

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));  // отменится через 5 с
// или: cts.CancelAfter(TimeSpan.FromSeconds(5));

string data = await _http.GetStringAsync(url, cts.Token);
```

Если запрос не успеет за 5 секунд, токен отменится, и запрос завершится `OperationCanceledException`.

### Связанные токены

Часто есть **две причины** отменить: пользователь ушёл (токен приходит снаружи) **или** вышел таймаут. Объединить их помогает связанный источник:

```csharp
public async Task<string> LoadAsync(string url, CancellationToken cancellationToken)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

    return await _http.GetStringAsync(url, linked.Token);  // отменится по любой из причин
}
```

`linked.Token` отменяется, как только отменён **любой** из исходных токенов. Короче — `CreateLinkedTokenSource(token)` и потом `linked.CancelAfter(...)`.

### Токен в ASP.NET Core

В веб-приложении токен даёт сам фреймворк. Если в параметрах действия контроллера или minimal API есть `CancellationToken`, он **отменится, когда клиент оборвёт соединение**:

```csharp
app.MapGet("/report", async (ReportService service, CancellationToken token) =>
    await service.BuildAsync(token));
```

Остаётся передать его во все вызовы базы и сервисов.

### Когда не отменять

Не всякую операцию стоит прерывать на полпути. Если вы уже списали деньги и записываете это в базу, отмена между двумя шагами оставит данные несогласованными. Такие участки либо выполняют без токена (`CancellationToken.None`), либо оборачивают в транзакцию, которая откатится целиком.

```quiz
id: cancel-after
type: output
prompt: Что выведет код?
code: |
  using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
  try
  {
      await Task.Delay(2000, cts.Token);
      Console.WriteLine("успели");
  }
  catch (OperationCanceledException)
  {
      Console.WriteLine("таймаут");
  }
answer: "таймаут"
explain: |
  Источник сам отменит токен через 50 мс, а задержка рассчитана на 2 секунды. `Task.Delay` прервётся отменой.
variants:
  - code: |
      using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
      try
      {
          await Task.Delay(20, cts.Token);
          Console.WriteLine("успели");
      }
      catch (OperationCanceledException)
      {
          Console.WriteLine("таймаут");
      }
    answer: "успели"
    explain: |
      Задержка 20 мс закончится задолго до таймаута в 2 секунды.
```

```quiz
id: linked
type: output
prompt: Что выведет код?
code: |
  using var user = new CancellationTokenSource();
  using var timeout = new CancellationTokenSource();
  using var linked = CancellationTokenSource.CreateLinkedTokenSource(user.Token, timeout.Token);
  timeout.Cancel();
  Console.WriteLine($"{linked.Token.IsCancellationRequested} {user.Token.IsCancellationRequested}");
answer: "True False"
explain: |
  Связанный токен отменяется, если отменён любой из исходных. При этом исходный токен пользователя не меняется: связь работает только в одну сторону.
```

:::level middle

### Регистрация обработчиков

Некоторые старые API отменять через токен не умеют, но умеют «закрыться». Тогда регистрируют действие на отмену:

```csharp
using var reg = token.Register(() => socket.Close());  // при отмене закроем сокет
```

`Register` возвращает объект, который нужно освободить, — иначе обработчик останется висеть на долгоживущем токене.

### Отмена и WhenAny

С `Task.WhenAny` удобно брать первый ответ, а остальные запросы отменять общим токеном:

```csharp
using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);
var tasks = mirrors.Select(m => FetchAsync(m, cts.Token)).ToList();
var first = await Task.WhenAny(tasks);
cts.Cancel();  // остальные больше не нужны
return await first;
```

### WaitAsync

С .NET 6 у задачи есть `WaitAsync(TimeSpan)` и `WaitAsync(CancellationToken)`: **ожидание** прекращается по таймауту или отмене. Но сама операция при этом продолжается — `WaitAsync` не останавливает работу, а только перестаёт её ждать.

```quiz
id: wait-async
type: choice
level: middle
prompt: "Что делает `await task.WaitAsync(TimeSpan.FromSeconds(1))`, если задача не успела за секунду?"
options:
  - "Бросает TimeoutException, а сама операция продолжает работать"
  - "Останавливает операцию и бросает TimeoutException"
  - "Возвращает null"
  - "Ждёт дальше без ограничения"
answer: 0
explain: |
  `WaitAsync` ограничивает только ожидание. Чтобы операция остановилась, ей нужно передать токен отмены.
```

:::

::::

::::practice

```quiz
id: sum-cancel-task
type: code
lang: csharp
prompt: |
  Допишите метод `SumAsync`: он складывает числа из списка, вызывая для каждого асинхронную функцию `load(id, token)` и передавая ей токен. Перед загрузкой каждого числа проверяйте токен — при отмене метод должен бросить `OperationCanceledException`, а не вернуть неполную сумму.
starter: |
  public static class Sums
  {
      public static async Task<int> SumAsync(List<int> ids, Func<int, CancellationToken, Task<int>> load, CancellationToken token)
      {
      }
  }
tests: |
  var seen = new List<CancellationToken>();
  async Task<int> Load(int id, CancellationToken t) { seen.Add(t); await Task.Delay(1); return id * 10; }
  using var cts = new CancellationTokenSource();
  Assert.Equal(60, await Sums.SumAsync(new List<int> { 1, 2, 3 }, Load, cts.Token));
  Assert.True(seen.All(t => t == cts.Token));
  int calls = 0;
  async Task<int> Stopper(int id, CancellationToken t) { calls++; if (calls == 2) cts.Cancel(); await Task.Delay(1); return id; }
  await Assert.ThrowsAsync<OperationCanceledException>(() => Sums.SumAsync(new List<int> { 1, 2, 3, 4 }, Stopper, cts.Token));
  Assert.Equal(2, calls);
solution: |
  public static class Sums
  {
      public static async Task<int> SumAsync(List<int> ids, Func<int, CancellationToken, Task<int>> load, CancellationToken token)
      {
          int sum = 0;
          foreach (var id in ids)
          {
              token.ThrowIfCancellationRequested();
              sum += await load(id, token);
          }
          return sum;
      }
  }
explain: |
  Токен передаётся в каждый вызов — чтобы отменилась и сама загрузка, — и проверяется перед следующей. После отмены на второй загрузке третья уже не начинается.
variants:
  - prompt: |
      Допишите метод `FindAsync`: он перебирает страницы с номерами от 1 до `pages`, для каждой вызывает асинхронную функцию `search(page, token)` и возвращает номер первой страницы, где функция вернула `true`, или `-1`. Передавайте токен в функцию и проверяйте его перед каждой страницей: при отмене нужно бросить `OperationCanceledException`.
    starter: |
      public static class Finder
      {
          public static async Task<int> FindAsync(int pages, Func<int, CancellationToken, Task<bool>> search, CancellationToken token)
          {
          }
      }
    tests: |
      using var cts = new CancellationTokenSource();
      async Task<bool> IsSeven(int p, CancellationToken t) { Assert.True(t == cts.Token); await Task.Delay(1); return p == 7; }
      Assert.Equal(7, await Finder.FindAsync(10, IsSeven, cts.Token));
      Assert.Equal(-1, await Finder.FindAsync(5, IsSeven, cts.Token));
      int calls = 0;
      async Task<bool> Stopper(int p, CancellationToken t) { calls++; if (calls == 3) cts.Cancel(); await Task.Delay(1); return false; }
      await Assert.ThrowsAsync<OperationCanceledException>(() => Finder.FindAsync(10, Stopper, cts.Token));
      Assert.Equal(3, calls);
    solution: |
      public static class Finder
      {
          public static async Task<int> FindAsync(int pages, Func<int, CancellationToken, Task<bool>> search, CancellationToken token)
          {
              for (int page = 1; page <= pages; page++)
              {
                  token.ThrowIfCancellationRequested();
                  if (await search(page, token))
                      return page;
              }
              return -1;
          }
      }
    explain: |
      Проверка перед каждой страницей не даёт начать новую работу после отмены, а переданный токен позволяет прервать и текущий поиск.
```

```quiz
id: timeout-load-task
type: code
lang: csharp
prompt: |
  Допишите метод `LoadAsync`: он вызывает `fetch(token)` с токеном, который отменится, если отменён внешний `token` **или** прошло `limit` времени. Если сработал именно таймаут (а внешний токен не отменён), бросьте `TimeoutException`. Если отменил внешний токен — пусть летит `OperationCanceledException`.
starter: |
  public static class Loader
  {
      public static async Task<string> LoadAsync(Func<CancellationToken, Task<string>> fetch, TimeSpan limit, CancellationToken token)
      {
      }
  }
tests: |
  async Task<string> Slow(CancellationToken t) { await Task.Delay(1000, t); return "медленно"; }
  async Task<string> Fast(CancellationToken t) { await Task.Delay(5, t); return "быстро"; }
  Assert.Equal("быстро", await Loader.LoadAsync(Fast, TimeSpan.FromMilliseconds(500), CancellationToken.None));
  await Assert.ThrowsAsync<TimeoutException>(() => Loader.LoadAsync(Slow, TimeSpan.FromMilliseconds(20), CancellationToken.None));
  using var user = new CancellationTokenSource();
  user.CancelAfter(20);
  var e = await Assert.ThrowsAsync<OperationCanceledException>(() => Loader.LoadAsync(Slow, TimeSpan.FromSeconds(5), user.Token));
  Assert.True(e is not null);
solution: |
  public static class Loader
  {
      public static async Task<string> LoadAsync(Func<CancellationToken, Task<string>> fetch, TimeSpan limit, CancellationToken token)
      {
          using var linked = CancellationTokenSource.CreateLinkedTokenSource(token);
          linked.CancelAfter(limit);
          try
          {
              return await fetch(linked.Token);
          }
          catch (OperationCanceledException) when (!token.IsCancellationRequested)
          {
              throw new TimeoutException();
          }
      }
  }
explain: |
  Связанный источник отменяется и по внешнему токену, и по своему таймеру. Фильтр `when` отличает причины: если внешний токен не отменён, значит, сработал таймаут. Так устроены таймауты в `HttpClient`.
```

::::

::::traps

- **Отмена кооперативная.** Код, который не проверяет токен и не передаёт его дальше, не остановится.
- **Передавайте токен во все вызовы**, которые его принимают. Иначе отмена застрянет.
- **`CancellationTokenSource` — `IDisposable`**, особенно с таймером: `using`.
- **Ловите `OperationCanceledException`**, а не `TaskCanceledException`: базовый тип ловит оба.
- **Отмена — не ошибка.** Не логируйте её как сбой.
- **`break` по `IsCancellationRequested` возвращает неполный результат** как будто успешный. Обычно нужен `ThrowIfCancellationRequested`.
- **`WaitAsync` и `WhenAny` не останавливают работу**, а только перестают её ждать.

::::

::::summary

```quiz
id: cancellation-recall
type: recall
prompt: Как устроена отмена в .NET и как сделать таймаут?
answer: |
  **Источник и токен:** `CancellationTokenSource` (у того, кто решает; `Cancel()`, `IDisposable`) и `CancellationToken` (у работы; только узнать). Отмена кооперативная: `Cancel` лишь помечает токен.
  **Как работа узнаёт:** передаёт токен во все асинхронные методы (последний параметр, `= default`); в своём цикле — `token.ThrowIfCancellationRequested()` (или `IsCancellationRequested`). Отменённая операция бросает `OperationCanceledException` (наследник — `TaskCanceledException`), задача получает `IsCanceled`. Отмена — не ошибка.
  **Таймауты:** `new CancellationTokenSource(TimeSpan)` или `CancelAfter`. Несколько причин — `CreateLinkedTokenSource(a, b)`. В ASP.NET Core токен параметра отменяется при обрыве соединения. Неделимые шаги — без отмены или в транзакции.
  **Middle:** `token.Register` для старых API (освобождать регистрацию); отмена лишних задач после `WhenAny`; `WaitAsync` ограничивает только ожидание.
```

::::

::::test

```quiz
id: test-cooperative
type: choice
part: "Токен отмены"
prompt: Что делает CancellationTokenSource.Cancel()?
options:
  - "Помечает токен как отменённый; работа должна сама это заметить"
  - "Убивает поток, выполняющий задачу"
  - "Удаляет задачу из памяти"
  - "Немедленно бросает исключение во всех потоках"
answer: 0
explain: |
  Отмена — сигнал. Остановиться работа должна сама: проверив токен или передав его методам, которые умеют отменяться.
```

```quiz
id: test-who-cancels
type: choice
part: "Токен отмены"
prompt: Метод получил CancellationToken в параметре. Может ли он сам отменить операцию через этот токен?
options:
  - "Нет: у токена нет метода Cancel, отменить может только владелец источника"
  - "Да, через token.Cancel()"
  - "Да, если присвоить token = default"
  - "Да, вызвав token.ThrowIfCancellationRequested()"
answer: 0
explain: |
  Токен только сообщает об отмене. `ThrowIfCancellationRequested` бросает исключение лишь тогда, когда отмену уже запросили.
```

```quiz
id: test-default-token
type: output
part: "Токен отмены"
prompt: Что выведет код?
code: |
  CancellationToken t = default;
  Console.WriteLine($"{t.IsCancellationRequested} {t.CanBeCanceled} {t == CancellationToken.None}");
answer: "False False True"
explain: |
  `default` — то же самое, что `CancellationToken.None`: токен без источника, который никогда не отменится.
```

```quiz
id: test-pass-on
type: find-bug
part: "Как работа узнаёт об отмене"
prompt: Отмена не прерывает загрузку файлов. В какой строке ошибка?
code: |
  public async Task SaveAllAsync(List<string> urls, CancellationToken token)
  {
      foreach (var url in urls)
      {
          token.ThrowIfCancellationRequested();
          var bytes = await _http.GetByteArrayAsync(url);
          await File.WriteAllBytesAsync(Path.GetFileName(url), bytes, token);
      }
  }
answer: 6
explain: |
  Токен проверяется перед каждой загрузкой и передаётся в запись, но не в сам HTTP-запрос. Долгая загрузка не прервётся. Нужно `GetByteArrayAsync(url, token)`.
```

```quiz
id: test-throw-vs-break
type: choice
part: "Как работа узнаёт об отмене"
prompt: Чем ThrowIfCancellationRequested обычно лучше, чем break при IsCancellationRequested?
options:
  - "Вызывающий узнает, что операция не завершена, а не получит неполный результат как успешный"
  - "ThrowIfCancellationRequested работает быстрее"
  - "break не работает в асинхронных методах"
  - "IsCancellationRequested всегда возвращает false"
answer: 0
explain: |
  После `break` метод вернёт то, что успел посчитать, и вызывающий примет это за полный результат. Исключение явно говорит об отмене.
```

```quiz
id: test-canceled-status
type: output
part: "Как работа узнаёт об отмене"
prompt: Что выведет код?
code: |
  using var cts = new CancellationTokenSource();
  cts.Cancel();
  var task = Task.Delay(100, cts.Token);
  try { await task; } catch (OperationCanceledException) { }
  Console.WriteLine($"{task.IsCanceled} {task.IsFaulted}");
answer: "True False"
explain: |
  Задача, завершённая отменой, имеет состояние `Canceled`. Это отдельное состояние, не ошибка.
```

```quiz
id: test-log-cancel
type: choice
part: "Как работа узнаёт об отмене"
prompt: Пользователь закрыл вкладку, и запрос отменился. Как это обрабатывать?
options:
  - "Как обычное прекращение работы, без записи в лог ошибок"
  - "Как критическую ошибку с отправкой оповещения"
  - "Повторить запрос автоматически"
  - "Показать пользователю сообщение об ошибке сервера"
answer: 0
explain: |
  Отмена — ожидаемая ситуация. Если логировать её как ошибку, настоящие сбои утонут в шуме.
```

```quiz
id: test-timeout-ctor
type: multi
part: "Таймауты и связанные токены"
prompt: Как получить токен, который отменится через 3 секунды?
options:
  - "`new CancellationTokenSource(TimeSpan.FromSeconds(3)).Token`"
  - "Создать источник и вызвать `cts.CancelAfter(TimeSpan.FromSeconds(3))`"
  - "`new CancellationTokenSource(3000).Token`"
  - "`CancellationToken.None` с `Task.Delay(3000)`"
answer: [0, 1, 2]
explain: |
  Таймаут можно задать в конструкторе (`TimeSpan` или миллисекунды) или методом `CancelAfter`. `CancellationToken.None` никогда не отменяется.
```

```quiz
id: test-linked
type: choice
part: "Таймауты и связанные токены"
prompt: Метод получает токен от вызывающего и должен ещё ограничить время до 5 секунд. Как правильно?
options:
  - "Создать связанный источник CreateLinkedTokenSource(token) и вызвать CancelAfter(5 с)"
  - "Вызвать token.CancelAfter(5 с)"
  - "Игнорировать внешний токен и создать новый с таймаутом"
  - "Вызвать Task.Delay(5000) перед работой"
answer: 0
explain: |
  Связанный токен отменится и по внешней причине, и по таймауту. У самого токена нет `CancelAfter`, а игнорировать внешний токен — значит не дать вызывающему отменить работу.
```

```quiz
id: test-aspnet-token
type: choice
part: "Таймауты и связанные токены"
prompt: Когда отменяется CancellationToken, который ASP.NET Core передаёт в параметр обработчика запроса?
options:
  - "Когда клиент обрывает соединение"
  - "Через 30 секунд после начала запроса"
  - "Никогда"
  - "Когда сервер перезапускается, и только тогда"
answer: 0
explain: |
  Фреймворк связывает токен с соединением. Если клиент ушёл, продолжать работу бессмысленно, и токен это сообщает.
```

```quiz
id: test-register
type: choice
part: "Таймауты и связанные токены"
level: middle
prompt: Зачем освобождать объект, который возвращает token.Register(...)?
options:
  - "Иначе обработчик останется зарегистрированным на долгоживущем токене и будет держать объекты в памяти"
  - "Иначе обработчик выполнится дважды"
  - "Иначе токен никогда не отменится"
  - "Register ничего не возвращает"
answer: 0
explain: |
  Регистрация живёт, пока жив токен. Если токен долгоживущий (например, токен остановки приложения), забытые регистрации накапливаются.
```

```quiz
id: test-waitasync
type: choice
part: "Таймауты и связанные токены"
level: middle
prompt: "Чем `await work.WaitAsync(token)` отличается от передачи token в саму операцию?"
options:
  - "WaitAsync перестаёт ждать при отмене, но операция продолжает работать"
  - "Ничем, это одно и то же"
  - "WaitAsync отменяет операцию принудительно"
  - "WaitAsync ждёт отмены и только потом результата"
answer: 0
explain: |
  `WaitAsync` управляет ожиданием, а не работой. Остановить операцию может только она сама, получив токен.
```

::::
