---
id: csharp.async.concurrent
title: Конкурентные коллекции, SemaphoreSlim и Channel
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 8
requires: [csharp.async.races]
quickCheck: [getoradd-lazy, semaphore-limit, add-or-update, channel-bounded]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-concurrent
type: output
prompt: Что выведет код?
code: |
  using System.Collections.Concurrent;

  var counts = new ConcurrentDictionary<string, int>();
  foreach (var w in new[] { "a", "b", "a", "a" })
      counts.AddOrUpdate(w, 1, (_, old) => old + 1);
  Console.WriteLine($"{counts["a"]} {counts["b"]}");
answer: "3 1"
explain: |
  `AddOrUpdate` добавляет 1 для нового ключа, а для существующего вызывает функцию обновления со старым значением. «a» встретилось три раза, «b» — один.
variants:
  - code: |
      using System.Collections.Concurrent;

      var d = new ConcurrentDictionary<int, string>();
      bool first = d.TryAdd(1, "один");
      bool second = d.TryAdd(1, "ещё один");
      Console.WriteLine($"{first} {second} {d[1]}");
    answer: "True False один"
    explain: |
      `TryAdd` добавляет, только если ключа ещё нет. Второй вызов вернул `false` и ничего не изменил.
```

::::

::::part Потокобезопасные коллекции

### Обычные коллекции и потоки

`List<T>`, `Dictionary<K, V>`, `Queue<T>` **не потокобезопасны**. Если один поток добавляет элемент, а другой в это же время читает или тоже добавляет, коллекция может:

- потерять элемент;
- бросить странное исключение («индекс вне диапазона» там, где его быть не может);
- повредить свою внутреннюю структуру. Испорченный `Dictionary` может даже зациклиться навсегда при чтении.

Защитить можно `lock` вокруг каждого обращения. Но для частых случаев в пространстве `System.Collections.Concurrent` есть готовые коллекции, которые сами безопасны для многих потоков и часто работают быстрее одного общего замка:

| Коллекция | Что это |
|---|---|
| `ConcurrentDictionary<K, V>` | словарь |
| `ConcurrentQueue<T>` | очередь (первым пришёл — первым ушёл) |
| `ConcurrentStack<T>` | стек |
| `ConcurrentBag<T>` | неупорядоченный набор |

### Другой стиль методов

Главное отличие — не внутреннее устройство, а **набор методов**. В многопоточном мире нельзя писать «проверил, потом сделал»: между проверкой и действием другой поток успеет всё поменять. Поэтому методы конкурентных коллекций делают проверку и действие **за один вызов**:

```csharp
var queue = new ConcurrentQueue<string>();
queue.Enqueue("задача");

if (queue.TryDequeue(out var job))  // проверка «не пусто» и извлечение — одно действие
    Console.WriteLine(job);
```

Плохо — `if (queue.Count > 0) queue.Dequeue()`: другой поток мог забрать последний элемент между этими строками. Поэтому у `ConcurrentQueue` и нет обычного `Dequeue`, только `TryDequeue`.

### ConcurrentDictionary

Самая востребованная из конкурентных коллекций. Её методы-«атомы»:

- `TryAdd(key, value)` — добавить, если ключа нет;
- `TryGetValue(key, out value)` — прочитать;
- `TryRemove(key, out value)` — удалить и вернуть значение;
- `GetOrAdd(key, factory)` — вернуть значение или создать и добавить;
- `AddOrUpdate(key, addValue, updateFactory)` — добавить или обновить на основе старого значения.

Типичный кэш:

```csharp
private readonly ConcurrentDictionary<int, User> _cache = new();

public User Get(int id) => _cache.GetOrAdd(id, key => LoadUser(key));
```

### Подвох GetOrAdd

`GetOrAdd` гарантирует, что в словаре окажется **одно** значение для ключа. Но **фабрика может вызваться несколько раз**: два потока одновременно не нашли ключ, оба вызвали `LoadUser`, один результат сохранился, второй выброшен. Внутри словаря не держится замок на время фабрики — иначе одна медленная загрузка тормозила бы все остальные ключи.

Если фабрика дорогая или имеет побочные эффекты (запрос к базе, списание денег), хранят `Lazy<T>`:

```csharp
private readonly ConcurrentDictionary<int, Lazy<User>> _cache = new();

public User Get(int id) =>
    _cache.GetOrAdd(id, key => new Lazy<User>(() => LoadUser(key))).Value;
