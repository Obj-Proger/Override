---
id: tools.ci.deploy
title: Развёртывание, версии и миграции
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 2
requires: [tools.ci.pipelines]
quickCheck: [semver-bump, blue-green, canary, expand-contract]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-friday
type: choice
prompt: Команда выкатывает новую версию раз в месяц, вручную по инструкции на 40 шагов, и каждый выпуск — стресс с ночными откатами. Что изменить в первую очередь?
options:
  - "Автоматизировать выпуск и выпускать часто маленькими порциями, с быстрым откатом"
  - "Выпускать ещё реже, раз в полгода"
  - "Написать инструкцию подробнее"
  - "Выпускать только по пятницам вечером"
answer: 0
explain: |
  Маленькие частые выпуски несут мало изменений: проще найти причину проблемы и откатить. Автоматизация убирает ошибки ручных шагов.
```

::::

::::part Окружения и версии

### Окружения

Код проходит несколько **окружений**:

| Окружение | Для чего |
|---|---|
| Development | локальная машина разработчика |
| Test / QA | автоматические и ручные проверки |
| Staging | копия продакшена максимально близко к нему: проверка перед выпуском |
| Production | реальные пользователи |

Принцип: **один артефакт на все окружения**. Образ `shop-api:1.4.0` собирается один раз в CI и без пересборки проходит staging и production. Различается только **конфигурация**: строки подключения, ключи, флаги — через переменные окружения и хранилища секретов. В ASP.NET Core окружение задаётся `ASPNETCORE_ENVIRONMENT`, и подключается `appsettings.{Environment}.json`.

Если пересобирать отдельно для продакшена, в продакшен уйдёт не то, что проверили.

### Семантическое версионирование

**SemVer**: `MAJOR.MINOR.PATCH`, например `2.4.1`.

- **PATCH** — исправления без изменения API: `2.4.1` → `2.4.2`;
- **MINOR** — новые возможности, обратно совместимые: `2.4.2` → `2.5.0` (PATCH сбрасывается);
- **MAJOR** — несовместимые изменения: `2.5.0` → `3.0.0` (MINOR и PATCH сбрасываются).

Предварительные версии: `3.0.0-beta.2` — меньше, чем `3.0.0`. Версии до `1.0.0` считаются нестабильными: любое изменение может быть несовместимым.

С Conventional Commits версию можно вычислять автоматически: были коммиты `feat!:` или `BREAKING CHANGE` — MAJOR; `feat:` — MINOR; только `fix:` — PATCH.

Версию сборки удобно ставить в теги Git (`v2.5.0`), теги образов и в саму сборку (`<Version>` в csproj), чтобы по логам было видно, какая версия работает.

```quiz
id: semver-bump
type: choice
prompt: Текущая версия библиотеки 2.4.1. Добавили новый необязательный метод, ничего не сломав. Какая следующая версия?
options:
  - "2.5.0"
  - "2.4.2"
  - "3.0.0"
  - "2.5.1"
answer: 0
explain: |
  Новая совместимая возможность увеличивает MINOR и сбрасывает PATCH.
variants:
  - prompt: Текущая версия 2.5.3. Удалили публичный метод, которым пользовались клиенты. Какая следующая версия?
    options:
      - "3.0.0"
      - "2.6.0"
      - "2.5.4"
      - "3.5.3"
    explain: |
      Несовместимое изменение — новая MAJOR-версия, остальные части сбрасываются.
```

```quiz
id: one-artifact
type: choice
prompt: Почему образ собирают один раз и продвигают его через staging в production, а не пересобирают для каждого окружения?
options:
  - "Чтобы в продакшен ушло ровно то, что проверили на staging; отличается только конфигурация"
  - "Пересборка запрещена Docker"
  - "Так образ меньше"
  - "Чтобы сэкономить место в реестре"
answer: 0
explain: |
  Пересборка может подтянуть другие версии пакетов или базового образа.
