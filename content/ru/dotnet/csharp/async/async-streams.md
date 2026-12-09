---
id: csharp.async.async-streams
title: IAsyncEnumerable и ValueTask
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 6
requires: [csharp.async.deadlocks, csharp.collections.enumerable]
quickCheck: [await-foreach-order, yield-async, valuetask-once, valuetask-when]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-stream
type: output
prompt: Что выведет код?
code: |
  await foreach (var n in Numbers())
      Console.Write(n + " ");

  static async IAsyncEnumerable<int> Numbers()
  {
      for (int i = 1; i <= 3; i++)
      {
          await Task.Delay(10);
          yield return i * 10;
      }
  }
answer: "10 20 30"
explain: |
  Асинхронный итератор отдаёт значения по одному: ждёт задержку, возвращает число, `await foreach` его получает и печатает, потом снова.
variants:
  - code: |
      int sum = 0;
      await foreach (var n in Numbers())
          sum += n;
      Console.WriteLine(sum);

      static async IAsyncEnumerable<int> Numbers()
      {
          for (int i = 1; i <= 4; i++)
          {
              await Task.Delay(5);
              yield return i;
          }
      }
    answer: "10"
    explain: |
      Итератор отдаёт 1, 2, 3, 4, а цикл складывает их: 10.
```

::::

::::part Асинхронные последовательности

### Проблема: всё или ничего

Допустим, нужно обработать миллион строк из базы данных или все страницы ответа API. Есть два привычных способа, и оба плохи.

**Вернуть `Task<List<T>>`:**

```csharp
async Task<List<Order>> LoadAllAsync() { ... }  // загружает всё, потом отдаёт
```

Пока не загрузится **весь** миллион, обработка не начнётся. И весь миллион должен поместиться в память.

**Вернуть `IEnumerable<T>` с `yield`:** элементы отдаются по одному, но внутри итератора нельзя писать `await`. Пришлось бы ждать базу **синхронно**, блокируя поток.

Нужно что-то третье: последовательность, где **каждый следующий элемент можно ждать асинхронно**.

### IAsyncEnumerable<T>

С C# 8 есть **`IAsyncEnumerable<T>`** — асинхронная последовательность. Она объединяет два знакомых понятия:

- как `IEnumerable<T>` — элементы идут по одному, по мере надобности;
- как `Task<T>` — получение каждого элемента можно ждать через `await`, не блокируя поток.

Аналогия: конвейер на кухне. Повар не ждёт, пока приготовят все сто блюд, а отдаёт каждое, как только оно готово. Официант уносит блюда по одному.

### Как написать: async + yield return

Метод становится асинхронным итератором, если он `async`, возвращает `IAsyncEnumerable<T>` и использует `yield return`:

```csharp
async IAsyncEnumerable<string> ReadLinesAsync(string path)
{
    using var reader = new StreamReader(path);
    string? line;
    while ((line = await reader.ReadLineAsync()) is not null)
        yield return line;  // отдаём строку, как только прочитали
}
```

Внутри можно и `await`, и `yield return`. Компилятор, как и для обычных итераторов, создаёт машину состояний.

### Как читать: await foreach

```csharp
await foreach (var line in ReadLinesAsync("log.txt"))
{
    if (line.Contains("ERROR"))
        Console.WriteLine(line);
}
```

`await foreach` на каждом шаге асинхронно ждёт следующий элемент. Пока ждёт — поток свободен.

### Ленивость

Как и обычный итератор, асинхронный **ленивый**: при вызове метода код внутри ещё не выполняется. Он начинает работать только при первом шаге `await foreach`, и выполняется ровно настолько, насколько цикл просит элементов. Если цикл вышел через `break`, итератор остановится, а его `using` и `finally` выполнятся.

### Где встречается

- **EF Core:** `AsAsyncEnumerable()` — строки из базы по одной, без загрузки всей таблицы.
- **ASP.NET Core:** действие может вернуть `IAsyncEnumerable<T>`, и JSON будет отправляться клиенту по мере появления элементов.
- **gRPC и каналы** (отдельная тема) отдают потоки сообщений через `IAsyncEnumerable<T>`.

```quiz
id: await-foreach-order
type: output
prompt: Что выведет код?
code: |
  await foreach (var x in Items())
  {
      Console.Write($"получил {x}; ");
      if (x == 2)
          break;
  }

  static async IAsyncEnumerable<int> Items()
  {
      try
      {
          for (int i = 1; i <= 5; i++)
          {
              await Task.Delay(5);
              Console.Write($"отдаю {i}; ");
              yield return i;
          }
      }
      finally
      {
          Console.Write("закрыт");
      }
  }
