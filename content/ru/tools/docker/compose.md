---
id: tools.docker.compose
title: Docker Compose и окружение разработки
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 2
requires: [tools.docker.containers]
quickCheck: [compose-why, depends-on-healthy, compose-dns, env-substitution]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-many-runs
type: choice
prompt: Для локальной разработки нужны API, PostgreSQL, Redis и RabbitMQ. Каждый раз набирать четыре длинные команды docker run с сетями и томами неудобно. Что поможет?
options:
  - "Описать все сервисы в одном файле docker compose и поднимать их одной командой"
  - "Установить все программы прямо на компьютер"
  - "Запускать только API без зависимостей"
  - "Записать команды в заметки"
answer: 0
explain: |
  Compose — декларативное описание набора контейнеров: какие образы, порты, тома, переменные и в каком порядке запускать.
```

::::

::::part compose.yaml

### Что такое Docker Compose

**Docker Compose** описывает приложение из нескольких контейнеров в одном YAML-файле (`compose.yaml` или `docker-compose.yml`) и управляет ими как целым. Compose сам создаёт общую сеть, тома и запускает контейнеры в нужном порядке.

```text
services:
  api:
    build: .
    ports:
      - "8080:8080"
    environment:
      ConnectionStrings__Default: "Host=db;Database=shop;Username=postgres;Password=${DB_PASSWORD}"
      Redis__Configuration: "cache:6379"
    depends_on:
      db:
        condition: service_healthy
      cache:
        condition: service_started

  db:
    image: postgres:18
    environment:
      POSTGRES_PASSWORD: ${DB_PASSWORD}
      POSTGRES_DB: shop
    volumes:
      - pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 5s
      retries: 10

  cache:
    image: redis:8

volumes:
  pgdata:
```

### Основные элементы

- **services** — контейнеры. У каждого либо `image` (готовый образ), либо `build` (собрать из Dockerfile).
- **ports** — проброс на хост. Нужен, только если к сервису обращаются **с хоста** (браузер, IDE). Сервисы между собой общаются по внутренней сети без проброса.
- **environment** — переменные окружения. `${DB_PASSWORD}` подставляется из окружения или файла `.env` рядом с compose-файлом.
- **volumes** — тома; именованные тома объявляются в корневом разделе `volumes`.
- **depends_on** — порядок запуска.
- **healthcheck** — команда проверки здоровья контейнера.

### Имена сервисов — это адреса

Compose создаёт сеть, в которой каждый сервис доступен **по имени сервиса**: из `api` база доступна как `db:5432`, Redis — как `cache:6379`. Поэтому в строке подключения `Host=db`, а не `localhost`.

### Команды

```shell
docker compose up -d            # собрать при необходимости и запустить всё в фоне
docker compose ps               # состояние сервисов
docker compose logs -f api      # логи одного сервиса
docker compose up -d --build    # пересобрать образы и перезапустить
docker compose down             # остановить и удалить контейнеры и сеть
docker compose down -v          # ... и тома (данные пропадут)
docker compose exec db psql -U postgres
```

```quiz
id: compose-why
type: choice
prompt: Что даёт Docker Compose по сравнению с отдельными командами docker run?
options:
  - "Декларативное описание всех сервисов, сети, томов и порядка запуска в одном файле и управление ими одной командой"
  - "Контейнеры работают быстрее"
  - "Не нужны образы"
  - "Можно обойтись без Docker"
answer: 0
explain: |
  Файл хранится в репозитории, и любой разработчик поднимает окружение командой `docker compose up -d`.
variants:
  - prompt: Что сделает docker compose down -v?
    options:
      - "Остановит и удалит контейнеры, сеть и тома — данные баз пропадут"
      - "Только остановит контейнеры"
      - "Удалит образы"
      - "Обновит версии сервисов"
    explain: |
      Без `-v` тома сохраняются, и при следующем `up` данные на месте.
```

```quiz
id: compose-dns
type: choice
prompt: В compose-файле есть сервисы api и db. Как api подключается к базе?
options:
  - "По имени сервиса: Host=db — Compose создаёт общую сеть с такими именами"
  - "Host=localhost"
  - "По IP-адресу хоста"
  - "Только через проброшенный на хост порт"