```

::::

::::part Стратегии выпуска

### Остановить и заменить

Самое простое: остановить старую версию, запустить новую. Есть **простой** (downtime), и при проблеме откат — снова простой. Подходит для внутренних инструментов, где несколько минут недоступности не страшны.

### Rolling update

Экземпляры заменяются **по одному** (или небольшими группами): поднять новый, дождаться готовности (readiness), убрать старый, повторить. Простоя нет, дополнительных ресурсов почти не нужно. Это поведение по умолчанию в Kubernetes.

Особенность: какое-то время **одновременно работают старая и новая версии**. Значит, они должны быть совместимы: с одной схемой базы, одним форматом сообщений, одним API.

### Blue-green

Два одинаковых окружения: **blue** (текущая версия) и **green** (новая). Новую версию разворачивают в green, проверяют, затем **переключают трафик** (балансировщик, DNS) целиком. Откат — переключить обратно, мгновенно. Цена — двойные ресурсы на время выпуска; общая база данных всё равно должна подходить обеим версиям.

### Canary

**Канареечный выпуск**: новую версию получает сначала малая доля трафика (1 %, 5 %), и по метрикам (ошибки, задержки) решают — увеличивать долю или откатить. Проблему увидят немногие пользователи. Требует хорошей наблюдаемости и маршрутизации трафика по долям.

### Флаги функций

**Флаг функции** (feature flag) отделяет **развёртывание** кода от **включения** функции. Код с выключенной функцией уезжает в продакшен; её включают для сотрудников, потом для 10 % пользователей, потом для всех — без нового деплоя. Если что-то пошло не так — выключают флаг. В .NET есть `Microsoft.FeatureManagement`.

Флаги нужно убирать после полного включения, иначе код зарастает ветвлениями.

### Откат

План отката — часть выпуска: предыдущая версия образа в реестре, команда отката, понимание, что делать с уже применёнными миграциями. Иногда быстрее выпустить исправление вперёд (roll forward), но возможность отката должна быть всегда.

```quiz
id: blue-green
type: choice
prompt: Как выполняется откат при blue-green развёртывании?
options:
  - "Трафик переключается обратно на старое окружение, которое всё ещё работает — почти мгновенно"
  - "Старую версию собирают заново"
  - "Восстанавливают сервер из резервной копии"
  - "Откат невозможен"
answer: 0
explain: |
  Старое окружение остаётся готовым, пока новое не подтвердило стабильность.
variants:
  - prompt: Какая особенность rolling update требует совместимости версий?
    options:
      - "Во время обновления одновременно работают экземпляры старой и новой версии"
      - "Все экземпляры обновляются одновременно"
      - "Обновление требует остановки базы"
      - "Rolling update не работает с базами"
    explain: |
      Поэтому схема базы и форматы сообщений должны подходить обеим версиям.
```

```quiz
id: canary
type: choice
prompt: Что такое канареечный выпуск?
options:
  - "Новую версию сначала получает малая доля трафика, и по метрикам решают, расширять или откатывать"
  - "Выпуск только для разработчиков"
  - "Выпуск в выходные"
  - "Выпуск без тестов"
answer: 0
explain: |
  Если новая версия плохая, пострадает немного пользователей, а метрики покажут это быстро.
variants:
  - prompt: Что дают флаги функций в процессе выпуска?
    options:
      - "Отделяют развёртывание кода от включения функции: включить, расширить или выключить можно без нового деплоя"
      - "Ускоряют сборку"
      - "Заменяют тесты"
      - "Шифруют конфигурацию"
    explain: |
      Выключить проблемную функцию флагом быстрее, чем откатывать весь выпуск.
```

```quiz
id: deploy-vs-release
type: choice
prompt: Чем развёртывание (deploy) отличается от выпуска функции (release) при использовании флагов?
options:
  - "Deploy — код оказался на серверах, release — функцию включили для пользователей; это может происходить в разное время"
  - "Это синонимы"
  - "Release происходит раньше deploy"
  - "Deploy — только для баз данных"
answer: 0
explain: |
  Код можно развернуть заранее выключенным и включить, когда всё готово.