```

Создать лишний объект `Lazy` дёшево, а `LoadUser` выполнится один раз: все потоки получат один и тот же `Lazy` из словаря.

То же с `AddOrUpdate`: функция обновления может вызваться несколько раз, если значение успели поменять. Она должна быть **чистой** — только вычислять новое значение из старого.

```quiz
id: getoradd-lazy
type: choice
prompt: Почему в ConcurrentDictionary кэшируют Lazy<T>, а не сам результат дорогой загрузки?
options:
  - "Фабрика в GetOrAdd может вызваться несколько раз; Lazy гарантирует, что загрузка выполнится один раз"
  - "ConcurrentDictionary не умеет хранить обычные объекты"
  - "Lazy занимает меньше памяти"
  - "Без Lazy GetOrAdd бросает исключение"
answer: 0
explain: |
  Несколько потоков могут одновременно вызвать фабрику для одного ключа. В словарь попадёт один `Lazy`, и его `Value` выполнит загрузку однажды.
variants:
  - prompt: Что гарантирует ConcurrentDictionary.GetOrAdd(key, factory)?
    options:
      - "В словаре для ключа окажется одно значение, но фабрика может вызваться больше одного раза"
      - "Фабрика вызовется ровно один раз для каждого ключа"
      - "На время фабрики весь словарь блокируется"
      - "Фабрика вызывается при каждом обращении, даже если ключ есть"
    answer: 0
    explain: |
      Словарь не держит замок во время фабрики. При одновременных промахах её вызовут несколько потоков, но сохранится одно значение.
```

```quiz
id: add-or-update
type: output
prompt: Что выведет код?
code: |
  using System.Collections.Concurrent;

  var stock = new ConcurrentDictionary<string, int>();
  stock.TryAdd("чай", 10);
  stock.AddOrUpdate("чай", 0, (_, old) => old - 3);
  stock.AddOrUpdate("кофе", 5, (_, old) => old - 3);
  var tea = stock.GetOrAdd("чай", 100);
  Console.WriteLine($"{tea} {stock["кофе"]}");
answer: "7 5"
explain: |
  «чай» уже есть: функция обновления даёт 10 − 3 = 7. «кофе» нет: добавляется значение 5, функция не вызывается. `GetOrAdd` для существующего ключа просто возвращает 7.
```

```quiz
id: try-dequeue
type: find-bug
prompt: Код вызывают из нескольких потоков-обработчиков. Иногда он падает. В какой строке ошибка?
code: |
  private readonly Queue<string> _jobs = new();

  public void Work()
  {
      while (_jobs.Count > 0)
      {
          var job = _jobs.Dequeue();
          Process(job);
      }
  }
answer: [1, 7]
explain: |
  Обычная `Queue` не потокобезопасна, а проверка `Count > 0` и `Dequeue` — два шага: между ними другой поток может забрать последний элемент. Нужна `ConcurrentQueue` (строка 1) и `TryDequeue` вместо `Dequeue` (строка 7).
```

::::

::::part SemaphoreSlim

### Ограничить, а не запретить

`lock` пускает в критическую секцию **одного**. Иногда нужно пустить **несколько, но не больше N**:

- не больше 5 одновременных запросов к внешнему API (у него лимит);
- не больше 10 одновременных загрузок файлов;
- не больше 3 тяжёлых отчётов одновременно.

Для этого есть **семафор** — `SemaphoreSlim`. Он хранит счётчик свободных мест:

- `Wait()` / `await WaitAsync()` — занять место; если мест нет — ждать;
- `Release()` — освободить место.

Аналогия: парковка на 5 мест со шлагбаумом. Табло показывает свободные места. Нет мест — шлагбаум не поднимается, машина ждёт. Кто-то уехал — следующая заезжает.

### Асинхронное ожидание

Главное преимущество `SemaphoreSlim` — метод **`WaitAsync`**. Он ждёт свободное место **без блокировки потока**, через `await`. Поэтому `SemaphoreSlim(1, 1)` — это **асинхронный замок**: то, что нельзя сделать через `lock`, потому что внутри `lock` запрещён `await`.

```csharp
private readonly SemaphoreSlim _gate = new(1, 1);  // одно место

