---
id: aspnet.infra.background
title: Фоновые задачи
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 3
requires: [aspnet.infra.logging, csharp.async.cancellation]
quickCheck: [hosted-lifetime, execute-exception, scope-in-worker, lost-queue]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-email
type: choice
prompt: При регистрации сервер отправляет письмо, и почтовый сервер отвечает 5 секунд. Пользователь всё это время ждёт ответа на запрос. Как улучшить?
options:
  - "Ответить сразу, а письмо отправить в фоне, отдельно от обработки запроса"
  - "Увеличить таймаут в браузере"
  - "Отправлять письмо дважды, чтобы быстрее дошло"
  - "Никак, письмо — часть регистрации"
answer: 0
explain: |
  Работа, результат которой не нужен в ответе, выносится из запроса: в очередь, которую разбирает фоновая задача.
```

::::

::::part IHostedService и BackgroundService

### Где выполнять работу вне запросов

Некоторые задачи не привязаны к HTTP-запросам: раз в минуту чистить устаревшие корзины, разбирать очередь писем, синхронизировать курсы валют. Их выполняют **фоновые службы**, которые запускает тот же хост, что и веб-сервер.

### IHostedService

```csharp
public interface IHostedService
{
    Task StartAsync(CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
}

builder.Services.AddHostedService<CartCleaner>();
```

Хост вызывает `StartAsync` каждой службы при запуске приложения и `StopAsync` при остановке. `AddHostedService` регистрирует службу как **singleton**.

`StartAsync` должен быстро вернуть управление: пока он не завершился, приложение не считается запущенным. Долгую работу в нём делать нельзя.

### BackgroundService

Для «бесконечной» работы есть базовый класс `BackgroundService`. Достаточно переопределить один метод:

```csharp
public sealed class CartCleaner(ILogger<CartCleaner> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await CleanAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Cart cleanup failed");
            }
        }
    }
}
```

- `ExecuteAsync` запускается при старте и работает, пока приложение живо.
- `stoppingToken` отменяется при остановке приложения — цикл должен на это реагировать.
- `PeriodicTimer` ждёт следующего тика асинхронно, не занимая поток, и бросает `OperationCanceledException` при отмене токена.

### Что будет при исключении

Если исключение вылетает из `ExecuteAsync`, служба умирает. С .NET 6 по умолчанию хост при этом **останавливает всё приложение** (`BackgroundServiceExceptionBehavior.StopHost`) — лучше упасть заметно, чем тихо перестать работать. Поэтому ошибки одной итерации ловят внутри цикла, логируют и продолжают.

### Остановка

При остановке (Ctrl+C, `SIGTERM` из Docker или Kubernetes) хост отменяет `stoppingToken` и ждёт завершения служб — по умолчанию до 30 секунд (`HostOptions.ShutdownTimeout`). Служба должна за это время закончить текущую единицу работы и выйти. Не успела — процесс завершится, и работа оборвётся на полпути.

```quiz
id: hosted-lifetime
type: choice
prompt: С каким временем жизни AddHostedService регистрирует фоновую службу?
options:
  - "Singleton — один экземпляр на всё время работы приложения"
  - "Scoped"
  - "Transient"
  - "Новый экземпляр на каждый тик таймера"
answer: 0
explain: |
  Служба создаётся при запуске и живёт до остановки приложения. Поэтому внедрять в неё scoped-сервисы напрямую нельзя.
variants:
  - prompt: Что произойдёт, если в StartAsync своей реализации IHostedService запустить цикл обработки очереди и ждать его завершения?
    options:
      - "Приложение не завершит запуск: хост ждёт, пока StartAsync вернёт управление"
      - "Цикл автоматически уйдёт в фоновый поток"
      - "Хост вызовет StopAsync через 30 секунд"
      - "Ничего особенного, так и задумано"
    explain: |
      `StartAsync` должен быстро вернуть управление. Долгую работу запускают в `ExecuteAsync` у `BackgroundService`.
```

```quiz
id: execute-exception
type: choice
prompt: "В .NET 8 из ExecuteAsync фоновой службы вылетело необработанное исключение. Что произойдёт по умолчанию?"
options:
  - "Исключение запишется в журнал, и хост остановит приложение"
  - "Служба тихо перестанет работать, приложение продолжит"
  - "Служба перезапустится автоматически"
  - "Исключение будет проигнорировано, цикл продолжится"
