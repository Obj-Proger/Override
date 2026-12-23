---
id: arch.distributed.observability
title: Наблюдаемость, метрики и трейсинг
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 5
requires: [arch.distributed.microservices]
quickCheck: [three-pillars, structured-logs, metric-types, trace-propagation]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-slow
type: choice
prompt: Пользователи жалуются, что оформление заказа иногда занимает 8 секунд. Запрос проходит через шлюз и пять сервисов. Что нужно, чтобы найти виновника?
options:
  - "Видеть путь конкретного медленного запроса через все сервисы со временем каждого шага"
  - "Прочитать весь код всех сервисов"
  - "Перезапустить все сервисы"
  - "Добавить Console.WriteLine в каждый метод"
answer: 0
explain: |
  В распределённой системе без сквозного трейсинга и связанных логов поиск причины превращается в угадывание.
```

::::

::::part Логи

### Наблюдаемость

**Наблюдаемость** (observability) — способность понять, что происходит внутри системы, по данным, которые она отдаёт наружу. Её строят на трёх видах данных — **три столпа**:

| | Что это | Отвечает на вопрос |
|---|---|---|
| Логи | записи о событиях | что именно произошло в этом запросе? |
| Метрики | числа во времени | сколько, как часто, как быстро — в целом? |
| Трейсы | путь запроса через сервисы | где тратится время и где ошибка? |

Мониторинг говорит, **что** сломалось (алерт: ошибок стало 5 %), наблюдаемость помогает понять **почему**.

### Структурные логи

Плохой лог — строка, собранная интерполяцией:

```csharp
logger.LogInformation($"Order {orderId} placed by {userId} for {total}");
```

Хороший — **шаблон сообщения** с именованными параметрами:

```csharp
logger.LogInformation("Order {OrderId} placed by {UserId} for {Total}", orderId, userId, total);
```

Во втором случае параметры сохраняются **отдельными полями**. В системе сбора логов (Seq, Elasticsearch/Kibana, Grafana Loki) можно найти все записи с `OrderId = 42` или посчитать заказы пользователя. Из строки, собранной интерполяцией, поля уже не достать. Плюс шаблон не тратит время на форматирование, если уровень логирования отключён.

Для высоконагруженного кода есть **генератор логов** (`[LoggerMessage]`): метод логирования создаётся при компиляции, без упаковки параметров.

### Уровни

`Trace` → `Debug` → `Information` → `Warning` → `Error` → `Critical`. В продакшене обычно пишут с `Information`, а для шумных библиотек (`Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore`) — с `Warning`. Уровни настраиваются в конфигурации без пересборки.

- **Information** — значимые бизнес-события: заказ создан, платёж прошёл.
- **Warning** — что-то необычное, но работа продолжается: повтор запроса, медленный ответ.
- **Error** — операция не удалась: исключение, которое не удалось обработать.

### Корреляция

Запрос пользователя порождает десятки записей в разных сервисах. Чтобы собрать их вместе, каждая запись должна содержать **идентификатор корреляции** — общий для всего запроса. В .NET им служит **TraceId** из трейсинга: ASP.NET Core добавляет его в область логирования автоматически, если включить `IncludeScopes`, а `HttpClient` передаёт его следующему сервису в заголовке `traceparent`.

Свои поля для всех записей в рамках операции добавляют **областью**:

```csharp
using (logger.BeginScope(new Dictionary<string, object> { ["OrderId"] = orderId }))
{
    logger.LogInformation("Reserving stock");
    logger.LogInformation("Charging payment");  // обе записи получат OrderId
}
```

### Чего не писать в логи

Пароли, токены, номера карт, персональные данные — логи читает много людей, хранятся они долго. Также не стоит логировать каждое тело запроса: дорого и шумно.

```quiz
id: structured-logs
type: choice
prompt: Чем logger.LogInformation("Order {OrderId} placed", id) лучше logger.LogInformation($"Order {id} placed")?
options:
  - "OrderId сохраняется отдельным полем, по которому можно искать и группировать; строка не форматируется, если уровень отключён"
  - "Ничем, результат одинаковый"
  - "Интерполяция не компилируется"
  - "Шаблон короче"
answer: 0
explain: |
  Это структурное логирование. После интерполяции получается просто текст, из которого поля уже не достать.
variants:
  - prompt: Какой уровень логирования подходит для записи «повторяем запрос к платёжному API после таймаута»?
    options:
      - "Warning"
      - "Critical"
      - "Trace"
      - "Error"
    explain: |
      Ситуация необычная, но система с ней справляется. Error — если все повторы исчерпаны.
```

```quiz
id: correlation
type: choice
prompt: Как собрать вместе логи одного запроса, прошедшего через пять сервисов?
options:
  - "По общему идентификатору (TraceId), который передаётся между сервисами и попадает в каждую запись"
  - "По времени записи"
  - "По имени сервера"
  - "Это невозможно"
