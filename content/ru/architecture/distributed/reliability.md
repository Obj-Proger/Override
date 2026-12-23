---
id: arch.distributed.reliability
title: Надёжность, Polly, outbox и saga
level: junior
tracks: [backend, fullstack]
minutes: 50
order: 3
requires: [arch.distributed.messaging]
quickCheck: [retry-what, backoff-jitter, circuit-breaker-why, idempotency-key]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-network
type: choice
prompt: Сервис вызывает платёжный API. Раз в несколько тысяч запросов вызов падает по таймауту, а повтор через секунду проходит. Как к этому относиться?
options:
  - "Как к норме: сеть и удалённые сервисы иногда сбоят, код должен это переживать"
  - "Как к ошибке в нашем коде, которую нужно найти"
  - "Платёжный API сломан, нужно сменить провайдера"
  - "Это невозможно, сеть всегда надёжна"
answer: 0
explain: |
  Сбои в распределённой системе — не исключение, а обычное состояние. Надёжность строят из таймаутов, повторов, защиты от дублей и изоляции отказов.
```

::::

::::part Таймауты и повторы

### Сеть ненадёжна

В распределённой системе любой удалённый вызов может:

- **упасть** сразу (сервис недоступен, отказ в соединении);
- **зависнуть** (сервис перегружен и не отвечает);
- **выполниться, но ответ потеряется** — самое коварное: мы не знаем, прошла ли операция.

Отсюда три базовых правила: у каждого вызова есть **таймаут**, временные ошибки **повторяют**, а повторы делают **безопасными** для операций с побочными эффектами.

### Таймауты

Вызов без таймаута может ждать бесконечно, удерживая поток, соединение и запрос пользователя. `HttpClient` по умолчанию ждёт 100 секунд — для большинства API это слишком долго. Таймаут подбирают по реальному времени ответа сервиса (например, чуть больше 99-го процентиля) и передают `CancellationToken` по всей цепочке, чтобы отменённый запрос не продолжал работу.

### Что повторять

Повторять имеет смысл **временные** (transient) ошибки — те, что могут пройти сами:

- таймаут, обрыв соединения;
- HTTP `408 Request Timeout`, `429 Too Many Requests`, `502`, `503`, `504`;
- взаимоблокировка или сбой сериализации в базе.

**Не повторяют** постоянные ошибки: `400 Bad Request`, `401`, `403`, `404`, `422` — повтор вернёт то же самое. С `500` осторожно: это может быть и временный сбой, и ошибка в коде.

### Экспоненциальная задержка и разброс

Повторять сразу и много раз — плохая идея: перегруженный сервис получит ещё больше запросов. Поэтому пауза между попытками растёт: 1 с, 2 с, 4 с, 8 с — **экспоненциальная задержка** (exponential backoff).

Если тысяча клиентов упала одновременно, они и повторять будут одновременно — волнами. **Разброс** (jitter) — случайная добавка к паузе — размазывает повторы во времени.

Если сервер прислал заголовок `Retry-After` (обычно с `429` или `503`), уважают его.

```quiz
id: retry-what
type: choice
prompt: Какую ошибку HTTP-вызова имеет смысл повторить?
options:
  - "503 Service Unavailable"
  - "400 Bad Request"
  - "404 Not Found"
  - "401 Unauthorized"
answer: 0
explain: |
  503 — временная недоступность. Остальные ошибки постоянные: повтор с теми же данными вернёт тот же ответ.
variants:
  - prompt: Какая ошибка НЕ является временной?
    options:
      - "422 Unprocessable Entity — данные не прошли проверку"
      - "Таймаут соединения"
      - "429 Too Many Requests"
      - "504 Gateway Timeout"
    explain: |
      Неверные данные останутся неверными при повторе.
```

```quiz
id: backoff-jitter
type: choice
prompt: Зачем к экспоненциальной задержке между повторами добавляют случайный разброс (jitter)?
options:
  - "Чтобы клиенты, упавшие одновременно, не повторяли запросы одновременно и не создавали волны нагрузки"
  - "Чтобы повторов было больше"
  - "Чтобы ускорить первую попытку"
  - "Для безопасности"
answer: 0
explain: |
  Без разброса тысяча клиентов повторит запрос в одну и ту же секунду, и сервис снова упадёт.
variants:
  - prompt: Почему пауза между повторами растёт экспоненциально, а не остаётся постоянной?
    options:
      - "Чтобы не добивать перегруженный сервис: чем дольше он не отвечает, тем реже к нему обращаются"
      - "Так проще считать"
      - "Чтобы быстрее получить ответ"
      - "Этого требует HTTP"
    explain: |
      Короткие частые повторы превращают сбой в лавину запросов.
