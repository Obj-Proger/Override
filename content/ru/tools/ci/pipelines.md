---
id: tools.ci.pipelines
title: CI и GitHub Actions
level: junior
tracks: [backend, fullstack, frontend]
minutes: 40
order: 1
requires: [tools.docker.compose]
quickCheck: [ci-why, workflow-structure, needs-parallel, secrets-in-ci]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-broken-main
type: choice
prompt: В main регулярно попадает код, который не собирается или ломает тесты, и это обнаруживают только через день. Что поможет?
options:
  - "Автоматически собирать проект и запускать тесты на каждый push и pull request, не давая влить красный PR"
  - "Просить всех внимательнее проверять код"
  - "Запретить коммиты в main"
  - "Собирать проект раз в неделю"
answer: 0
explain: |
  Это непрерывная интеграция (CI): каждое изменение проверяется сразу, пока автор ещё помнит, что менял.
```

::::

::::part Непрерывная интеграция

### CI и CD

- **CI** (continuous integration, непрерывная интеграция) — каждое изменение автоматически собирается и проверяется: сборка, тесты, анализаторы, форматирование. Цель — узнать о поломке через минуты, а не через дни.
- **CD** (continuous delivery) — каждое успешное изменение автоматически готовится к выпуску: собирается артефакт (пакет, образ), он разворачивается на тестовое окружение; выпуск в продакшен — нажатием кнопки.
- **Continuous deployment** — ещё шаг: в продакшен уходит автоматически всё, что прошло проверки.

### Что проверяет CI

Типичный конвейер (pipeline) для .NET:

1. Получить код (checkout).
2. Установить SDK, восстановить пакеты (`dotnet restore`) — с кэшем.
3. Собрать (`dotnet build -c Release`), предупреждения — как ошибки.
4. Запустить тесты (`dotnet test`), собрать покрытие.
5. Проверить форматирование (`dotnet format --verify-no-changes`), анализаторы, уязвимые пакеты (`dotnet list package --vulnerable`).
6. Собрать артефакт: `dotnet publish` или Docker-образ.

Принципы:

- **Быстро.** CI, который идёт 40 минут, начинают игнорировать. Кэш, параллельные задачи, сначала быстрые проверки.
- **Воспроизводимо.** Сборка на CI не должна зависеть от того, что установлено на конкретной машине: фиксированные версии SDK (`global.json`), пакетов (lock-файлы), образов.
- **Красный main чинят первым делом.** Пока main сломан, все остальные не могут нормально работать.

### Обязательные проверки

В защите ветки `main` CI отмечают как **обязательную проверку**: PR нельзя влить, пока конвейер не зелёный. Так сломанный код просто не попадает в main.

```quiz
id: ci-why
type: choice
prompt: В чём главная цель непрерывной интеграции?
options:
  - "Автоматически проверять каждое изменение, чтобы узнать о поломке сразу, а не через дни"
  - "Автоматически писать код"
  - "Заменить ревью кода"
  - "Хранить резервные копии репозитория"
answer: 0
explain: |
  Чем раньше найдена ошибка, тем дешевле её исправить: автор ещё помнит контекст.
variants:
  - prompt: Чем continuous delivery отличается от continuous deployment?
    options:
      - "При delivery каждое изменение готово к выпуску, но в продакшен уходит по решению человека; при deployment — автоматически"
      - "Это одно и то же"
      - "Delivery — только тесты, deployment — только сборка"
      - "Deployment не использует CI"
    explain: |
      Continuous deployment требует очень надёжных автоматических проверок.
```

```quiz
id: reproducible
type: choice
prompt: Сборка проходит у разработчика, но падает на CI из-за другой версии SDK. Как сделать сборку воспроизводимой?
options:
  - "Зафиксировать версию SDK в global.json и версии пакетов (lock-файлы, центральное управление пакетами)"
  - "Установить на CI самую новую версию всего"
  - "Отключить CI"
  - "Собирать только локально"
answer: 0
explain: |
  CI и разработчики должны использовать одни и те же версии инструментов.
```

::::

::::part GitHub Actions

### Структура workflow

**GitHub Actions** — CI/CD, встроенный в GitHub. Конвейер описывается YAML-файлом в `.github/workflows/`:

```text
name: CI