answer: 0
explain: |
  Поведение по умолчанию — `StopHost`. Ошибки отдельной итерации нужно ловить внутри цикла.
variants:
  - prompt: Почему в цикле фоновой службы ошибку итерации ловят и логируют, а не дают ей вылететь из ExecuteAsync?
    options:
      - "Иначе из-за одной неудачной итерации хост остановит всё приложение"
      - "Иначе компилятор выдаст предупреждение"
      - "Исключения в фоне не логируются вообще"
      - "Чтобы StopAsync вызывался чаще"
    explain: |
      Исключение из `ExecuteAsync` по умолчанию останавливает хост. Сбой одной итерации (недоступная сеть) не должен ронять веб-приложение.
```

::::

::::part Сервисы внутри фоновой задачи

### Проблема

Фоновая служба — singleton. А `DbContext` и многие другие сервисы — scoped. Внедрить `AppDbContext` в конструктор службы — та самая захваченная зависимость: один контекст на всё время жизни приложения, с бесконечно растущим кэшем отслеживания.

### Своя область на итерацию

Служба получает `IServiceScopeFactory` и создаёт область на каждую единицу работы:

```csharp
public sealed class CartCleaner(IServiceScopeFactory scopes) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Carts
                .Where(c => c.UpdatedAt < DateTime.UtcNow.AddDays(-7))
                .ExecuteDeleteAsync(stoppingToken);
        }  // область закрыта — контекст освобождён
    }
}
```

Область в фоне играет ту же роль, что HTTP-запрос: свои экземпляры scoped-сервисов на одну единицу работы, освобождаемые в конце.

### Токен отмены — дальше по цепочке

`stoppingToken` передают во все асинхронные вызовы: запросы к базе, HTTP-запросы, задержки. Тогда остановка приложения прервёт ожидание, а не будет ждать, пока долгий запрос завершится сам.

```quiz
id: scope-in-worker
type: choice
prompt: Фоновой службе нужен AppDbContext (scoped). Как правильно его получить?
options:
  - "Внедрить IServiceScopeFactory и создавать область с контекстом на каждую итерацию"
  - "Внедрить AppDbContext в конструктор службы"
  - "Создать один static AppDbContext"
  - "Зарегистрировать AppDbContext как singleton"
answer: 0
explain: |
  Служба живёт всё время работы приложения. Контекст из конструктора стал бы захваченной зависимостью, а область на итерацию даёт свежий контекст и освобождает его.
variants:
  - prompt: "Фоновая служба получила AppDbContext через конструктор и работает уже неделю. Что с ней не так?"
    options:
      - "Один контекст на всё время жизни: кэш отслеживания растёт, а в Development контейнер вообще не даст так сделать"
      - "Всё нормально, контекст можно держать сколько угодно"
      - "Контекст сам закроется через час"
      - "Контекст будет пересоздаваться на каждый запрос"
    explain: |
      Это захваченная зависимость. Правильно — `IServiceScopeFactory` и область на итерацию.
```

```quiz
id: pass-token
type: choice
prompt: Зачем передавать stoppingToken в вызовы базы данных и HTTP-клиента внутри фоновой службы?
options:
  - "Чтобы остановка приложения прерывала долгие ожидания, а не ждала их естественного окончания"
  - "Чтобы запросы выполнялись быстрее"
  - "Это требуется для авторизации"
  - "Без токена запросы не компилируются"
answer: 0
explain: |
  Хост ждёт остановки служб ограниченное время. Токен позволяет быстро прервать ожидание и выйти.
```

::::

::::part Очереди и надёжность

### Очередь в памяти

Типичный приём: обработчик запроса кладёт задание в очередь в памяти (`Channel<T>`) и сразу отвечает, а фоновая служба разбирает очередь:

```csharp
// в обработчике запроса
await emailQueue.Writer.WriteAsync(new WelcomeEmail(user.Id), ct);
return Results.Accepted();

// в фоновой службе
await foreach (var job in emailQueue.Reader.ReadAllAsync(stoppingToken))
    await sender.SendAsync(job, stoppingToken);