answer: "отдаю 1; получил 1; отдаю 2; получил 2; закрыт"
explain: |
  Итератор и цикл работают по очереди: элемент отдан — элемент получен. После `break` итератор не продолжается, но его `finally` выполняется.
variants:
  - code: |
      var stream = Items();
      Console.Write("создан; ");
      await foreach (var x in stream)
          Console.Write(x + "; ");

      static async IAsyncEnumerable<int> Items()
      {
          Console.Write("старт; ");
          await Task.Delay(5);
          yield return 1;
      }
    answer: "создан; старт; 1;"
    explain: |
      Вызов итератора ничего не выполняет: код внутри стартует только при первом шаге `await foreach`. Поэтому «создан» печатается раньше, чем «старт».
```

```quiz
id: yield-async
type: choice
prompt: Нужно читать большой файл построчно и не блокировать поток на чтении диска. Что должен возвращать метод?
options:
  - "IAsyncEnumerable<string>, с await внутри и yield return"
  - "Task<List<string>>"
  - "IEnumerable<string>, с .Result внутри"
  - "Task<IEnumerable<string>>"
answer: 0
explain: |
  `IAsyncEnumerable` отдаёт строки по одной и ждёт каждую асинхронно. `Task<List>` загрузит весь файл в память, а `.Result` в обычном итераторе заблокирует поток.
variants:
  - prompt: Чем IAsyncEnumerable<T> отличается от Task<List<T>>?
    options:
      - "Элементы приходят по мере готовности, и обработка может начаться до загрузки всех"
      - "IAsyncEnumerable всегда загружает данные быстрее"
      - "Task<List<T>> нельзя ждать через await"
      - "IAsyncEnumerable хранит все элементы в памяти сразу"
    answer: 0
    explain: |
      `Task<List<T>>` завершится, только когда загружены все элементы. Асинхронная последовательность отдаёт их по одному.
```

::::

::::part Отмена и LINQ для потоков

### Токен в асинхронном итераторе

Асинхронный поток может длиться долго, поэтому его нужно уметь отменять. Токен передают через атрибут `[EnumeratorCancellation]`:

```csharp
using System.Runtime.CompilerServices;

async IAsyncEnumerable<Order> StreamOrdersAsync(
    [EnumeratorCancellation] CancellationToken token = default)
{
    int page = 0;
    while (true)
    {
        var batch = await _api.GetPageAsync(page++, token);
        if (batch.Count == 0)
            yield break;  // элементов больше нет
        foreach (var order in batch)
            yield return order;
    }
}
```

Зачем атрибут? Токен можно передать двумя способами: при вызове метода (`StreamOrdersAsync(token)`) или при переборе (`.WithCancellation(token)`). Атрибут говорит компилятору: «токен из `WithCancellation` положи в этот параметр». Без него токен из `WithCancellation` никуда не дойдёт.

```csharp
await foreach (var order in StreamOrdersAsync().WithCancellation(token))
    Process(order);
```

### LINQ для асинхронных потоков

Обычный LINQ работает с `IEnumerable<T>`. Для `IAsyncEnumerable<T>` в .NET 10 есть встроенный класс `AsyncEnumerable` с теми же операторами: `Where`, `Select`, `Take`, `ToListAsync`, `FirstOrDefaultAsync` и другими. В более ранних версиях их брали из пакета `System.Linq.Async`.

```csharp
var firstErrors = await ReadLinesAsync("log.txt")
    .Where(l => l.Contains("ERROR"))
    .Take(10)
    .ToListAsync();