on:
  push:
    branches: [main]
  pull_request:

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: global.json
      - uses: actions/cache@v4
        with:
          path: ~/.nuget/packages
          key: nuget-${{ hashFiles('**/packages.lock.json') }}
      - run: dotnet restore
      - run: dotnet build -c Release --no-restore -warnaserror
      - run: dotnet test -c Release --no-build

  docker:
    needs: build
    if: github.ref == 'refs/heads/main'
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - run: docker build -t ghcr.io/acme/shop-api:${{ github.sha }} .
```

Понятия:

- **workflow** — файл с конвейером;
- **on** — **триггеры**: `push`, `pull_request`, `schedule` (по расписанию, cron), `workflow_dispatch` (запуск вручную), `release`;
- **job** — задача, выполняется на отдельной виртуальной машине (**runner**); задачи по умолчанию идут **параллельно**;
- **needs** — зависимость: `docker` начнётся только после успешного `build`;
- **step** — шаг задачи: `uses` — готовое действие (action) из маркетплейса, `run` — команда оболочки;
- **if** — условие выполнения.

Шаги одной задачи выполняются последовательно на одной машине и видят файлы друг друга. Разные задачи — на разных машинах: передать файлы между ними можно через **артефакты** (`actions/upload-artifact` / `download-artifact`).

### Матрица

**Матрица** запускает задачу в нескольких вариантах параллельно:

```text
    strategy:
      matrix:
        os: [ubuntu-latest, windows-latest]
        dotnet: ["9.0.x", "10.0.x"]
    runs-on: ${{ matrix.os }}
```

Получится 4 задачи: каждая ОС с каждой версией.

### Сервисы для тестов

Интеграционным тестам нужна база. Задача может поднять контейнеры рядом с собой:

```text
    services:
      postgres:
        image: postgres:18
        env:
          POSTGRES_PASSWORD: test
        ports: ["5432:5432"]
        options: --health-cmd "pg_isready" --health-interval 5s
```

Либо тесты сами поднимают контейнеры через Testcontainers — на runner-ах Linux Docker уже установлен.

### Кэш

Без кэша каждый запуск заново скачивает все NuGet-пакеты. `actions/cache` сохраняет каталог по **ключу**; ключ строится из хеша lock-файлов, поэтому при изменении зависимостей кэш обновится. `setup-dotnet` умеет кэшировать сам (`cache: true`).

```quiz
id: workflow-structure
type: choice
prompt: Как по умолчанию выполняются две задачи (jobs) одного workflow без needs?
options:
  - "Параллельно, на разных машинах"
  - "Последовательно, на одной машине"
  - "Только первая"
  - "По очереди, в алфавитном порядке"
answer: 0
explain: |
  Порядок задают через `needs`. Шаги внутри одной задачи, наоборот, идут последовательно.
variants:
  - prompt: Чем шаг с uses отличается от шага с run?
    options:
      - "uses подключает готовое действие (например, actions/checkout), run выполняет команду оболочки"
      - "Это синонимы"
      - "run запускает другой workflow"
      - "uses выполняется только на Windows"
    explain: |
      Действия — переиспользуемые блоки из маркетплейса или своего репозитория.
```

```quiz
id: needs-parallel
type: choice
prompt: Задача build собирает проект, а задача deploy должна выполниться только после её успеха. Как это описать?
options:
  - "Указать у deploy needs: build"
  - "Расположить deploy ниже в файле"
  - "Объединить в один шаг"
  - "Это невозможно"
answer: 0
explain: |
  Без `needs` задачи запустились бы одновременно.
variants:
  - prompt: Как передать собранные файлы из задачи build в задачу deploy?
    options:
      - "Через артефакты: upload-artifact в build и download-artifact в deploy"
      - "Они и так видят файлы друг друга"
      - "Через переменные окружения"
      - "Через git commit"
    explain: |
      Каждая задача выполняется на отдельной чистой машине.
```

```quiz
id: matrix
type: choice
prompt: Сколько задач запустит матрица os [ubuntu, windows] × dotnet [9.0.x, 10.0.x]?
options:
  - "4"
  - "2"
  - "1"
  - "8"
answer: 0
explain: |
  Каждое сочетание значений — отдельная задача, и они идут параллельно.
```

::::

::::part Секреты и безопасность

### Секреты

Пароли, токены и ключи хранятся в **секретах** репозитория или окружения (Settings → Secrets) и подставляются в workflow: `${{ secrets.NUGET_API_KEY }}`. GitHub маскирует их в логах звёздочками. Секреты **не передаются** в workflow, запущенные из PR форков: иначе любой мог бы прислать PR, который печатает ваши секреты.

Встроенный `GITHUB_TOKEN` выдаётся каждому запуску автоматически. Его права настраивают через `permissions`, по принципу минимальных прав:

```text
permissions:
  contents: read
  packages: write   # чтобы публиковать образы в ghcr.io