answer: 0
explain: |
  ASP.NET Core и HttpClient передают контекст трейса в заголовке `traceparent` автоматически.
```

::::

::::part Метрики

### Что такое метрики

**Метрика** — числовое значение, измеряемое во времени: число запросов в секунду, доля ошибок, время ответа, длина очереди, занятая память. Метрики дешёвые (храним числа, а не тексты) и подходят для **графиков и алертов**.

### Типы метрик

- **Счётчик** (counter) — только растёт: число запросов, число ошибок, число заказов. Смотрят на скорость роста: запросов в секунду.
- **Датчик** (gauge) — текущее значение, может расти и падать: длина очереди, число активных соединений, память.
- **Гистограмма** (histogram) — распределение значений: время ответа. Позволяет считать **перцентили**.

### Почему перцентили, а не среднее

100 запросов: 99 по 50 мс и один 5 секунд. Среднее — около 100 мс, «всё хорошо». А один пользователь из ста ждал 5 секунд. **Перцентиль p99** — значение, быстрее которого выполняются 99 % запросов. Смотрят на p50 (медиана), p95, p99. Хвосты распределения — это реальные недовольные пользователи.

### RED и USE

Что мерить, чтобы не утонуть в данных:

- **RED** для сервисов: **R**ate (запросов в секунду), **E**rrors (доля ошибок), **D**uration (время ответа, перцентили).
- **USE** для ресурсов: **U**tilization (загрузка), **S**aturation (насыщение, очередь), **E**rrors.

### Метрики в .NET

API `System.Diagnostics.Metrics`:

```csharp
public class OrderMetrics
{
    private readonly Counter<long> _placed;
    private readonly Histogram<double> _total;

    public OrderMetrics(IMeterFactory factory)
    {
        var meter = factory.Create("Shop.Orders");
        _placed = meter.CreateCounter<long>("orders.placed");
        _total = meter.CreateHistogram<double>("orders.total", unit: "RUB");
    }

    public void Placed(decimal total, string channel)
    {
        _placed.Add(1, new KeyValuePair<string, object?>("channel", channel));
        _total.Record((double)total);
    }
}
```

ASP.NET Core, `HttpClient`, рантайм уже публикуют свои метрики: длительность HTTP-запросов, число активных запросов, сборки мусора, пул потоков.

**Теги** (метки) позволяют разрезать метрику: по каналу, методу, коду ответа. Но **не** по `userId` или `orderId`: каждое уникальное значение тега — отдельный временной ряд, и миллионы рядов положат систему метрик. Это называют **высокой кардинальностью**.

Метрики собирает **Prometheus** (опрашивает эндпоинт `/metrics`), а графики и алерты строят в **Grafana**.

```quiz
id: metric-types
type: choice
prompt: Каким типом метрики измерять текущую длину очереди сообщений?
options:
  - "Датчик (gauge): значение растёт и падает"
  - "Счётчик (counter)"
  - "Гистограмма"
  - "Лог"
answer: 0
explain: |
  Счётчик только растёт — им считают события. Гистограмма — для распределения значений вроде времени ответа.
variants:
  - prompt: Каким типом метрики измерять время ответа API, чтобы видеть p95 и p99?
    options:
      - "Гистограмма"
      - "Счётчик"
      - "Датчик"
      - "Лог"
    explain: |
      Гистограмма хранит распределение по интервалам, из него вычисляются перцентили.
```

```quiz
id: percentile
type: choice
prompt: Почему для времени ответа смотрят на p99, а не только на среднее?
options:
  - "Среднее скрывает редкие очень медленные запросы, а p99 показывает, сколько ждут самые невезучие 1 % пользователей"
  - "Среднее нельзя вычислить"
  - "p99 всегда меньше среднего"
  - "Так требует Prometheus"
answer: 0
explain: |
  99 запросов по 50 мс и один по 5 с дают среднее около 100 мс — проблема незаметна.
```

```quiz
id: cardinality
type: choice
prompt: Почему нельзя добавлять userId тегом к метрике запросов?
options:
  - "Каждое уникальное значение тега создаёт отдельный временной ряд; миллионы пользователей — миллионы рядов"
  - "userId — секретные данные"
  - "Теги не поддерживают числа"
  - "Можно, это рекомендуется"
answer: 0
explain: |
  Это высокая кардинальность. Конкретного пользователя ищут в логах и трейсах, а не в метриках.
```

::::

::::part Трейсинг и OpenTelemetry

### Распределённый трейсинг

**Трейс** — путь одного запроса через систему. Он состоит из **спанов** (span): каждый спан — одна операция с началом, длительностью, именем и атрибутами: входящий HTTP-запрос, запрос к базе, вызов другого сервиса, публикация сообщения. Спаны вложены друг в друга: у каждого есть родитель.

```text
POST /orders                         [=============== 820 ms ===============]
  ├ orders: SELECT customers           [= 12 ms]
  ├ HTTP GET catalog/products/5          [==== 140 ms ====]
  │   └ catalog: SELECT products            [= 9 ms]
  ├ HTTP POST payments/charge                      [========= 610 ms =========]
  │   └ payments: call bank                          [======== 590 ms ========]
  └ publish OrderPlaced                                                    [3 ms]