```

`Take(10)` остановит чтение файла, как только найдены десять строк, — ленивость сохраняется.

```quiz
id: enumerator-cancellation
type: choice
prompt: "Зачем в асинхронном итераторе параметр токена помечают `[EnumeratorCancellation]`?"
options:
  - "Чтобы токен, переданный через WithCancellation при переборе, попал в этот параметр"
  - "Чтобы итератор отменялся автоматически через 30 секунд"
  - "Без атрибута итератор не может содержать await"
  - "Чтобы токен нельзя было передать при вызове"
answer: 0
explain: |
  `WithCancellation(token)` передаёт токен перечислителю. Атрибут указывает, в какой параметр итератора его подставить.
```

```quiz
id: take-stops
type: output
prompt: Что выведет код?
code: |
  int produced = 0;
  await foreach (var x in Numbers())
  {
      if (x > 3)
          break;
  }
  Console.WriteLine(produced);

  async IAsyncEnumerable<int> Numbers()
  {
      for (int i = 1; i <= 100; i++)
      {
          await Task.Yield();
          produced++;
          yield return i;
      }
  }
answer: "4"
explain: |
  Итератор выдаёт элементы, только пока их просят. Цикл получил 1, 2, 3 и 4, на четвёртом вышел. Остальные 96 так и не были созданы.
```

::::

::::part ValueTask

### Лишняя задача

`Task` — это класс, объект в куче. Каждый вызов асинхронного метода, который возвращает `Task<T>`, обычно создаёт новый объект. Обычно это неважно. Но представьте метод, который **почти всегда** отвечает из кэша мгновенно и лишь изредка идёт в сеть:

```csharp
public async Task<int> GetPriceAsync(string id)
{
    if (_cache.TryGetValue(id, out var price))
        return price;                 // 99 % вызовов: результат готов сразу
    return await LoadPriceAsync(id);  // 1 %: настоящее ожидание
}
```

Вызывают его миллион раз в секунду — и миллион раз создаётся объект `Task<int>` только для того, чтобы передать готовое число. Это нагрузка на сборщик мусора.

### ValueTask<T>

**`ValueTask<T>`** — **структура**, которая хранит **либо** готовый результат, **либо** настоящую задачу. Если результат готов сразу, никакого объекта в куче не создаётся.

```csharp
public async ValueTask<int> GetPriceAsync(string id)
{
    if (_cache.TryGetValue(id, out var price))
        return price;  // без выделения памяти
    return await LoadPriceAsync(id);
}
```

Вызывающий код почти не меняется: `int p = await GetPriceAsync("tea");`.

### Строгие правила

За экономию приходится платить ограничениями. `ValueTask` можно **только один раз дождаться через `await`**. Нельзя:

- ждать один и тот же `ValueTask` дважды;
- ждать его из нескольких мест одновременно;
- вызывать `.Result` до того, как он завершился.

Причина: внутри `ValueTask` может быть переиспользуемый объект, который после первого ожидания уже отдан другой операции. Повторное ожидание прочитает чужой результат или упадёт.

Если нужно что-то из этого — превратите его в обычную задачу: `valueTask.AsTask()`.

### Когда что выбирать

- **По умолчанию — `Task` / `Task<T>`.** Он проще и безопаснее.
- **`ValueTask` / `ValueTask<T>`** — когда метод **часто** завершается синхронно (кэш, буфер) и вызывается в горячем коде, а замеры показали, что выделения памяти важны. Так сделаны, например, `Stream.ReadAsync(Memory<byte>)` и методы `IAsyncEnumerator<T>`.

```quiz
id: valuetask-once
type: find-bug
prompt: Код может работать неправильно. В какой строке ошибка?
code: |
  ValueTask<int> vt = GetPriceAsync("tea");
  int first = await vt;
  int second = await vt;
  Console.WriteLine(first + second);
answer: 3
explain: |
  `ValueTask` можно дождаться только один раз. Второй `await` того же значения запрещён. Если результат нужен дважды — сохраните его в переменную (как `first`) или вызовите `AsTask()`.