```

### OIDC вместо долгоживущих ключей

Для деплоя в облако (Azure, AWS, GCP) вместо хранения ключа доступа в секретах используют **OIDC**: облако доверяет токену, который GitHub выдаёт конкретному workflow конкретного репозитория, и выдаёт короткоживущие права. Утечь нечему — постоянного ключа нет.

### Закрепление версий действий

`uses: actions/checkout@v4` берёт то, на что сейчас указывает тег `v4`. Если автор действия (или взломщик) перевесит тег, ваш конвейер выполнит чужой код с доступом к вашим секретам. Для сторонних действий надёжнее закреплять **полный хеш коммита**: `uses: some/action@8f4b7f84...`.

### Окружения

**Environments** (`staging`, `production`) — именованные окружения со своими секретами и правилами: например, деплой в `production` требует одобрения ответственного человека и разрешён только из `main`.

:::level middle

### Ускорение конвейера

- Кэш пакетов и слоёв Docker (`cache-from`/`cache-to` у `docker/build-push-action`).
- Разделение на параллельные задачи: юнит-тесты, интеграционные, анализ.
- `paths` / `paths-ignore` у триггеров: изменения только в документации не запускают сборку.
- `concurrency` с `cancel-in-progress: true` — новый push в ту же ветку отменяет устаревший запуск.

### Самостоятельные runner-ы

Свои машины (self-hosted runners) дают доступ к внутренней сети и мощному железу, но их нельзя использовать для публичных репозиториев: PR из форка выполнит произвольный код на вашей машине.

```quiz
id: concurrency-cancel
type: choice
prompt: Разработчик пушит в ветку PR пять раз за минуту, и каждый push запускает 15-минутный конвейер. Что поможет?
options:
  - "concurrency с cancel-in-progress: true — новый запуск отменяет устаревшие для той же ветки"
  - "Увеличить число runner-ов в 5 раз"
  - "Отключить CI для PR"
  - "Запретить частые push"
answer: 0
explain: |
  Результат проверки старых коммитов уже никому не нужен.
```

:::

```quiz
id: secrets-in-ci
type: choice
prompt: Как правильно передать API-ключ NuGet в workflow GitHub Actions?
options:
  - "Сохранить в секретах репозитория и использовать ${{ secrets.NUGET_API_KEY }}"
  - "Записать в YAML-файл workflow"
  - "Закоммитить в отдельный файл"
  - "Передать через имя ветки"
answer: 0
explain: |
  Секреты не видны в коде, маскируются в логах и не передаются в PR из форков.
variants:
  - prompt: Почему секреты не передаются в workflow, запущенный из pull request форка?
    options:
      - "Иначе любой мог бы прислать PR с изменённым workflow, который отправит ваши секреты себе"
      - "Форки не поддерживают Actions"
      - "Секреты слишком большие"
      - "Это ошибка GitHub"
    explain: |
      Код PR из форка — чужой и недоверенный.
```

```quiz
id: pin-sha
type: choice
prompt: Зачем сторонние действия закрепляют по полному хешу коммита, а не по тегу?
options:
  - "Тег можно перевесить на другой код, а хеш однозначно указывает на проверенную версию"
  - "Так быстрее скачивается"
  - "Теги не поддерживаются"
  - "Так требует YAML"
answer: 0
explain: |
  Действие выполняется с доступом к секретам и коду, поэтому подмена — серьёзная атака на цепочку поставок.
```

```quiz
id: least-privilege-token
type: choice
prompt: Зачем в workflow явно задают permissions для GITHUB_TOKEN?
options:
  - "Чтобы у запуска были только нужные права, например чтение кода и запись пакетов"
  - "Без этого токен не работает"
  - "Чтобы увеличить лимиты API"
  - "Это нужно только для приватных репозиториев"
answer: 0
explain: |
  Если шаг конвейера скомпрометирован, урон ограничен выданными правами.