public async Task SaveAsync(string data)
{
    await _gate.WaitAsync();
    try
    {
        await File.AppendAllTextAsync("log.txt", data);  // await внутри можно
    }
    finally
    {
        _gate.Release();                                 // обязательно в finally
    }
}
```

Разберём:

1. `new SemaphoreSlim(1, 1)` — начальное число мест 1, максимум 1.
2. `await WaitAsync()` — занимаем место или асинхронно ждём.
3. Работа — в `try`.
4. `Release()` — в `finally`, чтобы место освободилось даже при исключении. Иначе после первой ошибки семафор навсегда останется занятым.

### Ограничение параллельности

Отправить 1000 запросов, но не больше 5 одновременно:

```csharp
var gate = new SemaphoreSlim(5);

var tasks = urls.Select(async url =>
{
    await gate.WaitAsync();
    try
    {
        return await http.GetStringAsync(url);
    }
    finally
    {
        gate.Release();
    }
});

string[] pages = await Task.WhenAll(tasks);
```

Все 1000 задач стартуют сразу, но 995 из них тут же встают в очередь у семафора. Одновременно работают не больше пяти.

С .NET 6 для этого есть и готовый `Parallel.ForEachAsync(urls, new ParallelOptions { MaxDegreeOfParallelism = 5 }, async (url, ct) => ...)`.

### Важные отличия от lock

- Семафор **не привязан к потоку**: `Release` может вызвать другой поток. Поэтому он работает с `await`, но и ошибиться проще — лишний `Release` увеличит число мест.
- Семафор **не реентерабельный**: если метод под семафором `(1, 1)` вызовет сам себя и снова сделает `WaitAsync`, он будет ждать сам себя вечно.
- `SemaphoreSlim` — `IDisposable`.

```quiz
id: semaphore-limit
type: output
prompt: Что выведет код?
code: |
  var gate = new SemaphoreSlim(2);
  int running = 0, max = 0;
  var tasks = Enumerable.Range(0, 6).Select(async _ =>
  {
      await gate.WaitAsync();
      try
      {
          int now = Interlocked.Increment(ref running);
          lock (gate) max = Math.Max(max, now);
          await Task.Delay(20);
          Interlocked.Decrement(ref running);
      }
      finally
      {
          gate.Release();
      }
  });
  await Task.WhenAll(tasks);
  Console.WriteLine(max);
answer: "2"
explain: |
  Семафор на 2 места пропускает не больше двух задач одновременно. Остальные ждут в `WaitAsync`, пока кто-то не вызовет `Release`.
```

```quiz
id: release-finally
type: find-bug
prompt: После первого исключения в SendAsync все следующие вызовы зависают навсегда. В какой строке нужно исправить?
code: |
  private readonly SemaphoreSlim _gate = new(1, 1);

  public async Task SendSafeAsync(string message)
  {
      await _gate.WaitAsync();
      await SendAsync(message);
      _gate.Release();
  }
answer: [6, 7]
explain: |
  Если `SendAsync` бросит исключение, `Release` в строке 7 не выполнится, и место в семафоре останется занятым навсегда. Строку 6 нужно обернуть в `try`, а `Release` перенести в `finally`.
```

```quiz
id: async-lock
type: choice
prompt: Внутри критической секции нужен await. Чем защитить секцию?
options:
  - "SemaphoreSlim(1, 1) с await WaitAsync() и Release() в finally"
  - "lock — он поддерживает await с C# 10"
  - "volatile-полем"
  - "Interlocked.Increment"
answer: 0
explain: |
  `await` внутри `lock` запрещён. `SemaphoreSlim` с одним местом работает как асинхронный замок: ожидание через `WaitAsync` не блокирует поток.
```

::::

::::part Channel: производитель и потребитель

### Очередь между частями программы

Частая задача: одна часть программы **производит** работу (принимает заказы, читает файлы), а другая её **потребляет** (обрабатывает, сохраняет). Им нужна очередь посередине. Причём:

- потребитель должен **асинхронно ждать**, пока появится работа, а не крутиться в цикле с проверкой `TryDequeue`;
- если производитель быстрее, очередь не должна расти бесконечно.

`ConcurrentQueue` не умеет ждать. Для этого есть **каналы** — `System.Threading.Channels`.

### Как устроен канал

У канала две стороны:

- `channel.Writer` — для производителя: `await WriteAsync(item)`, в конце `Complete()`;
- `channel.Reader` — для потребителя: `await foreach (var item in reader.ReadAllAsync())`.

```csharp
using System.Threading.Channels;

var channel = Channel.CreateUnbounded<int>();

var producer = Task.Run(async () =>
{
    for (int i = 1; i <= 3; i++)
        await channel.Writer.WriteAsync(i);
    channel.Writer.Complete();  // больше ничего не будет
});