```

::::

::::part Миграции базы при выпуске

### Проблема

Приложение и схема базы должны совпадать. Но при rolling update или blue-green какое-то время работают **обе версии** приложения с **одной** базой. Если новая версия переименовала столбец `name` в `full_name`, старая версия падает, как только миграция применена.

### Expand / contract

Несовместимое изменение схемы разбивают на совместимые шаги — **расширение и сжатие**:

1. **Expand**: добавить новый столбец `full_name` (допускающий NULL). Старый код его не замечает.
2. Выпустить версию приложения, которая пишет в **оба** столбца и читает новый (с запасным чтением старого).
3. **Перенести данные**: заполнить `full_name` для старых строк (пачками, чтобы не держать долгих блокировок).
4. Выпустить версию, которая работает только с `full_name`.
5. **Contract**: удалить старый столбец `name` — когда ни одна работающая версия его не использует.

Каждый шаг совместим с соседними версиями, и в любой момент можно откатить приложение на шаг назад.

### Как применять миграции

Варианты для EF Core:

- **отдельный шаг конвейера** перед развёртыванием: `dotnet ef database update` или SQL-скрипт (`dotnet ef migrations script --idempotent`), либо **migration bundle** — исполняемый файл с миграциями;
- **при старте приложения** (`Database.Migrate()`) — просто, но если стартуют 5 экземпляров одновременно, они начнут применять миграции параллельно. Для продакшена обычно выбирают отдельный шаг.

Правила:

- миграции — только вперёд и совместимые с предыдущей версией кода;
- тяжёлые операции (индекс на большой таблице, перенос данных) — отдельно: `CREATE INDEX CONCURRENTLY` в PostgreSQL не блокирует запись;
- изменение, которое блокирует таблицу на минуты, в рабочее время — авария.

:::level middle

### Опасные изменения в PostgreSQL

- `ALTER TABLE ... ADD COLUMN ... DEFAULT <константа>` в современных версиях быстрый (значение хранится в метаданных), а `NOT NULL` на существующем столбце требует проверки всей таблицы под блокировкой — безопаснее через `CHECK (...) NOT VALID` и `VALIDATE CONSTRAINT`.
- Любой `ALTER TABLE` берёт эксклюзивную блокировку хотя бы на мгновение и ждёт завершения долгих транзакций, а за ним выстраиваются все остальные запросы. Поэтому задают `lock_timeout`, чтобы миграция лучше упала, чем остановила сервис.
- Изменение типа столбца часто переписывает всю таблицу.

### Откат и миграции

Откатить приложение легко, откатить миграцию с удалённым столбцом — нельзя: данные пропали. Поэтому `contract`-шаги делают через выпуск-другой после `expand`, когда уверены, что откатываться не придётся, а перед разрушающими изменениями делают резервную копию.

```quiz
id: lock-timeout
type: choice
prompt: Зачем перед миграцией в PostgreSQL задают lock_timeout?
options:
  - "Если ALTER TABLE не может быстро получить блокировку, он упадёт, а не встанет в очередь и не заблокирует все запросы за собой"
  - "Чтобы миграция шла быстрее"
  - "Чтобы отключить блокировки"
  - "Это требование EF Core"
answer: 0
explain: |
  Ожидающий ALTER TABLE блокирует и все запросы, пришедшие после него. Упавшую миграцию можно повторить позже.
```

:::

```quiz
id: expand-contract
type: choice
prompt: Нужно переименовать столбец name в full_name без простоя при rolling update. Как правильно?
options:
  - "Добавить full_name, выпустить код с записью в оба столбца, перенести данные, перейти на full_name, потом удалить name"
  - "Одной миграцией переименовать столбец и сразу выпустить новый код"
  - "Остановить все экземпляры, переименовать, запустить"
  - "Это невозможно"
answer: 0
explain: |
  Это expand/contract: каждый шаг совместим с версией приложения до и после него.
variants:
  - prompt: Когда безопасно удалять старый столбец при схеме expand/contract?
    options:
      - "Когда ни одна работающая версия приложения его не использует и откат на такую версию не планируется"
      - "Сразу после добавления нового столбца"
      - "До выпуска нового кода"
      - "Никогда"
    explain: |
      Удалённые данные не вернуть откатом приложения.
```

```quiz
id: migrate-on-start
type: choice
prompt: Чем опасно применять миграции EF Core при старте приложения в продакшене с несколькими экземплярами?
options:
  - "Экземпляры могут начать применять миграции одновременно, а падение миграции помешает запуску всех экземпляров"
  - "EF Core не умеет применять миграции"
  - "Миграции при старте медленнее"
  - "Ничем"
answer: 0
explain: |
  Надёжнее отдельный шаг конвейера: идемпотентный скрипт или migration bundle.
```

```quiz
id: concurrent-index
type: choice
prompt: Нужно добавить индекс к таблице на 100 миллионов строк в работающей системе PostgreSQL. Как сделать это без блокировки записи?
options:
  - "CREATE INDEX CONCURRENTLY"
  - "Обычный CREATE INDEX в транзакции"
  - "Остановить приложение на ночь"
  - "Индекс нельзя добавить к большой таблице"
answer: 0
explain: |
  Построение идёт дольше, но запись в таблицу продолжается. Такую команду нельзя выполнять внутри транзакции.
```

::::

::::practice

```quiz
id: semver-task
type: code
lang: csharp
prompt: |
  Допишите `SemVer`. `Parse(text)` разбирает `MAJOR.MINOR.PATCH` с необязательным `-prerelease` (числа без ведущих нулей, кроме самого `0`; иначе `FormatException`). Сравнение (`IComparable<SemVer>`): по числам, затем версия **с** prerelease меньше версии без него; два prerelease сравниваются по частям через точку: числовые части — как числа, текстовые — Ordinal, числовая часть меньше текстовой, при равенстве общих частей меньше та, где частей меньше. `Next(commits)` — следующая версия по сообщениям Conventional Commits: есть `!` перед `:` в типе (например, `feat!:`) или строка `BREAKING CHANGE` — MAJOR; есть `feat` — MINOR; иначе есть `fix` — PATCH; иначе версия не меняется. Prerelease в результате отбрасывается. `ToString()` — обратно в текст.