```

На такой диаграмме сразу видно: время уходит в банк, а не в наш код.

### Распространение контекста

Чтобы спаны из разных сервисов сложились в один трейс, контекст (TraceId и id родительского спана) передаётся с запросом. Стандарт **W3C Trace Context** — заголовок `traceparent`:

```text
traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01
             версия  trace id (общий для запроса)  parent span id  флаги
```

Для сообщений контекст кладут в заголовки сообщения, чтобы обработчик продолжил тот же трейс.

### В .NET: Activity

В .NET спан — это `System.Diagnostics.Activity`, а источник спанов — `ActivitySource`:

```csharp
private static readonly ActivitySource Source = new("Shop.Orders");

public async Task PlaceAsync(Order order)
{
    using var activity = Source.StartActivity("PlaceOrder");
    activity?.SetTag("order.id", order.Id);
    // ... работа; вложенные вызовы станут дочерними спанами
}
```

`activity?.` с вопросительным знаком: если никто не слушает этот источник, `StartActivity` вернёт `null` и ничего не будет стоить. ASP.NET Core, `HttpClient`, EF Core, Npgsql создают свои спаны сами.

### OpenTelemetry

**OpenTelemetry** (OTel) — открытый стандарт и набор библиотек для сбора логов, метрик и трейсов. Код инструментируется один раз, а данные отправляются в любую систему: Jaeger, Grafana Tempo, Zipkin, Prometheus, облачные сервисы. Без привязки к конкретному поставщику.

```csharp
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("orders"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("Shop.Orders")
        .AddOtlpExporter())
    .WithMetrics(m => m
        .AddAspNetCoreInstrumentation()
        .AddMeter("Shop.Orders")
        .AddOtlpExporter());
```

Данные обычно отправляются по протоколу **OTLP** в **OpenTelemetry Collector**, а он уже раскладывает их по хранилищам. Для локальной разработки удобен дашборд .NET Aspire.

### Сэмплирование

Записывать каждый трейс при тысячах запросов в секунду дорого. **Сэмплирование** сохраняет только часть: например, 10 % случайных. Умнее — **tail sampling** в коллекторе: сохранять все трейсы с ошибками и медленные, а из обычных — малую долю.

:::level middle

### Алерты

Алерт должен означать «нужно действовать», иначе к ним привыкают и перестают реагировать. Алертят по **симптомам**, которые видит пользователь (ошибки, задержка по RED), а не по причинам (загрузка CPU 80 % — не проблема, если пользователи довольны). **SLO** (цель уровня обслуживания) — например, «99,9 % запросов быстрее 300 мс за 30 дней»; **бюджет ошибок** — сколько можно нарушить SLO, прежде чем остановить выпуск новых функций и заняться надёжностью.

### Логи, метрики и трейсы вместе

Типичный разбор: алерт по метрике (p99 вырос) → **экземпляр** (exemplar) на графике ведёт к конкретному медленному трейсу → в трейсе виден медленный спан → по TraceId находятся логи этого запроса с подробностями. Поэтому все три вида данных связывают общими идентификаторами.

```quiz
id: alert-symptom
type: choice
prompt: По какому сигналу лучше настраивать алерт для дежурного?
options:
  - "Доля ошибок запросов к API выше 2 % в течение 5 минут"
  - "Загрузка процессора выше 70 %"
  - "Каждая запись уровня Warning"
  - "Каждый перезапуск экземпляра"
answer: 0
explain: |
  Ошибки и задержки — симптомы, которые видят пользователи. Высокий CPU при довольных пользователях действий не требует.
```

:::

```quiz
id: three-pillars
type: choice
prompt: Что лучше всего ответит на вопрос «на каком шаге тратится время в медленном запросе через пять сервисов»?
options:
  - "Распределённый трейс со спанами каждого шага"
  - "Метрика числа запросов"
  - "Лог одного сервиса"
  - "Датчик памяти"
answer: 0
explain: |
  Метрики показывают, что в целом стало медленно, логи — подробности в одном месте, трейс — путь и время по шагам.
variants:
  - prompt: Что лучше всего подходит для графика «доля ошибок за последние сутки» и алерта по нему?
    options:
      - "Метрики"
      - "Трейсы"
      - "Логи с интерполяцией"
      - "Дамп памяти"
    explain: |
      Метрики — дешёвые числа во времени, на них строят графики и алерты.
```

```quiz
id: trace-propagation
type: choice
prompt: Как спаны из разных сервисов объединяются в один трейс?
options:
  - "Контекст трейса (trace id и id родительского спана) передаётся с запросом, например в заголовке traceparent"
  - "По совпадению времени"
  - "Сервисы пишут в одну базу"
  - "Объединение невозможно"