```

```quiz
id: valuetask-when
type: choice
prompt: Когда оправдано вернуть ValueTask<T> вместо Task<T>?
options:
  - "Метод очень часто завершается сразу (например, из кэша) и вызывается в горячем коде"
  - "Всегда: ValueTask быстрее Task во всех случаях"
  - "Когда результат нужно дождаться из нескольких мест"
  - "Когда метод всегда делает сетевой запрос"
answer: 0
explain: |
  `ValueTask` экономит выделение памяти, только если результат часто готов синхронно. Для обычной асинхронной работы он не даёт выигрыша, а правила у него строже.
variants:
  - prompt: Что хранит ValueTask<T>?
    options:
      - "Либо готовый результат, либо ссылку на настоящую асинхронную операцию"
      - "Всегда ссылку на объект Task<T> в куче"
      - "Только готовый результат"
      - "Набор из нескольких задач"
    answer: 0
    explain: |
      Если результат готов сразу, `ValueTask` хранит его без объекта в куче. Иначе он ссылается на задачу или переиспользуемый источник результата.
```

:::level middle

### IValueTaskSource

Настоящая экономия `ValueTask` раскрывается с интерфейсом `IValueTaskSource<T>`: объект-источник результата **переиспользуется** между операциями. Так устроены сокеты и каналы в .NET: одна асинхронная операция за другой без выделений. Именно поэтому повторное ожидание опасно — источник уже обслуживает следующую операцию.

### ConfigureAwait для потоков

У `IAsyncEnumerable<T>` есть свой `ConfigureAwait(false)`: `await foreach (var x in source.ConfigureAwait(false))`. В библиотеках его ставят так же, как у обычных задач.

```quiz
id: value-task-source
type: choice
level: middle
prompt: Почему повторное ожидание ValueTask может вернуть чужой результат?
options:
  - "Источник результата (IValueTaskSource) переиспользуется и после первого ожидания уже обслуживает другую операцию"
  - "ValueTask копируется при каждом await"
  - "ValueTask хранит результат в статическом поле"
  - "Так не бывает, повторное ожидание всегда безопасно"
answer: 0
explain: |
  Ради экономии один объект-источник обслуживает операции по очереди. После первого `await` он считается свободным.
```

:::

::::

::::practice

```quiz
id: pages-task
type: code
lang: csharp
prompt: |
  API отдаёт данные постранично: функция `loadPage(page)` асинхронно возвращает список элементов страницы, а пустой список значит, что страниц больше нет. Допишите асинхронный итератор `ReadAll`, который начинает со страницы 0 и отдаёт элементы по одному. Следующую страницу загружайте только тогда, когда элементы текущей закончились.
starter: |
  public static class Paging
  {
      public static async IAsyncEnumerable<string> ReadAll(Func<int, Task<List<string>>> loadPage)
      {
      }
  }
tests: |
  var loaded = new List<int>();
  async Task<List<string>> Load(int page)
  {
      await Task.Delay(1);
      loaded.Add(page);
      return page switch
      {
          0 => new List<string> { "a", "b" },
          1 => new List<string> { "c" },
          _ => new List<string>()
      };
  }
  var all = new List<string>();
  await foreach (var x in Paging.ReadAll(Load))
      all.Add(x);
  Assert.Equal(new List<string> { "a", "b", "c" }, all);
  Assert.Equal(new List<int> { 0, 1, 2 }, loaded);
  loaded.Clear();
  await foreach (var x in Paging.ReadAll(Load))
      break;
  Assert.Equal(new List<int> { 0 }, loaded);
solution: |
  public static class Paging
  {
      public static async IAsyncEnumerable<string> ReadAll(Func<int, Task<List<string>>> loadPage)
      {
          for (int page = 0; ; page++)
          {
              var items = await loadPage(page);
              if (items.Count == 0)
                  yield break;

              foreach (var item in items)
                  yield return item;
          }
      }
  }
explain: |
  `yield break` завершает последовательность. Благодаря ленивости вторая страница не загружается, если цикл вышел после первого элемента. Так перебирают постраничные API, не загружая всё в память.