```

Очередь должна быть **ограниченной** (bounded): если задания приходят быстрее, чем обрабатываются, неограниченная очередь съест всю память.

### Чем плоха очередь в памяти

Задания живут в процессе. Перезапуск приложения (деплой, падение, масштабирование) — и всё, что не успели обработать, **потеряно**. Для писем со ссылкой «восстановить пароль» это неприемлемо.

Надёжные варианты:

- **таблица заданий в базе**: задание сохраняется в той же транзакции, что и данные, а служба выбирает и помечает выполненные (паттерн outbox);
- **библиотеки** Hangfire, Quartz.NET — хранят задания в базе, повторяют неудачные, показывают панель;
- **брокер сообщений** (RabbitMQ, Kafka) — когда задания обрабатывает другой сервис.

### Повторы

Внешний сервис недоступен — задание не выбрасывают, а повторяют с растущей паузой (1 с, 2 с, 4 с…), чтобы не добивать и без того упавший сервис. После нескольких неудач задание откладывают в «мёртвую» очередь (dead letter) для разбора человеком.

Раз задание может выполниться дважды (упали после отправки письма, но до пометки «готово»), обработчик делают **идемпотентным**: повторное выполнение не должно отправить второе письмо или списать деньги второй раз.

:::level middle

### Несколько экземпляров приложения

Приложение запущено в трёх экземплярах за балансировщиком — каждый запустит свою `CartCleaner`, и чистка пойдёт трижды. Варианты:

- **распределённая блокировка**: экземпляр выполняет работу, только если захватил блокировку (например, `pg_try_advisory_lock` в PostgreSQL);
- **выбор заданий с `FOR UPDATE SKIP LOCKED`**: каждый экземпляр берёт свои строки из таблицы заданий, не мешая другим;
- **отдельный процесс-воркер** (Worker Service) для фоновой работы, запущенный в одном экземпляре.

### Синхронный код в начале ExecuteAsync

`BackgroundService.StartAsync` вызывает `ExecuteAsync` и возвращает управление, когда тот дойдёт до первого настоящего `await`. Тяжёлый синхронный код до него задержит запуск всего приложения. Если такой код есть, в начало ставят `await Task.Yield();`.

```quiz
id: multi-instance
type: choice
prompt: Приложение с фоновой службой рассылки отчётов масштабировали до трёх экземпляров. Какая проблема появится?
options:
  - "Каждый экземпляр запустит свою службу — отчёты уйдут трижды, если не координировать экземпляры"
  - "Службы перестанут запускаться"
  - "Хост сам выберет один экземпляр для фоновых служб"
  - "Никакой, фоновые службы общие для всех экземпляров"
answer: 0
explain: |
  Фоновая служба — часть каждого процесса. Нужна координация: распределённая блокировка, разбор таблицы заданий со `SKIP LOCKED` или отдельный воркер.
```

:::

```quiz
id: lost-queue
type: choice
prompt: Задания на отправку писем хранятся в очереди в памяти процесса. Что произойдёт с необработанными заданиями при деплое новой версии?
options:
  - "Они потеряются вместе с процессом"
  - "Новая версия получит их автоматически"
  - "Они сохранятся в appsettings.json"
  - "Хост отправит их перед остановкой без ограничений по времени"
answer: 0
explain: |
  Очередь в памяти живёт только в процессе. Для важных заданий нужна таблица в базе, Hangfire/Quartz или брокер сообщений.
variants:
  - prompt: Почему очередь заданий в памяти делают ограниченной (bounded)?
    options:
      - "Если задания приходят быстрее, чем обрабатываются, неограниченная очередь займёт всю память"
      - "Ограниченная очередь работает без блокировок"
      - "Неограниченные очереди не поддерживают async"
      - "Чтобы задания не терялись при перезапуске"
    explain: |
      Ограничение — защита от перегрузки: при заполнении очереди пишущий ждёт или получает отказ.
```

```quiz
id: idempotent-job
type: choice
prompt: Фоновая служба отправила письмо и упала, не успев пометить задание выполненным. После перезапуска задание выполнится снова. Как избежать второго письма?
options:
  - "Сделать обработчик идемпотентным: перед отправкой проверять, не отправлено ли уже письмо по этому заданию"
  - "Отключить повторы совсем"
  - "Увеличить таймаут остановки"
  - "Логировать отправку на уровне Critical"
answer: 0
explain: |
  Повторное выполнение при сбоях неизбежно. Защита — идемпотентность: повтор не меняет результат.