```

::::

::::part Circuit breaker и Polly

### Автоматический выключатель

Платёжный сервис лёг на 10 минут. Каждый наш запрос ждёт таймаут 5 секунд, плюс 3 повтора. Потоки и соединения заняты ожиданием, пользователи ждут, а лежащий сервис получает нагрузку, которая мешает ему подняться. Это **каскадный отказ**.

**Автоматический выключатель** (circuit breaker) работает как предохранитель:

- **Closed** (замкнут) — запросы идут как обычно, выключатель считает ошибки.
- **Open** (разомкнут) — ошибок стало слишком много (например, 50 % за 30 секунд). Запросы **сразу** отклоняются без обращения к сервису. Быстрый отказ лучше долгого ожидания.
- **Half-open** (полуоткрыт) — через заданное время пропускается пробный запрос. Успех — выключатель замыкается, ошибка — снова размыкается.

Пока выключатель разомкнут, приложение может отдать **запасной вариант** (fallback): данные из кэша, значение по умолчанию, понятное сообщение «оплата временно недоступна».

### Bulkhead и rate limiter

- **Переборка** (bulkhead) — ограничение числа одновременных вызовов к одному сервису. Медленный сервис займёт не больше N слотов и не съест все ресурсы приложения.
- **Ограничитель частоты** (rate limiter) — не больше N запросов в секунду, чтобы не превысить квоту внешнего API.

### Polly и resilience в .NET

**Polly** — библиотека, где все эти механизмы собираются в **конвейер устойчивости** (resilience pipeline). В современном .NET для `HttpClient` есть готовый пакет `Microsoft.Extensions.Http.Resilience` на основе Polly:

```csharp
builder.Services.AddHttpClient<PaymentClient>(c => c.BaseAddress = new Uri("https://pay.example"))
    .AddStandardResilienceHandler();  // таймауты, повторы с jitter, circuit breaker, rate limiter
```

Стандартный обработчик уже включает разумные значения: общий таймаут, повторы временных ошибок с экспоненциальной задержкой и разбросом, circuit breaker и таймаут на каждую попытку. Свой конвейер настраивают явно:

```csharp
builder.Services.AddHttpClient<PaymentClient>()
    .AddResilienceHandler("payments", b =>
    {
        b.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
        });
        b.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = 0.5,
            SamplingDuration = TimeSpan.FromSeconds(30),
            BreakDuration = TimeSpan.FromSeconds(15),
        });
        b.AddTimeout(TimeSpan.FromSeconds(5));  // таймаут одной попытки
    });
```

Порядок важен: внешняя стратегия оборачивает внутренние. Таймаут **одной попытки** ставят внутри повторов, а общий таймаут — снаружи, чтобы повторы не растянули запрос пользователя бесконечно.

```quiz
id: circuit-breaker-why
type: choice
prompt: Зачем нужен circuit breaker, если уже есть повторы с задержкой?
options:
  - "Когда сервис лежит долго, он сразу отклоняет запросы, а не ждёт таймауты, и даёт сервису подняться"
  - "Чтобы повторов стало больше"
  - "Он заменяет таймауты"
  - "Чтобы шифровать запросы"
answer: 0
explain: |
  Повторы помогают при кратких сбоях. При длительном отказе они только множат ожидание и нагрузку — это каскадный отказ.
variants:
  - prompt: Что происходит в состоянии half-open у circuit breaker?
    options:
      - "Пропускается пробный запрос: успех замыкает выключатель, ошибка снова размыкает"
      - "Пропускаются все запросы"
      - "Все запросы отклоняются навсегда"
      - "Запросы ставятся в очередь"
    explain: |
      Так выключатель проверяет, поднялся ли сервис, не обрушивая на него весь поток.
```

```quiz
id: timeout-order
type: choice
prompt: Почему таймаут одной попытки ставят внутри стратегии повторов, а общий таймаут — снаружи?
options:
  - "Повисшая попытка обрывается и повторяется, а общий таймаут ограничивает суммарное время всех попыток"
  - "Порядок стратегий не важен"
  - "Иначе Polly не скомпилируется"
  - "Чтобы повторов не было"
answer: 0
explain: |
  Если таймаут поставить только снаружи, одна зависшая попытка съест всё время и повторов не будет.