```

::::

::::practice

```quiz
id: jobs-task
type: code
lang: csharp
prompt: |
  Допишите `PipelineRunner` — выполнение задач с зависимостями, как `needs` в GitHub Actions. Задача: `Job(string Name, List<string> Needs, Func<bool> Run)`. `Execute(jobs)` выполняет задачи волнами: в волне — все задачи, чьи зависимости уже завершились; внутри волны — по алфавиту (Ordinal). Задача, у которой хотя бы одна зависимость упала или пропущена, не запускается и считается `"skipped"`. Результат — словарь «задача → `"success"` / `"failure"` / `"skipped"`» и список волн (имена запущенных или пропущенных задач по волнам). Цикл в зависимостях — `InvalidOperationException`.
starter: |
  public record Job(string Name, List<string> Needs, Func<bool> Run);

  public static class PipelineRunner
  {
      public static (Dictionary<string, string> Results, List<List<string>> Waves) Execute(List<Job> jobs)
      {
      }
  }
tests: |
  var log = new List<string>();
  Func<bool> Ok(string name) => () => { log.Add(name); return true; };
  Func<bool> Fail(string name) => () => { log.Add(name); return false; };

  var (results, waves) = PipelineRunner.Execute(new List<Job>
  {
      new("build", new(), Ok("build")),
      new("lint", new(), Ok("lint")),
      new("unit", new() { "build" }, Ok("unit")),
      new("integration", new() { "build" }, Fail("integration")),
      new("docker", new() { "unit", "integration" }, Ok("docker")),
      new("deploy", new() { "docker" }, Ok("deploy")),
      new("report", new() { "unit", "lint" }, Ok("report")),
  });

  Assert.Equal(new List<string> { "build", "lint" }, waves[0]);
  Assert.Equal(new List<string> { "integration", "unit" }, waves[1]);
  Assert.Equal(new List<string> { "docker", "report" }, waves[2]);
  Assert.Equal(new List<string> { "deploy" }, waves[3]);
  Assert.Equal("failure", results["integration"]);
  Assert.Equal("skipped", results["docker"]);
  Assert.Equal("skipped", results["deploy"]);
  Assert.Equal("success", results["report"]);
  Assert.False(log.Contains("docker"));
  Assert.Equal(new List<string> { "build", "lint", "integration", "unit", "report" }, log);

  Assert.Throws<InvalidOperationException>(() => PipelineRunner.Execute(new List<Job>
  {
      new("a", new() { "b" }, Ok("a")),
      new("b", new() { "a" }, Ok("b")),
  }));
solution: |
  public record Job(string Name, List<string> Needs, Func<bool> Run);

  public static class PipelineRunner
  {
      public static (Dictionary<string, string> Results, List<List<string>> Waves) Execute(List<Job> jobs)
      {
          var results = new Dictionary<string, string>();
          var waves = new List<List<string>>();
          while (results.Count < jobs.Count)
          {
              var ready = jobs
                  .Where(j => !results.ContainsKey(j.Name) && j.Needs.All(results.ContainsKey))
                  .OrderBy(j => j.Name, StringComparer.Ordinal)
                  .ToList();
              if (ready.Count == 0) throw new InvalidOperationException("Cycle in job dependencies");

              foreach (var job in ready)
              {
                  if (job.Needs.Any(n => results[n] != "success")) results[job.Name] = "skipped";
                  else results[job.Name] = job.Run() ? "success" : "failure";
              }
              waves.Add(ready.Select(j => j.Name).ToList());
          }
          return (results, waves);
      }
  }
explain: |
  Задачи одной волны независимы и в настоящем CI идут параллельно на разных машинах. Падение `integration` пропускает `docker` и всё, что от него зависит, а `report`, которому нужны только `unit` и `lint`, выполняется. Так устроены `needs` в GitHub Actions: по умолчанию задача выполняется, только если все зависимости успешны.