```

::::

::::practice

```quiz
id: worker-task
type: code
lang: csharp
prompt: |
  Допишите `PollingWorker.ExecuteAsync` — цикл фоновой службы. Пока `stoppingToken` не отменён: вызвать `tick(stoppingToken)`; успех — записать в `log` строку `"tick ok"`; исключение — записать `"tick failed: <сообщение>"` и продолжить. Затем `delay(stoppingToken)`. Если `tick` или `delay` бросили `OperationCanceledException` при отменённом `stoppingToken` — выйти из цикла без записи об ошибке. После цикла записать `"stopped"`.
starter: |
  public static class PollingWorker
  {
      public static async Task ExecuteAsync(
          Func<CancellationToken, Task> tick,
          Func<CancellationToken, Task> delay,
          List<string> log,
          CancellationToken stoppingToken)
      {
      }
  }
tests: |
  Task Delay(CancellationToken ct) => ct.IsCancellationRequested ? Task.FromCanceled(ct) : Task.CompletedTask;

  var cts = new CancellationTokenSource();
  int calls = 0;
  Task Tick(CancellationToken ct)
  {
      calls++;
      if (calls == 2) throw new InvalidOperationException("db down");
      if (calls == 3) cts.Cancel();
      return Task.CompletedTask;
  }
  var log = new List<string>();
  await PollingWorker.ExecuteAsync(Tick, Delay, log, cts.Token);
  Assert.Equal(new List<string> { "tick ok", "tick failed: db down", "tick ok", "stopped" }, log);

  var cts2 = new CancellationTokenSource();
  Task Slow(CancellationToken ct)
  {
      cts2.Cancel();
      ct.ThrowIfCancellationRequested();
      return Task.CompletedTask;
  }
  var log2 = new List<string>();
  await PollingWorker.ExecuteAsync(Slow, Delay, log2, cts2.Token);
  Assert.Equal(new List<string> { "stopped" }, log2);

  var log3 = new List<string>();
  await PollingWorker.ExecuteAsync(Tick, Delay, log3, new CancellationToken(true));
  Assert.Equal(new List<string> { "stopped" }, log3);
solution: |
  public static class PollingWorker
  {
      public static async Task ExecuteAsync(
          Func<CancellationToken, Task> tick,
          Func<CancellationToken, Task> delay,
          List<string> log,
          CancellationToken stoppingToken)
      {
          while (!stoppingToken.IsCancellationRequested)
          {
              try
              {
                  await tick(stoppingToken);
                  log.Add("tick ok");
              }
              catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
              {
                  break;
              }
              catch (Exception ex)
              {
                  log.Add("tick failed: " + ex.Message);
              }

              try
              {
                  await delay(stoppingToken);
              }
              catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
              {
                  break;
              }
          }
          log.Add("stopped");
      }
  }
explain: |
  Ошибка одной итерации логируется и не убивает службу, а отмена при остановке — нормальный выход, а не ошибка. Фильтр `when (stoppingToken.IsCancellationRequested)` отличает остановку приложения от таймаута внутри итерации: тот тоже бросает `OperationCanceledException`, но должен считаться обычным сбоем.
variants:
  - prompt: |
      Допишите `ScopedRunner.Run` — модель фоновой службы, которая создаёт область на каждую итерацию. Для `i` от 1 до `iterations`: создать область `createScope(i)`, выполнить `work(scope)`, записать в `log` `"ok <i>"`; если `work` бросил исключение — записать `"failed <i>: <сообщение>"` и продолжить. Область освобождается (`Dispose`) после каждой итерации — и при успехе, и при ошибке.
    starter: |
      public class FakeScope : IDisposable
      {
          public int Id { get; }
          public bool Disposed { get; private set; }
          public FakeScope(int id) => Id = id;
          public void Dispose() => Disposed = true;
      }

      public static class ScopedRunner
      {
          public static void Run(int iterations, Func<int, FakeScope> createScope, Action<FakeScope> work, List<string> log)
          {
          }
      }
    tests: |
      var scopes = new List<FakeScope>();
      FakeScope Create(int i)
      {
          var s = new FakeScope(i);
          scopes.Add(s);
          return s;
      }
      var seenOpen = new List<bool>();
      void Work(FakeScope s)
      {
          seenOpen.Add(!s.Disposed);
          if (s.Id == 2) throw new TimeoutException("smtp timeout");
      }
      var log = new List<string>();
      ScopedRunner.Run(3, Create, Work, log);
      Assert.Equal(new List<string> { "ok 1", "failed 2: smtp timeout", "ok 3" }, log);
      Assert.Equal(3, scopes.Count);
      Assert.True(scopes.All(s => s.Disposed));
      Assert.True(seenOpen.All(open => open));
      Assert.Equal(new List<int> { 1, 2, 3 }, scopes.Select(s => s.Id).ToList());
    solution: |
      public class FakeScope : IDisposable
      {
          public int Id { get; }
          public bool Disposed { get; private set; }
          public FakeScope(int id) => Id = id;
          public void Dispose() => Disposed = true;
      }

      public static class ScopedRunner
      {
          public static void Run(int iterations, Func<int, FakeScope> createScope, Action<FakeScope> work, List<string> log)
          {
              for (int i = 1; i <= iterations; i++)
              {
                  using var scope = createScope(i);
                  try
                  {
                      work(scope);
                      log.Add($"ok {i}");
                  }
                  catch (Exception ex)
                  {
                      log.Add($"failed {i}: {ex.Message}");
                  }
              }
          }
      }
    explain: |
      `using` внутри цикла освобождает область в конце каждой итерации, даже если работа упала. Так scoped-сервисы (`DbContext`) живут ровно одну единицу работы, как в HTTP-запросе.
