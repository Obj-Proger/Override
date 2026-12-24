---
id: tools.docker.containers
title: Docker, образы и контейнеры
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 1
requires: [tools.git.branching]
quickCheck: [container-vs-vm, image-vs-container, layer-cache, multi-stage]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-works-on-my-machine
type: choice
prompt: "Приложение работает у разработчика, но падает на сервере: там другая версия .NET и нет нужной библиотеки. Что решает эту проблему?"
options:
  - "Упаковать приложение вместе со средой выполнения и зависимостями в образ контейнера и запускать везде его"
  - "Написать подробную инструкцию по настройке сервера"
  - "Разрабатывать прямо на сервере"
  - "Переписать приложение на другом языке"
answer: 0
explain: |
  Контейнер несёт с собой всё нужное для запуска, поэтому ведёт себя одинаково на ноутбуке, в CI и в продакшене.
```

::::

::::part Контейнеры и образы

### Контейнер и виртуальная машина

**Виртуальная машина** эмулирует целый компьютер: у каждой своя операционная система с ядром. Тяжело: гигабайты, минуты на запуск.

**Контейнер** — обычный процесс на хосте, изолированный средствами ядра Linux:

- **namespaces** — у процесса свой вид на систему: свои процессы, сеть, файловая система, имя хоста;
- **cgroups** — ограничения ресурсов: не больше 512 МБ памяти и одного ядра.

Все контейнеры используют **ядро хоста**. Поэтому контейнер запускается за доли секунды и весит десятки мегабайт. Цена — изоляция слабее, чем у ВМ, и Linux-контейнеру нужно ядро Linux (на Windows и macOS Docker Desktop запускает лёгкую Linux-ВМ).

### Образ и контейнер

- **Образ** (image) — неизменяемый шаблон: файловая система с приложением и зависимостями плюс настройки запуска. Как класс.
- **Контейнер** — запущенный экземпляр образа со своим слоем для записи. Как объект. Из одного образа можно запустить сколько угодно контейнеров.

Образы хранятся в **реестрах**: Docker Hub, GitHub Container Registry, Azure Container Registry. Имя образа: `mcr.microsoft.com/dotnet/aspnet:10.0` — реестр, репозиторий, **тег** (версия).

### Слои

Образ состоит из **слоёв** — каждый слой хранит изменения файловой системы относительно предыдущего. Слои общие: десять образов на основе `aspnet:10.0` хранят базовые слои один раз. Контейнер добавляет сверху тонкий слой для записи; при удалении контейнера он исчезает.

Отсюда важное следствие: **данные внутри контейнера временные**. Базу данных в контейнере без тома потеряете при пересоздании.

### Основные команды

```shell
docker pull postgres:18                    # скачать образ
docker run -d --name db -p 5432:5432 -e POSTGRES_PASSWORD=secret postgres:18
docker ps                                  # запущенные контейнеры
docker logs -f db                          # логи контейнера
docker exec -it db psql -U postgres        # выполнить команду внутри
docker stop db && docker rm db             # остановить и удалить
docker images                              # локальные образы
```

- `-d` — в фоне;
- `-p 5432:5432` — **проброс порта**: порт хоста → порт контейнера;
- `-e` — переменная окружения;
- `-v pgdata:/var/lib/postgresql/data` — **том** (volume) для данных, переживающих контейнер.

```quiz
id: container-vs-vm
type: choice
prompt: Почему контейнер запускается намного быстрее виртуальной машины?
options:
  - "Контейнер — изолированный процесс на ядре хоста, ему не нужно загружать свою операционную систему"
  - "Контейнеры работают без процессора"
  - "Контейнеры заранее запущены в облаке"
  - "Виртуальные машины специально замедлены"
answer: 0
explain: |
  Изоляцию дают namespaces и cgroups ядра Linux. Виртуальная машина эмулирует целый компьютер со своим ядром.
variants:
  - prompt: Какой механизм ядра Linux ограничивает контейнеру память и процессор?
    options:
      - "cgroups"
      - "namespaces"
      - "systemd"
      - "iptables"
    explain: |
      Namespaces отвечают за изоляцию (что процесс видит), cgroups — за ограничение ресурсов (сколько он может потребить).
```

```quiz
id: image-vs-container
type: choice
prompt: Как соотносятся образ и контейнер?
options:
  - "Образ — неизменяемый шаблон, контейнер — его запущенный экземпляр; из одного образа можно запустить много контейнеров"
  - "Это одно и то же"
  - "Контейнер — шаблон, образ — запущенный процесс"
  - "Из образа можно запустить только один контейнер"
answer: 0
explain: |
  Как класс и объекты. Изменения внутри контейнера не меняют образ.