answer: 0
explain: |
  Это стандарт W3C Trace Context. Для сообщений контекст кладут в заголовки сообщения.
variants:
  - prompt: Какой тип в .NET представляет спан трейса?
    options:
      - "System.Diagnostics.Activity"
      - "System.Threading.Task"
      - "ILogger"
      - "HttpContext"
    explain: |
      Спаны создаются через `ActivitySource.StartActivity`, а OpenTelemetry их собирает и экспортирует.
```

```quiz
id: otel-why
type: choice
prompt: Что даёт OpenTelemetry?
options:
  - "Единый стандарт сбора логов, метрик и трейсов с отправкой в любую систему без привязки к поставщику"
  - "Новую базу данных для логов"
  - "Замену ASP.NET Core"
  - "Автоматическое исправление ошибок"
answer: 0
explain: |
  Код инструментируется один раз, а Jaeger, Prometheus или облачный сервис выбираются настройкой экспортёра.
```

::::

::::practice

```quiz
id: template-task
type: code
lang: csharp
prompt: |
  Допишите `LogTemplate.Parse` — разбор шаблона сообщения, как его делает структурный логгер. `Parse(template, args)` возвращает `LogEntry`: `Message` — текст с подставленными значениями, `Fields` — словарь «имя → значение» в порядке появления. Плейсхолдеры `{Name}` сопоставляются с аргументами **по порядку**, а не по имени. `{{` и `}}` — экранированные фигурные скобки. Числа и даты форматируются в `InvariantCulture`. Аргументов меньше, чем плейсхолдеров, — оставшиеся плейсхолдеры выводятся как есть (`{Name}`) и в `Fields` не попадают; лишние аргументы игнорируются. Повтор имени — значение берётся из первого вхождения, в `Fields` одно поле.
starter: |
  public record LogEntry(string Message, List<KeyValuePair<string, object?>> Fields);

  public static class LogTemplate
  {
      public static LogEntry Parse(string template, params object?[] args)
      {
      }
  }
tests: |
  var e = LogTemplate.Parse("Order {OrderId} placed by {UserId} for {Total}", 42, "ann", 1500.5m);
  Assert.Equal("Order 42 placed by ann for 1500.5", e.Message);
  Assert.Equal(new List<string> { "OrderId", "UserId", "Total" }, e.Fields.Select(f => f.Key).ToList());
  Assert.Equal((object)42, e.Fields[0].Value);

  var esc = LogTemplate.Parse("Json {{\"id\": {Id}}}", 7);
  Assert.Equal("Json {\"id\": 7}", esc.Message);
  Assert.Equal(1, esc.Fields.Count);

  var few = LogTemplate.Parse("{A} and {B}", 1);
  Assert.Equal("1 and {B}", few.Message);
  Assert.Equal(1, few.Fields.Count);

  var rep = LogTemplate.Parse("{X} then {X}", 5, 6);
  Assert.Equal("5 then 6", rep.Message);
  Assert.Equal(1, rep.Fields.Count);
  Assert.Equal((object)5, rep.Fields[0].Value);

  Assert.Equal("null is {N}", LogTemplate.Parse("{V} is {{N}}", new object?[] { null }).Message);
solution: |
  public record LogEntry(string Message, List<KeyValuePair<string, object?>> Fields);

  public static class LogTemplate
  {
      public static LogEntry Parse(string template, params object?[] args)
      {
          var sb = new StringBuilder();
          var fields = new List<KeyValuePair<string, object?>>();
          int argIndex = 0;

          for (int i = 0; i < template.Length; i++)
          {
              char c = template[i];
              if (c == '{' && i + 1 < template.Length && template[i + 1] == '{') { sb.Append('{'); i++; continue; }
              if (c == '}' && i + 1 < template.Length && template[i + 1] == '}') { sb.Append('}'); i++; continue; }
              if (c == '{')
              {
                  int end = template.IndexOf('}', i);
                  if (end < 0) { sb.Append(template[i..]); break; }
                  var name = template[(i + 1)..end];
                  if (argIndex < args.Length)
                  {
                      var value = args[argIndex++];
                      sb.Append(Format(value));
                      if (!fields.Any(f => f.Key == name)) fields.Add(new(name, value));
                  }
                  else
                  {
                      sb.Append('{').Append(name).Append('}');
                  }
                  i = end;
                  continue;
              }
              sb.Append(c);
          }
          return new LogEntry(sb.ToString(), fields);
      }

      private static string Format(object? value) => value switch
      {
          null => "null",
          IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
          _ => value.ToString() ?? "",
      };
  }
explain: |
  Сопоставление идёт по позиции, поэтому имена в шаблоне — это имена полей для поиска, а не имена переменных. Именно поэтому шаблон должен быть константой: если собрать его интерполяцией, каждое сообщение станет новым шаблоном, и группировка по нему сломается. Анализатор CA2254 в .NET предупреждает об этом.