```

```quiz
id: queue-task
type: code
lang: csharp
prompt: |
  Допишите `WorkQueue` — ограниченную очередь заданий. `TryEnqueue(item)` добавляет задание в конец и возвращает `true`; если в очереди уже `capacity` заданий — возвращает `false`. `DrainAsync(handler, ct)` обрабатывает задания по порядку, пока очередь не пуста и `ct` не отменён, и возвращает число успешно обработанных. Задание удаляется из очереди только после успешной обработки. Если `handler` бросил `OperationCanceledException` при отменённом `ct` — обработка останавливается, задание остаётся в очереди. Любое другое исключение — задание удаляется из очереди и попадает в список `Failed` (dead letter), обработка продолжается.
starter: |
  public class WorkQueue
  {
      public WorkQueue(int capacity)
      {
      }

      public int Count { get; }
      public List<string> Failed { get; } = new();

      public bool TryEnqueue(string item)
      {
      }

      public async Task<int> DrainAsync(Func<string, CancellationToken, Task> handler, CancellationToken ct)
      {
      }
  }
tests: |
  var q = new WorkQueue(3);
  Assert.True(q.TryEnqueue("a"));
  Assert.True(q.TryEnqueue("bad"));
  Assert.True(q.TryEnqueue("c"));
  Assert.False(q.TryEnqueue("d"));
  Assert.Equal(3, q.Count);

  var done = new List<string>();
  Task Handle(string item, CancellationToken ct)
  {
      if (item == "bad") throw new FormatException("broken payload");
      done.Add(item);
      return Task.CompletedTask;
  }
  Assert.Equal(2, await q.DrainAsync(Handle, CancellationToken.None));
  Assert.Equal(new List<string> { "a", "c" }, done);
  Assert.Equal(new List<string> { "bad" }, q.Failed);
  Assert.Equal(0, q.Count);

  var q2 = new WorkQueue(5);
  q2.TryEnqueue("x");
  q2.TryEnqueue("y");
  q2.TryEnqueue("z");
  var cts = new CancellationTokenSource();
  var handled = new List<string>();
  Task Stop(string item, CancellationToken ct)
  {
      if (item == "y")
      {
          cts.Cancel();
          ct.ThrowIfCancellationRequested();
      }
      handled.Add(item);
      return Task.CompletedTask;
  }
  Assert.Equal(1, await q2.DrainAsync(Stop, cts.Token));
  Assert.Equal(new List<string> { "x" }, handled);
  Assert.Equal(2, q2.Count);
  Assert.Equal(0, q2.Failed.Count);
  Assert.True(q2.TryEnqueue("w"));
solution: |
  public class WorkQueue
  {
      private readonly Queue<string> _items = new();
      private readonly int _capacity;

      public WorkQueue(int capacity)
      {
          _capacity = capacity;
      }

      public int Count => _items.Count;
      public List<string> Failed { get; } = new();

      public bool TryEnqueue(string item)
      {
          if (_items.Count >= _capacity)
              return false;
          _items.Enqueue(item);
          return true;
      }

      public async Task<int> DrainAsync(Func<string, CancellationToken, Task> handler, CancellationToken ct)
      {
          int processed = 0;
          while (_items.Count > 0 && !ct.IsCancellationRequested)
          {
              var item = _items.Peek();
              try
              {
                  await handler(item, ct);
                  _items.Dequeue();
                  processed++;
              }
              catch (OperationCanceledException) when (ct.IsCancellationRequested)
              {
                  break;
              }
              catch (Exception)
              {
                  _items.Dequeue();
                  Failed.Add(item);
              }
          }
          return processed;
      }
  }