```

::::

::::part Идемпотентность, outbox и saga

### Ключ идемпотентности

Клиент отправил `POST /payments`, ответ потерялся по таймауту. Повторять? Если платёж прошёл, повтор спишет деньги дважды.

Решение — **ключ идемпотентности**: клиент генерирует уникальный ключ (`Idempotency-Key: 7f3c...`) и отправляет его с запросом. Сервер запоминает ключ и результат. Повтор с тем же ключом не выполняет операцию заново, а возвращает сохранённый результат. Так работают платёжные API.

Методы HTTP `GET`, `PUT`, `DELETE` идемпотентны по смыслу: повторный `PUT` той же сущности даёт тот же результат. `POST` — нет, поэтому для него нужен ключ.

### Transactional outbox

Сервис должен сохранить заказ **и** опубликовать событие `OrderPlaced`. База и брокер — разные системы, общей транзакции нет: одно может пройти без другого.

**Outbox** решает это:

1. В одной транзакции сохраняются заказ и строка в таблице `outbox` с событием.
2. Фоновый процесс читает неотправленные строки, публикует их в брокер и помечает отправленными.
3. Упал между публикацией и пометкой — опубликует ещё раз. Значит, доставка at least once, и потребители идемпотентны.

```sql
BEGIN;
INSERT INTO orders (id, customer_id, total) VALUES (42, 7, 1500);
INSERT INTO outbox (id, type, payload) VALUES (gen_random_uuid(), 'OrderPlaced', '{"orderId":42}');
COMMIT;
```

Обратная сторона — **inbox** у получателя: таблица обработанных сообщений, чтобы пропускать дубли.

### Распределённые транзакции и saga

Оформление заказа затрагивает три сервиса: заказы, склад, оплату — у каждого своя база. Одной ACID-транзакции на всех нет (двухфазный коммит существует, но медленный, хрупкий и плохо поддерживается брокерами и облаками).

**Сага** — последовательность локальных транзакций. Каждый шаг фиксируется в своём сервисе. Если шаг не удался, выполняются **компенсирующие действия** для уже сделанных шагов:

| Шаг | Действие | Компенсация |
|---|---|---|
| 1 | создать заказ (Pending) | отменить заказ |
| 2 | зарезервировать товар | снять резерв |
| 3 | списать деньги | вернуть деньги |

Оплата не прошла — снимаем резерв, отменяем заказ, в обратном порядке. Компенсация — это не откат: письмо «заказ создан» уже ушло, поэтому компенсация — новое действие («заказ отменён»).

Два способа координации:

- **Хореография** — сервисы реагируют на события друг друга (`OrderCreated` → склад резервирует → `StockReserved` → оплата списывает…). Нет центра, но поток трудно увидеть целиком.
- **Оркестрация** — отдельный оркестратор командует шагами и хранит состояние саги. Поток виден в одном месте, но оркестратор — дополнительный компонент.

:::level middle

### Graceful degradation

Не все зависимости одинаково важны. Если сервис рекомендаций лёг, страница товара показывается без рекомендаций, а не с ошибкой 500. Для каждой зависимости решают заранее: она критична (без неё запрос не имеет смысла) или нет (можно отдать запасной вариант).

### Health checks

`builder.Services.AddHealthChecks().AddNpgSql(...)` и `app.MapHealthChecks("/health")` — оркестратор (Kubernetes) или балансировщик проверяет эндпоинт и перестаёт слать трафик на нездоровый экземпляр. Различают **liveness** (процесс жив, иначе перезапустить) и **readiness** (готов принимать трафик: прогрелся, база доступна). Проверку внешних сервисов в liveness не добавляют: падение чужого сервиса не должно приводить к перезапуску нашего.

```quiz
id: liveness-readiness
type: choice
prompt: Почему проверку доступности внешнего платёжного API не включают в liveness-проверку сервиса?
options:
  - "Если платёжный API ляжет, оркестратор начнёт перезапускать здоровые экземпляры нашего сервиса, что не поможет"
  - "Liveness-проверки не умеют делать HTTP-запросы"
  - "Так быстрее"
  - "Это требование ASP.NET Core"
answer: 0
explain: |
  Liveness отвечает на вопрос «жив ли процесс», readiness — «готов ли принимать трафик».
```

:::

```quiz
id: idempotency-key
type: choice
prompt: Клиент отправил POST /payments, и ответ потерялся по таймауту. Как безопасно повторить запрос?
options:
  - "Повторить с тем же ключом идемпотентности: сервер вернёт сохранённый результат, а не спишет деньги второй раз"
  - "Просто повторить POST"
  - "Отправить GET вместо POST"
  - "Никогда не повторять"
answer: 0
explain: |
  Ключ генерирует клиент один раз на операцию и передаёт во всех повторах.
variants:
  - prompt: Какой метод HTTP НЕ идемпотентен по своей семантике?
    options:
      - "POST"
      - "GET"
      - "PUT"
      - "DELETE"
    explain: |
      Повторный POST обычно создаёт новый ресурс. Для безопасных повторов нужен ключ идемпотентности.