variants:
  - prompt: |
      Допишите асинхронный итератор `Ticks`: он отдаёт числа 1, 2, 3, … до `count` включительно, перед каждым числом ждёт `Task.Delay(delayMs, token)`. Токен приходит через `WithCancellation`, поэтому параметр помечен `[EnumeratorCancellation]`.
    starter: |
      using System.Runtime.CompilerServices;

      public static class Ticker
      {
          public static async IAsyncEnumerable<int> Ticks(int count, int delayMs, [EnumeratorCancellation] CancellationToken token = default)
          {
          }
      }
    tests: |
      var got = new List<int>();
      await foreach (var t in Ticker.Ticks(3, 1))
          got.Add(t);
      Assert.Equal(new List<int> { 1, 2, 3 }, got);
      using var cts = new CancellationTokenSource();
      var some = new List<int>();
      await Assert.ThrowsAsync<OperationCanceledException>(async () =>
      {
          await foreach (var t in Ticker.Ticks(100, 1).WithCancellation(cts.Token))
          {
              some.Add(t);
              if (t == 2) cts.Cancel();
          }
      });
      Assert.Equal(new List<int> { 1, 2 }, some);
    solution: |
      using System.Runtime.CompilerServices;

      public static class Ticker
      {
          public static async IAsyncEnumerable<int> Ticks(int count, int delayMs, [EnumeratorCancellation] CancellationToken token = default)
          {
              for (int i = 1; i <= count; i++)
              {
                  await Task.Delay(delayMs, token);
                  yield return i;
              }
          }
      }
    explain: |
      Токен из `WithCancellation` попадает в параметр с атрибутом. После отмены следующий `Task.Delay` бросит `OperationCanceledException`, и перебор прервётся.
```

```quiz
id: cache-valuetask-task
type: code
lang: csharp
prompt: |
  Допишите класс `PriceCache`. Метод `GetAsync(id)` возвращает `ValueTask<int>`: если цена уже есть в словаре — сразу её, иначе вызывает асинхронную функцию `load(id)`, сохраняет результат в словарь и возвращает. Свойство `Loads` считает, сколько раз вызывалась `load`.
starter: |
  public class PriceCache(Func<string, Task<int>> load)
  {
      private readonly Dictionary<string, int> _prices = new();

      public int Loads { get; private set; }

      public async ValueTask<int> GetAsync(string id)
      {
      }
  }
tests: |
  async Task<int> Load(string id) { await Task.Delay(1); return id.Length * 100; }
  var cache = new PriceCache(Load);
  Assert.Equal(300, await cache.GetAsync("tea"));
  Assert.Equal(300, await cache.GetAsync("tea"));
  Assert.Equal(600, await cache.GetAsync("coffee"));
  Assert.Equal(2, cache.Loads);
  Assert.True(cache.GetAsync("tea").IsCompletedSuccessfully);
solution: |
  public class PriceCache(Func<string, Task<int>> load)
  {
      private readonly Dictionary<string, int> _prices = new();

      public int Loads { get; private set; }

      public async ValueTask<int> GetAsync(string id)
      {
          if (_prices.TryGetValue(id, out var price))
              return price;

          Loads++;
          price = await load(id);
          _prices[id] = price;
          return price;
      }
  }
explain: |
  Для цены из кэша метод завершается синхронно, и `ValueTask` возвращает готовое значение без создания объекта в куче — последняя проверка видит, что он уже завершён. Только промах кэша идёт в настоящую асинхронную загрузку.