explain: |
  Ограничение ёмкости защищает память при наплыве заданий. Задание снимается с очереди только после обработки, поэтому остановка не теряет его. А «ядовитое» задание, которое падает всегда, уходит в dead letter и не блокирует остальные.
variants:
  - prompt: |
      Допишите `Retry`. `Delays(retries, baseDelay, max)` возвращает паузы между попытками: `baseDelay`, `2·baseDelay`, `4·baseDelay`, … — всего `retries` штук, каждая не больше `max`. `RunAsync(operation, delays, sleep)` выполняет `operation`; если она бросила исключение и пауз ещё хватает — ждёт `sleep(очередная пауза)` и пробует снова. Возвращает номер успешной попытки (с 1). Если неудачны все `delays.Count + 1` попыток — пробрасывает последнее исключение.
    starter: |
      public static class Retry
      {
          public static List<TimeSpan> Delays(int retries, TimeSpan baseDelay, TimeSpan max)
          {
          }

          public static async Task<int> RunAsync(Func<Task> operation, List<TimeSpan> delays, Func<TimeSpan, Task> sleep)
          {
          }
      }
    tests: |
      Assert.Equal(
          new List<TimeSpan> { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(5) },
          Retry.Delays(4, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5)));
      Assert.Equal(0, Retry.Delays(0, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5)).Count);

      var slept = new List<TimeSpan>();
      Task Sleep(TimeSpan d) { slept.Add(d); return Task.CompletedTask; }

      int calls = 0;
      Task FailsTwice()
      {
          calls++;
          if (calls <= 2) throw new TimeoutException("503");
          return Task.CompletedTask;
      }
      var delays = Retry.Delays(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30));
      Assert.Equal(3, await Retry.RunAsync(FailsTwice, delays, Sleep));
      Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) }, slept);

      slept.Clear();
      int n = 0;
      Task Always() { n++; throw new InvalidOperationException("down " + n); }
      var e = await Assert.ThrowsAsync<InvalidOperationException>(() => Retry.RunAsync(Always, delays, Sleep));
      Assert.Equal("down 4", e.Message);
      Assert.Equal(3, slept.Count);
    solution: |
      public static class Retry
      {
          public static List<TimeSpan> Delays(int retries, TimeSpan baseDelay, TimeSpan max)
          {
              var result = new List<TimeSpan>();
              var current = baseDelay;
              for (int i = 0; i < retries; i++)
              {
                  result.Add(current < max ? current : max);
                  current += current;
              }
              return result;
          }

          public static async Task<int> RunAsync(Func<Task> operation, List<TimeSpan> delays, Func<TimeSpan, Task> sleep)
          {
              for (int attempt = 1; ; attempt++)
              {
                  try
                  {
                      await operation();
                      return attempt;
                  }
                  catch (Exception) when (attempt <= delays.Count)
                  {
                      await sleep(delays[attempt - 1]);
                  }
              }
          }
      }
    explain: |
      Растущая пауза (экспоненциальная задержка) даёт упавшему сервису время подняться и не добивает его шквалом повторов, а верхняя граница не даёт паузам расти бесконечно. Фильтр `when` пропускает последнее исключение наружу без потери стека.