```

```quiz
id: saga-compensation
type: choice
prompt: В саге оформления заказа заказ создан и товар зарезервирован, а оплата не прошла. Что происходит?
options:
  - "Выполняются компенсирующие действия в обратном порядке: снять резерв, отменить заказ"
  - "Откатывается общая транзакция всех сервисов"
  - "Заказ остаётся в ожидании навсегда"
  - "Оплата повторяется бесконечно"
answer: 0
explain: |
  У каждого сервиса своя транзакция, уже зафиксированная. Отменить её можно только новым действием.
```

```quiz
id: outbox-flow
type: choice
prompt: Что гарантирует transactional outbox?
options:
  - "Событие будет опубликовано тогда и только тогда, когда зафиксированы данные, но возможно повторно"
  - "Событие будет опубликовано ровно один раз"
  - "Данные сохранятся в брокере"
  - "Потребители не нужны"
answer: 0
explain: |
  Фоновый издатель может опубликовать событие дважды при сбое, поэтому потребители идемпотентны.
```

::::

::::practice

```quiz
id: retry-task
type: code
lang: csharp
prompt: |
  Допишите `RetryPolicy` — повторы с экспоненциальной задержкой. Конструктор: `(int maxRetries, TimeSpan baseDelay, Func<Exception, bool> isTransient)`. `Execute<T>(action)` вызывает `action`; при исключении, для которого `isTransient` вернул `true`, и если повторов было меньше `maxRetries`, ждёт `baseDelay * 2ⁿ` (n — номер повтора, начиная с 0) и вызывает снова. Постоянная ошибка пробрасывается сразу; после исчерпания повторов пробрасывается последняя ошибка. Ожидание не настоящее: задержки складываются в список `Delays`, чтобы тест работал мгновенно.
starter: |
  public class RetryPolicy
  {
      public List<TimeSpan> Delays { get; } = new();

      public RetryPolicy(int maxRetries, TimeSpan baseDelay, Func<Exception, bool> isTransient)
      {
      }

      public T Execute<T>(Func<T> action)
      {
      }
  }
tests: |
  var policy = new RetryPolicy(3, TimeSpan.FromSeconds(1), e => e is TimeoutException);
  int calls = 0;
  var result = policy.Execute(() => ++calls < 3 ? throw new TimeoutException() : "paid");
  Assert.Equal("paid", result);
  Assert.Equal(3, calls);
  Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) }, policy.Delays);

  var p2 = new RetryPolicy(3, TimeSpan.FromMilliseconds(100), e => e is TimeoutException);
  calls = 0;
  Assert.Throws<TimeoutException>(() => p2.Execute<int>(() => { calls++; throw new TimeoutException(); }));
  Assert.Equal(4, calls);
  Assert.Equal(new List<TimeSpan> { TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(400) }, p2.Delays);

  var p3 = new RetryPolicy(3, TimeSpan.FromSeconds(1), e => e is TimeoutException);
  calls = 0;
  Assert.Throws<ArgumentException>(() => p3.Execute<int>(() => { calls++; throw new ArgumentException(); }));
  Assert.Equal(1, calls);
  Assert.Equal(0, p3.Delays.Count);
solution: |
  public class RetryPolicy
  {
      private readonly int _maxRetries;
      private readonly TimeSpan _baseDelay;
      private readonly Func<Exception, bool> _isTransient;

      public List<TimeSpan> Delays { get; } = new();

      public RetryPolicy(int maxRetries, TimeSpan baseDelay, Func<Exception, bool> isTransient)
      {
          _maxRetries = maxRetries;
          _baseDelay = baseDelay;
          _isTransient = isTransient;
      }

      public T Execute<T>(Func<T> action)
      {
          for (int retry = 0; ; retry++)
          {
              try
              {
                  return action();
              }
              catch (Exception e) when (_isTransient(e) && retry < _maxRetries)
              {
                  Delays.Add(_baseDelay * Math.Pow(2, retry));
              }
          }
      }
  }
explain: |
  Фильтр `when` решает, ловить ли исключение: постоянная ошибка и исчерпанные повторы просто не попадают в `catch` и летят дальше без потери стека. В реальном коде к задержке добавляют случайный разброс и ждут асинхронно через `Task.Delay` с `CancellationToken`.