answer: 0
explain: |
  Внутри сети Compose имя сервиса разрешается в адрес его контейнера.
variants:
  - prompt: Нужно ли пробрасывать порт базы (ports) для того, чтобы к ней подключался сервис api в том же compose-файле?
    options:
      - "Нет: сервисы общаются по внутренней сети; ports нужен для доступа с хоста"
      - "Да, всегда"
      - "Да, иначе контейнеры не видят друг друга"
      - "Только для PostgreSQL"
    explain: |
      Проброс оставляют, если с базой работают из IDE или psql на хосте.
```

::::

::::part Зависимости и конфигурация

### depends_on и готовность

`depends_on: [db]` гарантирует только, что контейнер `db` **запущен** раньше `api`. Но «запущен» не значит «готов»: PostgreSQL ещё несколько секунд инициализируется и не принимает подключения. Приложение стартует и падает.

Решения:

- `healthcheck` у базы и `condition: service_healthy` у зависимого сервиса — Compose дождётся, пока проверка здоровья не станет успешной;
- **устойчивость в самом приложении** — повторять подключение при старте. Это нужно в любом случае: в продакшене база тоже может перезапуститься, а Kubernetes вообще не гарантирует порядок запуска.

### Переменные и .env

```text
# .env (не коммитить, если там секреты; коммитят .env.example)
DB_PASSWORD=dev_password
```

Подстановки в compose-файле:

- `${VAR}` — значение переменной (пусто, если не задана);
- `${VAR:-default}` — значение по умолчанию, если переменная не задана или пустая;
- `${VAR:?message}` — ошибка с сообщением, если не задана.

Для набора переменных одного сервиса удобно `env_file: .env.api`.

### Несколько файлов

`compose.yaml` — общее описание. `compose.override.yaml` подхватывается автоматически и дополняет его локальными настройками (проброс портов для отладки, монтирование кода). Для других окружений — явно: `docker compose -f compose.yaml -f compose.ci.yaml up`. Значения из следующего файла перекрывают предыдущий.

### Профили

Не все сервисы нужны всегда. `profiles: [tools]` у сервиса pgAdmin — и он поднимется только при `docker compose --profile tools up`.

```quiz
id: depends-on-healthy
type: choice
prompt: У сервиса api указано depends_on db без условий. API падает при старте, потому что база ещё не принимает подключения. Как исправить?
options:
  - "Добавить базе healthcheck, а у api указать condition: service_healthy; и сделать повтор подключения в приложении"
  - "Поменять порядок сервисов в файле"
  - "Убрать depends_on"
  - "Увеличить память контейнеру"
answer: 0
explain: |
  Обычный depends_on ждёт только запуска контейнера, а не готовности сервиса внутри него.
variants:
  - prompt: Что гарантирует depends_on без condition?
    options:
      - "Только что контейнер зависимости будет запущен раньше — не что сервис внутри готов"
      - "Что база готова принимать запросы"
      - "Что зависимость не упадёт"
      - "Ничего"
    explain: |
      Для ожидания готовности нужен healthcheck и `condition: service_healthy`.
```

```quiz
id: env-substitution
type: choice
prompt: Что подставит Compose вместо ${PORT:-8080}, если переменная PORT не задана?
options:
  - "8080"
  - "Пустую строку"
  - "Ошибку"
  - "Строку ${PORT:-8080}"
answer: 0
explain: |
  `:-` задаёт значение по умолчанию. `${PORT:?...}` вместо этого остановил бы запуск с ошибкой.
variants:
  - prompt: Как сделать, чтобы docker compose up отказался запускаться без заданной переменной DB_PASSWORD?
    options:
      - "Использовать ${DB_PASSWORD:?DB_PASSWORD is required}"
      - "Использовать ${DB_PASSWORD:-}"
      - "Использовать $DB_PASSWORD"
      - "Это невозможно"
    explain: |
      Лучше явная ошибка, чем база с пустым паролем.
```

```quiz
id: override-file
type: choice
prompt: Для чего обычно служит compose.override.yaml?
options:
  - "Для локальных дополнений к основному файлу (порты для отладки, монтирование кода); он подхватывается автоматически"
  - "Для продакшен-настроек"
  - "Для удаления сервисов"
  - "Это устаревший формат"