variants:
  - prompt: Вы запустили PostgreSQL в контейнере без тома, наполнили базу и пересоздали контейнер. Что с данными?
    options:
      - "Потеряны: они были в слое записи удалённого контейнера"
      - "Сохранились в образе"
      - "Перенеслись автоматически"
      - "Сохранились в реестре"
    explain: |
      Для данных, которые должны пережить контейнер, нужен том: `-v pgdata:/var/lib/postgresql/data`.
```

```quiz
id: port-mapping
type: choice
prompt: Что означает -p 8080:80 в команде docker run?
options:
  - "Запросы на порт 8080 хоста передаются на порт 80 внутри контейнера"
  - "Контейнер слушает порт 8080, а хост — 80"
  - "Ограничение в 8080 соединений"
  - "Используются порты с 80 по 8080"
answer: 0
explain: |
  Слева — порт хоста, справа — порт в контейнере.
```

::::

::::part Dockerfile

### Как собирается образ

**Dockerfile** — рецепт образа. Каждая инструкция создаёт слой:

| Инструкция | Что делает |
|---|---|
| `FROM` | базовый образ |
| `WORKDIR` | рабочий каталог |
| `COPY` | скопировать файлы из контекста сборки |
| `RUN` | выполнить команду при сборке (установить, собрать) |
| `ENV` | переменная окружения |
| `EXPOSE` | документирует порт (сам ничего не пробрасывает) |
| `USER` | пользователь, от которого запускается процесс |
| `ENTRYPOINT` / `CMD` | что запускать при старте контейнера |

### Многоэтапная сборка для .NET

Для сборки нужен SDK (около 800 МБ), а для запуска — только среда выполнения ASP.NET (около 200 МБ). **Многоэтапная сборка** (multi-stage) собирает в одном образе, а в итоговый копирует только результат:

```text
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Shop.Api/Shop.Api.csproj Shop.Api/
RUN dotnet restore Shop.Api/Shop.Api.csproj
COPY . .
RUN dotnet publish Shop.Api/Shop.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shop.Api.dll"]
```

Итоговый образ не содержит SDK, исходников и промежуточных файлов: он меньше, быстрее скачивается, и в нём меньше того, что можно атаковать.

```shell
docker build -t shop-api:1.0 .
docker run -d -p 8080:8080 shop-api:1.0
```

### Кэш слоёв

Docker кэширует слои. Если инструкция и её входные файлы не изменились, слой берётся из кэша. Но как только один слой пересобран, **все следующие тоже пересобираются**.

Поэтому порядок важен: сначала копируют только `.csproj` и делают `restore` (зависимости меняются редко), потом весь код (меняется постоянно). Изменили `Program.cs` — пересоберутся только слои после `COPY . .`, а скачивание пакетов возьмётся из кэша. Если бы `COPY . .` стоял первым, каждая правка кода заново скачивала бы все пакеты.

### .dockerignore

**Контекст сборки** — каталог, который отправляется Docker-у при `docker build`. `.dockerignore` исключает лишнее: `bin/`, `obj/`, `.git/`, `node_modules/`, секреты. Иначе сборка медленнее, кэш сбрасывается от изменений в `obj/`, а в образ могут попасть лишние файлы.

### Хорошие практики

- Фиксированные теги базовых образов (`aspnet:10.0`), а не `latest`: `latest` завтра может стать другой версией.
- Запуск не от root: в официальных образах .NET есть пользователь `app`, начиная с .NET 8 приложение по умолчанию слушает порт `8080`.
- Секреты — не в образе (`ENV PASSWORD=...` виден любому, у кого есть образ), а в переменных окружения при запуске или в хранилище секретов.
- Один процесс на контейнер: приложение и база — разные контейнеры.

```quiz
id: layer-cache
type: choice
prompt: Почему в Dockerfile для .NET сначала копируют .csproj и делают dotnet restore, и только потом копируют весь код?
options:
  - "Чтобы слой с зависимостями брался из кэша, пока не меняется .csproj, а правки кода пересобирали только последующие слои"
  - "Иначе dotnet restore не работает"
  - "Так образ получается меньше"
  - "Это требование синтаксиса Dockerfile"
answer: 0
explain: |
  Когда слой пересобирается, пересобираются и все следующие. Редко меняющееся ставят выше.
variants:
  - prompt: В Dockerfile изменилась строка RUN в середине файла. Какие слои пересоберутся?
    options:
      - "Этот слой и все слои после него"
      - "Только этот слой"
      - "Все слои, включая FROM"
      - "Никакие"
    explain: |
      Каждый слой строится поверх предыдущего, поэтому после изменения кэш дальше использовать нельзя.