```

::::

::::traps

- **Асинхронный итератор ленивый:** код внутри стартует при первом шаге `await foreach`.
- **Без `[EnumeratorCancellation]` токен из `WithCancellation` не дойдёт** до итератора.
- **`Task<List<T>>` грузит всё сразу.** Для больших потоков данных — `IAsyncEnumerable<T>`.
- **`ValueTask` ждут ровно один раз.** Дважды, параллельно или `.Result` до завершения — нельзя; нужно `AsTask()`.
- **`ValueTask` — не «быстрый `Task`».** Выигрыш есть, только если метод часто завершается синхронно.

::::

::::summary

```quiz
id: streams-recall
type: recall
prompt: Что такое IAsyncEnumerable и ValueTask, когда их использовать и какие у них ограничения?
answer: |
  **IAsyncEnumerable<T>** — асинхронная последовательность: элементы по одному (как `IEnumerable`), каждый можно ждать (как `Task`). Пишется как `async IAsyncEnumerable<T>` с `await` и `yield return`/`yield break`, читается `await foreach`. Ленивая: старт при первом шаге, `break` останавливает итератор и выполняет `finally`. Для больших и постраничных данных вместо `Task<List<T>>`. EF Core `AsAsyncEnumerable`, стриминг в ASP.NET Core.
  **Отмена:** параметр `[EnumeratorCancellation] CancellationToken`, при переборе `.WithCancellation(token)`. LINQ — класс `AsyncEnumerable` (.NET 10) или пакет `System.Linq.Async`.
  **ValueTask<T>** — структура: готовый результат или ссылка на операцию; экономит выделение, если метод часто завершается синхронно (кэш). По умолчанию — `Task`. Ждать один раз; не дважды, не параллельно, не `.Result` до завершения; иначе `AsTask()`.
  **Middle:** `IValueTaskSource` переиспользует источник результата — отсюда правило одного ожидания; `ConfigureAwait(false)` у асинхронных потоков.
```

::::

::::test

```quiz
id: test-iae-what
type: choice
part: "Асинхронные последовательности"
prompt: Что сочетает в себе IAsyncEnumerable<T>?
options:
  - "Последовательную выдачу элементов по одному и асинхронное ожидание каждого"
  - "Хранение всех элементов в памяти и параллельную обработку"
  - "Синхронный перебор и блокировку потока"
  - "Только один элемент с асинхронным ожиданием"
answer: 0
explain: |
  Это «асинхронный `IEnumerable`»: элементы приходят по одному, и получение каждого можно ждать через `await`.
```

```quiz
id: test-lazy
type: output
part: "Асинхронные последовательности"
prompt: Что выведет код?
code: |
  var s = Data();
  Console.Write("A ");
  await foreach (var x in s)
      Console.Write(x + " ");

  static async IAsyncEnumerable<string> Data()
  {
      Console.Write("B ");
      await Task.Yield();
      yield return "C";
  }
answer: "A B C"
explain: |
  Вызов `Data()` только создаёт последовательность, код внутри не выполняется. «B» печатается при первом шаге `await foreach`.
```

```quiz
id: test-await-foreach-syntax
type: find-bug
part: "Асинхронные последовательности"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  static async Task PrintAsync(IAsyncEnumerable<int> items)
  {
      foreach (var item in items)
          Console.WriteLine(item);
  }
answer: 3
explain: |
  `IAsyncEnumerable<T>` перебирают через `await foreach`. Обычный `foreach` работает только с `IEnumerable<T>`.
```

```quiz
id: test-memory
type: choice
part: "Асинхронные последовательности"
prompt: Нужно обработать 10 миллионов строк из базы, не загружая их все в память. Что выбрать в EF Core?
options:
  - "AsAsyncEnumerable() и await foreach"
  - "ToListAsync() и foreach"
  - "ToList() и Parallel.ForEach"
  - "Task.Run(() => ToList())"
answer: 0
explain: |
  `AsAsyncEnumerable` отдаёт строки по одной по мере чтения. `ToList` и `ToListAsync` сначала загрузят все строки в память.
```

```quiz
id: test-break-finally
type: output
part: "Асинхронные последовательности"
prompt: Что выведет код?
code: |
  await foreach (var x in Source())
  {
      Console.Write(x + " ");
      break;
  }
  Console.Write("после");

  static async IAsyncEnumerable<int> Source()
  {
      try
      {
          await Task.Yield();
          yield return 1;
          yield return 2;
      }
      finally
      {
          Console.Write("освобождено ");
      }
  }
answer: "1 освобождено после"
explain: |
  После `break` перечислитель освобождается, и выполняется `finally` итератора. Второй элемент так и не отдаётся.
```

```quiz
id: test-with-cancellation
type: choice
part: "Отмена и LINQ для потоков"
prompt: Как передать токен отмены при переборе асинхронной последовательности, полученной из чужого метода?
options:
  - "`await foreach (var x in source.WithCancellation(token))`"
  - "`await foreach (var x in source, token)`"
  - "`await foreach (var x in source.Cancel(token))`"
  - "Никак, асинхронные потоки нельзя отменить"