answer: 0
explain: |
  Значения из override перекрывают и дополняют основной файл.
```

::::

::::part Compose в разработке и тестах

### Окружение одной командой

Типичная схема: зависимости (база, кэш, брокер) — в Compose, а само приложение разработчик запускает из IDE с отладчиком, подключаясь к проброшенным портам (`Host=localhost;Port=5432`). Новый член команды клонирует репозиторий и выполняет `docker compose up -d` — и через минуту у него всё работает.

### Инициализация данных

Официальный образ PostgreSQL выполняет скрипты из `/docker-entrypoint-initdb.d/` при **первом** создании базы (когда том пуст):

```text
  db:
    image: postgres:18
    volumes:
      - pgdata:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
```

Если том уже есть, скрипты не запустятся — чтобы пересоздать базу, `docker compose down -v`. В .NET-проектах схему чаще создают миграциями EF Core при старте или отдельной командой.

### Интеграционные тесты

Для тестов Compose удобен в CI (`docker compose up -d --wait` ждёт здоровья всех сервисов). Но в .NET чаще используют **Testcontainers**: тест сам поднимает нужный контейнер, получает его случайный порт и удаляет после себя. Тесты не зависят от заранее запущенного окружения и не конфликтуют по портам.

### .NET Aspire

**.NET Aspire** решает ту же задачу кодом на C#: в проекте AppHost описываются сервисы и зависимости (`builder.AddPostgres("db")`, `.WithReference(db)`), строки подключения передаются автоматически, а дашборд показывает логи, метрики и трейсы всех сервисов. Это альтернатива Compose для локальной разработки .NET-систем.

:::level middle

### Compose и продакшен

Compose подходит для разработки, тестов и небольших развёртываний на одном сервере. Для продакшена с несколькими серверами, автоматическим восстановлением и обновлениями без простоя используют оркестратор (Kubernetes). Compose-файл не переносится туда напрямую, но описывает те же понятия: образ, переменные, тома, проверки здоровья.

### restart и ресурсы

`restart: unless-stopped` перезапускает упавший контейнер. В `deploy.resources.limits` задают лимиты памяти и CPU. `healthcheck` с `start_period` даёт приложению время на запуск, прежде чем неудачные проверки начнут считаться.

```quiz
id: initdb-once
type: choice
prompt: Вы поменяли SQL-скрипт в docker-entrypoint-initdb.d и перезапустили docker compose up, но изменения не применились. Почему?
options:
  - "Скрипты инициализации выполняются только при создании базы с пустым томом, а том уже существует"
  - "Compose не поддерживает SQL"
  - "Нужно перезагрузить компьютер"
  - "Скрипты выполняются только по воскресеньям"
answer: 0
explain: |
  Нужно удалить том (`docker compose down -v`) — данные пропадут — или применить изменения миграцией.
```

:::

```quiz
id: testcontainers-why
type: choice
prompt: Чем Testcontainers удобнее заранее поднятого docker compose для интеграционных тестов?
options:
  - "Тест сам поднимает чистый контейнер на случайном порту и удаляет его, не завися от внешнего окружения"
  - "Testcontainers не использует Docker"
  - "Тесты выполняются без базы"
  - "Это быстрее компилируется"
answer: 0
explain: |
  Нет конфликтов портов и мусора от прошлых запусков.
```

```quiz
id: ide-plus-compose
type: choice
prompt: Зависимости запущены в Compose с пробросом портов, а API вы запускаете из IDE на хосте. Какой Host в строке подключения к базе?
options:
  - "localhost (с проброшенным портом), потому что приложение работает на хосте, а не в сети Compose"
  - "db"
  - "Имя контейнера API"
  - "0.0.0.0"
answer: 0
explain: |
  Имена сервисов разрешаются только внутри сети Compose. С хоста база видна через проброшенный порт.
```

::::

::::practice

```quiz
id: startup-order-task
type: code
lang: csharp
prompt: |
  Допишите `ComposeOrder.Plan` — порядок запуска сервисов. На вход — словарь «сервис → список зависимостей». Вернуть «волны»: в первой — сервисы без зависимостей, в каждой следующей — сервисы, все зависимости которых уже в предыдущих волнах. Внутри волны — по алфавиту (Ordinal). Зависимость от неописанного сервиса — `ArgumentException($"Unknown service {name}")`. Цикл — `InvalidOperationException`, в сообщении — сервисы, которые не удалось запустить, через запятую по алфавиту: `"Cycle: a, b"`.