variants:
  - prompt: |
      Допишите `Percentiles` — расчёт перцентилей времени ответа методом ближайшего ранга. `Add(ms)` добавляет измерение (отрицательное — `ArgumentOutOfRangeException`). `Get(p)` для `p` от 0 (не включая) до 100 включительно: отсортировать значения, ранг = `ceil(p / 100 * n)`, вернуть элемент с этим рангом (ранги с 1). Нет измерений — `InvalidOperationException`. `Average` — среднее, округлённое до 1 знака (`MidpointRounding.AwayFromZero`). `Count`.
    starter: |
      public class Percentiles
      {
          public int Count => throw new NotImplementedException();
          public double Average => throw new NotImplementedException();

          public void Add(double ms)
          {
          }

          public double Get(double p)
          {
          }
      }
    tests: |
      var stats = new Percentiles();
      for (int i = 0; i < 99; i++) stats.Add(50);
      stats.Add(5000);

      Assert.Equal(100, stats.Count);
      Assert.Equal(99.5, stats.Average);
      Assert.Equal(50.0, stats.Get(50));
      Assert.Equal(50.0, stats.Get(99));
      Assert.Equal(5000.0, stats.Get(99.5));
      Assert.Equal(5000.0, stats.Get(100));

      var small = new Percentiles();
      foreach (var v in new[] { 30.0, 10, 20, 40 }) small.Add(v);
      Assert.Equal(20.0, small.Get(50));
      Assert.Equal(40.0, small.Get(90));
      Assert.Equal(10.0, small.Get(1));

      Assert.Throws<InvalidOperationException>(() => new Percentiles().Get(50));
      Assert.Throws<ArgumentOutOfRangeException>(() => small.Add(-1));
      Assert.Throws<ArgumentOutOfRangeException>(() => small.Get(0));
    solution: |
      public class Percentiles
      {
          private readonly List<double> _values = new();

          public int Count => _values.Count;
          public double Average => Math.Round(_values.Average(), 1, MidpointRounding.AwayFromZero);

          public void Add(double ms)
          {
              if (ms < 0) throw new ArgumentOutOfRangeException(nameof(ms));
              _values.Add(ms);
          }

          public double Get(double p)
          {
              if (p <= 0 || p > 100) throw new ArgumentOutOfRangeException(nameof(p));
              if (_values.Count == 0) throw new InvalidOperationException("No measurements");
              var sorted = _values.OrderBy(v => v).ToList();
              var rank = (int)Math.Ceiling(p / 100 * sorted.Count);
              return sorted[rank - 1];
          }
      }
    explain: |
      Среднее 99,5 мс выглядит прилично, а p99.5 показывает запрос на 5 секунд. Системы метрик не хранят все значения: гистограмма раскладывает их по интервалам (bucket), и перцентиль оценивается по интервалам — приблизительно, зато дёшево.
```

```quiz
id: trace-task
type: code
lang: csharp
prompt: |
  Допишите `TraceAnalyzer`. Спан: `Span(string Id, string? ParentId, string Service, string Name, int StartMs, int DurationMs)`. `Critical(spans)` — путь от корневого спана (без родителя) вниз: на каждом шаге выбирается **самый долгий** дочерний спан (по `DurationMs`; при равенстве — с меньшим `Id`, Ordinal); путь — список имён в формате `"service: name"`. `SelfTime(spans, id)` — собственное время спана: его длительность минус суммарная длительность прямых детей (не меньше 0). `ByService(spans)` — суммарное собственное время по сервисам, отсортированное по убыванию времени, затем по имени сервиса. Корень в трейсе один.
starter: |
  public record Span(string Id, string? ParentId, string Service, string Name, int StartMs, int DurationMs);

  public static class TraceAnalyzer
  {
      public static List<string> Critical(List<Span> spans)
      {
      }

      public static int SelfTime(List<Span> spans, string id)
      {
      }

      public static List<(string Service, int Ms)> ByService(List<Span> spans)
      {
      }
  }
tests: |
  var spans = new List<Span>
  {
      new("1", null, "gateway", "POST /orders", 0, 820),
      new("2", "1", "orders", "SELECT customers", 5, 12),
      new("3", "1", "catalog", "GET product", 20, 140),
      new("4", "3", "catalog", "SELECT products", 30, 9),
      new("5", "1", "payments", "charge", 170, 610),
      new("6", "5", "bank", "call bank", 180, 590),
      new("7", "1", "orders", "publish OrderPlaced", 790, 3),
  };

  Assert.Equal(new List<string> { "gateway: POST /orders", "payments: charge", "bank: call bank" }, TraceAnalyzer.Critical(spans));
  Assert.Equal(55, TraceAnalyzer.SelfTime(spans, "1"));
  Assert.Equal(131, TraceAnalyzer.SelfTime(spans, "3"));
  Assert.Equal(590, TraceAnalyzer.SelfTime(spans, "6"));
  Assert.Equal(new List<(string, int)>
  {
      ("bank", 590), ("catalog", 140), ("gateway", 55), ("payments", 20), ("orders", 15),
  }, TraceAnalyzer.ByService(spans));

  var parallel = new List<Span>
  {
      new("a", null, "api", "root", 0, 100),
      new("b", "a", "x", "left", 0, 100),
      new("c", "a", "y", "right", 0, 100),
  };
  Assert.Equal(0, TraceAnalyzer.SelfTime(parallel, "a"));
  Assert.Equal(new List<string> { "api: root", "x: left" }, TraceAnalyzer.Critical(parallel));