await foreach (var n in channel.Reader.ReadAllAsync())  // ждёт новые элементы
    Console.WriteLine(n);

await producer;
```

Разберём:

1. Производитель пишет числа в канал.
2. Потребитель в `await foreach` получает их по мере появления. Если канал пуст — **асинхронно ждёт**, не занимая поток.
3. `Complete()` говорит: «больше элементов не будет». Когда потребитель разберёт всё оставшееся, `await foreach` закончится. Забыли `Complete` — потребитель будет ждать вечно.

Аналогия: конвейерная лента между двумя цехами. Первый цех кладёт детали, второй забирает. Лента пуста — второй цех ждёт. В конце смены первый цех вешает табличку «на сегодня всё».

### Ограниченный канал и обратное давление

`Channel.CreateUnbounded` растёт без предела. Если заказы приходят быстрее, чем обрабатываются, память кончится. Поэтому чаще используют **ограниченный** канал:

```csharp
var channel = Channel.CreateBounded<Order>(new BoundedChannelOptions(100)
{
    FullMode = BoundedChannelFullMode.Wait  // писатель ждёт, если места нет
});
```

Когда в канале 100 элементов, `WriteAsync` производителя **ждёт**, пока потребитель не освободит место. Быстрый производитель сам притормаживает под скорость потребителя. Это называют **обратным давлением** (backpressure). Другие режимы `FullMode` — выбрасывать самые старые или самые новые элементы (подходит, например, для телеметрии, где важны только свежие данные).

### Где применяют

- фоновая обработка в ASP.NET Core: обработчик запроса кладёт задачу в канал и сразу отвечает, а фоновый сервис (`BackgroundService`) читает канал и выполняет;
- конвейеры обработки данных: чтение → преобразование → запись, каждая стадия — своя задача, между стадиями каналы;
- несколько потребителей одного канала — простое распределение работы между обработчиками.

```quiz
id: channel-bounded
type: choice
prompt: Производитель кладёт задачи в канал быстрее, чем потребитель их обрабатывает. Что сделать, чтобы память не росла бесконечно?
options:
  - "Использовать Channel.CreateBounded с режимом Wait: писатель будет ждать свободного места"
  - "Заменить канал на List<T>"
  - "Добавить Thread.Sleep в потребителя"
  - "Вызывать Complete() после каждой записи"
answer: 0
explain: |
  Ограниченный канал с режимом `Wait` создаёт обратное давление: `WriteAsync` ждёт, пока потребитель освободит место. Производитель работает со скоростью потребителя.
variants:
  - prompt: Что такое обратное давление (backpressure) в ограниченном канале?
    options:
      - "Когда канал полон, производитель ждёт и сам замедляется до скорости потребителя"
      - "Потребитель отправляет данные обратно производителю"
      - "Канал удаляет все элементы при переполнении"
      - "Производитель получает исключение и останавливается навсегда"
    answer: 0
    explain: |
      В режиме `Wait` запись в полный канал асинхронно ждёт свободного места. Так быстрая сторона не заваливает медленную.
```

```quiz
id: channel-complete
type: choice
prompt: "Потребитель читает канал через `await foreach (var x in reader.ReadAllAsync())`, а цикл никогда не заканчивается, хотя все элементы обработаны. Почему?"
options:
  - "Производитель не вызвал Writer.Complete(), и потребитель ждёт новых элементов"
  - "ReadAllAsync читает элементы по кругу"
  - "В канале обязательно должен остаться один элемент"
  - "await foreach по каналу всегда бесконечен"
answer: 0
explain: |
  Канал не знает, что элементов больше не будет, пока писатель не вызовет `Complete()`. До этого пустой канал означает «подожди».
```

```quiz
id: channel-vs-queue
type: choice
prompt: Чем Channel удобнее ConcurrentQueue для связки производитель — потребитель?
options:
  - "Потребитель может асинхронно ждать новый элемент, а ограниченный канал сдерживает производителя"
  - "Channel быстрее хранит элементы в памяти"
  - "ConcurrentQueue не потокобезопасна"
  - "Channel сохраняет элементы на диск"
answer: 0
explain: |
  У `ConcurrentQueue` есть только `TryDequeue`: потребителю пришлось бы опрашивать её в цикле. Канал даёт `await ReadAsync`/`ReadAllAsync` и обратное давление.