starter: |
  public static class ComposeOrder
  {
      public static List<List<string>> Plan(Dictionary<string, List<string>> services)
      {
      }
  }
tests: |
  var plan = ComposeOrder.Plan(new()
  {
      ["api"] = new() { "db", "cache", "broker" },
      ["worker"] = new() { "db", "broker" },
      ["db"] = new(),
      ["cache"] = new(),
      ["broker"] = new(),
      ["gateway"] = new() { "api" },
      ["migrator"] = new() { "db" },
  });
  Assert.Equal(new List<string> { "broker", "cache", "db" }, plan[0]);
  Assert.Equal(new List<string> { "api", "migrator", "worker" }, plan[1]);
  Assert.Equal(new List<string> { "gateway" }, plan[2]);
  Assert.Equal(3, plan.Count);

  var e = Assert.Throws<InvalidOperationException>(() => ComposeOrder.Plan(new()
  {
      ["a"] = new() { "b" },
      ["b"] = new() { "a" },
      ["c"] = new(),
      ["d"] = new() { "a" },
  }));
  Assert.Equal("Cycle: a, b, d", e.Message);

  var u = Assert.Throws<ArgumentException>(() => ComposeOrder.Plan(new() { ["api"] = new() { "db" } }));
  Assert.Equal("Unknown service db", u.Message);
solution: |
  public static class ComposeOrder
  {
      public static List<List<string>> Plan(Dictionary<string, List<string>> services)
      {
          foreach (var deps in services.Values)
              foreach (var d in deps)
                  if (!services.ContainsKey(d)) throw new ArgumentException($"Unknown service {d}");

          var started = new HashSet<string>();
          var waves = new List<List<string>>();
          while (started.Count < services.Count)
          {
              var wave = services
                  .Where(s => !started.Contains(s.Key) && s.Value.All(started.Contains))
                  .Select(s => s.Key)
                  .OrderBy(s => s, StringComparer.Ordinal)
                  .ToList();
              if (wave.Count == 0)
              {
                  var stuck = services.Keys.Where(s => !started.Contains(s)).OrderBy(s => s, StringComparer.Ordinal);
                  throw new InvalidOperationException("Cycle: " + string.Join(", ", stuck));
              }
              waves.Add(wave);
              started.UnionWith(wave);
          }
          return waves;
      }
  }
explain: |
  Это топологическая сортировка по уровням: сервисы одной волны можно запускать параллельно. Если очередную волну собрать не удалось, а незапущенные сервисы остались, — среди них есть цикл (`d` не в цикле, но ждёт `a`, поэтому тоже не запустится). Compose в этом случае откажется стартовать с похожей ошибкой.