solution: |
  public record Span(string Id, string? ParentId, string Service, string Name, int StartMs, int DurationMs);

  public static class TraceAnalyzer
  {
      private static IEnumerable<Span> Children(List<Span> spans, string id) =>
          spans.Where(s => s.ParentId == id);

      public static List<string> Critical(List<Span> spans)
      {
          var path = new List<string>();
          var current = spans.Single(s => s.ParentId is null);
          while (true)
          {
              path.Add($"{current.Service}: {current.Name}");
              var next = Children(spans, current.Id)
                  .OrderByDescending(s => s.DurationMs)
                  .ThenBy(s => s.Id, StringComparer.Ordinal)
                  .FirstOrDefault();
              if (next is null) return path;
              current = next;
          }
      }

      public static int SelfTime(List<Span> spans, string id)
      {
          var span = spans.Single(s => s.Id == id);
          var children = Children(spans, id).Sum(s => s.DurationMs);
          return Math.Max(0, span.DurationMs - children);
      }

      public static List<(string Service, int Ms)> ByService(List<Span> spans) =>
          spans
              .GroupBy(s => s.Service)
              .Select(g => (Service: g.Key, Ms: g.Sum(s => SelfTime(spans, s.Id))))
              .OrderByDescending(x => x.Ms)
              .ThenBy(x => x.Service, StringComparer.Ordinal)
              .ToList();
  }
explain: |
  Собственное время показывает, где работа делается, а не где её ждут: у шлюза 820 мс общих, но своих — 55. Путь по самым долгим спанам ведёт к банку — именно его ускорение сократит запрос, а ускорение каталога почти ничего не даст. (Строгий критический путь учитывает ещё и параллельность спанов, но для разбора обычно хватает этого правила.) Так читают диаграммы в Jaeger и Tempo. Ограничение 0 нужно для параллельных детей: их суммарная длительность может превышать родителя.
variants:
  - prompt: |
      Допишите `TraceParent` — разбор и создание заголовка W3C `traceparent` вида `00-<trace-id>-<parent-id>-<flags>`: версия `00`, trace id — 32 шестнадцатеричных символа в нижнем регистре, не все нули; parent id — 16 таких символов, не все нули; флаги — 2 символа, `01` означает «записывается» (sampled). `TryParse(header, out ctx)` возвращает `false` при любом нарушении формата. `Child(ctx, newSpanId)` — контекст для исходящего вызова: тот же trace id и флаги, новый parent id (проверяется как parent id, иначе `ArgumentException`). `ToString()` контекста — снова заголовок.
    starter: |
      public record TraceContext(string TraceId, string ParentId, bool Sampled)
      {
          public override string ToString() => throw new NotImplementedException();
      }

      public static class TraceParent
      {
          public static bool TryParse(string header, out TraceContext? ctx)
          {
          }

          public static TraceContext Child(TraceContext ctx, string newSpanId)
          {
          }
      }
    tests: |
      var header = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
      Assert.True(TraceParent.TryParse(header, out var ctx));
      Assert.Equal("4bf92f3577b34da6a3ce929d0e0e4736", ctx!.TraceId);
      Assert.Equal("00f067aa0ba902b7", ctx.ParentId);
      Assert.True(ctx.Sampled);
      Assert.Equal(header, ctx.ToString());

      var child = TraceParent.Child(ctx, "b7ad6b7169203331");
      Assert.Equal("00-4bf92f3577b34da6a3ce929d0e0e4736-b7ad6b7169203331-01", child.ToString());

      Assert.True(TraceParent.TryParse("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00", out var off));
      Assert.False(off!.Sampled);

      Assert.False(TraceParent.TryParse("00-00000000000000000000000000000000-00f067aa0ba902b7-01", out _));
      Assert.False(TraceParent.TryParse("00-4BF92F3577B34DA6A3CE929D0E0E4736-00f067aa0ba902b7-01", out _));
      Assert.False(TraceParent.TryParse("00-4bf92f3577b34da6a3ce929d0e0e4736-0000000000000000-01", out _));
      Assert.False(TraceParent.TryParse("01-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01", out _));
      Assert.False(TraceParent.TryParse("00-4bf92f35-00f067aa0ba902b7-01", out _));
      Assert.False(TraceParent.TryParse("garbage", out _));
      Assert.Throws<ArgumentException>(() => TraceParent.Child(ctx, "xyz"));
    solution: |
      public record TraceContext(string TraceId, string ParentId, bool Sampled)
      {
          public override string ToString() => $"00-{TraceId}-{ParentId}-{(Sampled ? "01" : "00")}";
      }

      public static class TraceParent
      {
          private static bool IsHex(string s, int length) =>
              s.Length == length
              && s.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f')
              && s.Any(c => c != '0');

          public static bool TryParse(string header, out TraceContext? ctx)
          {
              ctx = null;
              var parts = header.Split('-');
              if (parts.Length != 4 || parts[0] != "00") return false;
              if (!IsHex(parts[1], 32) || !IsHex(parts[2], 16)) return false;
              if (parts[3] != "00" && parts[3] != "01") return false;
              ctx = new TraceContext(parts[1], parts[2], parts[3] == "01");
              return true;
          }

          public static TraceContext Child(TraceContext ctx, string newSpanId)
          {
              if (!IsHex(newSpanId, 16)) throw new ArgumentException("Invalid span id", nameof(newSpanId));
              return ctx with { ParentId = newSpanId };
          }
      }
    explain: |
      Trace id не меняется на всём пути запроса — по нему собираются спаны и логи. Parent id в каждом исходящем вызове — id текущего спана, поэтому принимающий сервис знает, к какому спану прицепить свой. Флаг sampled передаёт решение о записи трейса дальше, чтобы трейс не обрывался посередине. В .NET всё это делают `Activity` и `HttpClient` автоматически.