variants:
  - prompt: |
      Допишите `MatrixExpander.Expand(axes, exclude, include)` — разворачивание матрицы GitHub Actions. `axes` — оси со значениями (порядок осей и значений сохраняется). Результат — все сочетания (декартово произведение) в виде словарей «ось → значение», в порядке перебора: первая ось меняется медленнее всех. Сочетание удаляется, если подходит под любое правило `exclude` (все пары правила совпадают). Затем в конец добавляются сочетания из `include` как есть. Пустой список осей — пустой результат (до `include`).
    starter: |
      public static class MatrixExpander
      {
          public static List<Dictionary<string, string>> Expand(
              List<(string Axis, List<string> Values)> axes,
              List<Dictionary<string, string>> exclude,
              List<Dictionary<string, string>> include)
          {
          }
      }
    tests: |
      var axes = new List<(string, List<string>)>
      {
          ("os", new() { "ubuntu", "windows" }),
          ("dotnet", new() { "9.0", "10.0" }),
      };
      var result = MatrixExpander.Expand(axes,
          new() { new() { ["os"] = "windows", ["dotnet"] = "9.0" } },
          new() { new() { ["os"] = "macos", ["dotnet"] = "10.0" } });

      string Show(Dictionary<string, string> d) => $"{d["os"]}/{d["dotnet"]}";
      Assert.Equal(new List<string> { "ubuntu/9.0", "ubuntu/10.0", "windows/10.0", "macos/10.0" }, result.Select(Show).ToList());

      var three = MatrixExpander.Expand(new() { ("a", new() { "1", "2" }), ("b", new() { "x" }), ("c", new() { "p", "q", "r" }) },
          new() { new() { ["c"] = "q" } }, new());
      Assert.Equal(4, three.Count);
      Assert.Equal(0, MatrixExpander.Expand(new(), new(), new()).Count);
    solution: |
      public static class MatrixExpander
      {
          public static List<Dictionary<string, string>> Expand(
              List<(string Axis, List<string> Values)> axes,
              List<Dictionary<string, string>> exclude,
              List<Dictionary<string, string>> include)
          {
              var combos = new List<Dictionary<string, string>>();
              if (axes.Count > 0)
              {
                  combos.Add(new Dictionary<string, string>());
                  foreach (var (axis, values) in axes)
                  {
                      combos = combos
                          .SelectMany(c => values.Select(v => new Dictionary<string, string>(c) { [axis] = v }))
                          .ToList();
                  }
              }

              combos.RemoveAll(c => exclude.Any(rule => rule.All(p => c.TryGetValue(p.Key, out var v) && v == p.Value)));
              combos.AddRange(include.Select(i => new Dictionary<string, string>(i)));
              return combos;
          }
      }
    explain: |
      Каждая ось умножает число задач, поэтому матрицы быстро разрастаются: 3 ОС × 3 версии × 2 базы = 18 задач. `exclude` убирает ненужные сочетания, `include` добавляет особые. Правило исключения может задавать не все оси — тогда оно убирает все сочетания с совпадающей частью.
```

```quiz
id: cache-key-task
type: code
lang: csharp
prompt: |
  Допишите `CiCache` — кэш между запусками CI по ключу, как `actions/cache`. `Save(key, content)` сохраняет запись, если записи с таким ключом ещё нет (кэш неизменяемый: повторное сохранение игнорируется, вернуть `false`), иначе — `true`. `Restore(key, restoreKeys)`: точное совпадение ключа — `(content, "hit")`; иначе перебрать `restoreKeys` по порядку, и для первого префикса, с которого начинается хотя бы один сохранённый ключ, вернуть содержимое **самой свежей** такой записи и `"partial"`; ничего — `(null, "miss")`. `Key(prefix, files)` строит ключ: префикс, дефис и хеш содержимого файлов — сумма по модулю 1 000 000 007 кодов символов, умноженных на позицию (с 1) в склеенной строке, в шестнадцатеричном виде нижним регистром. Файлы склеиваются в порядке имени (Ordinal) как `"имя:содержимое\n"`.
starter: |
  public class CiCache
  {
      public bool Save(string key, string content)
      {
      }

      public (string? Content, string Status) Restore(string key, List<string> restoreKeys)
      {
      }

      public static string Key(string prefix, Dictionary<string, string> files)
      {
      }
  }
tests: |
  var lock1 = new Dictionary<string, string> { ["b/packages.lock.json"] = "B1", ["a/packages.lock.json"] = "A1" };
  var lock2 = new Dictionary<string, string> { ["a/packages.lock.json"] = "A2", ["b/packages.lock.json"] = "B1" };
  var k1 = CiCache.Key("nuget-linux", lock1);
  var k2 = CiCache.Key("nuget-linux", lock2);
  Assert.True(k1.StartsWith("nuget-linux-"));
  Assert.NotEqual(k1, k2);
  Assert.Equal(k1, CiCache.Key("nuget-linux", new Dictionary<string, string> { ["a/packages.lock.json"] = "A1", ["b/packages.lock.json"] = "B1" }));

  var cache = new CiCache();
  Assert.Equal((null, "miss"), cache.Restore(k1, new() { "nuget-linux-" }));
  Assert.True(cache.Save(k1, "packages v1"));
  Assert.False(cache.Save(k1, "packages changed"));
  Assert.Equal(("packages v1", "hit"), cache.Restore(k1, new()));

  Assert.Equal(("packages v1", "partial"), cache.Restore(k2, new() { "nuget-windows-", "nuget-linux-" }));
  cache.Save(k2, "packages v2");
  Assert.Equal(("packages v2", "partial"), cache.Restore("nuget-linux-zzz", new() { "nuget-" }));