```

::::

::::traps

- **`AddHostedService` — singleton**: scoped-сервисы — только через `IServiceScopeFactory` и область на итерацию.
- **`StartAsync` должен быстро вернуть управление**; долгая работа — в `ExecuteAsync`.
- **Исключение из `ExecuteAsync` останавливает приложение** — ловите ошибки итерации внутри цикла.
- **Отмена `stoppingToken` — нормальная остановка**, а не ошибка; передавайте токен дальше.
- **Очередь в памяти теряется при перезапуске** и должна быть ограниченной.
- **Повтор задания неизбежен** — обработчик должен быть идемпотентным.
- **Несколько экземпляров — несколько служб**: нужна координация.

::::

::::summary

```quiz
id: background-recall
type: recall
prompt: Как устроены фоновые задачи в ASP.NET Core?
answer: |
  **IHostedService:** `StartAsync` (быстро вернуть управление) и `StopAsync`; `AddHostedService` — singleton. **BackgroundService:** переопределить `ExecuteAsync(stoppingToken)`; цикл с `PeriodicTimer`, ошибки итерации ловить и логировать.
  **Исключение из ExecuteAsync** (.NET 6+) — лог и остановка хоста (`StopHost`). **Остановка:** токен отменяется, хост ждёт до `ShutdownTimeout` (30 с).
  **Scoped-сервисы:** `IServiceScopeFactory.CreateAsyncScope()` на каждую итерацию; токен — во все вызовы.
  **Очереди:** `Channel<T>` в памяти, ограниченный; теряется при перезапуске → таблица заданий (outbox), Hangfire/Quartz, брокер. Повторы с растущей паузой, dead letter, идемпотентные обработчики.
  **Middle:** несколько экземпляров → распределённая блокировка (`pg_try_advisory_lock`), `FOR UPDATE SKIP LOCKED`, отдельный воркер; синхронный код в начале `ExecuteAsync` задерживает запуск (`await Task.Yield()`).
```

::::

::::test

```quiz
id: test-register
type: choice
part: "IHostedService и BackgroundService"
prompt: Как зарегистрировать фоновую службу CartCleaner, унаследованную от BackgroundService?
options:
  - "builder.Services.AddHostedService<CartCleaner>()"
  - "builder.Services.AddScoped<CartCleaner>()"
  - "app.UseMiddleware<CartCleaner>()"
  - "app.MapGet(\"/clean\", ...)"
answer: 0
explain: |
  `AddHostedService` регистрирует службу так, чтобы хост запускал и останавливал её вместе с приложением.
```

```quiz
id: test-stopping-token
type: choice
part: "IHostedService и BackgroundService"
prompt: Когда отменяется stoppingToken, переданный в ExecuteAsync?
options:
  - "Когда приложение начинает останавливаться"
  - "Каждую минуту"
  - "Когда завершается HTTP-запрос"
  - "Никогда, это формальность"
answer: 0
explain: |
  Ctrl+C, `SIGTERM` из Docker или Kubernetes — хост отменяет токен и ждёт завершения служб.
```

```quiz
id: test-shutdown-timeout
type: choice
part: "IHostedService и BackgroundService"
prompt: Фоновая служба не реагирует на stoppingToken и продолжает долгую работу. Что произойдёт при остановке приложения?
options:
  - "Хост подождёт ShutdownTimeout (по умолчанию 30 секунд), после чего процесс завершится, оборвав работу"
  - "Хост будет ждать сколько угодно"
  - "Работа автоматически продолжится после перезапуска"
  - "Служба получит исключение и корректно закончит работу"
answer: 0
explain: |
  Время на остановку ограничено. Служба, игнорирующая токен, рискует оборваться на полпути.
```

```quiz
id: test-periodic
type: choice
part: "IHostedService и BackgroundService"
prompt: Чем цикл с await timer.WaitForNextTickAsync(stoppingToken) лучше цикла с Thread.Sleep(60000)?
options:
  - "Не занимает поток во время ожидания и прерывается при отмене токена"
  - "Ничем, это одно и то же"
  - "Thread.Sleep точнее"
  - "PeriodicTimer работает только в Development"
answer: 0
explain: |
  `Thread.Sleep` блокирует поток пула на всю паузу и не реагирует на остановку приложения.
```

```quiz
id: test-catch-inside
type: find-bug
part: "IHostedService и BackgroundService"
prompt: Первая же неудачная синхронизация останавливает всё веб-приложение. Какие строки нужно изменить?
code: |
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
      using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
      while (await timer.WaitForNextTickAsync(stoppingToken))
      {
          await SyncRatesAsync(stoppingToken);
      }
  }
answer: [6]
explain: |
  Исключение из `SyncRatesAsync` вылетает из `ExecuteAsync`, и хост по умолчанию останавливает приложение. Вызов в строке 6 нужно обернуть в `try/catch` с логированием, пропуская `OperationCanceledException`.
```

```quiz
id: test-db-in-ctor
type: choice
part: "Сервисы внутри фоновой задачи"
prompt: В Development приложение не запускается с ошибкой «Cannot consume scoped service AppDbContext from singleton». В чём причина?
options:
  - "AppDbContext внедрён в конструктор фоновой службы, а она singleton"
  - "AppDbContext не зарегистрирован"
  - "В Development фоновые службы запрещены"
  - "Не вызван app.UseRouting()"