```

::::

::::traps

- **Интерполяция в логах убивает структуру**: только шаблоны с константной строкой.
- **Секреты и персональные данные — не в логи.**
- **Среднее время ответа скрывает хвосты** — смотрите p95, p99.
- **Счётчик только растёт**; текущие значения — датчик.
- **`userId` в тегах метрик — высокая кардинальность.**
- **Без передачи контекста трейс рвётся на куски** — для сообщений тоже.
- **`activity?.`** — `StartActivity` возвращает `null`, если никто не слушает.
- **Алерты — по симптомам, а не по причинам.**

::::

::::summary

```quiz
id: observability-recall
type: recall
prompt: Как устроена наблюдаемость в .NET-сервисах?
answer: |
  **Три столпа:** логи (что произошло), метрики (сколько и как быстро), трейсы (где время и ошибка). Мониторинг — что сломалось, наблюдаемость — почему.
  **Логи:** структурные, шаблон с именованными параметрами (не интерполяция), `[LoggerMessage]`; уровни и фильтры в конфигурации; корреляция по TraceId; `BeginScope`; без секретов. Хранилища: Seq, Elasticsearch, Loki.
  **Метрики:** counter, gauge, histogram; перцентили p50/p95/p99 вместо среднего; RED и USE; `System.Diagnostics.Metrics`, `IMeterFactory`; теги без высокой кардинальности; Prometheus + Grafana.
  **Трейсинг:** трейс из спанов с родителями; W3C `traceparent` (trace id, parent id, flags), контекст в заголовках сообщений; в .NET — `Activity`/`ActivitySource`, `activity?.`.
  **OpenTelemetry:** единый стандарт, `AddOpenTelemetry().WithTracing().WithMetrics()`, OTLP, Collector, бэкенды Jaeger/Tempo/Prometheus; сэмплирование, tail sampling.
  **Middle:** алерты по симптомам, SLO и бюджет ошибок; связка метрика → exemplar → трейс → логи.
```

::::

::::test

```quiz
id: test-monitoring-vs
type: choice
part: "Логи"
prompt: Чем наблюдаемость отличается от мониторинга?
options:
  - "Мониторинг сообщает, что что-то сломалось, наблюдаемость позволяет разобраться почему"
  - "Это одно и то же"
  - "Мониторинг — для логов, наблюдаемость — для базы"
  - "Наблюдаемость не использует метрики"
answer: 0
explain: |
  Алерт по метрике — мониторинг. Поиск причины по трейсам и логам — наблюдаемость.
```

```quiz
id: test-log-secret
type: choice
part: "Логи"
prompt: Что из этого нельзя писать в логи?
options:
  - "JWT-токен пользователя"
  - "Идентификатор заказа"
  - "Время выполнения запроса"
  - "Код ответа HTTP"
answer: 0
explain: |
  Токен из лога позволит действовать от имени пользователя. Логи читают многие и хранят долго.
```

```quiz
id: test-log-level-prod
type: choice
part: "Логи"
prompt: Почему в продакшене для категории Microsoft.EntityFrameworkCore часто ставят уровень Warning?
options:
  - "На уровне Information EF Core пишет каждый SQL-запрос, и логи тонут в шуме"
  - "EF Core не поддерживает Information"
  - "Чтобы скрыть ошибки"
  - "Это ускоряет базу данных"
answer: 0
explain: |
  Подробные SQL-логи включают на время разбора проблемы.