starter: |
  public record SemVer(int Major, int Minor, int Patch, string? Pre = null) : IComparable<SemVer>
  {
      public static SemVer Parse(string text)
      {
      }

      public int CompareTo(SemVer? other)
      {
      }

      public SemVer Next(List<string> commits)
      {
      }

      public override string ToString() => throw new NotImplementedException();
  }
tests: |
  var v = SemVer.Parse("2.4.1");
  Assert.Equal("2.5.0", v.Next(new() { "fix: null check", "feat(cart): coupons" }).ToString());
  Assert.Equal("2.4.2", v.Next(new() { "fix: typo", "docs: readme" }).ToString());
  Assert.Equal("3.0.0", v.Next(new() { "feat!: remove v1 endpoints" }).ToString());
  Assert.Equal("3.0.0", v.Next(new() { "refactor: api\n\nBREAKING CHANGE: renamed route" }).ToString());
  Assert.Equal("2.4.1", v.Next(new() { "chore: deps" }).ToString());

  var list = new[] { "1.0.0", "1.0.0-alpha", "1.0.0-alpha.1", "1.0.0-beta.2", "1.0.0-beta.11", "1.0.0-alpha.beta", "0.9.9", "1.0.1" }
      .Select(SemVer.Parse).OrderBy(x => x).Select(x => x.ToString()).ToList();
  Assert.Equal(new List<string> { "0.9.9", "1.0.0-alpha", "1.0.0-alpha.1", "1.0.0-alpha.beta", "1.0.0-beta.2", "1.0.0-beta.11", "1.0.0", "1.0.1" }, list);

  Assert.Equal("1.0.1", SemVer.Parse("1.0.0-rc.1").Next(new() { "fix: x" }).ToString());
  Assert.Throws<FormatException>(() => SemVer.Parse("1.02.3"));
  Assert.Throws<FormatException>(() => SemVer.Parse("1.2"));
solution: |
  public record SemVer(int Major, int Minor, int Patch, string? Pre = null) : IComparable<SemVer>
  {
      private static int Number(string s) =>
          s.Length > 0 && s.All(char.IsAsciiDigit) && (s == "0" || s[0] != '0')
              ? int.Parse(s)
              : throw new FormatException($"Bad number {s}");

      public static SemVer Parse(string text)
      {
          string? pre = null;
          var dash = text.IndexOf('-');
          if (dash >= 0)
          {
              pre = text[(dash + 1)..];
              text = text[..dash];
          }
          var parts = text.Split('.');
          if (parts.Length != 3) throw new FormatException("Expected MAJOR.MINOR.PATCH");
          return new SemVer(Number(parts[0]), Number(parts[1]), Number(parts[2]), pre);
      }

      public int CompareTo(SemVer? other)
      {
          if (other is null) return 1;
          int c = Major.CompareTo(other.Major);
          if (c == 0) c = Minor.CompareTo(other.Minor);
          if (c == 0) c = Patch.CompareTo(other.Patch);
          if (c != 0) return c;
          if (Pre is null) return other.Pre is null ? 0 : 1;
          if (other.Pre is null) return -1;

          var a = Pre.Split('.');
          var b = other.Pre.Split('.');
          for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
          {
              bool an = int.TryParse(a[i], out var ai), bn = int.TryParse(b[i], out var bi);
              int r = (an, bn) switch
              {
                  (true, true) => ai.CompareTo(bi),
                  (true, false) => -1,
                  (false, true) => 1,
                  _ => string.CompareOrdinal(a[i], b[i]),
              };
              if (r != 0) return r;
          }
          return a.Length.CompareTo(b.Length);
      }

      public SemVer Next(List<string> commits)
      {
          bool breaking = commits.Any(c => c.Contains("BREAKING CHANGE") || (c.IndexOf(':') is var i && i > 0 && c[i - 1] == '!'));
          bool feature = commits.Any(c => c.StartsWith("feat"));
          bool fix = commits.Any(c => c.StartsWith("fix"));
          if (breaking) return new SemVer(Major + 1, 0, 0);
          if (feature) return new SemVer(Major, Minor + 1, 0);
          if (fix) return new SemVer(Major, Minor, Patch + 1);
          return this;
      }

      public override string ToString() => $"{Major}.{Minor}.{Patch}" + (Pre is null ? "" : "-" + Pre);
  }