```

```quiz
id: multi-stage
type: choice
prompt: Что даёт многоэтапная сборка образа .NET-приложения?
options:
  - "Итоговый образ содержит только среду выполнения и опубликованное приложение, без SDK и исходников"
  - "Приложение собирается быстрее в 10 раз"
  - "Можно запускать несколько приложений в одном контейнере"
  - "Не нужен Dockerfile"
answer: 0
explain: |
  SDK нужен только на этапе сборки. Образ на основе `aspnet` в несколько раз меньше и безопаснее.
variants:
  - prompt: Почему для базового образа указывают тег aspnet:10.0, а не latest?
    options:
      - "latest со временем начнёт указывать на другую версию, и сборка станет невоспроизводимой"
      - "latest не существует"
      - "latest работает медленнее"
      - "Тег 10.0 бесплатный, latest платный"
    explain: |
      Сегодняшняя и завтрашняя сборка с `latest` могут получить разные базовые образы.
```

```quiz
id: env-secret
type: choice
prompt: Почему пароль от базы нельзя прописывать в Dockerfile через ENV?
options:
  - "Он сохранится в слое образа, и его увидит любой, у кого есть доступ к образу"
  - "ENV не поддерживает спецсимволы"
  - "Docker удалит такую переменную"
  - "Можно, это безопасно"
answer: 0
explain: |
  Секреты передают при запуске (переменные окружения, файлы секретов) или берут из хранилища секретов.
```

::::

::::part Сети, тома и отладка

### Тома и монтирование

- **Том** (named volume) — хранилище, которым управляет Docker: `-v pgdata:/var/lib/postgresql/data`. Переживает удаление контейнера. Подходит для данных баз.
- **Монтирование каталога** (bind mount): `-v ./config:/app/config` — каталог хоста виден в контейнере. Удобно в разработке, чтобы правки файлов сразу были видны внутри.

### Сети

Контейнеры в одной пользовательской сети Docker обращаются друг к другу **по имени контейнера**: приложение подключается к `Host=db;Port=5432`, а не к `localhost`. Внутри контейнера `localhost` — это сам контейнер, а не хост и не соседний контейнер. Это частая ошибка новичков.

```shell
docker network create shop
docker run -d --name db --network shop -e POSTGRES_PASSWORD=secret postgres:18
docker run -d --name api --network shop -p 8080:8080 \
  -e ConnectionStrings__Default="Host=db;Database=shop;Username=postgres;Password=secret" shop-api:1.0
```

Двойное подчёркивание в имени переменной `ConnectionStrings__Default` — так конфигурация ASP.NET Core читает вложенный ключ `ConnectionStrings:Default` из переменных окружения.

### Отладка

- `docker logs <имя>` — что приложение написало в stdout. Поэтому в контейнерах логи пишут в консоль, а не в файлы.
- `docker exec -it <имя> sh` — зайти внутрь и посмотреть файлы, переменные, сеть.
- `docker inspect <имя>` — вся конфигурация: сети, тома, переменные.
- Контейнер сразу завершился — смотреть `docker ps -a` (код выхода) и логи.

:::level middle

### Размер и безопасность образа

- Образы на **chiseled** или **alpine**-основе (`aspnet:10.0-noble-chiseled`) — без оболочки и менеджера пакетов: меньше размер, меньше уязвимостей. Но и `docker exec ... sh` не сработает.
- Сканирование уязвимостей (`docker scout`, Trivy) в CI.
- **Native AOT** и самодостаточная публикация позволяют обойтись образом `runtime-deps` без среды .NET вовсе.
- `dotnet publish /t:PublishContainer` собирает образ без Dockerfile — средствами SDK.

### Ресурсы и сигналы

Лимиты `--memory 512m --cpus 1` попадают в cgroups, и .NET учитывает их: размер кучи и число потоков пула подстраиваются под лимит контейнера. При остановке Docker посылает процессу SIGTERM и ждёт (по умолчанию 10 секунд), затем SIGKILL. ASP.NET Core на SIGTERM корректно завершает текущие запросы — если процесс запущен как `ENTRYPOINT ["dotnet", ...]` в exec-форме. В shell-форме (`ENTRYPOINT dotnet ...`) сигнал получает оболочка, а не приложение.

```quiz
id: exec-form
type: choice
prompt: Почему ENTRYPOINT пишут в exec-форме ["dotnet", "App.dll"], а не строкой dotnet App.dll?
options:
  - "В exec-форме приложение — главный процесс и получает SIGTERM при остановке; в shell-форме сигнал уходит оболочке"
  - "Строковая форма не поддерживается"
  - "Exec-форма быстрее компилирует"
  - "Разницы нет"
answer: 0
explain: |
  Без SIGTERM приложение не завершит запросы корректно и будет убито через тайм-аут.