```

:::level middle

### Несколько потребителей

Один канал могут читать несколько потребителей одновременно: каждый элемент достанется **одному** из них. Так распределяют работу между N обработчиками:

```csharp
var workers = Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
{
    await foreach (var job in channel.Reader.ReadAllAsync(token))
        await HandleAsync(job, token);
})).ToArray();
```

Опции `SingleReader = true` и `SingleWriter = true` позволяют каналу использовать более быструю реализацию, если сторона действительно одна.

### Ошибки в конвейере

Если производитель упал, он должен вызвать `Writer.Complete(exception)`. Тогда потребитель после разбора оставшегося получит это исключение и не будет ждать вечно. Потребитель, в свою очередь, должен уметь пережить ошибку одного элемента, иначе весь конвейер встанет.

### Когда это уже не очередь в памяти

Канал живёт в памяти одного процесса: перезапуск — и необработанные элементы потеряны. Для задач, которые нельзя терять, или для обмена между сервисами используют внешние брокеры сообщений (RabbitMQ, Kafka) — у них хранение на диске и подтверждения доставки.

```quiz
id: channel-memory
type: choice
level: middle
prompt: Заказы складываются в Channel и обрабатываются фоновым сервисом. Что будет с необработанными заказами при перезапуске приложения?
options:
  - "Они потеряются: канал хранит элементы только в памяти процесса"
  - "Они сохранятся на диск автоматически"
  - "Канал отправит их в базу данных"
  - "Приложение не перезапустится, пока канал не опустеет"
answer: 0
explain: |
  Канал — очередь в памяти. Для работы, которую нельзя потерять, нужна надёжная очередь: таблица в базе или брокер сообщений.
```

:::

::::

::::practice

```quiz
id: throttle-task
type: code
lang: csharp
prompt: |
  Допишите метод `MapLimitedAsync`: он вызывает асинхронную функцию `work` для каждого элемента списка и возвращает результаты в исходном порядке. Одновременно должно выполняться не больше `limit` вызовов — используйте `SemaphoreSlim` и не забудьте `Release` в `finally`.
starter: |
  public static class Throttle
  {
      public static async Task<List<TOut>> MapLimitedAsync<TIn, TOut>(List<TIn> items, int limit, Func<TIn, Task<TOut>> work)
      {
      }
  }
tests: |
  int running = 0, max = 0;
  async Task<int> Square(int x)
  {
      running++;
      max = Math.Max(max, running);
      await Task.Delay(10);
      running--;
      if (x < 0) throw new ArgumentException();
      return x * x;
  }
  var r = await Throttle.MapLimitedAsync(Enumerable.Range(1, 10).ToList(), 3, Square);
  Assert.Equal(new List<int> { 1, 4, 9, 16, 25, 36, 49, 64, 81, 100 }, r);
  Assert.Equal(3, max);
  max = 0;
  await Assert.ThrowsAsync<ArgumentException>(() => Throttle.MapLimitedAsync(new List<int> { 1, -1, 2, 3 }, 1, Square));
  var after = await Throttle.MapLimitedAsync(new List<int> { 2, 3 }, 1, Square);
  Assert.Equal(new List<int> { 4, 9 }, after);
solution: |
  public static class Throttle
  {
      public static async Task<List<TOut>> MapLimitedAsync<TIn, TOut>(List<TIn> items, int limit, Func<TIn, Task<TOut>> work)
      {
          using var gate = new SemaphoreSlim(limit);
          var tasks = items.Select(async item =>
          {
              await gate.WaitAsync();
              try
              {
                  return await work(item);
              }
              finally
              {
                  gate.Release();
              }
          }).ToList();

          return (await Task.WhenAll(tasks)).ToList();
      }
  }
explain: |
  Все задачи создаются сразу, но каждая сначала ждёт место в семафоре. `WhenAll` сохраняет порядок результатов. `Release` в `finally` возвращает место даже при исключении, иначе следующие элементы ждали бы вечно.