explain: |
  `beta.11` больше `beta.2`, потому что числовые части сравниваются как числа, а не как строки. Предварительная версия меньше финальной: `1.0.0-rc.1 < 1.0.0`. По Conventional Commits версию вычисляют инструменты вроде semantic-release или GitVersion — и выпуск обходится без ручных решений «какой номер ставить».
variants:
  - prompt: |
      Допишите `CanaryController` — решение о ходе канареечного выпуска. Шаги доли трафика задаются списком, например `[1, 5, 25, 50, 100]`. Начальная доля — первый шаг. `Evaluate(baselineErrorRate, canaryErrorRate, requests)`: если запросов к канарейке меньше `minRequests` — `"wait"` (доля не меняется); если доля ошибок канарейки больше доли основной версии плюс `tolerance` — `"rollback"`, доля становится 0 и дальнейшие вызовы возвращают `"rolled back"`; иначе — переход на следующий шаг и `"promote <доля>"`; на последнем шаге — `"done"`. Доли ошибок — числа от 0 до 1.
    starter: |
      public class CanaryController
      {
          public int Percent { get; private set; }

          public CanaryController(List<int> steps, int minRequests, double tolerance)
          {
          }

          public string Evaluate(double baselineErrorRate, double canaryErrorRate, int requests)
          {
          }
      }
    tests: |
      var canary = new CanaryController(new() { 1, 5, 25, 100 }, minRequests: 500, tolerance: 0.005);
      Assert.Equal(1, canary.Percent);
      Assert.Equal("wait", canary.Evaluate(0.01, 0.0, 120));
      Assert.Equal("promote 5", canary.Evaluate(0.010, 0.012, 800));
      Assert.Equal("promote 25", canary.Evaluate(0.010, 0.015, 5000));
      Assert.Equal("promote 100", canary.Evaluate(0.010, 0.009, 9000));
      Assert.Equal("done", canary.Evaluate(0.010, 0.010, 9000));
      Assert.Equal(100, canary.Percent);

      var bad = new CanaryController(new() { 1, 10, 100 }, 100, 0.01);
      Assert.Equal("promote 10", bad.Evaluate(0.02, 0.025, 1000));
      Assert.Equal("rollback", bad.Evaluate(0.02, 0.08, 1000));
      Assert.Equal(0, bad.Percent);
      Assert.Equal("rolled back", bad.Evaluate(0.02, 0.0, 1000));
    solution: |
      public class CanaryController
      {
          private readonly List<int> _steps;
          private readonly int _minRequests;
          private readonly double _tolerance;
          private int _index;
          private bool _rolledBack;

          public int Percent { get; private set; }

          public CanaryController(List<int> steps, int minRequests, double tolerance)
          {
              _steps = steps;
              _minRequests = minRequests;
              _tolerance = tolerance;
              Percent = steps[0];
          }

          public string Evaluate(double baselineErrorRate, double canaryErrorRate, int requests)
          {
              if (_rolledBack) return "rolled back";
              if (requests < _minRequests) return "wait";
              if (canaryErrorRate > baselineErrorRate + _tolerance)
              {
                  _rolledBack = true;
                  Percent = 0;
                  return "rollback";
              }
              if (_index == _steps.Count - 1) return "done";
              _index++;
              Percent = _steps[_index];
              return $"promote {Percent}";
          }
      }
    explain: |
      Канарейку сравнивают с основной версией в то же время, а не с абстрактным порогом: если ошибок стало больше у всех (например, упал внешний сервис), выпуск не виноват. Минимальное число запросов защищает от решений по случайному шуму: 1 ошибка на 50 запросов — ещё ни о чём не говорит.
```

```quiz
id: migration-plan-task
type: code
lang: csharp
prompt: |
  Допишите `MigrationCheck.Check` — проверку, безопасна ли миграция для выпуска без простоя (старая версия приложения ещё работает). Операция: `Op(string Kind, string Table, string? Column = null, bool Nullable = true, bool HasDefault = false)`. `usedByOld` — столбцы `"таблица.столбец"`, которые читает или пишет старая версия. Правила, по операциям в порядке списка — каждое нарушение добавляет строку в результат: `drop_column` или `rename_column` столбца из `usedByOld` → `"breaks old version: <таблица>.<столбец>"`; `add_column` с `Nullable = false` и без `HasDefault` → `"old version cannot insert: <таблица>.<столбец>"`; `create_index` → `"use CONCURRENTLY: <таблица>"`; `drop_table` таблицы, у которой есть столбцы в `usedByOld` → `"breaks old version: <таблица>"`. Остальные операции безопасны.