```

:::

```quiz
id: localhost-in-container
type: choice
prompt: Приложение в контейнере не может подключиться к PostgreSQL в соседнем контейнере по Host=localhost. Почему?
options:
  - "Внутри контейнера localhost — это сам контейнер; к соседу обращаются по имени контейнера в общей сети"
  - "PostgreSQL не работает в Docker"
  - "Нужно открыть порт 80"
  - "localhost запрещён в строках подключения"
answer: 0
explain: |
  В одной пользовательской сети Docker контейнеры находят друг друга по именам: `Host=db`.
variants:
  - prompt: Как ASP.NET Core прочитает переменную окружения ConnectionStrings__Default?
    options:
      - "Как ключ конфигурации ConnectionStrings:Default — двойное подчёркивание заменяет двоеточие"
      - "Как ключ ConnectionStrings__Default без изменений"
      - "Никак, переменные окружения не читаются"
      - "Только если она указана в appsettings.json"
    explain: |
      Двоеточие нельзя использовать в именах переменных окружения на всех платформах, поэтому используется `__`.
```

```quiz
id: volume-vs-bind
type: choice
prompt: Чем именованный том отличается от монтирования каталога хоста?
options:
  - "Томом управляет Docker, он хорош для данных баз; bind mount показывает в контейнере конкретный каталог хоста, удобно в разработке"
  - "Это одно и то же"
  - "Тома удаляются вместе с контейнером"
  - "Bind mount работает только на Windows"
answer: 0
explain: |
  Оба переживают удаление контейнера, но том не зависит от структуры папок хоста.
```

::::

::::practice

```quiz
id: layer-cache-task
type: code
lang: csharp
prompt: |
  Допишите `LayerCache` — модель кэша слоёв Docker. Инструкция: `Step(string Command, string Inputs)`; `Inputs` — хеш входных файлов (для `COPY`) или пустая строка. Ключ слоя — ключ предыдущего слоя + команда + входы (ключ первого строится от пустой строки), так что изменение любого шага меняет ключи всех следующих. `Build(steps)` возвращает список `"CACHED <команда>"` или `"RUN <команда>"` по шагам и запоминает построенные слои. Слой берётся из кэша, если слой с таким ключом уже строился в любой из прошлых сборок.
starter: |
  public record Step(string Command, string Inputs = "");

  public class LayerCache
  {
      public List<string> Build(List<Step> steps)
      {
      }
  }
tests: |
  var cache = new LayerCache();
  List<Step> Dockerfile(string csproj, string code) => new()
  {
      new("FROM sdk:10.0"),
      new("COPY *.csproj", csproj),
      new("RUN dotnet restore"),
      new("COPY . .", code),
      new("RUN dotnet publish"),
  };

  Assert.Equal(new List<string> { "RUN FROM sdk:10.0", "RUN COPY *.csproj", "RUN RUN dotnet restore", "RUN COPY . .", "RUN RUN dotnet publish" },
      cache.Build(Dockerfile("p1", "c1")));

  Assert.Equal(new List<string> { "CACHED FROM sdk:10.0", "CACHED COPY *.csproj", "CACHED RUN dotnet restore", "RUN COPY . .", "RUN RUN dotnet publish" },
      cache.Build(Dockerfile("p1", "c2")));

  Assert.Equal(new List<string> { "CACHED FROM sdk:10.0", "RUN COPY *.csproj", "RUN RUN dotnet restore", "RUN COPY . .", "RUN RUN dotnet publish" },
      cache.Build(Dockerfile("p2", "c2")));

  Assert.Equal(5, cache.Build(Dockerfile("p1", "c1")).Count(s => s.StartsWith("CACHED")));
solution: |
  public record Step(string Command, string Inputs = "");

  public class LayerCache
  {
      private readonly HashSet<string> _built = new();

      public List<string> Build(List<Step> steps)
      {
          var result = new List<string>();
          var key = "";
          foreach (var step in steps)
          {
              key = $"{key}|{step.Command}|{step.Inputs}";
              result.Add((_built.Contains(key) ? "CACHED " : "RUN ") + step.Command);
              _built.Add(key);
          }
          return result;
      }
  }
explain: |
  Ключ каждого слоя включает ключ предыдущего, поэтому изменение `.csproj` сбрасывает кэш для `restore` и всего ниже, а изменение кода — только для последних двух шагов. Последняя сборка полностью из кэша: такие слои уже строились. Настоящий Docker вместо склейки строк считает хеши.