variants:
  - prompt: |
      Допишите класс `SerialLog`: метод `WriteAsync(line)` асинхронно дописывает строку через функцию `append`, переданную в конструктор. Вызовы `append` не должны пересекаться во времени (асинхронный замок на `SemaphoreSlim(1, 1)`), а ошибка в одном вызове не должна блокировать следующие.
    starter: |
      public class SerialLog(Func<string, Task> append)
      {
          private readonly SemaphoreSlim _gate = new(1, 1);

          public async Task WriteAsync(string line)
          {
          }
      }
    tests: |
      int inside = 0, maxInside = 0;
      var lines = new List<string>();
      async Task Append(string s)
      {
          inside++;
          maxInside = Math.Max(maxInside, inside);
          await Task.Delay(5);
          inside--;
          if (s == "плохая") throw new IOException();
          lines.Add(s);
      }
      var log = new SerialLog(Append);
      await Task.WhenAll(Enumerable.Range(0, 5).Select(i => log.WriteAsync("строка " + i)));
      Assert.Equal(1, maxInside);
      Assert.Equal(5, lines.Count);
      await Assert.ThrowsAsync<IOException>(() => log.WriteAsync("плохая"));
      await log.WriteAsync("после ошибки");
      Assert.Equal("после ошибки", lines[^1]);
    solution: |
      public class SerialLog(Func<string, Task> append)
      {
          private readonly SemaphoreSlim _gate = new(1, 1);

          public async Task WriteAsync(string line)
          {
              await _gate.WaitAsync();
              try
              {
                  await append(line);
              }
              finally
              {
                  _gate.Release();
              }
          }
      }
    explain: |
      Семафор с одним местом пускает к `append` только одну операцию. `finally` гарантирует, что после исключения место освободится и следующая запись не зависнет.
```

```quiz
id: word-count-task
type: code
lang: csharp
prompt: |
  Допишите метод `CountWordsAsync`: он обрабатывает все тексты **одновременно** (через `Task.Run` для каждого текста) и складывает частоты слов в общий `ConcurrentDictionary`. Слова разделены пробелами, регистр не важен (приводите к нижнему регистру через `ToLowerInvariant`). Верните словарь.
starter: |
  using System.Collections.Concurrent;

  public static class Words
  {
      public static async Task<ConcurrentDictionary<string, int>> CountWordsAsync(List<string> texts)
      {
      }
  }
tests: |
  var d = await Words.CountWordsAsync(new List<string> { "Кот и пёс", "кот спит", "и снова КОТ" });
  Assert.Equal(3, d["кот"]);
  Assert.Equal(2, d["и"]);
  Assert.Equal(1, d["пёс"]);
  Assert.Equal(5, d.Count);
  var many = Enumerable.Repeat("a b", 200).ToList();
  var m = await Words.CountWordsAsync(many);
  Assert.Equal(200, m["a"]);
solution: |
  using System.Collections.Concurrent;

  public static class Words
  {
      public static async Task<ConcurrentDictionary<string, int>> CountWordsAsync(List<string> texts)
      {
          var counts = new ConcurrentDictionary<string, int>();
          var tasks = texts.Select(text => Task.Run(() =>
          {
              foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                  counts.AddOrUpdate(word.ToLowerInvariant(), 1, (_, old) => old + 1);
          }));
          await Task.WhenAll(tasks);
          return counts;
      }
  }
explain: |
  `AddOrUpdate` атомарно добавляет или увеличивает счётчик, даже если несколько задач встретили одно слово одновременно. С обычным `Dictionary` и `counts[w]++` слова терялись бы. Функция обновления чистая — её повторный вызов безопасен.
```

::::

::::traps

- **Обычные коллекции не потокобезопасны.** Одновременная запись может испортить даже `Dictionary`.
- **В конкурентных коллекциях не пишут «проверить, потом действовать».** Только `TryAdd`, `TryDequeue`, `GetOrAdd`, `AddOrUpdate`.
- **Фабрика `GetOrAdd` и функция `AddOrUpdate` могут вызваться несколько раз.** Дорогое — через `Lazy<T>`, обновление — чистая функция.
- **`Release` семафора — всегда в `finally`.**
- **`SemaphoreSlim` не реентерабельный** и не привязан к потоку: лишний `Release` добавит место.
- **Забыли `Writer.Complete()`** — потребитель канала ждёт вечно.
- **Неограниченный канал** может съесть всю память; обычно нужен `CreateBounded`.

::::

::::summary

```quiz
id: concurrent-recall
type: recall
prompt: Какие инструменты .NET помогают работать с данными из нескольких потоков и задач, и как ими пользоваться правильно?
answer: |
  **Конкурентные коллекции** (`System.Collections.Concurrent`): `ConcurrentDictionary`, `ConcurrentQueue`, `ConcurrentStack`, `ConcurrentBag`. Методы делают проверку и действие за один вызов: `TryAdd`, `TryGetValue`, `TryRemove`, `TryDequeue`, `GetOrAdd`, `AddOrUpdate`. Фабрика `GetOrAdd` может вызваться несколько раз → `Lazy<T>`; функция обновления — чистая.
  **SemaphoreSlim:** счётчик мест; `await WaitAsync()` и `Release()` в `finally`. `(1, 1)` — асинхронный замок (внутри можно `await`). `(N)` — ограничение параллельности, например запросов к API; есть `Parallel.ForEachAsync` с `MaxDegreeOfParallelism`. Не реентерабельный, не привязан к потоку.
  **Channel:** очередь производитель — потребитель. `Writer.WriteAsync`, `Writer.Complete()`, `Reader.ReadAllAsync()` с асинхронным ожиданием. `CreateBounded` + `FullMode.Wait` — обратное давление. Применяют для фоновой обработки и конвейеров.
  **Middle:** несколько потребителей одного канала, `SingleReader/SingleWriter`, `Complete(exception)`; канал в памяти теряет данные при перезапуске — для надёжности брокеры.