starter: |
  public record Op(string Kind, string Table, string? Column = null, bool Nullable = true, bool HasDefault = false);

  public static class MigrationCheck
  {
      public static List<string> Check(List<Op> ops, HashSet<string> usedByOld)
      {
      }
  }
tests: |
  var used = new HashSet<string> { "users.name", "users.email", "orders.total" };
  var problems = MigrationCheck.Check(new List<Op>
  {
      new("add_column", "users", "full_name"),
      new("add_column", "users", "tenant_id", Nullable: false),
      new("add_column", "users", "status", Nullable: false, HasDefault: true),
      new("rename_column", "users", "name"),
      new("drop_column", "users", "legacy_flag"),
      new("create_index", "orders"),
      new("drop_table", "orders"),
      new("drop_table", "audit_old"),
  }, used);

  Assert.Equal(new List<string>
  {
      "old version cannot insert: users.tenant_id",
      "breaks old version: users.name",
      "use CONCURRENTLY: orders",
      "breaks old version: orders",
  }, problems);

  Assert.Equal(new List<string>(), MigrationCheck.Check(new List<Op> { new("add_column", "users", "full_name") }, used));
solution: |
  public record Op(string Kind, string Table, string? Column = null, bool Nullable = true, bool HasDefault = false);

  public static class MigrationCheck
  {
      public static List<string> Check(List<Op> ops, HashSet<string> usedByOld)
      {
          var problems = new List<string>();
          foreach (var op in ops)
          {
              var column = $"{op.Table}.{op.Column}";
              switch (op.Kind)
              {
                  case "drop_column" or "rename_column" when usedByOld.Contains(column):
                      problems.Add($"breaks old version: {column}");
                      break;
                  case "add_column" when !op.Nullable && !op.HasDefault:
                      problems.Add($"old version cannot insert: {column}");
                      break;
                  case "create_index":
                      problems.Add($"use CONCURRENTLY: {op.Table}");
                      break;
                  case "drop_table" when usedByOld.Any(c => c.StartsWith(op.Table + ".")):
                      problems.Add($"breaks old version: {op.Table}");
                      break;
              }
          }
          return problems;
      }
  }
explain: |
  Старая версия не знает о `tenant_id`, и её INSERT упадёт на NOT NULL без значения по умолчанию. Переименование `name` ломает её запросы сразу после миграции. Удаление неиспользуемого `legacy_flag` и таблицы `audit_old` безопасно. Такие проверки делают в CI автоматически (например, линтеры миграций), чтобы опасная миграция не дошла до продакшена.
variants:
  - prompt: |
      Допишите `RollingUpdate.Simulate(total, maxUnavailable, startNew)` — rolling update: `total` экземпляров старой версии заменяются новыми. За один шаг: остановить до `maxUnavailable` старых экземпляров и запустить вместо них новые через `startNew()` (возвращает `true`, если новый экземпляр прошёл readiness). Если хотя бы один новый экземпляр на шаге не стал готовым, обновление останавливается: неготовые экземпляры удаляются, вместо них запускаются старые, а результат — `(false, шаги, готовых новых)`. Успех — `(true, шаги, total)`. `maxUnavailable < 1` — `ArgumentOutOfRangeException`. Также ведите журнал: на каждом шаге строка `"step <n>: old=<старых> new=<новых>"` после шага.
    starter: |
      public class RollingUpdate
      {
          public List<string> Log { get; } = new();

          public (bool Success, int Steps, int NewReady) Simulate(int total, int maxUnavailable, Func<bool> startNew)
          {
          }
      }
    tests: |
      var ok = new RollingUpdate();
      Assert.Equal((true, 3, 5), ok.Simulate(5, 2, () => true));
      Assert.Equal(new List<string> { "step 1: old=3 new=2", "step 2: old=1 new=4", "step 3: old=0 new=5" }, ok.Log);

      int n = 0;
      var bad = new RollingUpdate();
      Assert.Equal((false, 2, 2), bad.Simulate(6, 2, () => ++n != 4));
      Assert.Equal(new List<string> { "step 1: old=4 new=2", "step 2: old=4 new=2" }, bad.Log);
      Assert.Throws<ArgumentOutOfRangeException>(() => new RollingUpdate().Simulate(3, 0, () => true));
    solution: |
      public class RollingUpdate
      {
          public List<string> Log { get; } = new();

          public (bool Success, int Steps, int NewReady) Simulate(int total, int maxUnavailable, Func<bool> startNew)
          {
              if (maxUnavailable < 1) throw new ArgumentOutOfRangeException(nameof(maxUnavailable));
              int oldCount = total, newCount = 0, steps = 0;
              while (oldCount > 0)
              {
                  steps++;
                  int batch = Math.Min(maxUnavailable, oldCount);
                  oldCount -= batch;
                  int ready = 0;
                  for (int i = 0; i < batch; i++)
                      if (startNew()) ready++;

                  if (ready < batch)
                  {
                      oldCount += batch;
                      Log.Add($"step {steps}: old={oldCount} new={newCount}");
                      return (false, steps, newCount);
                  }
                  newCount += ready;
                  Log.Add($"step {steps}: old={oldCount} new={newCount}");
              }
              return (true, steps, newCount);
          }
      }
    explain: |
      Обновление идёт партиями, и проверка готовности новой партии — защита от выката сломанной версии на все экземпляры: на втором шаге один новый экземпляр не поднялся, и обновление остановилось с 4 старыми и 2 новыми экземплярами. Обе версии при этом обслуживают трафик одновременно — отсюда требование совместимости. Kubernetes делает то же с параметрами `maxUnavailable` и `maxSurge`.