variants:
  - prompt: |
      Допишите `ImageRef.Parse` — разбор имени образа Docker. Формат: `[реестр/]репозиторий[:тег][@digest]`. Реестр — первый сегмент до `/`, если в нём есть `.` или `:` или он равен `localhost`; иначе реестр — `docker.io`, а репозиторий без `/` получает префикс `library/` (`postgres` → `library/postgres`). Тег — после последнего `:` в последнем сегменте пути (двоеточие в реестре с портом — не тег); без тега и digest — `latest`. Digest — после `@`, тогда тег без явного указания — `null`. Вернуть `ImageRef(Registry, Repository, Tag, Digest)`.
    starter: |
      public record ImageRef(string Registry, string Repository, string? Tag, string? Digest)
      {
          public static ImageRef Parse(string name)
          {
          }
      }
    tests: |
      Assert.Equal(new ImageRef("docker.io", "library/postgres", "18", null), ImageRef.Parse("postgres:18"));
      Assert.Equal(new ImageRef("docker.io", "library/redis", "latest", null), ImageRef.Parse("redis"));
      Assert.Equal(new ImageRef("mcr.microsoft.com", "dotnet/aspnet", "10.0", null), ImageRef.Parse("mcr.microsoft.com/dotnet/aspnet:10.0"));
      Assert.Equal(new ImageRef("localhost:5000", "shop-api", "1.2.3", null), ImageRef.Parse("localhost:5000/shop-api:1.2.3"));
      Assert.Equal(new ImageRef("docker.io", "bitnami/kafka", "latest", null), ImageRef.Parse("bitnami/kafka"));
      Assert.Equal(new ImageRef("ghcr.io", "acme/app", null, "sha256:abc123"), ImageRef.Parse("ghcr.io/acme/app@sha256:abc123"));
      Assert.Equal(new ImageRef("localhost", "app", "dev", null), ImageRef.Parse("localhost/app:dev"));
    solution: |
      public record ImageRef(string Registry, string Repository, string? Tag, string? Digest)
      {
          public static ImageRef Parse(string name)
          {
              string? digest = null;
              var at = name.IndexOf('@');
              if (at >= 0)
              {
                  digest = name[(at + 1)..];
                  name = name[..at];
              }

              var registry = "docker.io";
              var slash = name.IndexOf('/');
              if (slash >= 0)
              {
                  var first = name[..slash];
                  if (first.Contains('.') || first.Contains(':') || first == "localhost")
                  {
                      registry = first;
                      name = name[(slash + 1)..];
                  }
              }

              string? tag = null;
              var lastSlash = name.LastIndexOf('/');
              var colon = name.LastIndexOf(':');
              if (colon > lastSlash)
              {
                  tag = name[(colon + 1)..];
                  name = name[..colon];
              }

              if (registry == "docker.io" && !name.Contains('/')) name = "library/" + name;
              if (tag is null && digest is null) tag = "latest";
              return new ImageRef(registry, name, tag, digest);
          }
      }
    explain: |
      `postgres:18` на самом деле `docker.io/library/postgres:18` — короткие имена раскрываются в официальные образы Docker Hub. Двоеточие в `localhost:5000` — порт реестра, поэтому тег ищут только в последнем сегменте. Digest (`@sha256:...`) указывает на неизменяемое содержимое образа: в отличие от тега, его нельзя «перевесить» на другую сборку.
```

```quiz
id: run-args-task
type: code
lang: csharp
prompt: |
  Допишите `RunArgs.Parse` — разбор аргументов `docker run` в конфигурацию контейнера. Поддерживаются: `-d` (фон), `--name <имя>`, `-p <хост>:<контейнер>` (можно несколько; порты — числа 1–65535, иначе `ArgumentException`), `-e <КЛЮЧ>=<значение>` (значение может содержать `=`; повтор ключа перезаписывает), `-v <источник>:<путь>`, `--network <сеть>`. Первый аргумент, не начинающийся с `-` и не являющийся значением опции, — образ; всё после образа — команда. Неизвестная опция до образа — `ArgumentException`. Нет образа — `ArgumentException`.
starter: |
  public class RunConfig
  {
      public bool Detached { get; set; }
      public string? Name { get; set; }
      public string? Network { get; set; }
      public List<(int Host, int Container)> Ports { get; } = new();
      public Dictionary<string, string> Env { get; } = new();
      public List<(string Source, string Target)> Volumes { get; } = new();
      public string Image { get; set; } = "";
      public List<string> Command { get; } = new();
  }

  public static class RunArgs
  {
      public static RunConfig Parse(string[] args)
      {
      }
  }