solution: |
  public class CiCache
  {
      private readonly List<(string Key, string Content)> _entries = new();

      public bool Save(string key, string content)
      {
          if (_entries.Any(e => e.Key == key)) return false;
          _entries.Add((key, content));
          return true;
      }

      public (string? Content, string Status) Restore(string key, List<string> restoreKeys)
      {
          foreach (var e in _entries)
              if (e.Key == key) return (e.Content, "hit");

          foreach (var prefix in restoreKeys)
          {
              for (int i = _entries.Count - 1; i >= 0; i--)
                  if (_entries[i].Key.StartsWith(prefix, StringComparison.Ordinal))
                      return (_entries[i].Content, "partial");
          }
          return (null, "miss");
      }

      public static string Key(string prefix, Dictionary<string, string> files)
      {
          var text = string.Concat(files.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}:{f.Value}\n"));
          long hash = 0;
          for (int i = 0; i < text.Length; i++)
              hash = (hash + text[i] * (long)(i + 1)) % 1_000_000_007;
          return $"{prefix}-{hash:x}";
      }
  }
explain: |
  Ключ зависит от lock-файлов: поменялись зависимости — новый ключ, и кэш соберётся заново. Пока его нет, `restore-keys` дают частичное попадание — старые пакеты, из которых `dotnet restore` докачает только новые. Сортировка файлов делает ключ независимым от порядка обхода каталогов. Кэш неизменяем: под тем же ключом содержимое не перезаписывается.
variants:
  - prompt: |
      Допишите `TriggerFilter.ShouldRun` — решение, запускать ли workflow по событию push. Конфигурация: `Branches` (шаблоны веток, пусто — любые), `PathsIgnore` (шаблоны путей). Событие: ветка и список изменённых файлов. Шаблон: `*` — любые символы, кроме `/`; `**` — любые символы, включая `/`. Workflow запускается, если ветка подходит под любой шаблон `Branches` (или список пуст) и **хотя бы один** изменённый файл не подходит ни под один шаблон `PathsIgnore`. Пустой список файлов — запуск (например, push тега).
    starter: |
      public record TriggerConfig(List<string> Branches, List<string> PathsIgnore);

      public static class TriggerFilter
      {
          public static bool ShouldRun(TriggerConfig config, string branch, List<string> changedFiles)
          {
          }

          public static bool Glob(string pattern, string text)
          {
          }
      }
    tests: |
      var cfg = new TriggerConfig(new() { "main", "release/*" }, new() { "docs/**", "**/*.md" });
      Assert.True(TriggerFilter.ShouldRun(cfg, "main", new() { "src/Program.cs", "README.md" }));
      Assert.False(TriggerFilter.ShouldRun(cfg, "main", new() { "docs/setup/guide.txt", "src/Api/README.md" }));
      Assert.True(TriggerFilter.ShouldRun(cfg, "release/2.1", new() { "src/a.cs" }));
      Assert.False(TriggerFilter.ShouldRun(cfg, "release/2.1/hotfix", new() { "src/a.cs" }));
      Assert.False(TriggerFilter.ShouldRun(cfg, "feature/x", new() { "src/a.cs" }));
      Assert.True(TriggerFilter.ShouldRun(cfg, "main", new()));
      Assert.True(TriggerFilter.ShouldRun(new TriggerConfig(new(), new()), "anything", new() { "x" }));
      Assert.True(TriggerFilter.Glob("**/*.md", "README.md"));
    solution: |
      public record TriggerConfig(List<string> Branches, List<string> PathsIgnore);

      public static class TriggerFilter
      {
          public static bool ShouldRun(TriggerConfig config, string branch, List<string> changedFiles)
          {
              if (config.Branches.Count > 0 && !config.Branches.Any(b => Glob(b, branch))) return false;
              if (changedFiles.Count == 0) return true;
              return changedFiles.Any(f => !config.PathsIgnore.Any(p => Glob(p, f)));
          }

          public static bool Glob(string pattern, string text) => Match(pattern, 0, text, 0);

          private static bool Match(string p, int i, string t, int j)
          {
              if (i == p.Length) return j == t.Length;
              if (p[i] == '*')
              {
                  bool deep = i + 1 < p.Length && p[i + 1] == '*';
                  int next = deep ? i + 2 : i + 1;
                  if (deep && next < p.Length && p[next] == '/' && Match(p, next + 1, t, j)) return true;
                  for (int k = j; k <= t.Length; k++)
                  {
                      if (Match(p, next, t, k)) return true;
                      if (k < t.Length && t[k] == '/' && !deep) return false;
                  }
                  return false;
              }
              return j < t.Length && p[i] == t[j] && Match(p, i + 1, t, j + 1);
          }
      }
    explain: |
      Правка только документации не запускает 15-минутную сборку, а изменение кода вместе с README — запускает. `release/*` подходит к `release/2.1`, но не к `release/2.1/hotfix`: одна звёздочка не проходит через `/`. `**/` может означать и «ни одного каталога», поэтому `**/*.md` ловит и `README.md` в корне.