```

::::

::::traps

- **Один артефакт на все окружения**, разная только конфигурация.
- **MINOR сбрасывает PATCH, MAJOR сбрасывает оба.**
- **Prerelease меньше финальной версии**, `beta.11 > beta.2`.
- **При rolling update и blue-green старая и новая версии работают одновременно.**
- **Переименование столбца одной миграцией ломает старую версию** — expand/contract.
- **NOT NULL без значения по умолчанию ломает INSERT старой версии.**
- **Миграции при старте многих экземпляров — гонка**; отдельный шаг конвейера надёжнее.
- **Индекс на большой таблице — `CONCURRENTLY`**, долгий `ALTER TABLE` — с `lock_timeout`.

::::

::::summary

```quiz
id: deploy-recall
type: recall
prompt: Как выпускают новые версии без простоя?
answer: |
  **Окружения:** development, test, staging, production; один артефакт, разная конфигурация (`ASPNETCORE_ENVIRONMENT`, секреты).
  **SemVer:** MAJOR (несовместимо), MINOR (новое совместимое), PATCH (исправления); prerelease меньше финальной; версия из Conventional Commits; версия в тегах и сборке.
  **Стратегии:** остановить и заменить (простой); rolling update (по одному, версии сосуществуют); blue-green (переключение и мгновенный откат, двойные ресурсы); canary (малая доля трафика + метрики); флаги функций (deploy ≠ release); план отката.
  **Миграции:** обе версии работают с одной базой → только совместимые шаги; expand/contract для переименований и удалений; миграции отдельным шагом (idempotent script, bundle), не при старте многих экземпляров; `CREATE INDEX CONCURRENTLY`.
  **Middle:** опасные ALTER TABLE, `lock_timeout`, `NOT VALID` + `VALIDATE`, необратимость удаления данных, contract — через выпуск-другой.
```

::::

::::test

```quiz
id: test-staging
type: choice
part: "Окружения и версии"
prompt: Зачем нужно окружение staging?
options:
  - "Проверить выпуск в условиях, максимально близких к продакшену, до реальных пользователей"
  - "Для локальной разработки"
  - "Для хранения резервных копий"
  - "Для обучения новых сотрудников"
answer: 0
explain: |
  Чем ближе staging к продакшену, тем больше проблем он ловит.
```

```quiz
id: test-env-config
type: choice
part: "Окружения и версии"
prompt: Что определяет переменная ASPNETCORE_ENVIRONMENT?
options:
  - "Имя окружения: от него зависят подключаемый appsettings.{Environment}.json и поведение вроде страницы ошибок"
  - "Версию .NET"
  - "Порт приложения"
  - "Имя базы данных"
answer: 0
explain: |
  Development, Staging, Production — стандартные значения.
```

```quiz
id: test-prerelease
type: choice
part: "Окружения и версии"
prompt: "Какая версия больше: 3.0.0-beta.2 или 3.0.0?"
options:
  - "3.0.0: предварительная версия меньше финальной"
  - "3.0.0-beta.2"
  - "Они равны"
  - "Сравнивать нельзя"
answer: 0
explain: |
  Prerelease — это версия до выхода финальной.
```

```quiz
id: test-zero-major
type: choice
part: "Окружения и версии"
prompt: Что означает версия библиотеки 0.8.3 по SemVer?
options:
  - "Начальная разработка: API нестабилен, и даже MINOR-изменение может быть несовместимым"
  - "Восьмая стабильная версия"
  - "Версия с 3 исправлениями без изменений API"
  - "Устаревшая версия"