tests: |
  var cfg = RunArgs.Parse(new[]
  {
      "-d", "--name", "api", "-p", "8080:8080", "-p", "9090:9090",
      "-e", "ConnectionStrings__Default=Host=db;Password=x=y", "-e", "MODE=a", "-e", "MODE=b",
      "-v", "pgdata:/data", "--network", "shop", "shop-api:1.0", "--urls", "http://+:8080",
  });
  Assert.True(cfg.Detached);
  Assert.Equal("api", cfg.Name);
  Assert.Equal("shop", cfg.Network);
  Assert.Equal(new List<(int, int)> { (8080, 8080), (9090, 9090) }, cfg.Ports);
  Assert.Equal("Host=db;Password=x=y", cfg.Env["ConnectionStrings__Default"]);
  Assert.Equal("b", cfg.Env["MODE"]);
  Assert.Equal(new List<(string, string)> { ("pgdata", "/data") }, cfg.Volumes);
  Assert.Equal("shop-api:1.0", cfg.Image);
  Assert.Equal(new List<string> { "--urls", "http://+:8080" }, cfg.Command);

  Assert.False(RunArgs.Parse(new[] { "redis" }).Detached);
  Assert.Throws<ArgumentException>(() => RunArgs.Parse(new[] { "-p", "70000:80", "redis" }));
  Assert.Throws<ArgumentException>(() => RunArgs.Parse(new[] { "--privileged", "redis" }));
  Assert.Throws<ArgumentException>(() => RunArgs.Parse(new[] { "-d" }));
solution: |
  public class RunConfig
  {
      public bool Detached { get; set; }
      public string? Name { get; set; }
      public string? Network { get; set; }
      public List<(int Host, int Container)> Ports { get; } = new();
      public Dictionary<string, string> Env { get; } = new();
      public List<(string Source, string Target)> Volumes { get; } = new();
      public string Image { get; set; } = "";
      public List<string> Command { get; } = new();
  }

  public static class RunArgs
  {
      private static int Port(string value) =>
          int.TryParse(value, out var p) && p is >= 1 and <= 65535 ? p : throw new ArgumentException($"Bad port {value}");

      private static (string, string) Pair(string value, char separator)
      {
          var i = value.IndexOf(separator);
          if (i <= 0) throw new ArgumentException($"Bad value {value}");
          return (value[..i], value[(i + 1)..]);
      }

      public static RunConfig Parse(string[] args)
      {
          var cfg = new RunConfig();
          int k = 0;
          string Next() => k + 1 < args.Length ? args[++k] : throw new ArgumentException($"Missing value for {args[k]}");

          for (; k < args.Length; k++)
          {
              var a = args[k];
              if (!a.StartsWith('-'))
              {
                  cfg.Image = a;
                  cfg.Command.AddRange(args.Skip(k + 1));
                  return cfg;
              }
              switch (a)
              {
                  case "-d": cfg.Detached = true; break;
                  case "--name": cfg.Name = Next(); break;
                  case "--network": cfg.Network = Next(); break;
                  case "-p":
                      var (host, container) = Pair(Next(), ':');
                      cfg.Ports.Add((Port(host), Port(container)));
                      break;
                  case "-e":
                      var (key, value) = Pair(Next(), '=');
                      cfg.Env[key] = value;
                      break;
                  case "-v":
                      cfg.Volumes.Add(Pair(Next(), ':'));
                      break;
                  default: throw new ArgumentException($"Unknown option {a}");
              }
          }
          throw new ArgumentException("Image is required");
      }
  }
explain: |
  Всё после имени образа — аргументы для процесса в контейнере, а не для Docker: поэтому `--urls` попало в команду, а не вызвало ошибку. Значение переменной делится только по первому `=`, иначе строка подключения сломалась бы. Порядок «опции, образ, команда» — частый источник ошибок: `docker run redis -d` передаст `-d` самому Redis.