```

::::

::::traps

- **CI ценен, только если быстрый и обязательный** для влития PR.
- **Задачи без `needs` идут параллельно на разных машинах**; файлы между ними — артефактами.
- **Секреты — только в secrets**, они не доходят до PR из форков.
- **Минимальные `permissions` у `GITHUB_TOKEN`.**
- **Сторонние действия — по хешу коммита.**
- **Кэш по ключу из lock-файлов**, иначе либо не обновится, либо не попадёт.
- **Self-hosted runner и публичный репозиторий — опасное сочетание.**

::::

::::summary

```quiz
id: ci-recall
type: recall
prompt: Как устроены CI и GitHub Actions?
answer: |
  **CI/CD:** CI — каждое изменение собирается и проверяется; continuous delivery — всегда готово к выпуску; continuous deployment — выпуск автоматически.
  **Конвейер .NET:** checkout → setup-dotnet (global.json) → restore с кэшем → build -warnaserror → test → format/анализаторы/уязвимости → артефакт. Быстро, воспроизводимо, красный main чинят сразу, обязательная проверка в защите ветки.
  **GitHub Actions:** `.github/workflows/*.yml`; `on` (push, pull_request, schedule, workflow_dispatch); jobs параллельно на runner-ах, `needs`, `if`; steps (`uses` / `run`) последовательно; артефакты; матрица; services для баз; `actions/cache` с ключом из lock-файлов.
  **Безопасность:** secrets (маскировка, не доходят до форков), `permissions` для GITHUB_TOKEN, OIDC вместо ключей, закрепление действий по хешу, environments с одобрением.
  **Middle:** кэш Docker-слоёв, `paths-ignore`, `concurrency` + `cancel-in-progress`, риски self-hosted runner-ов.
```

::::

::::test

```quiz
id: test-ci-speed
type: choice
part: "Непрерывная интеграция"
prompt: Почему важно, чтобы CI работал быстро?
options:
  - "Медленный CI начинают игнорировать или обходить, а обратная связь приходит, когда автор уже забыл контекст"
  - "GitHub ограничивает время в 1 минуту"
  - "Быстрый CI находит больше ошибок"
  - "Скорость не важна"
answer: 0
explain: |
  Кэш, параллельные задачи и быстрые проверки первыми держат конвейер коротким.
```

```quiz
id: test-format-check
type: choice
part: "Непрерывная интеграция"
prompt: Что делает dotnet format --verify-no-changes в CI?
options:
  - "Проверяет, что код отформатирован по правилам, и падает, если нужны изменения"
  - "Форматирует и коммитит код"
  - "Удаляет форматирование"
  - "Собирает проект"
answer: 0
explain: |
  Споры о стиле решаются автоматически, а ревьюеры смотрят на смысл.
```

```quiz
id: test-red-main
type: choice
part: "Непрерывная интеграция"
prompt: CI на main стал красным. Что делает команда?
options:
  - "Чинит или откатывает виновное изменение в первую очередь"
  - "Продолжает вливать новые PR"
  - "Отключает CI"
  - "Ждёт, пока само починится"
answer: 0
explain: |
  Пока main сломан, все ветки получают сломанную основу, а новые ошибки прячутся за старыми.
```

```quiz
id: test-required-check
type: choice
part: "Непрерывная интеграция"
prompt: Как не дать влить PR с упавшими тестами?
options:
  - "Сделать задачу CI обязательной проверкой в защите ветки main"
  - "Попросить ревьюеров смотреть внимательнее"
  - "Запускать CI после слияния"
  - "Никак"