variants:
  - prompt: |
      Допишите `ComposeEnv.Substitute(text, vars)` — подстановку переменных, как в compose-файле. `${NAME}` — значение или пустая строка; `${NAME:-default}` — значение, а если переменная не задана или пустая, — `default`; `${NAME:?message}` — значение, а если не задана или пустая, — `InvalidOperationException(message)`. `$$` — литеральный символ `$`. Незакрытая `${` — `FormatException`. Имя — латинские буквы, цифры и `_`.
    starter: |
      public static class ComposeEnv
      {
          public static string Substitute(string text, Dictionary<string, string> vars)
          {
          }
      }
    tests: |
      var vars = new Dictionary<string, string> { ["DB_PASSWORD"] = "secret", ["EMPTY"] = "", ["PORT"] = "5433" };
      Assert.Equal("Host=db;Password=secret", ComposeEnv.Substitute("Host=db;Password=${DB_PASSWORD}", vars));
      Assert.Equal("5433:5432", ComposeEnv.Substitute("${PORT:-5432}:5432", vars));
      Assert.Equal("8080", ComposeEnv.Substitute("${API_PORT:-8080}", vars));
      Assert.Equal("x", ComposeEnv.Substitute("${EMPTY:-x}", vars));
      Assert.Equal("[]", ComposeEnv.Substitute("[${MISSING}]", vars));
      Assert.Equal("cost $5", ComposeEnv.Substitute("cost $$5", vars));
      var e = Assert.Throws<InvalidOperationException>(() => ComposeEnv.Substitute("${TOKEN:?TOKEN is required}", vars));
      Assert.Equal("TOKEN is required", e.Message);
      Assert.Equal("secret", ComposeEnv.Substitute("${DB_PASSWORD:?no}", vars));
      Assert.Throws<FormatException>(() => ComposeEnv.Substitute("${PORT", vars));
    solution: |
      public static class ComposeEnv
      {
          public static string Substitute(string text, Dictionary<string, string> vars)
          {
              var sb = new StringBuilder();
              for (int i = 0; i < text.Length; i++)
              {
                  if (text[i] != '$') { sb.Append(text[i]); continue; }
                  if (i + 1 < text.Length && text[i + 1] == '$') { sb.Append('$'); i++; continue; }
                  if (i + 1 >= text.Length || text[i + 1] != '{') { sb.Append('$'); continue; }

                  int end = text.IndexOf('}', i);
                  if (end < 0) throw new FormatException("Unclosed ${");
                  var body = text[(i + 2)..end];
                  int nameEnd = 0;
                  while (nameEnd < body.Length && (char.IsAsciiLetterOrDigit(body[nameEnd]) || body[nameEnd] == '_')) nameEnd++;
                  var name = body[..nameEnd];
                  var rest = body[nameEnd..];
                  var value = vars.GetValueOrDefault(name) ?? "";

                  if (rest.StartsWith(":-")) sb.Append(value.Length > 0 ? value : rest[2..]);
                  else if (rest.StartsWith(":?"))
                      sb.Append(value.Length > 0 ? value : throw new InvalidOperationException(rest[2..]));
                  else sb.Append(value);
                  i = end;
              }
              return sb.ToString();
          }
      }
    explain: |
      `:-` и `:?` проверяют и «не задана», и «пустая» — двоеточие означает именно это. `$$` нужен, когда в значении действительно должен быть знак доллара, например в пароле или в команде оболочки. Перед запуском `docker compose config` показывает файл после всех подстановок — удобно для проверки.
```

```quiz
id: healthcheck-task
type: code
lang: csharp
prompt: |
  Допишите `HealthWaiter` — ожидание готовности сервиса, как `condition: service_healthy`. Конструктор: `(Func<bool> check, int retries, TimeSpan interval, TimeSpan startPeriod)`. `Wait()` вызывает `check` раз в `interval` (первая проверка — сразу, время не тратится на вызов). Неудачные проверки в течение `startPeriod` от начала не учитываются. Сервис здоров при первой успешной проверке — вернуть `(true, elapsed)`. Если учтённых неудач подряд стало `retries` — вернуть `(false, elapsed)`. Ожидание не настоящее: вместо `Thread.Sleep` прибавляйте `interval` к прошедшему времени. `Checks` — сколько раз вызвана проверка.
starter: |
  public class HealthWaiter
  {
      public int Checks { get; private set; }

      public HealthWaiter(Func<bool> check, int retries, TimeSpan interval, TimeSpan startPeriod)
      {
      }

      public (bool Healthy, TimeSpan Elapsed) Wait()
      {
      }
  }
tests: |
  int calls = 0;
  var db = new HealthWaiter(() => ++calls >= 4, retries: 5, TimeSpan.FromSeconds(5), TimeSpan.Zero);
  Assert.Equal((true, TimeSpan.FromSeconds(15)), db.Wait());
  Assert.Equal(4, db.Checks);

  var down = new HealthWaiter(() => false, retries: 3, TimeSpan.FromSeconds(5), TimeSpan.Zero);
  Assert.Equal((false, TimeSpan.FromSeconds(10)), down.Wait());
  Assert.Equal(3, down.Checks);

  var slow = new HealthWaiter(() => false, retries: 2, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(20));
  Assert.Equal((false, TimeSpan.FromSeconds(25)), slow.Wait());
  Assert.Equal(6, slow.Checks);

  int n = 0;
  var warm = new HealthWaiter(() => ++n == 5, retries: 2, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15));
  Assert.True(warm.Wait().Healthy);