variants:
  - prompt: |
      Допишите `EnvConfig.ToKeys` — преобразование переменных окружения в ключи конфигурации ASP.NET Core. Учитываются только переменные с префиксом (например, `SHOP_`, без учёта регистра); префикс отрезается. `__` превращается в `:`. Ключи сравниваются без учёта регистра: при повторе побеждает переменная, идущая позже. Результат — словарь «ключ → значение», ключи в том регистре, в каком они пришли в последней переменной; `ToSortedList` возвращает строки `"ключ=значение"`, отсортированные по ключу (OrdinalIgnoreCase).
    starter: |
      public static class EnvConfig
      {
          public static Dictionary<string, string> ToKeys(List<(string Name, string Value)> env, string prefix)
          {
          }

          public static List<string> ToSortedList(Dictionary<string, string> keys)
          {
          }
      }
    tests: |
      var env = new List<(string, string)>
      {
          ("SHOP_ConnectionStrings__Default", "Host=db"),
          ("PATH", "/usr/bin"),
          ("shop_Logging__LogLevel__Default", "Warning"),
          ("SHOP_Features__Cart__Enabled", "true"),
          ("SHOP_FEATURES__CART__ENABLED", "false"),
      };
      var keys = EnvConfig.ToKeys(env, "SHOP_");
      Assert.Equal(3, keys.Count);
      Assert.Equal("Host=db", keys["ConnectionStrings:Default"]);
      Assert.Equal("false", keys["features:cart:enabled"]);
      Assert.Equal(new List<string>
      {
          "ConnectionStrings:Default=Host=db",
          "FEATURES:CART:ENABLED=false",
          "Logging:LogLevel:Default=Warning",
      }, EnvConfig.ToSortedList(keys));
    solution: |
      public static class EnvConfig
      {
          public static Dictionary<string, string> ToKeys(List<(string Name, string Value)> env, string prefix)
          {
              var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
              foreach (var (name, value) in env)
              {
                  if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                  var key = name[prefix.Length..].Replace("__", ":");
                  result.Remove(key);
                  result[key] = value;
              }
              return result;
          }

          public static List<string> ToSortedList(Dictionary<string, string> keys) =>
              keys.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase)
                  .Select(k => $"{k.Key}={k.Value}")
                  .ToList();
      }
    explain: |
      Ключи конфигурации в .NET нечувствительны к регистру, поэтому `Features:Cart:Enabled` и `FEATURES:CART:ENABLED` — один ключ. `Remove` перед записью нужен, чтобы словарь запомнил новое написание ключа. Так `AddEnvironmentVariables("SHOP_")` подмешивает настройки контейнера поверх `appsettings.json`.
```

::::

::::traps

- **Контейнер — процесс на ядре хоста**, а не ВМ.
- **Данные в контейнере без тома временные.**
- **`-p хост:контейнер`** — не перепутать порядок.
- **Порядок инструкций влияет на кэш**: зависимости — выше кода.
- **`latest` — невоспроизводимые сборки.**
- **Секреты в `ENV` Dockerfile остаются в образе.**
- **`localhost` в контейнере — сам контейнер.**
- **`EXPOSE` ничего не пробрасывает**; пробрасывает `-p`.
- **Опции `docker run` — до имени образа**, после него — команда контейнера.

::::

::::summary

```quiz
id: docker-recall
type: recall
prompt: Что нужно знать о Docker, образах и контейнерах?
answer: |
  **Контейнер vs ВМ:** изолированный процесс на ядре хоста (namespaces — изоляция, cgroups — ресурсы), быстрый и лёгкий; ВМ — своё ядро.
  **Образ:** неизменяемый шаблон из слоёв, контейнер — экземпляр с тонким слоем записи; реестры и теги; данные — в томах.
  **Команды:** `run -d --name -p хост:контейнер -e -v --network`, `ps`, `logs`, `exec -it`, `stop/rm`, `build -t`.
  **Dockerfile:** FROM, WORKDIR, COPY, RUN, ENV, EXPOSE, USER, ENTRYPOINT/CMD; многоэтапная сборка (sdk → aspnet); кэш слоёв (csproj + restore выше кода); `.dockerignore`; фиксированные теги, не root, порт 8080, без секретов в образе.
  **Сети и тома:** контейнеры в одной сети — по именам, `localhost` — сам контейнер; `__` в переменных = `:` в конфигурации; volume vs bind mount; логи в stdout.
  **Middle:** chiseled-образы, сканирование, PublishContainer, лимиты cgroups и .NET, SIGTERM и exec-форма ENTRYPOINT.
```

::::

::::test

```quiz
id: test-namespaces
type: choice
part: "Контейнеры и образы"
prompt: За что отвечают namespaces в Linux-контейнерах?
options:
  - "За изоляцию: у контейнера свои процессы, сеть, файловая система и имя хоста"
  - "За ограничение памяти"
  - "За сборку образов"
  - "За хранение образов"
answer: 0
explain: |
  Ограничение ресурсов — задача cgroups.
```

```quiz
id: test-shared-layers
type: choice
part: "Контейнеры и образы"
prompt: На сервере 10 разных образов на основе aspnet:10.0. Сколько раз хранятся базовые слои aspnet?
options:
  - "Один раз: слои общие для всех образов"
  - "Десять раз"
  - "Ни разу, они скачиваются при каждом запуске"
  - "Зависит от числа контейнеров"
answer: 0
explain: |
  Слои адресуются по содержимому и переиспользуются.
```

```quiz
id: test-registry
type: choice
part: "Контейнеры и образы"
prompt: Где хранятся образы для обмена между машинами?
options:
  - "В реестре: Docker Hub, GitHub Container Registry, Azure Container Registry"
  - "В репозитории Git"
  - "В базе данных"
  - "Только на машине, где их собрали"
answer: 0
explain: |
  CI собирает образ и публикует в реестр, сервер скачивает его оттуда.