```

::::

::::test

```quiz
id: test-list-threads
type: choice
part: "Потокобезопасные коллекции"
prompt: Что может случиться, если несколько потоков одновременно добавляют элементы в обычный List<T>?
options:
  - "Элементы могут потеряться или возникнуть неожиданное исключение"
  - "Ничего, List<T> потокобезопасен"
  - "Добавление станет медленнее, но всё сохранится"
  - "Ошибка компиляции"
answer: 0
explain: |
  Добавление в список — несколько шагов: проверка места, запись, увеличение `Count`. Потоки перемешивают их и портят данные.
```

```quiz
id: test-no-dequeue
type: choice
part: "Потокобезопасные коллекции"
prompt: Почему у ConcurrentQueue нет обычного метода Dequeue, только TryDequeue?
options:
  - "Проверка «не пусто» и извлечение должны быть одним действием, иначе между ними вмешается другой поток"
  - "Dequeue работает слишком медленно"
  - "ConcurrentQueue не умеет удалять элементы"
  - "Dequeue есть, но называется Pop"
answer: 0
explain: |
  В многопоточном коде `Count > 0` может стать неправдой сразу после проверки. `TryDequeue` проверяет и извлекает атомарно.
```

```quiz
id: test-getoradd-count
type: output
part: "Потокобезопасные коллекции"
prompt: Что выведет код?
code: |
  using System.Collections.Concurrent;

  var cache = new ConcurrentDictionary<int, string>();
  int calls = 0;
  string Make(int k) { calls++; return "v" + k; }
  cache.GetOrAdd(1, Make);
  cache.GetOrAdd(1, Make);
  cache.GetOrAdd(2, Make);
  Console.WriteLine($"{calls} {cache.Count}");
answer: "2 2"
explain: |
  В одном потоке фабрика вызывается только при промахе: для ключа 1 один раз, для ключа 2 — один раз. Второй вызов для 1 возвращает уже сохранённое значение.
```

```quiz
id: test-addorupdate-pure
type: choice
part: "Потокобезопасные коллекции"
prompt: "Почему в функции обновления `AddOrUpdate` нельзя, например, отправлять письмо?"
options:
  - "Функция может вызваться несколько раз, если значение успели изменить другие потоки"
  - "В функции обновления запрещены вызовы методов"
  - "Функция обновления выполняется только при компиляции"
  - "AddOrUpdate блокирует весь словарь на время функции"
answer: 0
explain: |
  `AddOrUpdate` вычисляет новое значение и пытается записать его, только если старое не изменилось. Иначе вычисляет заново. Побочные эффекты повторятся.
```

```quiz
id: test-semaphore-what
type: choice
part: "SemaphoreSlim"
prompt: Что делает new SemaphoreSlim(3)?
options:
  - "Пропускает в защищённый участок не больше трёх участников одновременно"
  - "Создаёт три потока"
  - "Повторяет операцию три раза"
  - "Ждёт три секунды"
answer: 0
explain: |
  Семафор хранит счётчик свободных мест. `WaitAsync` занимает место, `Release` освобождает. Четвёртый ждёт, пока кто-то не выйдет.
```

```quiz
id: test-semaphore-await
type: choice
part: "SemaphoreSlim"
prompt: Чем SemaphoreSlim(1, 1) лучше lock в асинхронном коде?
options:
  - "Его можно ждать через await WaitAsync() без блокировки потока, и внутри разрешён await"
  - "Он быстрее lock во всех случаях"
  - "Он автоматически освобождается без Release"
  - "Он реентерабельный"