answer: 0
explain: |
  Кнопка слияния будет недоступна, пока проверка не станет зелёной.
```

```quiz
id: test-trigger-manual
type: choice
part: "GitHub Actions"
prompt: Какой триггер позволяет запустить workflow вручную из интерфейса GitHub?
options:
  - "workflow_dispatch"
  - "push"
  - "schedule"
  - "pull_request"
answer: 0
explain: |
  Часто так делают деплой или служебные задачи с параметрами.
```

```quiz
id: test-schedule
type: choice
part: "GitHub Actions"
prompt: Как запускать проверку уязвимых пакетов каждую ночь?
options:
  - "Триггер schedule с cron-выражением"
  - "Триггер push"
  - "Вручную каждую ночь"
  - "Это невозможно"
answer: 0
explain: |
  Например, `cron: "0 3 * * *"` — каждый день в 3:00 UTC.
```

```quiz
id: test-steps-shared
type: choice
part: "GitHub Actions"
prompt: Видит ли шаг dotnet test файлы, собранные предыдущим шагом dotnet build той же задачи?
options:
  - "Да: шаги одной задачи выполняются последовательно на одной машине"
  - "Нет, каждый шаг на новой машине"
  - "Только через артефакты"
  - "Только на Windows"
answer: 0
explain: |
  Поэтому можно писать `dotnet test --no-build`.
```

```quiz
id: test-services
type: choice
part: "GitHub Actions"
prompt: Как поднять PostgreSQL для интеграционных тестов в задаче GitHub Actions?
options:
  - "Описать его в разделе services задачи или запускать через Testcontainers в тестах"
  - "Установить PostgreSQL на свой ноутбук"
  - "Использовать продакшен-базу"
  - "Это невозможно"
answer: 0
explain: |
  Контейнер живёт столько же, сколько задача, и каждый запуск получает чистую базу.
```

```quiz
id: test-oidc
type: choice
part: "Секреты и безопасность"
prompt: Чем OIDC лучше хранения ключа доступа к облаку в секретах?
options:
  - "Нет долгоживущего ключа: облако выдаёт короткоживущие права по токену конкретного workflow"
  - "OIDC быстрее загружает код"
  - "OIDC не требует настройки облака"
  - "Ничем"
answer: 0
explain: |
  Утечь нечему, а доступ ограничен конкретным репозиторием и веткой.
```

```quiz
id: test-mask
type: choice
part: "Секреты и безопасность"
prompt: Что GitHub делает со значением секрета, если шаг случайно выведет его в лог?
options:
  - "Маскирует звёздочками"
  - "Публикует как есть"
  - "Удаляет репозиторий"
  - "Останавливает GitHub"
answer: 0
explain: |
  Маскировка — страховка, а не повод печатать секреты: преобразованное значение (например, в base64) уже не замаскируется.
```

```quiz
id: test-environment-approval
type: choice
part: "Секреты и безопасность"
prompt: Как сделать, чтобы деплой в production выполнялся только после одобрения ответственного?
options:
  - "Окружение production с обязательными ревьюерами, и задача деплоя ссылается на него"
  - "Написать в README просьбу не деплоить"
  - "Убрать деплой из CI"
  - "Использовать матрицу"
answer: 0
explain: |
  У окружения могут быть свои секреты, ревьюеры и ограничения по веткам.
```

```quiz
id: test-paths-ignore
type: choice
part: "Секреты и безопасность"
level: middle
prompt: Как не запускать сборку, если в коммите изменилась только документация в docs/?
options:
  - "paths-ignore: [\"docs/**\"] у триггера"
  - "if: false"
  - "Удалить workflow"
  - "concurrency"
answer: 0
explain: |
  Если изменены и код, и документация, сборка всё равно запустится.
```

```quiz
id: test-self-hosted
type: choice
part: "Секреты и безопасность"
level: middle
prompt: Почему self-hosted runner опасно подключать к публичному репозиторию?
options:
  - "PR из форка может выполнить произвольный код на вашей машине с доступом к внутренней сети"
  - "Self-hosted runner медленнее"
  - "GitHub это запрещает технически"
  - "Он не поддерживает Docker"
answer: 0
explain: |
  Для публичных проектов используют runner-ы GitHub: это одноразовые чистые машины.
```

::::