answer: 0
explain: |
  `WithCancellation` передаёт токен перечислителю, а итератор получает его через параметр с `[EnumeratorCancellation]`.
```

```quiz
id: test-linq-async
type: choice
part: "Отмена и LINQ для потоков"
prompt: "Что произойдёт с чтением в `await ReadLinesAsync(path).Where(IsError).Take(5).ToListAsync()`?"
options:
  - "Чтение остановится, как только найдены пять подходящих строк"
  - "Сначала прочитается весь файл, потом выберутся пять строк"
  - "Не скомпилируется: LINQ не работает с асинхронными потоками"
  - "Строки будут читаться параллельно"
answer: 0
explain: |
  Операторы для `IAsyncEnumerable` ленивые, как обычный LINQ. `Take` перестаёт запрашивать элементы, когда набрал нужное количество.
```

```quiz
id: test-valuetask-what
type: choice
part: "ValueTask"
prompt: Чем ValueTask<T> отличается от Task<T>?
options:
  - "Это структура, которая не выделяет память в куче, если результат готов сразу"
  - "Это класс с более быстрым планировщиком"
  - "Его можно ждать сколько угодно раз"
  - "Он выполняется в отдельном потоке"
answer: 0
explain: |
  `Task<T>` — объект в куче. `ValueTask<T>` хранит готовый результат прямо в себе, а для настоящего ожидания ссылается на операцию.
```

```quiz
id: test-valuetask-rules
type: multi
part: "ValueTask"
prompt: Что нельзя делать с ValueTask?
options:
  - "Ждать один и тот же ValueTask дважды"
  - "Ждать его одновременно из двух мест"
  - "Читать .Result до завершения"
  - "Один раз дождаться его через await"
answer: [0, 1, 2]
explain: |
  Единственное безопасное действие — один `await`. Для всего остального его превращают в задачу через `AsTask()`.
```

```quiz
id: test-valuetask-default
type: choice
part: "ValueTask"
prompt: Что возвращать из нового асинхронного метода репозитория, который всегда ходит в базу?
options:
  - "Task<T>"
  - "ValueTask<T>"
  - "void"
  - "IAsyncEnumerable<T> из одного элемента"
answer: 0
explain: |
  Метод всегда ждёт базу, синхронного пути нет, и `ValueTask` ничего не сэкономит. По умолчанию выбирают `Task<T>`.
```

```quiz
id: test-astask
type: choice
part: "ValueTask"
prompt: ValueTask<int> нужно передать в Task.WhenAll вместе с другими задачами. Что сделать?
options:
  - "Вызвать AsTask() и передать полученную задачу"
  - "Передать ValueTask как есть"
  - "Дождаться его через .Result и обернуть результат"
  - "Это невозможно"
answer: 0
explain: |
  `WhenAll` работает с `Task`. `AsTask()` превращает `ValueTask` в обычную задачу, которую можно ждать где угодно.
```

```quiz
id: test-ivts
type: choice
part: "ValueTask"
level: middle
prompt: Как ValueTask позволяет совсем не выделять память даже для настоящих асинхронных операций?
options:
  - "Через IValueTaskSource: один объект-источник переиспользуется для операций по очереди"
  - "Он хранит асинхронную операцию на стеке"
  - "Он выполняет все операции синхронно"
  - "Он кэширует потоки"
answer: 0
explain: |
  Например, сокет переиспользует один источник для каждого следующего чтения. Поэтому `ValueTask` и нельзя ждать повторно.
```

```quiz
id: test-stream-configure
type: choice
part: "ValueTask"
level: middle
prompt: Как в коде библиотеки отключить возврат в контекст при переборе асинхронной последовательности?
options:
  - "`await foreach (var x in source.ConfigureAwait(false))`"
  - "`await foreach (var x in source) { ConfigureAwait(false); }`"
  - "Это делается автоматически"
  - "`foreach (var x in source.Result)`"
answer: 0
explain: |
  У `IAsyncEnumerable` есть свой `ConfigureAwait`, который применяется к каждому ожиданию следующего элемента.
```

::::