answer: 0
explain: |
  `lock` блокирует поток и не допускает `await` внутри. `WaitAsync` ждёт асинхронно. Освобождать его нужно вручную, и он не реентерабельный.
```

```quiz
id: test-semaphore-reentrant
type: choice
part: "SemaphoreSlim"
prompt: Метод под SemaphoreSlim(1, 1) внутри вызывает сам себя, и вложенный вызов тоже делает await WaitAsync(). Что произойдёт?
options:
  - "Вложенный вызов будет ждать вечно: семафор не реентерабельный, место занято внешним вызовом"
  - "Вложенный вызов пройдёт, потому что это тот же поток"
  - "Семафор автоматически увеличит число мест"
  - "Будет ошибка компиляции"
answer: 0
explain: |
  Семафор не знает, кто занял место. Внешний вызов ждёт вложенный, а вложенный ждёт место, которое держит внешний.
```

```quiz
id: test-throttle-why
type: choice
part: "SemaphoreSlim"
prompt: Внешний API разрешает не больше 10 одновременных запросов, а нужно отправить 500. Как правильно?
options:
  - "Запустить все задачи, но внутри каждой ждать SemaphoreSlim(10) перед запросом"
  - "Отправить все 500 одновременно через Task.WhenAll"
  - "Отправлять строго по одному"
  - "Создать 10 потоков через new Thread"
answer: 0
explain: |
  Семафор держит не больше 10 запросов в работе, остальные асинхронно ждут. По одному — слишком медленно, все сразу — нарушение лимита.
```

```quiz
id: test-channel-sides
type: choice
part: "Channel: производитель и потребитель"
prompt: Какие части есть у Channel<T>?
options:
  - "Writer для производителя и Reader для потребителя"
  - "Head и Tail"
  - "Input и Output, оба для записи"
  - "Только Reader"
answer: 0
explain: |
  Производитель пишет через `Writer.WriteAsync` и завершает `Complete()`, потребитель читает через `Reader.ReadAsync` или `ReadAllAsync`.
```

```quiz
id: test-channel-wait
type: choice
part: "Channel: производитель и потребитель"
prompt: Что делает потребитель, когда канал пуст, но Complete() ещё не вызван?
options:
  - "Асинхронно ждёт новый элемент, не занимая поток"
  - "Сразу завершает await foreach"
  - "Крутится в цикле, проверяя канал"
  - "Бросает исключение"
answer: 0
explain: |
  Пустой незавершённый канал означает «элементы ещё будут». `ReadAllAsync` ждёт через `await`.
```

```quiz
id: test-full-mode
type: choice
part: "Channel: производитель и потребитель"
prompt: "Что происходит в `Channel.CreateBounded(new BoundedChannelOptions(10) { FullMode = BoundedChannelFullMode.Wait })`, когда в канале уже 10 элементов?"
options:
  - "WriteAsync производителя ждёт, пока потребитель освободит место"
  - "Самый старый элемент удаляется"
  - "Канал увеличивается до 20"
  - "WriteAsync бросает исключение"
answer: 0
explain: |
  Режим `Wait` — обратное давление. Режимы `DropOldest`, `DropNewest`, `DropWrite` выбрасывают элементы вместо ожидания.
```

```quiz
id: test-multi-consumers
type: choice
part: "Channel: производитель и потребитель"
level: middle
prompt: Четыре потребителя читают один канал через ReadAllAsync. Сколько из них получат каждый элемент?
options:
  - "Ровно один"
  - "Все четыре"
  - "Первые два"
  - "Ни один, канал нельзя читать из нескольких мест"
answer: 0
explain: |
  Канал — очередь: прочитанный элемент из неё уходит. Поэтому несколько потребителей делят работу между собой.
```

```quiz
id: test-complete-exception
type: choice
part: "Channel: производитель и потребитель"
level: middle
prompt: Производитель упал с ошибкой. Как сообщить об этом потребителю канала?
options:
  - "Вызвать Writer.Complete(exception): потребитель получит исключение после разбора оставшихся элементов"
  - "Ничего не делать, канал сам узнает"
  - "Записать в канал null"
  - "Вызвать Reader.Complete()"
answer: 0
explain: |
  Иначе потребитель будет вечно ждать элементов, которых не будет. `Complete(exception)` закрывает канал и передаёт ошибку.
```

::::