variants:
  - prompt: |
      Допишите `IdempotencyStore` — обработку запросов с ключом идемпотентности. `Execute(key, requestHash, action)`: первый запрос с ключом выполняет `action()` и запоминает результат вместе с хешем запроса; повтор с тем же ключом и тем же хешем возвращает сохранённый результат без вызова `action`; тот же ключ с другим хешем (клиент по ошибке переиспользовал ключ для другого запроса) — `InvalidOperationException("Idempotency key reused with a different request")`. Если `action` бросил исключение, результат не запоминается — повтор выполнит действие снова. Ключ пустой или из пробелов — `ArgumentException`.
    starter: |
      public class IdempotencyStore
      {
          public string Execute(string key, string requestHash, Func<string> action)
          {
          }
      }
    tests: |
      var store = new IdempotencyStore();
      int charges = 0;
      string Charge() { charges++; return $"payment-{charges}"; }

      Assert.Equal("payment-1", store.Execute("k1", "100 RUB to 7", Charge));
      Assert.Equal("payment-1", store.Execute("k1", "100 RUB to 7", Charge));
      Assert.Equal(1, charges);
      var e = Assert.Throws<InvalidOperationException>(() => store.Execute("k1", "500 RUB to 7", Charge));
      Assert.Equal("Idempotency key reused with a different request", e.Message);
      Assert.Equal("payment-2", store.Execute("k2", "100 RUB to 7", Charge));

      int attempts = 0;
      Assert.Throws<TimeoutException>(() => store.Execute("k3", "x", () => { attempts++; throw new TimeoutException(); }));
      Assert.Equal("ok", store.Execute("k3", "x", () => { attempts++; return "ok"; }));
      Assert.Equal(2, attempts);
      Assert.Throws<ArgumentException>(() => store.Execute(" ", "x", Charge));
    solution: |
      public class IdempotencyStore
      {
          private readonly Dictionary<string, (string Hash, string Result)> _results = new();

          public string Execute(string key, string requestHash, Func<string> action)
          {
              if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Key is required", nameof(key));

              if (_results.TryGetValue(key, out var saved))
              {
                  if (saved.Hash != requestHash)
                      throw new InvalidOperationException("Idempotency key reused with a different request");
                  return saved.Result;
              }

              var result = action();
              _results[key] = (requestHash, result);
              return result;
          }
      }
    explain: |
      Хеш запроса защищает от ошибки клиента: ключ, переиспользованный для другой операции, не должен молча вернуть чужой результат. В реальном сервисе ключи хранят в базе с уникальным индексом и сроком жизни (например, сутки), а одновременные запросы с одним ключом блокируют друг друга.
```

```quiz
id: breaker-task
type: code
lang: csharp
prompt: |
  Допишите `CircuitBreaker`. Конструктор: `(TimeProvider time, int failureThreshold, TimeSpan breakDuration)`. `Execute<T>(action)`: в состоянии `Closed` вызывает действие; успех обнуляет счётчик подряд идущих ошибок, ошибка увеличивает его и пробрасывается; когда счётчик достиг порога — состояние `Open` с запоминанием момента. В `Open` действие не вызывается, бросается `BrokenCircuitException`, пока не прошло `breakDuration`; после этого состояние `HalfOpen`, и следующий вызов — пробный: успех → `Closed` (счётчик 0), ошибка → снова `Open` (с новым моментом) и проброс ошибки.
starter: |
  public enum CircuitState { Closed, Open, HalfOpen }

  public class BrokenCircuitException : Exception
  {
      public BrokenCircuitException() : base("Circuit is open") { }
  }

  public class ManualTime : TimeProvider
  {
      private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
      public override DateTimeOffset GetUtcNow() => _now;
      public void Advance(TimeSpan by) => _now += by;
  }

  public class CircuitBreaker
  {
      public CircuitBreaker(TimeProvider time, int failureThreshold, TimeSpan breakDuration)
      {
      }

      public CircuitState State => throw new NotImplementedException();

      public T Execute<T>(Func<T> action)
      {
      }
  }
tests: |
  var time = new ManualTime();
  var breaker = new CircuitBreaker(time, 3, TimeSpan.FromSeconds(30));
  int calls = 0;
  int Fail() { calls++; throw new TimeoutException(); }
  int Ok() { calls++; return 1; }

  Assert.Throws<TimeoutException>(() => breaker.Execute(Fail));
  Assert.Throws<TimeoutException>(() => breaker.Execute(Fail));
  breaker.Execute(Ok);
  Assert.Throws<TimeoutException>(() => breaker.Execute(Fail));
  Assert.Throws<TimeoutException>(() => breaker.Execute(Fail));
  Assert.Equal(CircuitState.Closed, breaker.State);
  Assert.Throws<TimeoutException>(() => breaker.Execute(Fail));
  Assert.Equal(CircuitState.Open, breaker.State);

  calls = 0;
  Assert.Throws<BrokenCircuitException>(() => breaker.Execute(Ok));
  Assert.Equal(0, calls);

  time.Advance(TimeSpan.FromSeconds(30));
  Assert.Equal(CircuitState.HalfOpen, breaker.State);
  Assert.Throws<TimeoutException>(() => breaker.Execute(Fail));
  Assert.Equal(CircuitState.Open, breaker.State);
  time.Advance(TimeSpan.FromSeconds(29));
  Assert.Throws<BrokenCircuitException>(() => breaker.Execute(Ok));

  time.Advance(TimeSpan.FromSeconds(1));
  Assert.Equal(1, breaker.Execute(Ok));
  Assert.Equal(CircuitState.Closed, breaker.State);
  Assert.Throws<TimeoutException>(() => breaker.Execute(Fail));
  Assert.Equal(CircuitState.Closed, breaker.State);