solution: |
  public class HealthWaiter
  {
      private readonly Func<bool> _check;
      private readonly int _retries;
      private readonly TimeSpan _interval;
      private readonly TimeSpan _startPeriod;

      public int Checks { get; private set; }

      public HealthWaiter(Func<bool> check, int retries, TimeSpan interval, TimeSpan startPeriod)
      {
          _check = check;
          _retries = retries;
          _interval = interval;
          _startPeriod = startPeriod;
      }

      public (bool Healthy, TimeSpan Elapsed) Wait()
      {
          var elapsed = TimeSpan.Zero;
          int failures = 0;
          while (true)
          {
              Checks++;
              if (_check()) return (true, elapsed);
              if (elapsed >= _startPeriod) failures++;
              if (failures >= _retries) return (false, elapsed);
              elapsed += _interval;
          }
      }
  }
explain: |
  `start_period` даёт медленно стартующему сервису время: неудачи в этот период не считаются, иначе база, которой нужно 20 секунд на инициализацию, была бы объявлена нездоровой раньше, чем успела бы подняться. Ожидание через прибавление интервала, а не `Sleep`, позволяет проверить логику мгновенно.
variants:
  - prompt: |
      Допишите `ComposeMerge.Merge(baseFile, overrideFile)` — слияние двух compose-файлов, как при `-f compose.yaml -f compose.override.yaml`. Сервис: `ServiceDef(string? Image, Dictionary<string, string> Env, List<string> Ports)`. Правила для сервиса, который есть в обоих файлах: `Image` из override, если он не `null`; `Env` — объединение, значения override перекрывают базовые; `Ports` — объединение без повторов, сначала базовые. Сервисы только из одного файла переносятся как есть. Результат — новый словарь, исходные объекты не меняются.
    starter: |
      public record ServiceDef(string? Image, Dictionary<string, string> Env, List<string> Ports);

      public static class ComposeMerge
      {
          public static Dictionary<string, ServiceDef> Merge(Dictionary<string, ServiceDef> baseFile, Dictionary<string, ServiceDef> overrideFile)
          {
          }
      }
    tests: |
      var b = new Dictionary<string, ServiceDef>
      {
          ["api"] = new("shop-api:1.0", new() { ["ASPNETCORE_ENVIRONMENT"] = "Production", ["LOG"] = "Warning" }, new() { "8080:8080" }),
          ["db"] = new("postgres:18", new() { ["POSTGRES_DB"] = "shop" }, new()),
      };
      var o = new Dictionary<string, ServiceDef>
      {
          ["api"] = new(null, new() { ["ASPNETCORE_ENVIRONMENT"] = "Development" }, new() { "8080:8080", "5005:5005" }),
          ["db"] = new("postgres:18-alpine", new(), new() { "5432:5432" }),
          ["pgadmin"] = new("dpage/pgadmin4", new(), new() { "5050:80" }),
      };
      var m = ComposeMerge.Merge(b, o);
      Assert.Equal("shop-api:1.0", m["api"].Image);
      Assert.Equal("Development", m["api"].Env["ASPNETCORE_ENVIRONMENT"]);
      Assert.Equal("Warning", m["api"].Env["LOG"]);
      Assert.Equal(new List<string> { "8080:8080", "5005:5005" }, m["api"].Ports);
      Assert.Equal("postgres:18-alpine", m["db"].Image);
      Assert.Equal(new List<string> { "5432:5432" }, m["db"].Ports);
      Assert.Equal(3, m.Count);
      Assert.Equal("Production", b["api"].Env["ASPNETCORE_ENVIRONMENT"]);
      Assert.Equal(1, b["api"].Ports.Count);
    solution: |
      public record ServiceDef(string? Image, Dictionary<string, string> Env, List<string> Ports);

      public static class ComposeMerge
      {
          private static ServiceDef Copy(ServiceDef s) => new(s.Image, new(s.Env), new(s.Ports));

          public static Dictionary<string, ServiceDef> Merge(Dictionary<string, ServiceDef> baseFile, Dictionary<string, ServiceDef> overrideFile)
          {
              var result = baseFile.ToDictionary(kv => kv.Key, kv => Copy(kv.Value));
              foreach (var (name, over) in overrideFile)
              {
                  if (!result.TryGetValue(name, out var current))
                  {
                      result[name] = Copy(over);
                      continue;
                  }
                  var env = new Dictionary<string, string>(current.Env);
                  foreach (var (k, v) in over.Env) env[k] = v;
                  var ports = current.Ports.Concat(over.Ports).Distinct().ToList();
                  result[name] = new ServiceDef(over.Image ?? current.Image, env, ports);
              }
              return result;
          }
      }
    explain: |
      Override-файл описывает только отличия: в разработке у API другое окружение и порт отладчика, у базы — проброшенный порт, плюс pgAdmin. Скалярные значения заменяются, словари сливаются, списки портов объединяются — примерно так Compose и сливает файлы. Копии нужны, чтобы слияние не испортило исходное описание.