answer: 0
explain: |
  Контейнер в Development проверяет области и не даёт singleton захватить scoped-сервис. Нужен `IServiceScopeFactory` и область на итерацию.
```

```quiz
id: test-scope-dispose
type: choice
part: "Сервисы внутри фоновой задачи"
prompt: Зачем область, созданную в итерации фоновой службы, оборачивают в using / await using?
options:
  - "Чтобы в конце итерации освободить scoped-сервисы, например DbContext с его соединением"
  - "Чтобы итерация выполнялась быстрее"
  - "Без using область не создаётся"
  - "Чтобы область жила до остановки приложения"
answer: 0
explain: |
  Область освобождает созданные в ней сервисы при `Dispose`. Без него контексты копились бы и держали соединения.
```

```quiz
id: test-accepted
type: choice
part: "Очереди и надёжность"
prompt: Обработчик запроса положил задание на генерацию отчёта в очередь и сразу отвечает. Какой код ответа подходит?
options:
  - "202 Accepted — запрос принят, обработка ещё не завершена"
  - "201 Created"
  - "200 OK с готовым отчётом"
  - "204 No Content"
answer: 0
explain: |
  202 сообщает, что работа принята к выполнению. Часто в ответе дают адрес, по которому можно узнать статус.
```

```quiz
id: test-reliable
type: choice
part: "Очереди и надёжность"
prompt: Какой вариант сохранит задания на отправку писем при перезапуске приложения?
options:
  - "Таблица заданий в базе данных (или Hangfire, хранящий задания в базе)"
  - "Channel<T> в памяти"
  - "static List<T>"
  - "Локальная переменная в обработчике запроса"
answer: 0
explain: |
  Всё, что хранится в памяти процесса, теряется при его перезапуске.
```

```quiz
id: test-backoff
type: choice
part: "Очереди и надёжность"
prompt: Почему повторы к упавшему сервису делают с растущей паузой (1 с, 2 с, 4 с…), а не сразу подряд?
options:
  - "Чтобы дать сервису время восстановиться и не добивать его шквалом запросов"
  - "Чтобы запросы шли в правильном порядке"
  - "Потому что HTTP запрещает повторы чаще раза в секунду"
  - "Чтобы сэкономить память"
answer: 0
explain: |
  Мгновенные повторы от многих клиентов умножают нагрузку как раз тогда, когда сервис и так не справляется.
```

```quiz
id: test-dead-letter
type: choice
part: "Очереди и надёжность"
prompt: Одно задание в очереди падает при каждой попытке из-за испорченных данных. Что с ним делать?
options:
  - "После нескольких попыток переложить в отдельную очередь неудачных (dead letter) для разбора и продолжить остальные"
  - "Повторять бесконечно, пока не пройдёт"
  - "Остановить всю обработку очереди"
  - "Удалить молча"
answer: 0
explain: |
  «Ядовитое» задание не должно блокировать остальные, но и пропадать бесследно не должно.
```

```quiz
id: test-advisory-lock
type: choice
part: "Очереди и надёжность"
level: middle
prompt: Ночной отчёт должен строиться один раз, а приложение запущено в трёх экземплярах. Какой приём решает задачу?
options:
  - "Перед работой захватывать распределённую блокировку, например pg_try_advisory_lock; кто не захватил — пропускает"
  - "Зарегистрировать службу как scoped"
  - "Увеличить ShutdownTimeout"
  - "Использовать PeriodicTimer вместо Task.Delay"
answer: 0
explain: |
  Фоновая служба работает в каждом экземпляре. Блокировка в общей базе гарантирует, что работу выполнит только один.
```

```quiz
id: test-task-yield
type: choice
part: "Очереди и надёжность"
level: middle
prompt: В начале ExecuteAsync выполняется тяжёлый синхронный прогрев кэша на 20 секунд, и только потом первый await. Как это скажется на приложении?
options:
  - "Запуск всего приложения задержится на эти 20 секунд"
  - "Никак, ExecuteAsync всегда выполняется в отдельном потоке"
  - "Хост пропустит эту службу"
  - "Приложение запустится, а служба — нет"
answer: 0
explain: |
  `StartAsync` у `BackgroundService` возвращает управление, когда `ExecuteAsync` доходит до первого настоящего `await`. Синхронный код до него выполняется в потоке запуска; помогает `await Task.Yield()` в начале.
```

::::