solution: |
  public enum CircuitState { Closed, Open, HalfOpen }

  public class BrokenCircuitException : Exception
  {
      public BrokenCircuitException() : base("Circuit is open") { }
  }

  public class ManualTime : TimeProvider
  {
      private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
      public override DateTimeOffset GetUtcNow() => _now;
      public void Advance(TimeSpan by) => _now += by;
  }

  public class CircuitBreaker
  {
      private readonly TimeProvider _time;
      private readonly int _threshold;
      private readonly TimeSpan _breakDuration;
      private int _failures;
      private bool _open;
      private DateTimeOffset _openedAt;

      public CircuitBreaker(TimeProvider time, int failureThreshold, TimeSpan breakDuration)
      {
          _time = time;
          _threshold = failureThreshold;
          _breakDuration = breakDuration;
      }

      public CircuitState State =>
          !_open ? CircuitState.Closed
          : _time.GetUtcNow() >= _openedAt + _breakDuration ? CircuitState.HalfOpen
          : CircuitState.Open;

      public T Execute<T>(Func<T> action)
      {
          var state = State;
          if (state == CircuitState.Open) throw new BrokenCircuitException();

          try
          {
              var result = action();
              _open = false;
              _failures = 0;
              return result;
          }
          catch (Exception)
          {
              _failures++;
              if (state == CircuitState.HalfOpen || _failures >= _threshold)
              {
                  _open = true;
                  _openedAt = _time.GetUtcNow();
              }
              throw;
          }
      }
  }
explain: |
  Состояние `HalfOpen` не хранится, а вычисляется по времени: прошло `breakDuration` — пора пробовать. Пока выключатель открыт, лежащий сервис не получает ни одного запроса, а вызывающий код сразу получает понятную ошибку вместо долгого таймаута. В Polly порог задаётся долей ошибок за интервал, а не числом подряд, но идея та же.
variants:
  - prompt: |
      Допишите `Saga` — выполнение шагов с компенсацией. `AddStep(name, action, compensate)` добавляет шаг. `Run()` выполняет шаги по порядку, записывая в `Log` строки `"do <name>"`. Если шаг бросил исключение, записывается `"fail <name>"`, затем для **уже успешно выполненных** шагов в **обратном** порядке вызывается компенсация с записью `"undo <name>"`; `Run` возвращает `false`. Если компенсация сама упала — записать `"undo failed <name>"` и продолжить компенсировать остальные. Все шаги успешны — `true`.
    starter: |
      public class Saga
      {
          public List<string> Log { get; } = new();

          public Saga AddStep(string name, Action action, Action compensate)
          {
          }

          public bool Run()
          {
          }
      }
    tests: |
      var stock = 10;
      var saga = new Saga()
          .AddStep("order", () => { }, () => { })
          .AddStep("reserve", () => stock -= 2, () => stock += 2)
          .AddStep("notify", () => { }, () => throw new InvalidOperationException())
          .AddStep("pay", () => throw new TimeoutException(), () => { });

      Assert.False(saga.Run());
      Assert.Equal(10, stock);
      Assert.Equal(new List<string>
      {
          "do order", "do reserve", "do notify", "do pay", "fail pay",
          "undo notify", "undo failed notify", "undo reserve", "undo order",
      }, saga.Log);

      var ok = new Saga().AddStep("a", () => { }, () => { }).AddStep("b", () => { }, () => { });
      Assert.True(ok.Run());
      Assert.Equal(new List<string> { "do a", "do b" }, ok.Log);
    solution: |
      public class Saga
      {
          private readonly List<(string Name, Action Action, Action Compensate)> _steps = new();

          public List<string> Log { get; } = new();

          public Saga AddStep(string name, Action action, Action compensate)
          {
              _steps.Add((name, action, compensate));
              return this;
          }

          public bool Run()
          {
              var done = new Stack<(string Name, Action Compensate)>();
              foreach (var step in _steps)
              {
                  Log.Add($"do {step.Name}");
                  try
                  {
                      step.Action();
                      done.Push((step.Name, step.Compensate));
                  }
                  catch (Exception)
                  {
                      Log.Add($"fail {step.Name}");
                      while (done.TryPop(out var completed))
                      {
                          Log.Add($"undo {completed.Name}");
                          try { completed.Compensate(); }
                          catch (Exception) { Log.Add($"undo failed {completed.Name}"); }
                      }
                      return false;
                  }
              }
              return true;
          }
      }
    explain: |
      Стек естественно даёт обратный порядок компенсаций. Упавший шаг не компенсируют — он не выполнился. Упавшую компенсацию нельзя просто проглотить в реальной системе: её повторяют или отдают человеку, иначе данные останутся в несогласованном состоянии.