answer: 0
explain: |
  Гарантии совместимости начинаются с 1.0.0.
```

```quiz
id: test-rolling-default
type: choice
part: "Стратегии выпуска"
prompt: Какая стратегия используется в Kubernetes по умолчанию при обновлении Deployment?
options:
  - "Rolling update"
  - "Blue-green"
  - "Canary"
  - "Остановить и заменить"
answer: 0
explain: |
  Параметры `maxUnavailable` и `maxSurge` управляют скоростью замены.
```

```quiz
id: test-blue-green-cost
type: choice
part: "Стратегии выпуска"
prompt: Какова главная цена blue-green развёртывания?
options:
  - "На время выпуска нужно вдвое больше ресурсов: два полных окружения"
  - "Долгий простой"
  - "Невозможность отката"
  - "Нельзя использовать базу данных"
answer: 0
explain: |
  Зато переключение и откат почти мгновенные.
```

```quiz
id: test-canary-metrics
type: choice
part: "Стратегии выпуска"
prompt: Без чего канареечный выпуск бессмыслен?
options:
  - "Без метрик, сравнивающих канарейку с основной версией (ошибки, задержки)"
  - "Без ручного тестирования"
  - "Без второго дата-центра"
  - "Без флагов функций"
answer: 0
explain: |
  Решение о расширении или откате принимают по данным.
```

```quiz
id: test-flag-cleanup
type: choice
part: "Стратегии выпуска"
prompt: Что делать с флагом функции после того, как функция включена для всех?
options:
  - "Удалить флаг и ветвление в коде"
  - "Оставить навсегда на всякий случай"
  - "Выключить"
  - "Переименовать"
answer: 0
explain: |
  Старые флаги превращают код в лабиринт условий, которые уже никто не помнит.
```

```quiz
id: test-add-nullable
type: choice
part: "Миграции базы при выпуске"
prompt: Какое изменение схемы безопасно для старой версии приложения, которая ещё работает?
options:
  - "Добавить новый столбец, допускающий NULL"
  - "Удалить столбец, который читает старая версия"
  - "Переименовать таблицу"
  - "Добавить NOT NULL столбец без значения по умолчанию"
answer: 0
explain: |
  Старая версия про новый столбец не знает, а её INSERT по-прежнему проходит.
```

```quiz
id: test-idempotent-script
type: choice
part: "Миграции базы при выпуске"
prompt: Что даёт dotnet ef migrations script --idempotent?
options:
  - "SQL-скрипт, который проверяет, какие миграции уже применены, и применяет только недостающие"
  - "Удаление всех миграций"
  - "Откат базы к началу"
  - "Миграцию без SQL"
answer: 0
explain: |
  Такой скрипт можно безопасно запускать на любой базе в любом состоянии.
```

```quiz
id: test-backfill
type: choice
part: "Миграции базы при выпуске"
prompt: Почему перенос данных в новый столбец большой таблицы делают пачками, а не одним UPDATE?
options:
  - "Один огромный UPDATE долго держит блокировки строк и раздувает таблицу и журнал; пачки этого не делают"
  - "UPDATE не работает на больших таблицах"
  - "Так требует EF Core"
  - "Ради красоты кода"
answer: 0
explain: |
  Пачки по несколько тысяч строк с паузами не мешают рабочей нагрузке.
```

```quiz
id: test-not-valid
type: choice
part: "Миграции базы при выпуске"
level: middle
prompt: Как добавить ограничение CHECK к большой таблице PostgreSQL, не блокируя её надолго?
options:
  - "Добавить его с NOT VALID, а затем отдельно выполнить VALIDATE CONSTRAINT"
  - "Обычным ALTER TABLE ADD CONSTRAINT"
  - "Удалить и пересоздать таблицу"
  - "Это невозможно"
answer: 0
explain: |
  NOT VALID сразу проверяет новые строки, а проверка старых при VALIDATE идёт под более мягкой блокировкой.
```

```quiz
id: test-irreversible
type: choice
part: "Миграции базы при выпуске"
level: middle
prompt: Почему шаг contract (удаление старого столбца) откладывают на выпуск-другой после перехода на новый столбец?
options:
  - "Удалённые данные не вернуть откатом приложения, поэтому сначала убеждаются, что откат на старую версию не понадобится"
  - "PostgreSQL не позволяет удалять столбцы сразу"
  - "Так быстрее"
  - "Это требование SemVer"
answer: 0
explain: |
  Пока старый столбец есть, откат приложения безопасен.
```

::::