```

::::

::::traps

- **Имена сервисов — адреса внутри сети Compose**; с хоста — `localhost` и проброшенный порт.
- **`ports` нужен только для доступа с хоста.**
- **`depends_on` ждёт запуска, а не готовности** — healthcheck + `service_healthy` и повторы в приложении.
- **`down -v` удаляет данные.**
- **`.env` с секретами не коммитят** — коммитят `.env.example`.
- **Скрипты initdb выполняются только на пустом томе.**
- **Compose — для разработки и простых развёртываний**, продакшен с несколькими серверами — оркестратор.

::::

::::summary

```quiz
id: compose-recall
type: recall
prompt: Как устроен Docker Compose и как его используют в разработке?
answer: |
  **compose.yaml:** services (image или build), ports (только для хоста), environment и `${VAR}` из `.env`, volumes (именованные — в корне), depends_on, healthcheck.
  **Сеть:** общая сеть, сервисы по именам (`Host=db`).
  **Команды:** `up -d`, `up -d --build`, `ps`, `logs -f`, `exec`, `down`, `down -v`.
  **Готовность:** depends_on — только запуск; `condition: service_healthy` + healthcheck; повторы подключения в приложении.
  **Конфигурация:** `${VAR:-default}`, `${VAR:?message}`, `env_file`, `compose.override.yaml`, `-f` для нескольких файлов, profiles.
  **Разработка:** зависимости в Compose, приложение в IDE через localhost; initdb-скрипты на пустом томе; Testcontainers для тестов; .NET Aspire как альтернатива.
  **Middle:** Compose vs оркестратор, restart, лимиты, `start_period`.
```

::::

::::test

```quiz
id: test-build-vs-image
type: choice
part: "compose.yaml"
prompt: Чем build отличается от image в описании сервиса?
options:
  - "build собирает образ из Dockerfile в указанном каталоге, image использует готовый образ из реестра"
  - "Это синонимы"
  - "image собирает образ, build скачивает"
  - "build нужен только для баз данных"
answer: 0
explain: |
  Своё приложение обычно собирают через `build`, а PostgreSQL и Redis берут готовыми через `image`.
```

```quiz
id: test-up-build
type: choice
part: "compose.yaml"
prompt: Вы изменили код API. Какая команда пересоберёт образ и перезапустит сервис?
options:
  - "docker compose up -d --build"
  - "docker compose ps"
  - "docker compose logs"
  - "docker compose down -v"
answer: 0
explain: |
  Без `--build` Compose использует уже собранный образ.
```

```quiz
id: test-named-volume
type: choice
part: "compose.yaml"
prompt: Где объявляют именованный том pgdata, используемый сервисом db?
options:
  - "В корневом разделе volumes compose-файла"
  - "В Dockerfile"
  - "В .env"
  - "Нигде, том создаётся только вручную"
answer: 0
explain: |
  Сервис ссылается на том в своём разделе volumes: `pgdata:/var/lib/postgresql/data`.
```

```quiz
id: test-env-file
type: choice
part: "compose.yaml"
prompt: Откуда Compose по умолчанию берёт значения для ${DB_PASSWORD}?
options:
  - "Из переменных окружения оболочки и файла .env рядом с compose-файлом"
  - "Из appsettings.json"
  - "Из реестра образов"
  - "Из Dockerfile"
answer: 0
explain: |
  Переменные оболочки имеют приоритет над `.env`.
```

```quiz
id: test-env-example
type: choice
part: "Зависимости и конфигурация"
prompt: Как поделиться списком нужных переменных, не публикуя секреты?
options:
  - "Закоммитить .env.example с именами и безопасными значениями, а .env добавить в .gitignore"
  - "Закоммитить .env с настоящими паролями"
  - "Написать пароли в README"
  - "Никак"