```

::::

::::traps

- **У каждого удалённого вызова — таймаут** и `CancellationToken`.
- **Повторяют только временные ошибки**; 4xx (кроме 408, 429) — нет.
- **Повторы без задержки и разброса добивают сервис.**
- **Повтор POST без ключа идемпотентности — двойное списание.**
- **Circuit breaker — против долгих отказов**, повторы — против кратких.
- **Таймаут попытки — внутри повторов, общий — снаружи.**
- **Сохранить и опубликовать — двойная запись**: outbox, а получателю — идемпотентность.
- **Компенсация в саге — новое действие, а не откат.**

::::

::::summary

```quiz
id: reliability-recall
type: recall
prompt: Какие механизмы делают распределённую систему устойчивой к сбоям?
answer: |
  **Сбои — норма:** отказ, зависание, потерянный ответ.
  **Таймауты:** у каждого вызова, по реальному времени ответа, `CancellationToken` по цепочке.
  **Повторы:** только временные ошибки (таймаут, 408, 429, 502–504), экспоненциальная задержка + jitter, `Retry-After`.
  **Circuit breaker:** Closed → Open (быстрый отказ) → Half-open (пробный запрос); fallback; против каскадных отказов. Bulkhead, rate limiter.
  **.NET:** Polly, `Microsoft.Extensions.Http.Resilience`, `AddStandardResilienceHandler`; порядок стратегий: общий таймаут снаружи, таймаут попытки внутри повторов.
  **Идемпотентность:** ключ идемпотентности для POST (результат запоминается, хеш запроса), GET/PUT/DELETE идемпотентны.
  **Outbox/inbox:** событие в таблице в той же транзакции, фоновая публикация at least once, получатель пропускает дубли.
  **Saga:** локальные транзакции + компенсации в обратном порядке; хореография или оркестрация; 2PC не используют.
  **Middle:** graceful degradation, health checks (liveness vs readiness).
```

::::

::::test

```quiz
id: test-lost-response
type: choice
part: "Таймауты и повторы"
prompt: Почему потерянный ответ — самый коварный вид сбоя?
options:
  - "Неизвестно, выполнилась ли операция, и повтор может её задублировать"
  - "Он случается чаще всех"
  - "Его невозможно обнаружить"
  - "Он всегда означает ошибку в коде"
answer: 0
explain: |
  Поэтому повторы операций с побочными эффектами делают идемпотентными.
```

```quiz
id: test-httpclient-timeout
type: choice
part: "Таймауты и повторы"
prompt: Какой таймаут у HttpClient по умолчанию?
options:
  - "100 секунд"
  - "Бесконечный"
  - "5 секунд"
  - "1 секунда"
answer: 0
explain: |
  Для большинства внутренних API это слишком долго, таймаут задают явно.
```

```quiz
id: test-retry-after
type: choice
part: "Таймауты и повторы"
prompt: Сервер ответил 429 с заголовком Retry-After 20. Что правильно сделать?
options:
  - "Подождать 20 секунд перед повтором"
  - "Повторить немедленно"
  - "Больше никогда не обращаться к серверу"
  - "Повторить 20 раз"
answer: 0
explain: |
  Сервер сам сказал, когда снова принимать запросы.
```

```quiz
id: test-500
type: choice
part: "Таймауты и повторы"
prompt: Почему повторять HTTP 500 нужно осторожно?
options:
  - "Это может быть как временный сбой, так и ошибка в коде сервера, которую повтор не исправит"
  - "500 всегда временная ошибка"
  - "500 нельзя получить повторно"
  - "500 означает успех"
answer: 0
explain: |
  Если 500 стабильно воспроизводится, повторы только добавляют нагрузку.
```

```quiz
id: test-cascade
type: choice
part: "Circuit breaker и Polly"
prompt: Что такое каскадный отказ?
options:
  - "Отказ одного сервиса заставляет зависнуть и упасть вызывающие его сервисы, и сбой расползается по системе"
  - "Отказ всех серверов одновременно"
  - "Ошибка при развёртывании"
  - "Падение базы данных"