```

```quiz
id: test-exec
type: choice
part: "Контейнеры и образы"
prompt: Как выполнить команду psql внутри работающего контейнера db?
options:
  - "docker exec -it db psql -U postgres"
  - "docker run db psql"
  - "docker build db psql"
  - "docker logs db psql"
answer: 0
explain: |
  `docker run` создал бы новый контейнер, а `exec` выполняет команду в уже запущенном.
```

```quiz
id: test-expose
type: choice
part: "Dockerfile"
prompt: Что делает инструкция EXPOSE 8080 в Dockerfile?
options:
  - "Документирует, какой порт слушает приложение; сама порт не пробрасывает"
  - "Пробрасывает порт 8080 на хост"
  - "Открывает порт в файрволе"
  - "Запускает приложение на порту 8080"
answer: 0
explain: |
  Пробрасывает порт ключ `-p` при `docker run`.
```

```quiz
id: test-dockerignore
type: choice
part: "Dockerfile"
prompt: Зачем нужен файл .dockerignore?
options:
  - "Исключить из контекста сборки лишнее: bin, obj, .git, секреты — сборка быстрее, кэш стабильнее, в образ не попадает лишнее"
  - "Чтобы Docker игнорировал ошибки"
  - "Чтобы не запускать контейнер"
  - "Он заменяет .gitignore"
answer: 0
explain: |
  Без него `COPY . .` копирует всё, включая результаты локальной сборки.
```

```quiz
id: test-run-vs-cmd
type: choice
part: "Dockerfile"
prompt: Чем RUN отличается от ENTRYPOINT в Dockerfile?
options:
  - "RUN выполняется при сборке образа, ENTRYPOINT задаёт, что запускать при старте контейнера"
  - "Это синонимы"
  - "RUN запускает приложение, ENTRYPOINT устанавливает пакеты"
  - "RUN работает только в Windows"
answer: 0
explain: |
  `RUN dotnet publish` — при сборке, `ENTRYPOINT ["dotnet", "App.dll"]` — при запуске.
```

```quiz
id: test-nonroot
type: choice
part: "Dockerfile"
prompt: Зачем запускать приложение в контейнере не от root (USER app)?
options:
  - "При взломе приложения у атакующего будет меньше прав внутри контейнера и меньше шансов выбраться на хост"
  - "От root приложение не запускается"
  - "Так быстрее"
  - "Это нужно только на Windows"
answer: 0
explain: |
  Принцип минимальных привилегий. Официальные образы .NET содержат пользователя `app`.
```

```quiz
id: test-logs-stdout
type: choice
part: "Сети, тома и отладка"
prompt: Куда приложению в контейнере лучше писать логи?
options:
  - "В stdout/stderr: их собирает docker logs и системы сбора логов"
  - "В файл внутри контейнера"
  - "В образ"
  - "Никуда"
answer: 0
explain: |
  Файл внутри контейнера исчезнет вместе с ним, а stdout собирается средой выполнения.
```

```quiz
id: test-exited
type: choice
part: "Сети, тома и отладка"
prompt: Контейнер сразу завершается после запуска. С чего начать разбор?
options:
  - "docker ps -a (код выхода) и docker logs — что приложение написало перед падением"
  - "Переустановить Docker"
  - "Удалить все образы"
  - "Увеличить диск"
answer: 0
explain: |
  Чаще всего причина в логах: нет строки подключения, неверный путь к DLL, исключение при старте.
```

```quiz
id: test-bind-dev
type: choice
part: "Сети, тома и отладка"
prompt: Когда удобно монтирование каталога хоста (bind mount)?
options:
  - "В разработке: правки файлов на хосте сразу видны внутри контейнера"
  - "Для данных продакшен-базы"
  - "Для хранения образов"
  - "Никогда"
answer: 0
explain: |
  Для данных баз надёжнее именованные тома, которыми управляет Docker.
```

```quiz
id: test-chiseled
type: choice
part: "Сети, тома и отладка"
level: middle
prompt: Чем хороши chiseled-образы .NET?
options:
  - "В них нет оболочки и менеджера пакетов: меньше размер и меньше поверхность атаки"
  - "В них есть SDK"
  - "Они работают без Linux"
  - "В них удобно отлаживать через sh"
answer: 0
explain: |
  Обратная сторона — внутрь не зайдёшь через `docker exec ... sh`.
```

```quiz
id: test-sigterm
type: choice
part: "Сети, тома и отладка"
level: middle
prompt: Что происходит при docker stop?
options:
  - "Процессу посылается SIGTERM, через тайм-аут (по умолчанию 10 с) — SIGKILL"
  - "Контейнер сразу убивается"
  - "Контейнер ставится на паузу"
  - "Образ удаляется"
answer: 0
explain: |
  ASP.NET Core на SIGTERM корректно завершает текущие запросы, если получает сигнал сам.
```

::::