```

```quiz
id: test-scope
type: choice
part: "Логи"
prompt: Что делает logger.BeginScope с полем OrderId?
options:
  - "Добавляет OrderId ко всем записям лога внутри области"
  - "Создаёт новый логгер для каждого заказа"
  - "Открывает транзакцию"
  - "Отключает логирование"
answer: 0
explain: |
  Не нужно передавать OrderId в каждый вызов логгера вручную.
```

```quiz
id: test-counter
type: choice
part: "Метрики"
prompt: Какой тип метрики подходит для числа оформленных заказов?
options:
  - "Счётчик (counter)"
  - "Датчик (gauge)"
  - "Гистограмма"
  - "Трейс"
answer: 0
explain: |
  Заказы только прибавляются. По скорости роста счётчика видно «заказов в минуту».
```

```quiz
id: test-red
type: choice
part: "Метрики"
prompt: Что означает RED в метриках сервиса?
options:
  - "Rate, Errors, Duration — частота запросов, доля ошибок, время ответа"
  - "Read, Execute, Delete"
  - "Redis, Elastic, Docker"
  - "Retry, Escalate, Deploy"
answer: 0
explain: |
  Три метрики, которые показывают здоровье сервиса глазами пользователя.
```

```quiz
id: test-prometheus
type: choice
part: "Метрики"
prompt: Как Prometheus обычно получает метрики сервиса?
options:
  - "Сам периодически опрашивает эндпоинт сервиса (например, /metrics)"
  - "Читает логи"
  - "Подключается к базе сервиса"
  - "Получает их по электронной почте"
answer: 0
explain: |
  Это модель pull. Через OTLP метрики можно и отправлять (push) в коллектор.
```

```quiz
id: test-builtin-metrics
type: choice
part: "Метрики"
prompt: Какие метрики ASP.NET Core публикует без дополнительного кода?
options:
  - "Длительность HTTP-запросов и число активных запросов"
  - "Выручку магазина"
  - "Число зарегистрированных пользователей"
  - "Никакие"
answer: 0
explain: |
  Бизнес-метрики создаются своим кодом через `Meter`.
```

```quiz
id: test-span
type: choice
part: "Трейсинг и OpenTelemetry"
prompt: Что такое спан (span) в трейсинге?
options:
  - "Одна операция в рамках трейса: имя, время начала, длительность, атрибуты и ссылка на родителя"
  - "Весь запрос целиком"
  - "Строка лога"
  - "Метрика времени"
answer: 0
explain: |
  Трейс — дерево спанов одного запроса.
```

```quiz
id: test-traceparent
type: choice
part: "Трейсинг и OpenTelemetry"
prompt: Что передаёт заголовок traceparent?
options:
  - "Версию, trace id, id родительского спана и флаги сэмплирования"
  - "Токен авторизации"
  - "Имя пользователя"
  - "Размер ответа"
answer: 0
explain: |
  Это стандарт W3C Trace Context.
```

```quiz
id: test-otlp
type: choice
part: "Трейсинг и OpenTelemetry"
prompt: Зачем между сервисами и хранилищами ставят OpenTelemetry Collector?
options:
  - "Принимать данные по OTLP, обрабатывать (сэмплирование, фильтры) и отправлять в нужные хранилища"
  - "Хранить данные вечно"
  - "Заменять базу данных"
  - "Компилировать сервисы"
answer: 0
explain: |
  Сервисам не нужно знать, куда в итоге уходят данные: это настраивается в коллекторе.
```

```quiz
id: test-tail-sampling
type: choice
part: "Трейсинг и OpenTelemetry"
prompt: Чем tail sampling лучше простого случайного сэмплирования 10 %?
options:
  - "Решение принимается после завершения трейса, поэтому можно сохранить все трейсы с ошибками и медленные"
  - "Сохраняет все трейсы бесплатно"
  - "Не требует коллектора"
  - "Ничем"
answer: 0
explain: |
  Случайное сэмплирование может потерять именно тот редкий медленный запрос, который нужен.
```

```quiz
id: test-slo
type: choice
part: "Трейсинг и OpenTelemetry"
level: middle
prompt: SLO — 99,9 % успешных запросов за 30 дней. Что такое бюджет ошибок?
options:
  - "Допустимые 0,1 % неудачных запросов: пока бюджет не исчерпан, можно выпускать новые функции, иначе — заняться надёжностью"
  - "Деньги на исправление ошибок"
  - "Число разработчиков на дежурстве"
  - "Лимит логов"
answer: 0
explain: |
  Бюджет ошибок превращает надёжность в измеримую величину для решений.
```

```quiz
id: test-exemplar
type: choice
part: "Трейсинг и OpenTelemetry"
level: middle
prompt: Что даёт exemplar на графике метрики времени ответа?
options:
  - "Ссылку на конкретный трейс, попавший в эту точку графика, — можно сразу перейти к медленному запросу"
  - "Пример кода метрики"
  - "Среднее значение"
  - "Прогноз нагрузки"
answer: 0
explain: |
  Так метрики связываются с трейсами, а трейсы — с логами по TraceId.
```

::::