answer: 0
explain: |
  Каждый разработчик копирует `.env.example` в `.env` и подставляет свои значения.
```

```quiz
id: test-profiles
type: choice
part: "Зависимости и конфигурация"
prompt: Зачем сервису pgAdmin указывают profiles [tools]?
options:
  - "Чтобы он запускался только по запросу: docker compose --profile tools up"
  - "Чтобы он запускался первым"
  - "Чтобы ограничить ему память"
  - "Чтобы он не имел доступа к сети"
answer: 0
explain: |
  Обычный `docker compose up` такие сервисы пропускает.
```

```quiz
id: test-app-retry
type: choice
part: "Зависимости и конфигурация"
prompt: Почему приложению всё равно нужен повтор подключения к базе, даже при service_healthy в Compose?
options:
  - "В продакшене база может перезапуститься, а оркестраторы не гарантируют порядок запуска"
  - "service_healthy не работает"
  - "Повторы ускоряют запросы"
  - "Не нужен"
answer: 0
explain: |
  Ожидание в Compose — удобство для разработки, а не гарантия надёжности.
```

```quiz
id: test-multi-file
type: choice
part: "Зависимости и конфигурация"
prompt: Что делает docker compose -f compose.yaml -f compose.ci.yaml up?
options:
  - "Сливает оба файла, значения из второго перекрывают первый, и запускает результат"
  - "Запускает два независимых окружения"
  - "Использует только второй файл"
  - "Выдаёт ошибку"
answer: 0
explain: |
  Так одно базовое описание дополняют настройками для разных окружений.
```

```quiz
id: test-wait
type: choice
part: "Compose в разработке и тестах"
prompt: Что делает docker compose up -d --wait в CI?
options:
  - "Запускает сервисы и ждёт, пока все проверки здоровья станут успешными"
  - "Ждёт нажатия клавиши"
  - "Запускает сервисы по одному с паузой"
  - "Ничего не запускает"
answer: 0
explain: |
  После этого можно сразу запускать тесты, не гадая, готова ли база.
```

```quiz
id: test-aspire
type: choice
part: "Compose в разработке и тестах"
prompt: Что такое .NET Aspire в контексте локальной разработки?
options:
  - "Описание сервисов и зависимостей кодом на C# с автоматической передачей строк подключения и дашбордом телеметрии"
  - "Новая версия Docker"
  - "ORM для PostgreSQL"
  - "Облачный хостинг"
answer: 0
explain: |
  Это альтернатива compose-файлу для .NET-систем.
```

```quiz
id: test-host-vs-service
type: choice
part: "Compose в разработке и тестах"
prompt: API запущен в Compose вместе с базой. Какой Host указать в строке подключения API?
options:
  - "db — имя сервиса базы"
  - "localhost"
  - "127.0.0.1"
  - "host.docker.internal всегда"
answer: 0
explain: |
  Внутри сети Compose сервисы видят друг друга по именам. `localhost` — сам контейнер API.
```

```quiz
id: test-start-period
type: choice
part: "Compose в разработке и тестах"
level: middle
prompt: Зачем в healthcheck задают start_period?
options:
  - "Чтобы неудачные проверки во время запуска медленного сервиса не делали его нездоровым раньше времени"
  - "Чтобы задать время работы контейнера"
  - "Чтобы запускать проверки реже"
  - "Чтобы отложить запуск контейнера"
answer: 0
explain: |
  База, которой нужно 20 секунд на инициализацию, иначе успела бы исчерпать попытки.
```

```quiz
id: test-compose-prod
type: choice
part: "Compose в разработке и тестах"
level: middle
prompt: Почему для продакшена на нескольких серверах обычно выбирают Kubernetes, а не Compose?
options:
  - "Compose управляет контейнерами на одной машине; оркестратор распределяет их по серверам, восстанавливает и обновляет без простоя"
  - "Compose запрещён в продакшене"
  - "Kubernetes не использует контейнеры"
  - "Compose не поддерживает PostgreSQL"
answer: 0
explain: |
  Для одного сервера и простых случаев Compose вполне достаточно.
```

::::