answer: 0
explain: |
  Защита — таймауты, circuit breaker, bulkhead.
```

```quiz
id: test-fallback
type: choice
part: "Circuit breaker и Polly"
prompt: Выключатель к сервису курсов валют разомкнут. Что разумно отдать пользователю?
options:
  - "Последний известный курс из кэша с пометкой времени"
  - "Ошибку 500 без объяснений"
  - "Случайное число"
  - "Бесконечную загрузку"
answer: 0
explain: |
  Запасной вариант (fallback) сохраняет работоспособность там, где устаревшие данные допустимы.
```

```quiz
id: test-bulkhead
type: choice
part: "Circuit breaker и Polly"
prompt: Что делает bulkhead (переборка)?
options:
  - "Ограничивает число одновременных вызовов к сервису, чтобы медленный сервис не занял все ресурсы"
  - "Шифрует трафик"
  - "Кэширует ответы"
  - "Повторяет запросы"
answer: 0
explain: |
  Название от переборок на корабле: пробоина затапливает один отсек, а не весь корабль.
```

```quiz
id: test-standard-handler
type: choice
part: "Circuit breaker и Polly"
prompt: Что подключает AddStandardResilienceHandler() у HttpClient?
options:
  - "Готовый набор: таймауты, повторы с jitter, circuit breaker и ограничитель"
  - "Только логирование"
  - "Аутентификацию"
  - "Кэш ответов"
answer: 0
explain: |
  Это пакет `Microsoft.Extensions.Http.Resilience` на основе Polly.
```

```quiz
id: test-idempotent-put
type: choice
part: "Идемпотентность, outbox и saga"
prompt: Почему повторный PUT /users/7 с тем же телом безопасен?
options:
  - "PUT заменяет ресурс целиком, и повтор приводит к тому же состоянию"
  - "Сервер игнорирует повторы"
  - "PUT не меняет данные"
  - "Это не безопасно"
answer: 0
explain: |
  PUT идемпотентен по семантике HTTP, в отличие от POST.
```

```quiz
id: test-2pc
type: choice
part: "Идемпотентность, outbox и saga"
prompt: Почему в микросервисах обычно не используют двухфазный коммит?
options:
  - "Он медленный, блокирует ресурсы, хрупок при сбоях координатора и плохо поддерживается брокерами и облаками"
  - "Его не существует"
  - "Он запрещён законом"
  - "Он работает только в PostgreSQL"
answer: 0
explain: |
  Вместо него используют саги и согласованность в конечном счёте.
```

```quiz
id: test-choreography
type: choice
part: "Идемпотентность, outbox и saga"
prompt: Чем хореография саги отличается от оркестрации?
options:
  - "В хореографии сервисы реагируют на события друг друга без центра, в оркестрации шагами командует отдельный оркестратор"
  - "Это одно и то же"
  - "Хореография синхронная, оркестрация асинхронная"
  - "Оркестрация не использует сообщения"
answer: 0
explain: |
  Хореография проще для пары шагов, оркестрация — нагляднее для длинных процессов.
```

```quiz
id: test-inbox
type: choice
part: "Идемпотентность, outbox и saga"
prompt: Что такое inbox у получателя сообщений?
options:
  - "Таблица обработанных сообщений, чтобы пропускать дубли"
  - "Очередь в брокере"
  - "Почтовый ящик пользователя"
  - "Таблица событий для публикации"
answer: 0
explain: |
  Outbox даёт at least once на стороне отправителя, inbox превращает его в эффективно однократную обработку.
```

```quiz
id: test-readiness
type: choice
part: "Идемпотентность, outbox и saga"
level: middle
prompt: Экземпляр сервиса запустился, но ещё прогревает кэш и подключается к базе. Какая проверка должна возвращать «не готов»?
options:
  - "Readiness: балансировщик пока не отправляет на него трафик"
  - "Liveness: экземпляр нужно перезапустить"
  - "Никакая"
  - "Обе"
answer: 0
explain: |
  Процесс жив, но к трафику не готов. Liveness с ошибкой привела бы к бессмысленному перезапуску.
```

```quiz
id: test-degradation
type: choice
part: "Идемпотентность, outbox и saga"
level: middle
prompt: Сервис рекомендаций не отвечает. Как правильно поступить со страницей товара?
options:
  - "Показать страницу без блока рекомендаций"
  - "Вернуть 500 на всю страницу"
  - "Ждать, пока рекомендации не ответят"
  - "Перенаправить на главную"
answer: 0
explain: |
  Некритичная зависимость не должна ломать основной сценарий — это graceful degradation.
```

::::
